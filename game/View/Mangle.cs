using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;

namespace Hallonkriget.Game.View;

/// <summary>
/// Algots vedmangel (Sling i simuleringen): en tvättmangel på ben, där veden glider ner i en ränna och skjuts ut mellan valsarna. En sten
/// i ett rep driver den. Algot vevar upp stenen, den sjunker medan mangeln går, och när den är nere står allt still. Delarna är ritade i
/// art/platser/mangeln.py ur en modell i fem vyer, som folkets, och var de sitter i var och en står i mangeln.json. Speglade blir de åtta
/// håll, och utkastet står åt det som ligger närmast den som är närmast.
///
/// Stenens höjd räknas ur ticken, så att den är nere när simuleringen säger att tiden är ute. Resten är bara rörelse.
/// </summary>
public sealed partial class Mangle : Node2D
{
    /// <summary>Så länge vevar Algot, i sekunder, och så många varv: som vevar_mangel i art/people/gubbarna.py.</summary>
    private const float WindsFor = 1.6f, WindTurns = 3;

    /// <summary>
    /// Vedträet börjar glida ner i rännan så långt efter det förra, och ligger strax bakom valsarna så långt efter (Waits av vägen).
    /// Så länge tar det för valsarna att dra in det. På andra sidan syns det först när det lämnar dem, redan i full fart.
    /// </summary>
    private const float SlidesAt = 0.7f, Slid = 1.7f, Waits = 0.5f, DrawnIn = 0.1f;

    /// <summary>Så många vedträn ligger i traven på rännan, och så tjocka är de. Den krymper medan stenen sjunker.</summary>
    private const int Pile = 2;
    private const float Thick = 6.6f;
    private const float Rises = 0.3f, Falls = 0.5f, Leans = 1.5f, Lies = 4, StandsStill = 3.2f, Fades = 0.8f, Turns = 0.13f, WheelRolls = 1.3f, WheelTips = 0.3f;
    /// <summary>Så långt bort ser den fienden, i rutor. Längre än den når, så att den står rätt redan när de kommer.</summary>
    private const int Watches = 24;

    /// <summary>En av vyerna: var modellens framåt och längs valsarna hamnar i bild, var delarna sitter i världspixlar, och hur han står.</summary>
    private sealed record Spots(int Index, Vector2 Ahead, Vector2 Across, Vector2 Wheel, Vector2 Crank, Vector2 Rope, Vector2 Ground, float StoneDown, float StoneUp, Vector2 Chute, Vector2 Mouth, Vector2 Out, float OutHeight,
        Vector2 Lower, Vector2 Upper, Vector2 Middle, Vector2 Stands, float Hand, string[] Order);

    private static readonly Spots[] Views = Read();

    /// <summary>Vyn och speglingen för vart och ett av de åtta hållen, medsols från höger.</summary>
    private static readonly (int View, float Mirror)[] Ways = { (0, 1), (1, 1), (2, 1), (1, -1), (0, -1), (3, -1), (4, 1), (3, 1) };

    private static Spots[] Read()
    {
        using var doc = JsonDocument.Parse(FileAccess.GetFileAsString("res://art/platser/mangeln.json"));
        return doc.RootElement.EnumerateArray().Select((v, i) =>
        {
            Vector2 P(string name) => new(v.GetProperty(name)[0].GetSingle(), v.GetProperty(name)[1].GetSingle());
            float F(string name) => v.GetProperty(name).GetSingle();
            return new Spots(i, P("framat"), P("langs"), P("hjul"), P("vev"), P("rep"), P("mark"), F("sten_ner"), F("sten_upp"), P("ranna"), P("mun"), P("ut"), F("ut_hojd"),
                P("nedre"), P("ovre"), P("mitt"), P("star"), F("han"), v.GetProperty("ordning").EnumerateArray().Select(o => o.GetString()!).ToArray());
        }).ToArray();
    }

    /// <summary>Delarna i en vy. De läggs ut första gången den vänder sig dit.</summary>
    private sealed class Look
    {
        public readonly Node2D Root = new(), Upper = new();
        public readonly Sprite2D[] Lowers = new Sprite2D[Phases], Uppers = new Sprite2D[Phases], Pile = new Sprite2D[Mangle.Pile];
        public Sprite2D Log = null!, Wheel = null!, Crank = null!, Rope = null!, Stone = null!;
    }

    private const int Phases = 3;

