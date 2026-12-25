using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.View;

/// <summary>
/// Något som någon har ställt på gräset framför varje gårds stuga en viss dag om året. Byggs det ett hus där, eller dras en stig,
/// flyttas det till närmaste lediga fläck.
/// </summary>
public abstract class Feast : Secret
{
    private const int Within = 8;

    private readonly bool _today;
    private bool _forced;
    private readonly Dictionary<byte, Place> _places = new();

    protected sealed class Place
    {
        public required byte Player;
        public required Vector2 At;
        public required Node2D Node;
        public required Building Home;
        public float Age;
    }

    protected Feast(Secrets all, bool today) : base(all) => _today = today;

    /// <summary>Hur mycket gräs det tar, i rutor.</summary>
    protected abstract (int Width, int Height) Room { get; }

    /// <summary>En plats som redan finns vid huset, så att det inte behövs något gräs. Null när det ska stå på gräset.</summary>
    protected virtual Vector2? Ready(Building home) => null;

    /// <summary>Det som ställs dit. Nodens läge är mitten av gräset.</summary>
    protected abstract Node2D Build(Building home);

    /// <summary>Var femte bilduta i speltid är gott nog för det mesta; det som vajar ritas om i Move.</summary>
    protected abstract void Move(Place place, float seconds);

    /// <summary>De lediga runt omkring får något att göra.</summary>
    protected virtual void Invite(Place place) { }

    protected IEnumerable<Place> Places => _places.Values;

    public override void Tick()
    {
        if (!_today && !_forced) return;
        if (Now % Second == 0) SetUp();
        foreach (var p in _places.Values) Invite(p);
    }

    private void SetUp()
    {
        foreach (var player in State.Players)
        {
            var home = All.HomeOf(player.Id);
            if (_places.TryGetValue(player.Id, out var place))
            {
                var corner = place.At / T - new Vector2(Room.Width, Room.Height) / 2;
                if (home is not null && (Ready(home) is not null || All.IsLawn(new(Mathf.RoundToInt(corner.X), Mathf.RoundToInt(corner.Y)), Room.Width, Room.Height))) continue;
                place.Node.QueueFree();
                _places.Remove(player.Id);
            }
            if (home is null || (Ready(home) ?? All.Lawn(home.Entrance, Within, Room.Width, Room.Height)) is not { } at) continue;
            var node = Build(home);
            node.Position = at;
            World.Objects.AddChild(node);
            _places[player.Id] = new Place { Player = player.Id, At = at, Node = node, Home = home };
        }
    }

    public override void Show(float seconds)
    {
        foreach (var p in _places.Values)
        {
            p.Age += seconds;
            p.Node.Visible = All.View.Grow(3 * T).HasPoint(p.At);
            if (p.Node.Visible) Move(p, seconds);
        }
    }

    /// <summary>De som är lediga på gården, inom så många rutor från platsen, i fast ordning.</summary>
    protected IEnumerable<Person> Idle(Place place, float within) =>
        State.People.Where(p => p.Owner == place.Player && p is { Job: PersonJob.Idle, Inside: false, Unit: < 0, Carrying: < 0 } && WorldView.TileCenter(p.Tile).DistanceTo(place.At) < within * T).OrderBy(p => p.Id);

    public override void Force()
    {
        _forced = true;
        SetUp();
    }

    /// <summary>En bild på sin plats i noden.</summary>
    protected static Sprite2D Put(Node2D on, string name, Vector2 at)
    {
        var sprite = SecretArt.Node(name);
        sprite.Position = at;
        on.AddChild(sprite);
        return sprite;
    }
}

/// <summary>Midsommar: stången står på båda gårdarna, och den som är ledig dansar runt den tills någon behöver en bärare.</summary>
public sealed class MidsummerSecret : Feast
{
    private const int MostDancers = 10;
    private const float Turns = 0.36f;

    public MidsummerSecret(Secrets all) : base(all, all.Today.IsMidsummer) { }

    public override string Name => "midsommar";
    protected override (int Width, int Height) Room => (2, 2);

