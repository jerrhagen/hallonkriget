using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// Den som arbetar vid ett hus. Hen står vid ett arbetsställe (WorkPlaces), händerna griper om husets eget redskap och redskapet går i
/// takt med dem, och ibland byter hen ställe. Har huset inget ställe står hen vid dörren och arbetar med sitt eget verktyg. Allt är
/// räknat från husets nedre vänstra hörn, i bild utom höjden på marken, och bestäms av tick och husets frö.
/// </summary>
public partial class Workman : Node2D
{
    /// <summary>Så många tick står hen vid ett ställe innan det är dags för nästa, när huset har flera.</summary>
    private const int Shift = 260;

    private const float Pace = 46;

    /// <summary>Så fort kliver hen upp på lådan, i pixlar per sekund.</summary>
    private const float StepUp = 90;

    /// <summary>För provscenen: alla står vid det stället i ordningen (Arbetsprov --plats=1).</summary>
    internal static int? Only { get; set; }

    /// <summary>Lådorna i LifeArt: så höga är de. Den som bara behöver ett par pixlar till sträcker på sig.</summary>
    private static readonly (string Name, float Up)[] Crates = { ("lada_0", 8), ("lada_1", 16) };

    /// <summary>Ett ställe, räknat för just den här figuren.</summary>
    private sealed record Post(Bench? Bench, Vector2 At, float Up, Vector2 GripF, Vector2 GripB)
    {
        /// <summary>Så mycket av höjden är trappan eller golvet, och inte lådan.</summary>
        public float Floor { get; init; }
    }

    private readonly Post[] _posts;
    private readonly HouseLife? _life;
    private readonly float _front;
    private readonly Vector2 _corner;
    private readonly int _seed;
    private readonly List<Node2D> _props = new();
    private readonly Dictionary<Post, Node2D> _things = new();
    private Node2D? _halves;
    private Post _post;
    private Vector2 _at;
    private float _up, _grip, _fed, _share, _split;
    private bool _busy, _arrived = true, _first = true;

    public Klippdocka Doll { get; }

    /// <summary>Slaget tog, vid ett ställe som sprutar: källans slag och var.</summary>
    public event Action<string, Vector2>? Struck;

    /// <summary>
    /// at är platsen vid dörren, för hus utan ställen. from är var hen kommer ifrån, eller null när hen redan var där. front är väggens
    /// fot: hen sorteras alltid framför den. corner är husets nedre vänstra hörn på marken.
    /// </summary>
    public Workman(string figure, Bench[] benches, Vector2 at, Vector2? from, float front, HouseLife? life, int seed, Vector2 corner)
    {
        (_front, _life, _seed, _corner) = (front, life, seed, corner);
        Doll = new Klippdocka(figure) { Scale = Vector2.One * PersonView.FigureScale };
        foreach (var b in benches)
            if (!Doll.Can(b.Motion)) GD.PushError($"{figure} har inte rörelsen {b.Motion}: lägg till kroppen i VEM i art/people/arbete.py");
        _posts = benches.Where(b => Doll.Can(b.Motion)).Select(b => OnFloor(Measure(b))).ToArray();
        if (_posts.Length == 0) _posts = new[] { new Post(null, at, 0, default, default) };
        _post = _posts[0];
        _at = from ?? _post.At;
        _arrived = from is null;
        if (_arrived) _up = _post.Up;
        AddChild(Doll);
        Doll.Worked += Strike;
        Place();
    }

    /// <summary>Hen står uppe på huset, så mycket högre än marken framför: vedkastaren.</summary>
    public float Lifted
    {
        init
        {
            if (_posts[0].Bench is null) _up = value;
            Place();
        }
    }

    /// <summary>Var hen står, från husets hörn, på marken.</summary>
    public Vector2 At => _at;

    /// <summary>Hen är framme vid sitt ställe och arbetar.</summary>
    public bool AtWork => _busy && _arrived;

    /// <summary>Hen har sitt eget verktyg i handen. Slaktaren hugger bilan i kubben när han går till röktunnan.</summary>
    public bool HasOwnTool => !AtWork || _post.Bench?.Tool is null;

    /// <summary>Djuret som hen sköter om just nu.</summary>
    public (Vector2 At, int Way)? Tends => AtWork ? _post.Bench?.Animal : null;

    /// <summary>Djuret har kommit dit. Innan dess väntar hen på det.</summary>
    public bool HasAnimal { get; set; }

    // ---- Var fötterna ska stå ----

