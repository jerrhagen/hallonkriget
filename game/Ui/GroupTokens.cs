using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Grupperna som tecken på kartan, när kameran står så långt ut att figurerna inte går att läsa (View/Overview.cs). Ett tecken är en lapp
/// mitt på gruppen, lika stor på skärmen hur man än zoomar:
///
/// - ramen är gårdens färg, och en fiendes lapp har avskurna hörn, så att det går att skilja dem åt också utan färgen
/// - bilden är förbandet, som i arméfliken, och siffran hur många det är
/// - stapeln är humöret, och under en tredjedel är hela lappen röd: de ger snart upp
/// - spetsen utanför ramen är hållet gruppen står åt
/// - den lilla rundeln uppe till höger är vad de gör: slåss, går, väntar på kaffe. Röd ring har den när någon av dem är låst i närstrid (Locks)
/// - siffran uppe till vänster är tangenten som väljer gruppen (GroupKeys)
///
/// Den som alltid är ensam har ingen siffra och en egen form, så att den går att hitta på en blick: Algot och Holger är en rund medaljong
/// med ansiktet i guldram, det som kör (katapulten, skrindan, Ångpiskan, Grållen) står på hjul, och kon Rosa fyller sin lapp. Sixten och
/// Major är ingen grupp, men har också ett tecken: ett litet runt porträtt utan stapel och spets, som går undan för de andras.
///
/// Tecken som skulle hamna på varandra skjuts isär, och då går ett streck till platsen. De behåller ordningen de står i på marken, så
/// de egna blir kvar på sin sida av striden.
///
/// När kameran passerar gränsen växer de fram ur gruppen, eller krymper ihop i den, och vimplarna bleknar under tiden.
///
/// Tecknen går att klicka på och dra en ruta runt som figurerna (MapTools frågar här). En fiendes tecken finns bara medan någon av oss
/// ser gruppen, och räknar bara dem vi ser (Eyesight).
/// </summary>
public sealed partial class GroupTokens : Control
{
    /// <summary>Lappens höjd, i skärmens enheter. På en telefon är den ett finger.</summary>
    private static float Tall => Phone.Tall(42);

    private const float Pad = 5, Picture = 28, Bar = 5;

    /// <summary>Formen säger vad det är: ett förband, en ensam som är stor, en på hjul, gubben, eller Sixten och Major.</summary>
    private enum Shape { Group, Alone, Wheels, Hero, Pet }

    /// <summary>De runda tecknens tvärmått. Gubben är störst av alla, och Sixten och Major minst.</summary>
    private static float HeroWide => Phone.Tall(52);
    private static float PetWide => Phone.Tall(34);

    /// <summary>Bilden på en lapp utan siffra, och lappens mått.</summary>
    private const float LonePicture = 38;
    private static Vector2 LoneSize => new(Phone.Tall(50), Phone.Tall(50));

    private const float Wheel = 7;

    /// <summary>Luften mellan två lappar. Spetsen och rundeln ska få plats, och tangentens siffra när någon har en.</summary>
    private static readonly Vector2 Gap = new(11, 10);

    /// <summary>Luften mellan raden överst, eller ett larm, och en lapp: rundeln i hörnet och spetsen sticker upp ovanför den.</summary>
    private const float UnderBar = 13;

    /// <summary>Så här ofta, i sekunder, läses det som inte följer bilden: hur många, humöret och vad de gör.</summary>
    private const double Every = 0.2;

    private sealed class Token
    {
        public required int Group { get; init; }
        public required Control Icon { get; init; }
        public required Color Color { get; init; }
        public required bool Mine { get; init; }
        public required bool Foe { get; init; }
        public required Shape Shape { get; init; }
        /// <summary>Sixten eller Major. Gruppen är då ett tal under noll.</summary>
        public Mascot? Pet { get; init; }
        public readonly List<int> Members = new();
        public Vector2 Size, Home, Aside, Shown;
        public bool Placed, OnScreen;
        public string Count = "", Numbers = "";
        public string? Doing;
        public bool Locked, Dying;
        public int Mood, Facing;

        public bool IsRound => Shape is Shape.Hero or Shape.Pet;
        public Vector2 Middle => (Home + Shown).Round();
        public Rect2 Box => new(Middle - Size / 2, Size);
    }

    private readonly Hud _hud;
    private readonly SortedDictionary<int, Token> _tokens = new();
    private readonly List<Token> _placed = new();
    private readonly Control _icons = new() { MouseFilter = MouseFilterEnum.Ignore }, _front = new() { MouseFilter = MouseFilterEnum.Ignore };
    private readonly InkBatch _ink = new(), _over = new();
    private double _look;
    private int _lookedAt = -1, _checkedAt = -1, _aimed = -1;
    private bool _drew, _wanted;