    protected override Node2D Build(Building home)
    {
        var pole = new Node2D { Name = "Majstang" };
        const float cross = -132 * 1.25f;
        for (int i = 0; i < 2; i++) Put(pole, $"band_{i}", new Vector2(i * 6 - 3, cross + 4));
        Put(pole, "majstang", Vector2.Zero);
        foreach (int side in new[] { -1, 1 }) Put(pole, "majkrans", new Vector2(side * 36, cross + 3));
        return pole;
    }

    protected override void Move(Place place, float seconds)
    {
        float wind = Wind.At(place.At);
        for (int i = 0; i < 2; i++)
        {
            place.Node.GetChild<Node2D>(i).Rotation = -0.5f * wind * Wind.Side * (0.7f + 0.3f * i) + 0.12f * Mathf.Sin(Wind.Time * 2.6f + i);
            place.Node.GetChild<Node2D>(3 + i).Rotation = 0.16f * wind * Mathf.Sin(Wind.Time * 1.9f + i * 0.7f);
        }
    }

    protected override void Invite(Place place)
    {
        var dancers = Idle(place, 5.5f).Take(MostDancers).ToList();
        // En ensam dansar inte.
        if (dancers.Count < 3) return;
        for (int i = 0; i < dancers.Count; i++)
        {
            float angle = Now / (float)Second * Turns + i * Mathf.Tau / Mathf.Max(5, dancers.Count);
            All.Occupy(dancers[i].Id, new Pastime(place.At + new Vector2(Mathf.Cos(angle) * 92, Mathf.Sin(angle) * 50 + 4)));
        }
        if (Now % 9 == 0) World.Effects.Float("not", place.At + new Vector2(70 * Mathf.Sin(Now * 0.7f), 20), 66);
    }

    public override string? HintAt(Vector2 at) => Places.Any(p => new Rect2(p.At + new Vector2(-48, -224), new Vector2(96, 228)).HasPoint(at)) ? "majstang" : null;
}

/// <summary>Kräftskivan i augusti: ett dukat bord, kulörta lyktor mellan två störar, och månen.</summary>
public sealed partial class CrayfishSecret : Feast
{
    private const float Wide = 78, High = 82;

    public CrayfishSecret(Secrets all) : base(all, all.Today.IsCrayfishTime) { }

    public override string Name => "kraftskiva";
    protected override (int Width, int Height) Room => (2, 2);

    private static Vector2 Rope(float t) => new(Mathf.Lerp(-Wide, Wide, t), -High - 4 + 22 * 4 * t * (1 - t) - 22);

    protected override Node2D Build(Building home)
    {
        var node = new Node2D { Name = "Kraftskiva" };
        node.AddChild(new Lanterns());
        Put(node, "stor", new Vector2(-Wide, -22));
        Put(node, "stor", new Vector2(Wide, -22));
        for (int i = 0; i < 5; i++)
        {
            var lamp = Put(node, i == 2 ? "mane" : $"lykta_{(i < 2 ? i : i - 1)}", Rope((i + 0.8f) / 5.6f));
            // Bilden är nedräknad, så skenet i den får räknas upp.
            lamp.AddChild(new Glow(new Vector2(0, i == 2 ? 24 : 17) / lamp.Scale, (i == 2 ? 84 : 46) / lamp.Scale.X, Glow.Flame, 0.55f));
        }
        Put(node, "kraftbord", new Vector2(0, 12));
        return node;
    }

    protected override void Move(Place place, float seconds)
    {
        float wind = Wind.At(place.At);
        for (int i = 0; i < 5; i++) place.Node.GetChild<Node2D>(3 + i).Rotation = (i == 2 ? 0.08f : 0.2f) * wind * Mathf.Sin(Wind.Time * 2.2f + i * 1.3f);
    }

    protected override void Invite(Place place)
    {
        int seat = 0;
        foreach (var p in Idle(place, 5).Take(4))
        {
            int side = seat % 2 == 0 ? -1 : 1;
            All.Occupy(p.Id, new Pastime(place.At + new Vector2(side * (84 + 14 * (seat / 2)), 2 + seat / 2 * 24), "fika", -side));
            seat++;
        }
        if (seat > 1 && Now % 23 == 0) World.Effects.Float("not", place.At + new Vector2(place.At.X % 2 < 1 ? -80 : 80, 10), 52);
    }