    private Post Measure(Bench b)
    {
        const float s = PersonView.FigureScale;
        bool tall = Doll.Figure.Height > 120;
        if (b.Hit is null && (b.Part is null || b.X != 0) && !b.Round) return new Post(b, new Vector2(b.X + (tall ? 0 : b.Way * b.Shorter), -b.Ground + b.Nearer), 0, b.Shaft.A, b.Shaft.B);
        if (b.Hit is { } hit)
        {
            var tip = Lowest(b.Motion, Doll.ToolTip(b.Tool, b.Head)) * s;
            var (up, ground) = Stand(-hit.Y - b.Ground + tip.Y, b, tall);
            var at = new Vector2(hit.X - b.Way * tip.X, -ground);
            // Städet, kubben och röktunnan står på marken där de är. Ligger den högre där hen står går hen lite närmare, så att det tar lika lågt.
            if (b.ThingAt != Vector2.Zero && !b.OnHouse) at.Y += Mathf.Clamp(Lift(at) - Lift(b.ThingAt), -20, 20);
            return new Post(b, at, up, default, default);
        }
        // Handen tar på skaftet där den når utan att sträcka sig, och den andra en bit längre ner
        var hand = Doll.ToolAt(b.Motion, 0, Vector2.Zero) * s;
        var (a, e) = b.Shaft;
        float low = Mathf.Min(-a.Y, -e.Y), high = Mathf.Max(-a.Y, -e.Y), reach = b.Ground - hand.Y;
        if (Lowest(b, tall) is { } lowest)
        {
            // Mitt emellan det högsta och det lägsta som händerna går
            float pull = lowest + Pull(b) / 2;
            var (box, foot) = Stand(Mathf.Max(0, pull - reach), b, tall);
            return new Post(b, new Vector2(OnShaft(b, pull + Pull(b)).X - b.Way * hand.X, -foot), tall ? 0 : box + b.Higher, a, e);
        }
        var (raised, floor) = Stand(Mathf.Max(0, low - reach) + b.Higher, b, tall);
        float t = Mathf.Abs(a.Y - e.Y) < 0.5f ? 0.5f : Mathf.Clamp((reach + raised + a.Y) / (a.Y - e.Y), 0, 1);
        var grip = a.Lerp(e, t);
        var second = grip.MoveToward(-a.Y < -e.Y ? a : e, tall ? 7 : 4);
        if (grip.DistanceTo(second) < 3 && a != e) second = grip.MoveToward(-a.Y < -e.Y ? e : a, tall ? 7 : 4);
        var middle = b.Round && _life?.Part(b.Part!) is { } wheel ? wheel.Spec.Pivot : grip;
        return new Post(b, new Vector2(b.X != 0 ? b.X : middle.X - b.Way * (hand.X + b.Away * (tall ? 1 : 1.2f) - (tall ? b.Closer : 0)), -floor), raised, grip, second);
    }

    /// <summary>En människa har axlarna högre och tar högre upp.</summary>
    private static float? Lowest(Bench b, bool tall) => b.HandOverHand + (tall ? 4 : 0);

    /// <summary>Så långt drar en hand innan den andra tar vid: delen går hela vägen på två tag.</summary>
    private float Pull(Bench b) => (_life?.Part(b.Part!)?.Spec.Shift.Y ?? 0) / 2;

    /// <summary>Punkten på skaftet så högt över marken, när delen är stilla.</summary>
    private static Vector2 OnShaft(Bench b, float up) => b.Shaft.A.Lerp(b.Shaft.B, (up + b.Shaft.A.Y) / (b.Shaft.A.Y - b.Shaft.B.Y));

    /// <summary>
    /// Var händerna är på en del som dras ner och går upp igen (HousePart, "folj"). Den ena håller och följer med medan den andra släpper och
    /// tar ett nytt tag, och händerna är lika högt upp vid samma läge på väg ner som på väg upp.
    /// </summary>
    private (Vector2 Front, Vector2 Back)? Climbing(Bench b, float lowest)
    {
        float pull = Pull(b), gone = 1 - Mathf.Cos(Doll.Rounds * Mathf.Tau), share = Mathf.Abs(1 - gone);        // gone: 0 till 2 tag
        float loose = 3 * Mathf.Sin(share * Mathf.Pi);
        if (On(share, gone > 1) is { } f && On(1 - share, gone < 1) is { } g) return (f, g);
        return null;

        Vector2? On(float high, bool free) => _life!.PointOn(b.Part!, OnShaft(b, lowest + pull * (high + gone))) - new Vector2(free ? b.Way * loose : 0, 0);
    }