    /// <summary>Så många sekunder tar det för tecknen att växa fram.</summary>
    private const float Grows = 0.22f;

    /// <summary>Hur långt de har kommit, 0 till 1. Under noll: en ny match, och då är de framme från början.</summary>
    private float _grown = -1;

    public GroupTokens(Hud hud)
    {
        _hud = hud;
        Name = "Tecken";
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(_icons);
        AddChild(_front);
        _front.Draw += DrawFront;
    }

    private GameState State => _hud.State;

    /// <summary>Hur mycket tecknen har tagit över från figurerna, 0 till 1.</summary>
    public float Share { get; private set; }

    /// <summary>Är tecknen det man ser, och det man pekar på?</summary>
    public bool Rules => Share > 0.5f;

    /// <summary>Så många sekunder syns ringen om platsen som en tangent visar.</summary>
    private const float RingSeconds = 1.4f;

    private Vector2 _ringAt;
    private float _ringAge = RingSeconds;

    /// <summary>En röd ring som drar ihop sig om platsen, för den som redan ser hela kartan (Hud.GoTo).</summary>
    public void Ring(Vector2 ground) => (_ringAt, _ringAge) = (ground, 0);

    /// <summary>En ny match: inga tecken från den förra.</summary>
    public void Reset()
    {
        foreach (var t in _tokens.Values) t.Icon.QueueFree();
        _tokens.Clear();
        _placed.Clear();
        (_lookedAt, _look, Share, _grown, _ringAge) = (-1, 0, 0, -1, RingSeconds);
    }

    public override void _Process(double delta)
    {
        _wanted = Overview.ShowsTokens(_hud.Camera.Zoom.X, _wanted);
        // Den som bygger behöver se marken: då krymper de undan medan verktyget är framme.
        bool shows = _wanted && _hud.Tools.Current is MapTools.Tool.None or MapTools.Tool.Attack or MapTools.Tool.March or MapTools.Tool.Point;
        _grown = _grown < 0 ? shows ? 1 : 0 : Mathf.MoveToward(_grown, shows ? 1 : 0, (float)delta / Grows);
        // Göms gränssnittet (en film, slutet) är det figurerna och vimplarna som ska synas.
        Share = IsVisibleInTree() ? Mathf.SmoothStep(0, 1, _grown) : 0;
        _hud.World.TokenShare = Share;
        _ringAge = Mathf.Min(RingSeconds, _ringAge + (float)delta);
        if (Share <= 0)
        {
            if (!_drew) return;
            _drew = false;
            _icons.Visible = false;
            _placed.Clear();
            foreach (var t in _tokens.Values) t.Placed = false;
            QueueRedraw();
            _front.QueueRedraw();
            return;
        }
        _drew = true;
        _icons.Visible = true;
        if ((_look -= delta) <= 0 || _lookedAt < 0 || State.TickCount < _lookedAt || State.TickCount != _checkedAt && HasLostOne()) Look();
        _checkedAt = State.TickCount;
        Place((float)delta);
        _aimed = Rules && _hud.Tools.Shows && (_hud.Tools.Current == MapTools.Tool.Attack || _hud.Tools.Current == MapTools.Tool.None && _hud.SelectedGroups.Count > 0)
            ? _hud.Tools.TargetAt(_hud.Tools.Hover, _hud.Tools.Mouse)?.Group ?? -1 : -1;
        QueueRedraw();
        _front.QueueRedraw();
    }

    // ---- Vad som står på lapparna ----

    private readonly Dictionary<int, Person> _soldiers = new();

    /// <summary>
    /// Har någon lapp ingen kvar att stå för? När den sista i en grupp ger upp går den hem och syns fortfarande, men gruppen finns inte
    /// längre. Då läses allt om genast, så att lappen är borta i samma bildruta. Det räcker att fråga en gång per tick.
    /// </summary>
    private bool HasLostOne()
    {
        foreach (var t in _tokens.Values)
            if (t.Pet is null && !t.Members.Exists(id => _soldiers[id].Group == t.Group && _hud.Eyes.Sees(_soldiers[id]))) return true;
        return false;
    }