    public override string? HintAt(Vector2 at)
    {
        foreach (var p in Places)
        {
            if ((p.At + Rope(0.5f) + new Vector2(0, 24)).DistanceTo(at) < 24) return "mane";
            if (new Rect2(p.At + new Vector2(-54, -44), new Vector2(108, 58)).HasPoint(at)) return "kraftbord";
        }
        return null;
    }

    private sealed partial class Lanterns : Node2D
    {
        public override void _Draw()
        {
            var line = new Vector2[17];
            for (int i = 0; i < line.Length; i++) line[i] = Rope(i / 16f);
            DrawPolyline(line, new Color(0.17f, 0.13f, 0.1f, 0.9f), 1.4f, true);
        }
    }
}

/// <summary>
/// Den fjortonde juli: flaggan hissas på båda gårdarna när matchen börjar. På Torpet är det för att Sixten fyller år, och det står
/// en pannkakstårta vid trappan. På Storgården är det för att Torpet flaggar, och där har huset redan en stång: vimpeln tas ner.
/// </summary>
public sealed partial class DayOfWarSecret : Feast
{
    private const float Hoists = 16, Top = 171 * 1.25f, HouseTop = 242, Low = 74;

    private readonly Dictionary<Building, Sprite2D> _cakes = new();

    public DayOfWarSecret(Secrets all) : base(all, all.Today.IsDayOfWar) { }

    public override string Name => "flaggan";
    protected override (int Width, int Height) Room => (1, 1);

    protected override Node2D Build(Building home)
    {
        var node = new Node2D { Name = "Flaggstang" };
        bool own = Ready(home) is null;
        node.AddChild(new Flag { Top = own ? Top : HouseTop });
        if (own) Put(node, "flaggstang", Vector2.Zero);
        else World.HouseOf(home.Id)!.Part("vimpel")!.Visible = false;
        if (State.Players[home.Owner].Faction == Faction.Torpet && !_cakes.ContainsKey(home) && World.HouseOf(home.Id) is { } house)
        {
            _cakes[home] = SecretArt.Node("tarta");
            _cakes[home].Position = CakeAt(house);
            World.Objects.AddChild(_cakes[home]);
        }
        return node;
    }

    /// <summary>Foten på husets egen flaggstång. Vimpeln sitter 234 pixlar upp på den (art/buildings/mangardsbyggnaden.py).</summary>
    protected override Vector2? Ready(Building home) => World.HouseOf(home.Id) is { } house && house.Part("vimpel") is { } pennant ? house.Position + pennant.Spec.Pivot + new Vector2(2.5f, 234) : null;

    private static Vector2 CakeAt(BuildingView house) => house.Position + new Vector2(238, -34);

    protected override void Move(Place place, float seconds)
    {
        var flag = place.Node.GetChild<Flag>(0);
        float up = Mathf.SmoothStep(0, 1, Mathf.Clamp((place.Age - 2) / Hoists, 0, 1));
        flag.Position = new Vector2(3, -Mathf.Lerp(Low, flag.Top, up));
        flag.Wind = Wind.At(place.At);
        flag.Age += seconds;
        flag.QueueRedraw();
        foreach (var cake in _cakes.Values)
            if (Now % 16 == 0 && _smoked != Now) World.Effects.Steam(cake.Position + new Vector2(0, 1), 42);
        _smoked = Now;
    }

    private int _smoked;

    public override string? HintAt(Vector2 at)
    {
        foreach (var cake in _cakes.Values) if ((cake.Position - new Vector2(0, 18)).DistanceTo(at) < 24) return "tarta";
        foreach (var p in Places)
        {
            float top = p.Node.GetChild<Flag>(0).Top;
            if (new Rect2(p.At + new Vector2(-8, -top - 12), new Vector2(104, top + 16)).HasPoint(at) && (at.X < p.At.X + 10 || at.Y < p.At.Y - top + 74)) return "flagga";
        }
        return null;
    }

    private sealed partial class Flag : Node2D
    {
        public float Age, Wind, Top;