    private readonly WorldView _world;
    private readonly int _builtAt, _until;
    private readonly Node2D _tilts = new();
    private readonly Look?[] _looks = new Look?[5];
    private readonly float _ropeScale;
    private Look _look = null!;

    /// <summary>Hållet den står åt, och det den är på väg till: åttondels varv medsols från höger.</summary>
    private int _faces, _goal;
    private float _turning, _squeeze;

    private Spots At => Views[Ways[_faces].View];
    private float Mirror => Ways[_faces].Mirror;

    /// <summary>Sekunder sedan den byggdes och sedan det senaste kastet, tiden i tick, och hur långt valsarna, hjulet och veven har gått.</summary>
    private float _age, _sinceThrow, _ticks, _rolled, _turned, _cranked, _creaks = 0.4f;
    private float _sunk = 1, _kick;
    private float _down = -1, _falls = 1;
    private bool _toppled, _landed, _heard;

    public byte Farm { get; }
    public TilePoint Tile { get; }
    public bool Seen { get; set; } = true;
    public bool Stands => _down < 0;

    public Mangle(WorldView world, Sling sling)
    {
        (_world, Farm, Tile, _builtAt, _until) = (world, sling.Owner, sling.Tile, sling.BuiltAt, sling.Until);
        _ticks = world.Match.State.TickCount;
        // I en repris som har spolats hit har den redan stått en stund
        _age = (_ticks - _builtAt) / Sim.GameState.TicksPerSecond;
        _sinceThrow = _age;
        _faces = _goal = Toward(world, Farm, Tile);
        // Den står så att veven är i hans händer, och vänder sig sedan runt sin egen mitt
        Position = WorldView.TileCenter(Tile) + Turned(At.Stands) + Turned(At.Middle);
        AddChild(_tilts);
        // Bara skalan behövs här. En nod som aldrig läggs i trädet blir kvar i minnet, så den lämnas tillbaka direkt.
        var rope = PlaceArt.Node("mangel_rep");
        _ropeScale = rope.Scale.Y;
        rope.Free();
        Dress();
        Pose();
    }

    /// <summary>En punkt i vyn, speglad som den.</summary>
    private Vector2 Turned(Vector2 at) => new(at.X * Mirror, at.Y);

    /// <summary>Vyn för hållet den står åt.</summary>
    private void Dress()
    {
        if (_look is not null) _look.Root.Visible = false;
        _look = _looks[At.Index] ??= Build(At);
        _look.Root.Visible = true;
    }

    private Look Build(Spots at)
    {
        var look = new Look();
        _tilts.AddChild(look.Root);
        Sprite2D Part(string name, Vector2 where, Node2D? on = null)
        {
            var part = PlaceArt.Node(name);
            part.Position = where;
            (on ?? look.Root).AddChild(part);
            return part;
        }
        foreach (string name in at.Order)
            switch (name)
            {
                case "vals_n":
                    for (int i = 0; i < Phases; i++) look.Lowers[i] = Part($"mangel_vals{i}_{at.Index}", at.Lower);
                    break;
                case "vals_o":
                    look.Root.AddChild(look.Upper);
                    for (int i = 0; i < Phases; i++) look.Uppers[i] = Part($"mangel_vals{i}_{at.Index}", Vector2.Zero, look.Upper);
                    break;
                case "ved":
                    look.Log = Part($"mangel_ved_{at.Index}", at.Chute);
                    // Traven ligger på rännan, vedträ på vedträ
                    for (int i = 0; i < Pile; i++) look.Pile[i] = Part($"mangel_ved_{at.Index}", at.Chute + new Vector2(0, -Thick * i) + (at.Mouth - at.Chute) * (i % 2 == 0 ? -0.04f : 0.05f));
                    break;
                case "hjul": look.Wheel = Part("mangel_hjul", at.Wheel); break;
                case "rep": look.Rope = Part("mangel_rep", at.Rope); break;
                case "sten": look.Stone = Part("mangel_sten", new Vector2(at.Rope.X, at.StoneDown)); break;
                case "vev": look.Crank = Part("mangel_vev", at.Crank); break;
                default: Part($"mangel_{name}_{at.Index}", Vector2.Zero); break;
            }
        return look;
    }

    public void Sync(int now, int thrown)
    {
        if (!Stands) return;
        _ticks = now;
        // Den vänder sig mot den som är närmast, innan vedträet far
        if (_age < WindsFor + 0.6f || (now + _builtAt) % 3 != 0) return;
        _goal = Toward(_world, Farm, Tile, _goal);
    }