    private void Look()
    {
        (_look, _lookedAt) = (Every, State.TickCount);
        foreach (var t in _tokens.Values) t.Members.Clear();
        _soldiers.Clear();
        foreach (var p in State.People)
        {
            if (p.Group < 0 || p.Unit < 0 || !_hud.Eyes.Sees(p)) continue;
            _soldiers[p.Id] = p;
            if (!_tokens.TryGetValue(p.Group, out var token)) _tokens[p.Group] = token = Make(State.Groups[p.Group]);
            token.Members.Add(p.Id);
        }
        foreach (var pet in _hud.World.Mascots.All)
            if (IsOut(pet) && !_tokens.ContainsKey(KeyOf(pet))) _tokens[KeyOf(pet)] = Make(pet);
        foreach (var t in _tokens.Values.Where(t => t.Pet is null && t.Members.Count == 0).ToList())
        {
            t.Icon.QueueFree();
            _tokens.Remove(t.Group);
        }
        foreach (var t in _tokens.Values)
            if (t.Pet is null) Read(t);
    }

    /// <summary>Är Sixten eller Major där och går att skicka? På ett slagfält sitter de bara vid sidan av och ser på, och får inget tecken.</summary>
    private bool IsOut(Mascot pet) => pet is { Visible: true, Post: not null } && State.ScoutOf(pet.Player) is not null;

    /// <summary>Under noll, och inte −1: det är ingen grupp alls.</summary>
    private static int KeyOf(Mascot pet) => -2 - pet.Player;

    private Token Make(Group g)
    {
        var (unit, faction) = (_hud.Data.Units[g.Unit], State.Players[g.Owner].Faction);
        var shape = unit.Hero ? Shape.Hero : unit.GroupMax != 1 ? Shape.Group : Wagon.Of(unit.Id) is not null ? Shape.Wheels : Shape.Alone;
        var icon = shape == Shape.Hero ? new FaceIcon(Icons.Figure(unit, faction), FaceSize) : Icons.Unit(_hud.Data, unit, faction, shape == Shape.Group ? Picture : LonePicture);
        // Skrindan med sin häst är så lång att den blir låg, och får vara bredare.
        if (shape == Shape.Wheels && icon is DollIcon)
        {
            icon.Free();
            icon = Icons.Unit(_hud.Data, unit, faction, LoneSize.X - 4);
        }
        return Make(g.Id, g.Owner, shape, icon);
    }

    private Token Make(Mascot pet) => Make(KeyOf(pet), pet.Player, Shape.Pet, new PetIcon(Icons.Symbol(pet.IsCat ? "sixten" : "major"), PetWide - 7, State.AreEnemies(pet.Player, _hud.Me)), pet);

    private Token Make(int key, byte owner, Shape shape, Control icon, Mascot? pet = null)
    {
        icon.Size = icon.CustomMinimumSize;
        icon.Visible = false;
        _icons.AddChild(icon);
        return new Token
        {
            Group = key, Icon = icon, Shape = shape, Pet = pet, Size = shape switch { Shape.Pet => Vector2.One * PetWide, Shape.Hero => Vector2.One * HeroWide, _ => LoneSize },
            Color = PersonView.PlayerColors[owner % PersonView.PlayerColors.Length], Mine = owner == _hud.Me, Foe = State.AreEnemies(owner, _hud.Me),
        };
    }

    private void Read(Token t)
    {
        var g = State.Groups[t.Group];
        var members = t.Members.Select(id => _soldiers[id]).ToList();
        // Den som alltid är ensam har ingen siffra, som i arméfliken.
        t.Count = t.Shape == Shape.Group ? members.Count.ToString() : "";
        t.Mood = _hud.MoodPercent(members);
        // Samma gräns som skylten och listan. Algot och Holger äter hemma och räknas bara på ett slagfält.
        t.Dying = t.Mood < GroupStatus.HungryBelow && (_hud.IsField || !_hud.Data.Units[g.Unit].Hero);
        t.Facing = g.Facing;
        t.Numbers = t.Mine ? _hud.Keys.NumbersOf(g.Id).Replace('\n', ' ') : "";
        t.Locked = _hud.Locks.Of(g).Locked > 0;
        t.Doing = t.Mine ? DoingOf(GroupStatus.Of(_hud, g)) : DoingOf(members);
        if (t.Shape != Shape.Group) return;
        float text = Style.FontOf("").GetStringSize(t.Count, HorizontalAlignment.Left, -1, Style.TextSize).X + 4;
        t.Size = new Vector2(Mathf.Max(Phone.Tall(0), Pad * 2 + Picture + text), Tall);
    }

    private static string? DoingOf(GroupStatus status) => status.What == GroupStatus.Kind.Stands ? null : status.Icon;