        /// <summary>Åt vilket håll duken står: 1 åt höger, -1 åt vänster.</summary>
        private static float Way => View.Wind.Heading.X < 0 ? -1 : 1;
        public override void _Draw() => SecretArt.DrawCloth(this, "flagga", new Transform2D((0.10f - 0.10f * Wind) * Way, new Vector2(Way, 1), 0, Vector2.Zero), Age, 4 + 6 * Wind, home: 0);
    }
}

/// <summary>
/// Julafton till annandagen. De gamla figurerna, med röd bollnäsa och toppluva, kommer fram under stugan: en med lykta, en med
/// gröten och en med skeden. De ställer gröten på trappan, tittar på den som tittar och går hem igen. Fatet blir tomt när ingen ser det.
/// </summary>
public sealed class ChristmasSecret : Secret
{
    private const float Speed = 46, Gap = 40, Looks = 5.5f;
    private static readonly string[] Order = { "tomte_lykta", "tomte_grot", "tomte_sked" };
    private static readonly string[] Walks = { "ga_hang", "ga_fram", "ga_axel" }, Rests = { "vila_hang", "vila_fram", "vila_axel" };

    private sealed class Visit
    {
        public required BuildingView House;
        public required Trail Way;
        public required SecretDoll[] Dolls;
        public float Clock, Stood;
        public bool Served, HomeAgain;
    }

    private readonly List<Visit> _visits = new();
    private readonly Dictionary<int, (Sprite2D Bowl, bool Empty, float Unseen)> _bowls = new();
    private readonly bool _today;
    private int _next;

    public ChristmasSecret(Secrets all) : base(all)
    {
        _today = all.Today.IsChristmas;
        // När det har skymt, en gång om dagen. Den som laddar mitt i natten hinner komma hem först.
        _next = Now + 12 * Second;
    }

    public override string Name => "jul";

    public override void Tick()
    {
        if (!_today || Now < _next || !Glow.IsNight) return;
        _next = Now + GameClock.WeekTicks / 7;
        foreach (var p in State.Players) Come(p.Id);
    }

    /// <summary>Hålet de bor bakom, gången längs huset och platsen för gröten, räknat från husets nedre vänstra hörn.</summary>
    private static Vector2[] WayOf(BuildingView house) => house.Building.Def.Id == "stugan"
        ? new Vector2[] { new(118, -88), new(112, -66), new(124, -44), new(160, -28), new(196, -24) }
        : new Vector2[] { new(330, -96), new(338, -72), new(322, -46), new(286, -28), new(222, -24) };

    private static Vector2 BowlAt(BuildingView house) => house.Position + WayOf(house)[^1] + new Vector2(house.Building.Def.Id == "stugan" ? 24 : -24, -16);

    private void Come(byte player)
    {
        if (All.HomeOf(player) is not { } home || World.HouseOf(home.Id) is not { } house || _visits.Exists(v => v.House == house)) return;
        if (_bowls.Remove(home.Id, out var old)) old.Bowl.QueueFree();
        var way = new Trail(Trail.Smooth(WayOf(house).Select(p => p + house.Position).ToList()));
        var dolls = new SecretDoll[Order.Length];
        for (int i = 0; i < dolls.Length; i++)
        {
            dolls[i] = new SecretDoll(Order[i]) { Position = way.At(0), Modulate = new Color(1, 1, 1, 0) };
            dolls[i].Doll.SetPhase(i * 0.3f);
            if (i == 0) dolls[i].AddChild(new Glow(dolls[i].Middle - dolls[i].Position + new Vector2(0, 8), 74, Glow.Flame, 0.7f));
            World.Objects.AddChild(dolls[i]);
        }
        _visits.Add(new Visit { House = house, Way = way, Dolls = dolls });
    }