    /// <summary>
    /// Åt vilket av de åtta hållen utkastet ska stå: dit den närmaste fienden syns. Mätt i rutor, så att Algot och mangeln svarar lika.
    /// </summary>
    private static int Toward(WorldView world, byte owner, TilePoint tile, int keeps = -1)
    {
        var state = world.Match.State;
        int least = Watches + 1;
        var way = Vector2.Zero;
        foreach (var p in state.People)
        {
            if (p.Unit < 0 || p.Job != Sim.People.PersonJob.Soldiering || p.Mood <= 0 || !state.AreEnemies(p.Owner, owner)) continue;
            var (x, y) = (p.Tile.X - tile.X, p.Tile.Y - tile.Y);
            int far = Math.Max(Math.Abs(x), Math.Abs(y));
            if (far < least && world.Eyes.Sees(p.Tile)) (least, way) = (far, new Vector2(x, y));
        }
        return Toward(way, keeps);
    }

    /// <summary>Det närmaste hållet. Står den redan nästan rätt (keeps) står den kvar, så att den inte vänder sig fram och tillbaka.</summary>
    private static int Toward(Vector2 way, int keeps, float within = 0.68f)
    {
        if (way == Vector2.Zero) return Math.Max(0, keeps);
        float angle = way.Angle();
        if (keeps >= 0 && Mathf.Abs(Mathf.AngleDifference(angle, keeps * Eighth)) < Eighth * within) return keeps;
        return Mathf.PosMod(Mathf.RoundToInt(angle / Eighth), 8);
    }

    private const float Eighth = Mathf.Pi / 4;

    /// <summary>Åt vilket håll Algot är vänd när han vevar upp en mangel som ställs här: höger (1) eller vänster (-1).</summary>
    public static float HandFor(WorldView world, byte owner, TilePoint tile)
    {
        var (view, mirror) = Ways[Toward(world, owner, tile)];
        return Views[view].Hand * mirror;
    }

    private (PersonView? Victim, Vector2 To)? _next;
    private float _drawn;

    /// <summary>Valsarna drar in vedträet. Det far ut på andra sidan, mot den som träffas eller mot rutan där det slår ner (Fling).</summary>
    public void Throw(PersonView? victim, Vector2 at)
    {
        var to = victim?.Position ?? at;
        // Kasten sprider sig en ruta, och det vrider den inte för
        _goal = Toward(to - WorldView.TileCenter(Tile), _goal, 0.95f);
        (_next, _drawn) = ((victim, to), 0);
    }

    private void Fling(PersonView? victim, Vector2 to)
    {
        (_sinceThrow, _kick, _next) = (0, 1, null);
        if (Stands && _faces != _goal)
        {
            _faces = _goal;
            Dress();
        }
        if (!Visible || !Seen) return;
        Audio.GameAudio.Hear("mangel_slag", Position, Audio.SoundKind.Combat);
        var way = Vector2.FromAngle(_faces * Eighth);
        var mouth = Position + _tilts.Position + Turned(At.Out) + way * 6;
        _world.Effects.Chips(mouth, At.OutHeight, way.X, 3);
        _world.Effects.Fling(mouth, way, At.OutHeight, to, victim is null ? 0 : 26, () => _world.MissileLanded(Missile.Wood, to, victim is null ? Array.Empty<PersonView>() : new[] { victim }));
    }

    /// <summary>Stenen är nere. Den blir stående en stund, och sedan är den borta.</summary>
    public void Stop()
    {
        if (Stands) (_down, _toppled) = (0, false);
    }

    /// <summary>Någon välter den, åt höger (1) eller vänster (-1). Hjulet lossnar och rullar en bit.</summary>
    public void Fall(float way)
    {
        if (!Stands) return;
        (_down, _toppled, _falls) = (0, true, way);
    }

    /// <summary>Hur långt ner stenen är: 0 högst upp, 1 på marken.</summary>
    private float Sunk()
    {
        if (_age < WindsFor) return 1 - _age / WindsFor;
        float from = _builtAt + WindsFor * Sim.GameState.TicksPerSecond;
        // Repet rycker till när han släpper
        float jerk = _age - WindsFor;
        return Mathf.Clamp((_ticks - from) / Mathf.Max(1, _until - from), 0, 1) + (jerk < 0.7f ? 0.05f * Mathf.Exp(-jerk * 6) * Mathf.Sin(jerk * 26) : 0);
    }