    /// <summary>Om en annan gård säger lappen bara det som syns på figurerna: att de slåss, eller att de går.</summary>
    private string? DoingOf(List<Person> members)
    {
        if (members.Any(p => p.CombatTicks > 0)) return Icons.Symbol("anfall");
        return members.Count(p => p.LastStepAt > 0 && State.TickCount - p.LastStepAt < GameState.TicksPerSecond) * 2 > members.Count ? Icons.Symbol("ga") : null;
    }

    // ---- Var de sitter ----

    private void Place(float seconds)
    {
        _placed.Clear();
        var screen = new Rect2(Vector2.Zero, _hud.ScreenSize).Grow(Tall);
        bool fresh = false;
        foreach (var t in _tokens.Values)
        {
            var sum = Vector2.Zero;
            int n = 0;
            foreach (int id in t.Members)
                if (_hud.World.PositionOf(id) is { } feet) (sum, n) = (sum + feet, n + 1);
            if (t.Pet is { } pet && IsOut(pet)) (sum, n) = (pet.Position, 1);
            t.OnScreen = n > 0 && screen.HasPoint(t.Home = _hud.OnScreen(sum / Math.Max(1, n)));
            t.Icon.Visible = t.OnScreen;
            if (!t.OnScreen) t.Placed = false;
            else
            {
                _placed.Add(t);
                fresh |= !t.Placed;
                if (!t.Placed) t.Aside = Vector2.Zero;
            }
        }
        // De dras hem hela tiden och skjuts isär så mycket som behövs, och därför ligger de still när grupperna gör det.
        float keep = Mathf.Exp(-4 * seconds);
        foreach (var t in _placed) t.Aside *= keep;
        for (int i = fresh ? 60 : 8; i > 0; i--)
            if (!(PushApart() | StayBelowBar())) break;
        FindRoom();
        float follow = 1 - Mathf.Exp(-seconds / 0.07f);
        foreach (var t in _placed)
        {
            t.Shown = t.Placed ? t.Shown.Lerp(t.Aside, follow) : t.Aside;
            t.Placed = true;
            t.Icon.Position = t.Middle + (PictureAt(t) - t.Middle) * Share;
            t.Icon.Scale = Vector2.One * Share;
        }
    }

    private bool PushApart()
    {
        bool any = false;
        for (int i = 0; i < _placed.Count; i++)
        for (int j = i + 1; j < _placed.Count; j++)
        {
            var (a, b) = (_placed[i], _placed[j]);
            if (a.Pet is not null || b.Pet is not null) continue;
            Vector2 between = b.Home + b.Aside - a.Home - a.Aside, home = b.Home - a.Home, room = RoomBetween(a, b);
            // Åt det håll de står på marken. Står de på samma ställe avgör numret.
            var way = new Vector2(home.X < -1 ? -1 : 1, home.Y < -1 ? -1 : 1);
            var need = room - between * way;
            if (Mathf.Abs(between.X) >= room.X - 0.5f || Mathf.Abs(between.Y) >= room.Y - 0.5f) continue;
            any = true;
            var push = need.X < need.Y ? new Vector2(need.X * way.X, 0) : new Vector2(0, need.Y * way.Y);
            a.Aside -= push / 2;
            b.Aside += push / 2;
        }
        return any;
    }

    /// <summary>Så långt måste det vara mellan två lappars mitt, i sidled eller på höjden, för att de inte ska röra varandra.</summary>
    private static Vector2 RoomBetween(Token a, Token b) => (a.Size + b.Size) / 2 + Gap + new Vector2(a.Numbers != "" || b.Numbers != "" ? 8 : 0, 0);

    private const float Near = 240, Farthest = 170;
    private readonly List<Token> _around = new();
    private readonly List<float> _across = new(), _down = new();