    public override void Show(float seconds)
    {
        if (seconds <= 0) return;
        for (int i = _visits.Count - 1; i >= 0; i--)
        {
            if (GodotObject.IsInstanceValid(_visits[i].House) && !_visits[i].House.Building.IsTaken && Walk(_visits[i], seconds)) continue;
            foreach (var d in _visits[i].Dolls) d.QueueFree();
            _visits.RemoveAt(i);
        }
        All.HasVisitors = _visits.Count > 0;
        foreach (int id in _bowls.Keys.ToList())
        {
            var (bowl, empty, unseen) = _bowls[id];
            bool seen = All.View.HasPoint(bowl.Position);
            unseen = seen ? 0 : unseen + seconds;
            if (!empty && seen && Now % 13 == 0 && _steamed != Now) World.Effects.Steam(bowl.Position + new Vector2(0, 1), 14);
            if (!empty && unseen > 5)
            {
                var at = bowl.Position;
                bowl.QueueFree();
                (bowl, empty) = (SecretArt.Node("grot_tom"), true);
                bowl.Position = at;
                World.Objects.AddChild(bowl);
            }
            _bowls[id] = (bowl, empty, unseen);
        }
        _steamed = Now;
    }

    private int _steamed;

    private bool Walk(Visit v, float seconds)
    {
        v.Clock += seconds;
        float length = v.Way.Length, lead = v.Clock * Speed;
        if (!v.HomeAgain && lead > length + Gap * 0.2f) v.Stood += seconds;
        // Den andre ställer ner fatet när han är framme, och sedan står alla tre en stund.
        if (!v.Served && lead > length + Gap * 1.1f)
        {
            v.Served = true;
            v.Dolls[1].Doll.PlayOnce("bjud");
            var bowl = SecretArt.Node("grot");
            bowl.Position = BowlAt(v.House);
            World.Objects.AddChild(bowl);
            _bowls[v.House.Building.Id] = (bowl, false, 0);
        }
        if (!v.HomeAgain && v.Served && v.Stood > Looks + Gap * 2 / Speed) (v.HomeAgain, v.Clock) = (true, 0);
        bool any = false;
        for (int i = 0; i < v.Dolls.Length; i++)
        {
            var d = v.Dolls[i];
            // Framme står de bredvid varandra i den ordning de kom. Hem går den sista först.
            float there = length - i * Gap, from = v.HomeAgain ? there : -i * Gap;
            float at = v.HomeAgain ? there - Mathf.Max(0, v.Clock * Speed - (2 - i) * 6) : Mathf.Min(there, lead + from);
            bool moves = v.HomeAgain ? at < there : at < there && at > 0;
            var spot = v.Way.At(at);
            d.Visible = at > 0;
            any |= at > 0;
            if (at <= 0 && !v.HomeAgain) continue;
            if (i == 1 && v.Served && !d.Doll.Striking) d.Doll.SetFigure("tomte_grot_tom");
            string hold = i == 1 && v.Served ? "fri" : Walks[i][3..];
            if (moves) d.Doll.Face(v.Way.Heading(at) * (v.HomeAgain ? -1 : 1));
            else d.Doll.Face(v.Stood > 1.6f + Gap * 2 / Speed ? new Vector2(0, 1) : v.Way.Heading(length - 5));
            d.MoveTo(spot, seconds, moves ? "ga_" + hold : null, "vila_" + hold);
            // Ut ur mörkret under huset, och in i det igen
            d.Modulate = new Color(1, 1, 1, Mathf.Clamp(at / 16, 0, 1));
        }
        return !v.HomeAgain || any;
    }

    public override string? HintAt(Vector2 at)
    {
        foreach (var v in _visits)
        foreach (var d in v.Dolls)
            if (d.Visible && d.Middle.DistanceTo(at) < 20) return "tomte";
        foreach (var (bowl, empty, _) in _bowls.Values) if ((bowl.Position - new Vector2(0, 6)).DistanceTo(at) < 16) return empty ? "grot_tom" : "grot";
        return null;
    }

    public override Sight? SightFrom(Vector2 from, bool fights)
    {
        if (fights) return null;
        foreach (var v in _visits)
            if (v.Dolls[0].Visible && v.Dolls[0].Position.DistanceTo(from) < 2.2f * T) return new Sight(v.Dolls[0].Position, false);
        return null;
    }

    public override void Force()
    {
        _next = Now + GameClock.WeekTicks / 7;
        foreach (var p in State.Players) Come(p.Id);
    }
}