    /// <summary>I en backe står huset på en stenfot, och den som arbetar vid ugnen eller inne i porten följer med upp. Den som sår framför dörren står på trappans sten.</summary>
    private Post OnFloor(Post post)
    {
        if (_life is null || post.Bench is not { } b) return post;
        if (!b.OnHouse)
        {
            float stone = b.Hit is null && b.Part is null && b.Animal is null ? _life.OnStairs(post.At) : 0;
            return stone < 2 ? post : post with { Up = post.Up + stone, Floor = stone };
        }
        float up = _life.Under(post.At);
        return up < 4 ? post : post with { Up = post.Up + up, Floor = _life.HasStep(post.At.X) ? up : 0 };
    }

    /// <summary>Verktygets spets när slaget tar. Har rörelsen ingen sådan bildruta är det där spetsen är som lägst.</summary>
    private Vector2 Lowest(string motion, Vector2 tip)
    {
        var m = Doll.Find(motion)!;
        if (m.Hit >= 0) return Doll.ToolAt(motion, m.Hit, tip);
        var best = Doll.ToolAt(motion, 0, tip);
        for (int i = 1; i < m.Frames; i++)
            if (Doll.ToolAt(motion, i, tip) is var at && at.Y > best.Y) best = at;
        return best;
    }

    /// <summary>Hur hög låda som behövs, och var på marken hen då ska stå för att det ska stämma.</summary>
    private static (float Up, float Ground) Stand(float need, Bench b, bool tall)
    {
        // Människorna behöver ingen låda: de ställer sig längre bak, så når de lika högt i bild
        float up = tall || b.NoCrate || need <= 4 ? 0 : need <= 12 ? Crates[0].Up : Crates[1].Up;
        return (up, b.Ground + (b.Hit is null ? 0 : Mathf.Clamp(need - up, -9, tall || b.Over is not null ? 24 : 9)));
    }

    // ---- Vad hen gör ----

    /// <summary>busy: en omgång pågår. share är hur långt den har kommit, 0 till 1.</summary>
    public void Sync(bool busy, int tick, float share)
    {
        bool first = _first && _arrived;
        (_busy, _share, _first) = (busy, share, false);
        if (!busy || _posts.Length == 1) return;
        var next = _posts[Mathf.PosMod(Only ?? tick / Shift + _seed, _posts.Length)];
        if (next == _post) return;
        if (first)
        {
            // Hen har arbetat länge när spelet börjar visas
            (_post, _at, _up) = (next, next.At, next.Up);
            Place();
            return;
        }
        // Det sista varvet blir klart först
        if (_arrived && Doll.Rounds % 1 > 0.2f) return;
        Leave();
        _around = next.Bench?.Around ?? _post.Bench?.Around;
        _post = next;
        _arrived = false;
    }

    private void Leave()
    {
        Turn(_post.Bench, null, 0);
        if (_things.TryGetValue(_post, out var thing)) thing.Visible = false;
        if (_halves is not null) _halves.Visible = false;
        if (_loaf is not null) _loaf.Visible = false;
        _grip = 0;
        Doll.Hold(null, null, 0);
    }

    public void Advance(float seconds)
    {
        var bench = _post.Bench;
        var goal = _post.At + new Vector2(bench?.Feeds > 0 && _busy ? _fed * bench.Feeds : 0, 0);
        float step = 0;
        if (!_arrived || _at.DistanceTo(goal) > 14)
        {
            // Går mellan ställena, eller från dörren
            _arrived = false;
            _up = Mathf.MoveToward(_up, 0, StepUp * seconds);
            _grip = 0;
            Doll.Hold(null, null, 0);
            Doll.TakeOwnTool();
            var aim = _around ?? goal;
            var to = _at.MoveToward(aim, Pace * seconds);
            step = _at.DistanceTo(to) / PersonView.FigureScale;
            Doll.Face(aim - _at);
            Doll.Walk(Pace);
            _at = to;
            if (_at.DistanceTo(aim) < 0.5f && _around is not null) _around = null;
            else if (_at.DistanceTo(goal) < 0.5f)
            {
                _arrived = true;
                _shown = _share;
            }
        }
        else
        {
            _up = Mathf.MoveToward(_up, _post.Up, StepUp * seconds);
            if (bench is not null) Doll.Face(new Vector2(bench.Way, 0));
            if (_busy && (HasAnimal || bench?.Animal is null)) Work(bench, seconds, goal);
            else Rest();
        }
        Doll.Advance(seconds, step);
        ShowThing(seconds);
        Place();
    }

    private float _shown;