    /// <summary>
    /// Sixten och Major går undan för alla andra, och får sin plats sist: den lediga som ligger närmast. De knuffas inte, för den som står
    /// mellan gubben och larmen kom då ingenstans och blev liggande på gubben. Den plats de har behåller de tills en annan är klart närmare.
    /// </summary>
    private void FindRoom()
    {
        foreach (var t in _placed)
        {
            if (t.Pet is null) continue;
            var now = t.Home + t.Aside;
            _around.Clear();
            foreach (var o in _placed)
                if (o != t && (o.Pet is null || o.Group > t.Group) && (o.Home + o.Aside - t.Home).Length() < Near) _around.Add(o);
            (float min, float max) = (t.Home.X < Hud.MapLeft ? float.MinValue : Hud.MapLeft + t.Size.X / 2, t.Home.X > _hud.ScreenSize.X ? float.MaxValue : _hud.ScreenSize.X - t.Size.X / 2);
            _across.Clear();
            _across.Add(Mathf.Clamp(t.Home.X, min, max));
            foreach (var o in _around)
            {
                float side = RoomBetween(t, o).X, at = o.Home.X + o.Aside.X;
                if (at - side >= min) _across.Add(at - side);
                if (at + side <= max) _across.Add(at + side);
            }
            Vector2? best = null;
            float least = float.MaxValue;
            foreach (float x in _across)
            {
                // Den som lämnar bilden uppåt bryr sig inte om raden, som grupperna.
                float bar = t.Home.Y < 0 ? 0 : _hud.CoverBottom(x - t.Size.X / 2, x + t.Size.X / 2), top = bar > 0 ? bar + UnderBar + t.Size.Y / 2 : float.MinValue;
                _down.Clear();
                _down.Add(Mathf.Max(t.Home.Y, top));
                foreach (var o in _around)
                {
                    float up = RoomBetween(t, o).Y, at = o.Home.Y + o.Aside.Y;
                    if (at - up >= top) _down.Add(at - up);
                    if (at + up >= top) _down.Add(at + up);
                }
                foreach (float y in _down)
                {
                    var here = new Vector2(x, y);
                    float cost = here.DistanceTo(t.Home) + here.DistanceTo(now) * 0.3f;
                    if (cost >= least || here.DistanceTo(t.Home) > Farthest || !IsFree(here)) continue;
                    (best, least) = (here, cost);
                }
            }
            if (best is { } found) t.Aside = found - t.Home;

            bool IsFree(Vector2 here)
            {
                foreach (var o in _around)
                {
                    Vector2 room = RoomBetween(t, o), apart = (o.Home + o.Aside - here).Abs();
                    if (apart.X < room.X - 0.5f && apart.Y < room.Y - 0.5f) return false;
                }
                return true;
            }
        }
    }

    /// <summary>
    /// Raden överst, larmen och lappen om snåret får inte ligga över en lapp: den hamnar under dem, och strecket visar var gruppen står. En grupp som lämnar bilden
    /// uppåt släpper den efter hand, så att lappen inte rycker till när den försvinner.
    /// </summary>
    private bool StayBelowBar()
    {
        bool any = false;
        foreach (var t in _placed)
        {
            if (t.Pet is not null) continue;
            var middle = t.Home + t.Aside;
            float bar = _hud.CoverBottom(middle.X - t.Size.X / 2, middle.X + t.Size.X / 2);
            float down = (bar + UnderBar + t.Size.Y / 2 - middle.Y) * Mathf.Clamp(1 + t.Home.Y / Tall, 0, 1);
            if (bar <= 0 || down < 0.5f) continue;
            t.Aside.Y += down;
            any = true;
        }
        return any;
    }

    private static Vector2 PictureAt(Token t) => t.Middle + t.Shape switch
    {
        Shape.Group => new Vector2(-t.Size.X / 2 + Pad, -t.Size.Y / 2 + 3),
        Shape.Hero => new Vector2(-FaceSize / 2, -FaceSize / 2 - 3),
        Shape.Pet => -t.Icon.Size / 2,
        // De som är olika breda har fötterna och hjulen på samma linje.
        _ => new Vector2(-t.Icon.Size.X / 2, -t.Size.Y / 2 + 2 + LonePicture - t.Icon.Size.Y),
    };

    /// <summary>Humörets stapel. Den runda har en kortare, under hakan.</summary>
    private static Rect2 BarAt(Token t) => t.Shape == Shape.Hero ? new Rect2(t.Middle + new Vector2(-13, FaceSize / 2 - 4), new Vector2(26, Bar))
        : new Rect2(t.Box.Position + new Vector2(Pad + 1, t.Size.Y - Pad - Bar), new Vector2(t.Size.X - Pad * 2 - 2, Bar));

    private static float FaceSize => HeroWide - 18;

    // ---- Att peka på dem ----

    /// <summary>Lappen under en punkt på marken, eller den närmaste inom reach enheter på skärmen, av dem som räknas. Och hur långt bort den är.</summary>
    private (Token Token, float Away)? Nearest(Vector2 world, float reach, Func<Person, bool> counts)
    {
        if (!Rules) return null;
        var at = _hud.OnScreen(world);
        (Token, float)? best = null;
        float middle = float.MaxValue;
        foreach (var t in _placed)
        {
            float away = at.DistanceTo(at.Clamp(t.Box.Position, t.Box.End)), far = at.DistanceTo(t.Middle);
            if (away > reach || (best is { } b && (away > b.Item2 || away == b.Item2 && far >= middle)) || Leader(t) is not { } leader || !counts(leader)) continue;
            (best, middle) = ((t, away), far);
        }
        return best;
    }