    public bool Advance(float seconds)
    {
        Visible = Seen;
        if (_age < WindsFor && !_heard && Seen) Audio.GameAudio.Hear("mangel_vev", Position, own: Farm == _world.Match.LocalPlayer);
        _heard = true;
        _age += seconds;
        _kick = Mathf.MoveToward(_kick, 0, seconds * 3.2f);
        _squeeze = Mathf.MoveToward(_squeeze, 0, seconds / Turns);
        if (Stands && _faces != _goal && (_turning += seconds) >= Turns)
        {
            // Ett åttondels varv i taget, den kortaste vägen
            _faces = Mathf.PosMod(_faces + (Mathf.PosMod(_goal - _faces, 8) <= 4 ? 1 : -1), 8);
            (_turning, _squeeze) = (0, 1);
            Dress();
        }
        if (_next is { } next && (_drawn += seconds / DrawnIn) >= 1) Fling(next.Victim, next.To);
        if (Stands) Run(seconds);
        else if (!Finish(seconds)) return false;
        Pose();
        return true;
    }

    private void Run(float seconds)
    {
        _ticks += seconds * Sim.GameState.TicksPerSecond;
        _sinceThrow += seconds;
        _sunk = Sunk();
        if (_age < WindsFor)
        {
            _cranked = Mathf.Tau * WindTurns * _age / WindsFor;
            return;
        }
        // Valsarna far runt när de smäller iväg veden, och går sedan sakta tills nästa ligger rätt
        float pace = 1 + (_next is null ? 9 * _kick * _kick : 9);
        _cranked -= seconds * 1.5f * pace;
        _turned += seconds * 1.9f * pace;
        _rolled += seconds * 5.2f * pace;
        if ((_creaks -= seconds) > 0) return;
        _creaks = 1.9f + 0.5f * Mathf.Sin(_age * 3.7f);
        if (Visible) Audio.GameAudio.Hear("mangel_knarr", Position, Audio.SoundKind.Work);
    }

    /// <summary>Den är vält eller har stannat. Svarar om den fortfarande syns.</summary>
    private bool Finish(float seconds)
    {
        _down += seconds;
        if (_toppled)
        {
            float t = Mathf.Min(1, _down / Falls);
            // Först väger den, sedan går det fort, och den studsar till när den slår i
            float after = Mathf.Max(0, _down - Falls);
            _tilts.Rotation = _falls * (Leans * t * t * t - 0.09f * Mathf.Exp(-after * 7) * Mathf.Abs(Mathf.Sin(after * 13)));
            if (!_landed && t >= 1)
            {
                _landed = true;
                LoseWheel();
                if (Visible)
                {
                    _world.Effects.Thud(Position + new Vector2(_falls * 30, 0), 1.1f);
                    _world.Effects.Thud(Position + new Vector2(_falls * 74, -4), 1.3f);
                    Audio.GameAudio.Hear("mangel_sten", Position, Audio.SoundKind.Combat);
                    Audio.GameAudio.Hear("vedtra", Position, Audio.SoundKind.Combat);
                }
            }
            if (_landed) RollWheel(after);
            Modulate = new Color(1, 1, 1, Mathf.Clamp((Falls + Lies + Fades - _down) / Fades, 0, 1));
            return _down < Falls + Lies + Fades;
        }
        _sunk = Mathf.MoveToward(_sunk, 1, seconds * 3);
        if (!_landed && _sunk >= 1)
        {
            _landed = true;
            _kick = 0.5f;
            if (Visible)
            {
                _world.Effects.Thud(Position + _tilts.Position + Turned(At.Ground) + new Vector2(0, 2), 1.1f, splinters: false);
                Audio.GameAudio.Hear("mangel_sten", Position, own: Farm == _world.Match.LocalPlayer);
            }
        }
        Modulate = new Color(1, 1, 1, Mathf.Clamp((StandsStill + Fades - _down) / Fades, 0, 1));
        return _down < StandsStill + Fades;
    }

    private Vector2 _wheelFrom;
    private float _wheelScale;

    private void LoseWheel()
    {
        (_wheelFrom, _wheelScale) = (_tilts.Transform * At.Wheel, _ropeScale);
        _look.Root.RemoveChild(_look.Wheel);
        AddChild(_look.Wheel);
    }