    /// <summary>Punkten som vägen går om, till eller från ett ställe som har något i vägen (Bench.Around). Null när den är passerad.</summary>
    private Vector2? _around;

    private void Work(Bench? bench, float seconds, Vector2 goal)
    {
        if (bench is null)
        {
            Doll.Work();
            return;
        }
        Doll.Play(bench.Motion);
        if (bench.Tool is null && bench.Other is null) Doll.TakeOwnTool();
        else Doll.TakeUp(bench.Tool is null ? Doll.OwnTool : bench.Tool == "" ? null : DollLibrary.Part(bench.Tool) ?? LifeArt.Held(bench.Tool), bench.Other is null ? null : DollLibrary.Part(bench.Other));
        if (bench.Bakes is not null) Bake(bench);
        _grip = Mathf.MoveToward(_grip, 1, seconds * 3.5f);
        if (bench.Feeds > 0)
        {
            // Stocken går fram i knuffar: bara medan hen skjuter
            float t = Doll.Rounds % 1;
            if (_share < _fed - 0.05f) _fed = _share;
            else if (t is > 0.3f and < 0.72f) _fed = Mathf.MoveToward(_fed, _share, seconds * 0.16f);
            _at = _at.MoveToward(goal, Pace * seconds);
        }
        Turn(bench, bench.Feeds > 0 ? _fed * bench.Feeds : Doll.Rounds, _grip);
    }

    /// <summary>Redskapet går med hen, och det som redskapet driver. Utan varv släpper hen det.</summary>
    private void Turn(Bench? bench, float? rounds, float power)
    {
        if (bench?.Drives is { } driven) _life?.Hold(driven, rounds, power);
        if (bench?.Part is { } part) _life?.Hold(part, rounds, power);
    }

    private void Rest()
    {
        if (_loaf is not null) _loaf.Visible = false;
        Turn(_post.Bench, null, 0);
        _grip = 0;
        Doll.Hold(null, null, 0);
        Doll.TakeOwnTool();
        Doll.Rest();
    }

    /// <summary>Händerna läggs på det de håller i, sedan redskapet har flyttat sig. house är huset som punkterna är räknade från.</summary>
    public void Grasp(Node2D house)
    {
        if (!AtWork || _post.Bench is not { } bench || _grip <= 0) return;
        Vector2? front = null, back = null;
        if (Lowest(bench, Doll.Figure.Height > 120) is { } lowest && _life is not null && Climbing(bench, lowest) is { } hands) (front, back) = hands;
        else if (bench is { Drives: null, Part: { } part } && _life?.PointOn(part, _post.GripF) is { } f)
        {
            front = f;
            if (bench.BothHands) back = _life.PointOn(part, _post.GripB);
        }
        if (bench.Steady is { } still && _life is not null) back = _life.Seen(still);
        if (front is null && back is null) return;
        // Punkterna på huset är redan lyfta efter marken. Noden här lyfts först när bilden ritas (Lay.Follow), så det räknas in.
        var into = Doll.GetGlobalTransform().AffineInverse() * house.GetGlobalTransform() * new Transform2D(0, new Vector2(0, Lift(Position)));
        Doll.Hold(front is { } a ? into * a : null, back is { } b ? into * b : null, _grip);
    }

    // ---- Det som ligger på arbetsstället ----

    private void Strike()
    {
        if (!AtWork || _post.Bench is not { } bench) return;
        if (bench.Thing == "klabb") _split = 1.5f;
        if (bench.Spray is not null && bench.Hit is { } hit) Struck?.Invoke(bench.Spray, hit);
    }