    /// <summary>Den som tecknet står för: den främsta i gruppen av dem som syns.</summary>
    private Person? Leader(Token t) => t.Members.Select(id => _soldiers.GetValueOrDefault(id)).FirstOrDefault(p => p is not null && p.Group == t.Group && _hud.World.PositionOf(p) is not null);

    /// <summary>Någon i gruppen vars tecken ligger under punkten på marken, eller null när tecknen inte är framme.</summary>
    public Person? PersonAt(Vector2 world) => Nearest(world, 0, _ => true) is { } hit ? Leader(hit.Token) : null;

    /// <summary>Samma sak för ett finger som inte prickar: hur långt från tecknet det är räknas i världens mått, som i WorldView.PersonNear.</summary>
    public (Person Person, float Away)? PersonNear(Vector2 world, float reach, Func<Person, bool> counts)
    {
        float zoom = _hud.Camera.Zoom.X;
        return Nearest(world, reach * zoom, counts) is { } hit ? (Leader(hit.Token)!, hit.Away / zoom) : null;
    }

    /// <summary>De egna grupperna vars tecken har sin mitt i rutan på marken.</summary>
    public IEnumerable<int> In(Rect2 ground) =>
        Rules ? _placed.Where(t => t.Mine && t.Pet is null && ground.HasPoint(_hud.GroundAt(t.Middle))).Select(t => t.Group) : Enumerable.Empty<int>();

    /// <summary>Mitt på lappens överkant på skärmen, för det som ska stå ovanför den. Null när den inte är framme.</summary>
    public Vector2? TopOf(int group) => Rules && _tokens.TryGetValue(group, out var t) && t.OnScreen ? new Vector2(t.Middle.X, t.Box.Position.Y) : null;

    /// <summary>Tecknen som är framme just nu, för proven: gruppen och lappens ruta på skärmen.</summary>
    public IEnumerable<(int Group, Rect2 Box)> All => Rules ? _placed.Where(t => t.Pet is null).Select(t => (t.Group, t.Box)) : Enumerable.Empty<(int, Rect2)>();

    /// <summary>Sixtens och Majors tecken som är framme just nu.</summary>
    public IEnumerable<(Mascot Pet, Rect2 Box)> Pets => Rules ? _placed.Where(t => t.Pet is not null).Select(t => (t.Pet!, t.Box)) : Enumerable.Empty<(Mascot, Rect2)>();

    /// <summary>Sixten eller Major, när punkten på marken ligger under tecknet.</summary>
    public Mascot? PetAt(Vector2 world) => Pets.FirstOrDefault(p => p.Box.HasPoint(_hud.OnScreen(world))).Pet;

    // ---- Att rita ----

    public override void _Draw()
    {
        if (!_drew) return;
        Each(DrawStem);
        Each(DrawWheels);
        Each(DrawPlate);
        Each(DrawNose);
        Each(DrawBadge);
        _ink.Show(this);

        void Each(Action<Token> draw)
        {
            foreach (var t in _placed)
            {
                _ink.Grown = (t.Middle, Share);
                draw(t);
            }
        }
    }

    /// <summary>Strecket från lappen till platsen där gruppen står.</summary>
    private void DrawStem(Token t)
    {
        if (t.Box.Grow(-6).HasPoint(t.Home)) return;
        _ink.Line(t.Home, t.Middle, Style.Ink, 3.6f);
        _ink.Line(t.Home, t.Middle, t.Color, 1.8f);
        _ink.Disc(t.Home, 5, Style.Ink);
        _ink.Disc(t.Home, 3.6f, t.Color);
    }