    /// <summary>Hjulet rullar iväg, saktar in och lägger sig.</summary>
    private void RollWheel(float after)
    {
        const float Radius = 16, Goes = 90;
        float t = Mathf.Min(1, after / WheelRolls), gone = Goes * (1 - (1 - t) * (1 - t)), tips = Mathf.Clamp((after - WheelRolls) / WheelTips, 0, 1);
        float drops = Mathf.Min(1, after / 0.18f);
        // Rotationen ligger i bilden och tippningen utanpå den, så hjulet blir en platt ellips var det än stannar
        var spun = new Transform2D(_turned + _falls * gone / Radius, Vector2.Zero).ScaledLocal(Vector2.One * _wheelScale);
        var flat = Transform2D.Identity.Scaled(new Vector2(1, 1 - 0.62f * tips * tips));
        // Det var ritat i mangelns vy, och reser sig till ett helt hjul medan det faller
        var sees = new Transform2D(new Vector2(Mathf.Lerp(At.Ahead.X, 1, drops), At.Ahead.Y * (1 - drops)), Vector2.Down, Vector2.Zero);
        _look.Wheel.Transform = flat * sees * spun;
        _look.Wheel.Position = new Vector2(_wheelFrom.X + _falls * gone, Mathf.Lerp(Mathf.Lerp(_wheelFrom.Y, -Radius, drops * drops), -6, tips * tips));
    }

    /// <summary>Ställer in delarna.</summary>
    private void Pose()
    {
        float up = Mathf.Min(1, _age / Rises), size = 0.4f + 0.6f * Mathf.Sin(up * Mathf.Pi * 0.5f);
        // Varje åttondels varv syns som ett litet ryck
        _tilts.Scale = new Vector2(Mirror * (1 - 0.12f * _squeeze), size);
        _tilts.Position = -Turned(At.Middle);
        float slid = Mathf.Clamp((_sinceThrow - SlidesAt) / (Slid - SlidesAt), 0, 1), drawn = _next is null ? 0 : Mathf.Min(1, _drawn);
        if (Stands || _next is not null)
        {
            _look.Log.Visible = slid > 0 && (_next is null || drawn < 0.7f);
            _look.Log.Position = At.Chute.Lerp(At.Mouth, Mathf.Lerp(slid * slid * Waits, 1.3f, drawn));
        }
        if (Stands && _age >= WindsFor)
            for (int i = 0; i < Pile; i++) _look.Pile[i].Modulate = new Color(1, 1, 1, Mathf.Clamp((1.02f - _sunk) * Pile * 1.15f - i, 0, 1));
        // Vedträet trycker isär valsarna när det går igenom, och hela mangeln rycker till bakåt
        float bumps = _next is null ? _kick * _kick * Mathf.Abs(Mathf.Cos((1 - _kick) * 9)) : drawn;
        _look.Upper.Position = At.Upper + new Vector2(0, -6.5f * bumps);
        if (Stands) _tilts.Position -= Vector2.FromAngle(_faces * Eighth) * 2.5f * _kick * _kick;
        int phase = Mathf.PosMod((int)(_rolled * 8 / Mathf.Tau * Phases), Phases);
        for (int i = 0; i < Phases; i++) (_look.Lowers[i].Visible, _look.Uppers[i].Visible) = (i == phase, i == (Phases - phase) % Phases);
        // Hjulet ligger i modellens plan och vrids i det
        if (!_landed || !_toppled) _look.Wheel.Transform = new Transform2D(At.Ahead, Vector2.Down, At.Wheel) * new Transform2D(_turned, Vector2.Zero).ScaledLocal(Vector2.One * _ropeScale);
        _look.Crank.Rotation = _cranked;
        float y = Mathf.Lerp(At.StoneUp, At.StoneDown, _sunk);
        _look.Stone.Position = new Vector2(At.Rope.X, y);
        // Repet går från trissan till öglan på stenen (tio enheter långt i arket)
        _look.Rope.Scale = new Vector2(_look.Rope.Scale.X, _ropeScale * (y - 26 * Size - At.Rope.Y) / (10 * Size));
    }

    // ---- Skuggan ----