/// <summary>Den trettonde december går hönsen i rad runt gården, med ljus i håret. Den sista är stjärngosse.</summary>
public sealed class LuciaSecret : Secret
{
    private const float Speed = 42, Gap = 36, Size = 0.56f;
    private static readonly string[] Line = { "hona_lucia", "hona_tarna", "hona_tarna", "hona_tarna", "hona_stjarngosse" };

    private readonly List<(Trail Way, SecretDoll[] Hens, float Clock)> _trains = new();
    private readonly bool _today;
    private int _next;

    public LuciaSecret(Secrets all) : base(all)
    {
        _today = all.Today.IsLucia;
        _next = Now + 8 * Second;
    }

    public override string Name => "lucia";

    public override void Tick()
    {
        if (!_today || Now < _next || !Glow.IsNight) return;
        _next = Now + GameClock.WeekTicks / 7;
        foreach (var p in State.Players) Come(p.Id);
    }

    private void Come(byte player)
    {
        if (All.HomeOf(player) is not { } home) return;
        // Från hönshuset om det finns ett, annars från stugans dörr, ut på gräset och tillbaka.
        var door = State.Buildings.FirstOrDefault(b => b.Owner == player && b.Def.Id == "honshuset" && b.Stage == BuildingStage.Done && !b.IsTaken) ?? home;
        TilePoint? Free(int dx, int dy) => Mascots.NearestFree(Map, new TilePoint(Mathf.Clamp(home.Entrance.X + dx, 1, Map.Width - 2), Mathf.Clamp(home.Entrance.Y + dy, 1, Map.Height - 2)), 4);
        if (Free(-4, 1) is not { } west || Free(4, 2) is not { } east || All.Way(door.Entrance, west, east, door.Entrance) is not { } line) return;
        var hens = Line.Select(f => new SecretDoll(f, Size) { Position = line[0], Visible = false }).ToArray();
        for (int i = 0; i < hens.Length; i++)
        {
            hens[i].Doll.SetPhase(i * 0.37f);
            if (i == 0) hens[i].AddChild(new Glow(2 * (hens[i].Middle - hens[i].Position), 62, Glow.Flame, 0.75f));
            World.Objects.AddChild(hens[i]);
        }
        _trains.Add((new Trail(line), hens, 0));
    }

    public override void Show(float seconds)
    {
        if (seconds <= 0) return;
        for (int i = _trains.Count - 1; i >= 0; i--)
        {
            var (way, hens, clock) = _trains[i];
            clock += seconds;
            _trains[i] = (way, hens, clock);
            for (int k = 0; k < hens.Length; k++)
            {
                float at = clock * Speed - k * Gap;
                hens[k].Visible = at > 0 && at < way.Length;
                if (!hens[k].Visible) continue;
                hens[k].Doll.Face(new Vector2(way.Heading(at).X, 0));
                hens[k].Modulate = new Color(1, 1, 1, Mathf.Clamp(Mathf.Min(at, way.Length - at) / 20, 0, 1));
                hens[k].MoveTo(way.At(at), seconds, "ga");
            }
            if (Now % 12 == 0 && _sang != Now && hens[Now / 12 % hens.Length] is { Visible: true } singer) World.Effects.Float("not", singer.Position, 34);
            if (clock * Speed < way.Length + hens.Length * Gap) continue;
            foreach (var h in hens) h.QueueFree();
            _trains.RemoveAt(i);
        }
        _sang = Now;
    }

    private int _sang;

    public override string? HintAt(Vector2 at)
    {
        foreach (var (_, hens, _) in _trains)
            for (int k = 0; k < hens.Length; k++)
                if (hens[k].Visible && hens[k].Middle.DistanceTo(at) < 18) return k == 0 ? "lucia" : k == hens.Length - 1 ? "stjarngosse" : "tarna";
        return null;
    }

    public override Sight? SightFrom(Vector2 from, bool fights)
    {
        if (fights) return null;
        foreach (var (_, hens, _) in _trains) if (hens[0].Visible && hens[0].Position.DistanceTo(from) < 1.7f * T) return new Sight(hens[0].Position, false);
        return null;
    }

    public override void Force()
    {
        _next = Now + GameClock.WeekTicks / 7;
        foreach (var p in State.Players) Come(p.Id);
    }
}