    /// <summary>Lägger lådorna och det som arbetas med på tomten. house är husets nod, och place ställer något på marken där.</summary>
    public void Furnish(Node2D house, Action<Node2D> place)
    {
        foreach (var post in _posts)
        {
            float high = post.Up - post.Floor;
            if (post.Bench is not null && high > 2)
            {
                var stack = new Node2D { Position = Sorted(post.Bench, post.At) - new Vector2(0, 0.4f) };
                // En låda räcker på plan mark. I en backe staplas flera, och de är så höga att det går jämnt upp.
                var (kind, tall) = high <= 12 ? Crates[0] : Crates[1];
                int count = Mathf.Max(1, Mathf.RoundToInt(high / tall));
                for (int i = 0; i < count; i++)
                {
                    var crate = LifeArt.Node(LifeArt.Get(kind));
                    crate.Scale *= new Vector2(1, high / count / tall);
                    crate.Position = Seat(stack.Position, post.At, post.Floor + i * high / count) - new Vector2(i % 2 * 2, 0);
                    stack.AddChild(crate);
                }
                Put(stack);
            }
            if (post.Bench?.Bakes is not null) Put(_loaf = Loaf(Sorted(post.Bench, post.At) + new Vector2(0, 0.2f)));
            if (post.Bench?.Thing is not { } name) continue;
            var at = post.Bench.ThingAt;
            var thing = new Node2D { Position = at, Visible = false };
            var sprite = LifeArt.Node(LifeArt.Get(name == "klabb" ? "klabb_0" : name));
            sprite.Position = new Vector2(0, -post.Bench.ThingUp);
            if (post.Bench.OnHouse)
            {
                // Kubben i porten följer med huset upp på stenfoten, och det som ligger på den också
                thing.Position = new Vector2(at.X, Mathf.Max(at.Y, _front + 0.6f));
                sprite.Position = Seat(thing.Position, at, post.Bench.ThingUp + (_life?.Under(at) ?? 0));
            }
            thing.AddChild(sprite);
            Put(thing);
            _things[post] = thing;
            if (name != "klabb") continue;
            _halves = new Node2D { Position = post.Bench.ThingAt, Visible = false };
            for (int i = 1; i <= 2; i++) _halves.AddChild(LifeArt.Node(LifeArt.Get("klabb_" + i)));
            Put(_halves);
        }

        void Put(Node2D node)
        {
            _props.Add(node);
            house.AddChild(node);
            place(node);
        }
    }

    private void ShowThing(float seconds)
    {
        if (_post.Bench is not { Thing: not null } bench || !_things.TryGetValue(_post, out var thing)) return;
        if (bench.Thing != "klabb")
        {
            thing.Visible = AtWork;
            return;
        }
        // Klabben står på kubben från det att hen har ställt upp den tills yxan tar. Halvorna faller åt var sitt håll.
        float t = Doll.Rounds % 1;
        var motion = Doll.Find(bench.Motion)!;
        thing.Visible = AtWork && t > 0.26f && t * motion.Frames < motion.Hit;
        _split = Mathf.Max(0, _split - seconds);
        _halves!.Visible = _split > 0;
        if (_split <= 0) return;
        float k = 1.5f - _split;
        for (int i = 0; i < 2; i++)
        {
            int way = i == 0 ? -1 : 1;
            float fall = Mathf.Min(1, k / 0.34f);
            var half = _halves.GetChild<Node2D>(i);
            half.Position = new Vector2(way * (3 + 15 * fall), -bench.ThingUp * (1 - fall * fall) - 7 * Mathf.Sin(fall * Mathf.Pi) + 3 * fall);
            half.Rotation = way * 1.5f * fall;
        }
        _halves.Modulate = new Color(1, 1, 1, Mathf.Clamp(_split / 0.4f, 0, 1));
    }

    private bool _present = true;

    /// <summary>Visar eller gömmer hen och det som hör till arbetet.</summary>
    public bool Present
    {
        get => _present;
        set
        {
            _present = value;
            Doll.Visible = value;
            foreach (var p in _props) p.Visible = value && !_things.ContainsValue(p) && p != _halves && p != _loaf;
            if (!value) Leave();
        }
    }

    /// <summary>Börjar om vid dörren: hen har varit borta och kommer tillbaka.</summary>
    public void ComeFrom(Vector2 door)
    {
        _at = door;
        _arrived = false;
        _around = _post.Bench?.Around;
        Place();
    }

    public override void _ExitTree()
    {
        foreach (var p in _props)
            if (IsInstanceValid(p)) p.QueueFree();
    }

    private Vector2 Sorted(Bench? bench, Vector2 at) => new(at.X, bench switch
    {
        { Behind: true } when _life is not null => _life.Position.Y - 1,
        { Over: { } over } => Mathf.Max(at.Y, -over),
        _ => Mathf.Max(at.Y, _front + 1),
    });

    private void Place()
    {
        Position = Sorted(_arrived ? _post.Bench : null, _at);
        Doll.Position = Seat(Position, _at, _up);
    }

    /// <summary>Hur mycket marken är lyft i en punkt på tomten.</summary>
    private float Lift(Vector2 at) => Lay.Height(_corner + at);

    /// <summary>
    /// Var i en nod som sorteras vid node något ska sitta för att synas up över marken i at. Noden lyfts efter marken där den själv är, och
    /// det är inte alltid samma ställe: den som står bakom brunnen sorteras vid brunnens fot.
    /// </summary>
    private Vector2 Seat(Vector2 node, Vector2 at, float up) => new(at.X - node.X, at.Y - Lift(at) - up - (node.Y - Lift(node)));
}