    private void DrawPlate(Token t)
    {
        bool chosen = t.Pet is { } pet ? _hud.ScoutSelected && pet.Player == _hud.Me : _hud.SelectedGroups.Contains(t.Group);
        Span<Vector2> edge = stackalloc Vector2[Corners + 1];
        if (chosen || t.Group == _aimed)
        {
            var around = Outline(t, 5.5f, edge);
            _ink.Line(around, Style.Ink, 6);
            _ink.Line(around, chosen ? Style.PaperLight : Style.Pencil, 3.6f);
        }
        _ink.Shape(Outline(t, 1.5f, edge)[..^1], Style.Ink);
        _ink.Line(Outline(t, 1.5f, edge), Style.Ink, 1.5f);
        _ink.Shape(Outline(t, 0, edge)[..^1], t.Color);
        if (t.Shape == Shape.Hero)
        {
            _ink.Shape(Outline(t, -3.5f, edge)[..^1], Style.Ink);
            _ink.Shape(Outline(t, -4.5f, edge)[..^1], Gold);
        }
        _ink.Shape(Outline(t, t.Shape == Shape.Hero ? -7 : -3, edge)[..^1], chosen ? Chosen : t.Dying ? Dying : Style.PaperLight);
        if (t.Pet is not null) return;
        // Humöret, längst ner på lappen. Gubbens ritas ovanpå ansiktet.
        if (t.Shape != Shape.Hero) DrawMood(t, _ink);
        if (t.Dying) _ink.Line(Outline(t, -3.4f, edge), Style.Pencil, 1.8f);
    }

    private static void DrawMood(Token t, InkBatch ink)
    {
        var bar = BarAt(t);
        Fill(ink, bar.Grow(1), Style.Ink);
        Fill(ink, bar, Style.Paper);
        Fill(ink, new Rect2(bar.Position, new Vector2(bar.Size.X * t.Mood / 100, bar.Size.Y)), t.Mood > 60 ? Good : t.Mood >= 30 ? Fair : Style.Pencil);
    }

    /// <summary>Hjulen under det som kör. De sticker ut nedanför lappen, så att konturen är en annan också när bilden är för liten.</summary>
    private void DrawWheels(Token t)
    {
        if (t.Shape != Shape.Wheels) return;
        foreach (int side in new[] { -1, 1 })
        {
            var hub = new Vector2(t.Middle.X + side * (t.Size.X / 2 - Wheel - 2), t.Box.End.Y + 2.5f);
            _ink.Disc(hub, Wheel + 1.5f, Style.Ink);
            _ink.Disc(hub, Wheel - 0.5f, Style.PaperLight);
            _ink.Disc(hub, Wheel - 3, t.Color);
        }
    }

    private void DrawBadge(Token t)
    {
        if (t.Numbers != "")
        {
            // En siffra är en rundel, och flera en avlång lapp.
            Vector2 left = NumberAt(t), right = left + new Vector2(NumberWide(t) - NumberWide("1"), 0);
            foreach (var (radius, color) in new[] { (10f, Style.Ink), (8.7f, Style.PaperLight) })
            {
                _ink.Disc(left, radius, color);
                if (right.X - left.X < 1) continue;
                _ink.Disc(right, radius, color);
                Fill(new Rect2(left.X, left.Y - radius, right.X - left.X, radius * 2), color);
            }
        }
        if (t.Doing is null) return;
        var badge = BadgeAt(t);
        _ink.Disc(badge, 11.5f, Style.Ink);
        _ink.Disc(badge, 10.2f, t.Locked ? Style.Pencil : Style.PaperLight);
        if (t.Locked) _ink.Disc(badge, 8, Style.PaperLight);
    }

    private static readonly Color Chosen = new("ffe9a3"), Dying = new("f3b9a4"), Gold = new("e3b341"), Good = new("5d8f3a"), Fair = new("e09a2a");

    /// <summary>Spetsen på det håll gruppen är vänd.</summary>
    private void DrawNose(Token t)
    {
        if (t.Pet is not null) return;
        var (x, y) = Group.Directions[t.Facing];
        var way = new Vector2(x, y).Normalized();
        var side = way.Orthogonal();
        // Där strålen från mitten går ut genom kanten
        var half = t.Size / 2;
        float out_ = Mathf.Min(way.X == 0 ? float.MaxValue : half.X / Mathf.Abs(way.X), way.Y == 0 ? float.MaxValue : half.Y / Mathf.Abs(way.Y));
        if (x != 0 && y != 0) out_ = (half * way.Sign() - Vector2.One * way.Sign() * 3).Dot(way);
        var from = x != 0 && y != 0 ? t.Middle + (half - Vector2.One * 4) * way.Sign() : t.Middle + way * out_;
        if (t.IsRound) from = t.Middle + way * (t.Size.X / 2 - 1);
        _ink.Shape(stackalloc[] { from + side * 10.5f, from + way * 14.5f, from - side * 10.5f }, Style.Ink);
        _ink.Shape(stackalloc[] { from + side * 7.6f, from + way * 11.4f, from - side * 7.6f }, t.Color);
    }