    /// <summary>
    /// Det som kastar skugga: ställen på marken (åt höger och inåt) och höjder, i samma mått som bilden i mangeln.py, med tjockleken sist.
    /// Benen, valsarna, galgen och dess arm.
    /// </summary>
    private static readonly float[][] Limbs =
    {
        new float[] { 5, 0, 0, 15, 0, 108, 3 }, new float[] { 55, 0, 0, 45, 0, 108, 3 }, new float[] { 5, 58, 0, 15, 58, 108, 3 }, new float[] { 55, 58, 0, 45, 58, 108, 3 },
        new float[] { 12, 0, 108, 48, 0, 108, 4 }, new float[] { 12, 58, 108, 48, 58, 108, 4 },
        new float[] { 30, 0, 65, 30, 58, 65, 11 }, new float[] { 30, 0, 90, 30, 58, 90, 11 },
        new float[] { -37, 0, 0, -37, 0, 142, 4 }, new float[] { -42, 0, 143, -6, 0, 143, 4 }, new float[] { -17, 29, 93, 26, 29, 78, 9 }, new float[] { 40, 29, 68, 88, 29, 75, 9 },
    };

    private const int Rim = 10;
    private const float Size = 0.64f;
    private static readonly Vector2[] Corners = new Vector2[(Limbs.Length + 2) * 8 + Rim * 4], Heights = new Vector2[Corners.Length];
    private static readonly int[] Faces = MakeFaces();
    private static readonly Color[] White = { Colors.White };
    private int _corner;

    private static int[] MakeFaces()
    {
        var faces = new int[Corners.Length / 4 * 6];
        for (int q = 0; q < Corners.Length / 4; q++)
            for (int k = 0; k < 6; k++) faces[q * 6 + k] = q * 4 + new[] { 0, 1, 3, 0, 3, 2 }[k];
        return faces;
    }

    /// <summary>Skuggan på ljuskartan (skuggkast): var varje hörn är på marken, och hur högt över den. Den faller med mangeln.</summary>
    public bool AddShadow(Rid on)
    {
        if (Modulate.A < 1) return false;
        _corner = 0;
        foreach (var l in Limbs) Limb(l[0], l[1], l[2], l[3], l[4], l[5], l[6]);
        float x = -13, stone = (At.Ground.Y - Mathf.Lerp(At.StoneUp, At.StoneDown, _sunk)) / Size;
        Limb(x, 0, stone, x, 0, stone + 22, 11);
        Limb(x, 0, stone + 22, x, 0, 138, 1.2f);
        for (int i = 0; i < Rim; i++)
        {
            var (a, b) = (Vector2.FromAngle(Mathf.Tau * i / Rim), Vector2.FromAngle(Mathf.Tau * (i + 1) / Rim));
            Corner(30 + a.X * 19, 0, 33 + a.Y * 19);
            Corner(30 + a.X * 26, 0, 33 + a.Y * 26);
            Corner(30 + b.X * 19, 0, 33 + b.Y * 19);
            Corner(30 + b.X * 26, 0, 33 + b.Y * 26);
        }
        RenderingServer.CanvasItemAddTriangleArray(on, Faces, Corners, White, Heights);
        return true;
    }

    /// <summary>En bjälke som två band i kors, så att den är lika tjock var solen än står.</summary>
    private void Limb(float x0, float z0, float h0, float x1, float z1, float h1, float thick)
    {
        bool stands = Mathf.Abs(h1 - h0) > Mathf.Abs(x1 - x0) + Mathf.Abs(z1 - z0), along = Mathf.Abs(x1 - x0) > Mathf.Abs(z1 - z0);
        float side = stands || !along ? thick : 0, inward = stands || along ? thick * 2 : 0, up = stands ? 0 : thick;
        for (int band = 0; band < 2; band++)
        {
            // Den som står är bred åt sidan och inåt, den som ligger på höjden och tvärs över
            float dx = band == 0 ? side : 0, dz = band == 1 && (stands || along) ? inward : 0, dh = band == 1 && !stands && !along ? up : band == 0 && along && !stands ? up : 0;
            Corner(x0 - dx, z0 - dz, h0 - dh);
            Corner(x0 + dx, z0 + dz, h0 + dh);
            Corner(x1 - dx, z1 - dz, h1 - dh);
            Corner(x1 + dx, z1 + dz, h1 + dh);
        }
    }

    private void Corner(float x, float z, float height)
    {
        var ground = (At.Ahead * x + At.Across * z) * Size;
        float right = ground.X * _tilts.Scale.X, up = height * Size * _tilts.Scale.Y, turn = _tilts.Rotation;
        // Vält ligger den längs marken
        var (sin, cos) = (Mathf.Sin(turn), Mathf.Cos(turn));
        Corners[_corner] = Position + _tilts.Position + new Vector2(right * cos + up * sin, ground.Y);
        Heights[_corner++] = new Vector2(Mathf.Max(0, up * cos - right * sin), 0);
    }
}