    private static float NumberWide(string text) => Style.FontOf("").GetStringSize(text, HorizontalAlignment.Left, -1, Style.SmallSize).X;
    private static float NumberWide(Token t) => NumberWide(t.Numbers);

    /// <summary>Mitten av den första siffran, uppe till vänster.</summary>
    private static Vector2 NumberAt(Token t) => t.IsRound ? t.Middle + new Vector2(-0.4f, -0.36f) * t.Size : t.Box.Position + new Vector2(1, 3);

    private static Vector2 BadgeAt(Token t) => t.IsRound ? t.Middle + new Vector2(0.4f, -0.36f) * t.Size : new(t.Box.End.X - 1, t.Box.Position.Y + 2);

    private void Fill(Rect2 r, Color color) => Fill(_ink, r, color);

    private static void Fill(InkBatch ink, Rect2 r, Color color) => ink.Shape(stackalloc[] { r.Position, new Vector2(r.End.X, r.Position.Y), r.End, new Vector2(r.Position.X, r.End.Y) }, color);

    /// <summary>Så många hörn har en rund. En fiendes är åttkantig, som en lapp med avskurna hörn.</summary>
    private const int Corners = 28, FoeCorners = 8;

    /// <summary>Lappens kant, så många enheter utanför: rundade hörn, och avskurna på en fiendes. Den sista punkten är den första.</summary>
    private static Span<Vector2> Outline(Token t, float grow, Span<Vector2> points)
    {
        if (t.IsRound)
        {
            int sides = t.Foe ? FoeCorners : Corners;
            // Åttkantens raka sidor når lika långt ut som cirkeln.
            float radius = (t.Size.X / 2 + grow) / (t.Foe ? Mathf.Cos(Mathf.Pi / FoeCorners) : 1);
            for (int i = 0; i <= sides; i++) points[i] = t.Middle + Vector2.FromAngle((i + 0.5f) * Mathf.Tau / sides) * radius;
            return points[..(sides + 1)];
        }
        var half = t.Size / 2 + Vector2.One * grow;
        float cut = Mathf.Max(2, (t.Foe ? 9 : 7) + grow * 0.6f);
        int n = 0, steps = t.Foe ? 1 : 3;
        for (int corner = 0; corner < 4; corner++)
        {
            float angle = Mathf.Pi + corner * Mathf.Pi / 2;
            var inner = t.Middle + new Vector2(corner is 0 or 3 ? -half.X + cut : half.X - cut, corner < 2 ? -half.Y + cut : half.Y - cut);
            for (int i = 0; i <= steps; i++) points[n++] = inner + Vector2.FromAngle(angle + i * Mathf.Pi / 2 / steps) * cut;
        }
        points[n++] = points[0];
        return points[..n];
    }

    /// <summary>Det som ligger ovanpå bilderna: antalet, tangenten och det de gör.</summary>
    private void DrawFront()
    {
        if (!_drew) return;
        var font = Style.FontOf("");
        foreach (var t in _placed.Where(t => t.Shape == Shape.Hero))
        {
            _over.Grown = (t.Middle, Share);
            DrawMood(t, _over);
        }
        _over.Show(_front);
        foreach (var t in _placed)
        {
            _front.DrawSetTransform(t.Middle * (1 - Share), 0, Vector2.One * Share);
            if (t.Count != "")
                _front.DrawString(font, PictureAt(t) + new Vector2(Picture + 2, Picture * 0.5f + Style.TextSize * 0.36f), t.Count, HorizontalAlignment.Left, -1, Style.TextSize, Style.Ink);
            if (t.Numbers != "") _front.DrawString(font, NumberAt(t) + new Vector2(-NumberWide("1") / 2, Style.SmallSize * 0.36f), t.Numbers, HorizontalAlignment.Left, -1, Style.SmallSize, Style.Red);
            if (t.Doing is { } doing) Icons.Draw(_front, doing, new Rect2(BadgeAt(t) - Vector2.One * 8.5f, Vector2.One * 17));
        }
        _front.DrawSetTransform(Vector2.Zero);
        if (_ringAge >= RingSeconds) return;
        float left = 1 - _ringAge / RingSeconds, radius = 34 + 60 * left * left;
        _front.DrawArc(_hud.OnScreen(_ringAt), radius, 0, Mathf.Tau, 48, new Color(Style.PaperLight, Mathf.Min(1, left * 3)), 7, true);
        _front.DrawArc(_hud.OnScreen(_ringAt), radius, 0, Mathf.Tau, 48, new Color(Style.Pencil, Mathf.Min(1, left * 3)), 4, true);
    }
}
