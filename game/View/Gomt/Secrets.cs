using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.Net;
using Hallonkriget.Game.Ui;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.View;

/// <summary>
/// Det gömda: små saker i bildens kant som belönar den som klickar, väntar och tittar. Det här är det enda stället där de
/// kopplas in. Gard skapar den och skickar hit klicken, PersonView frågar vad folk tittar på (Sight) och har för sig (PastimeOf),
/// och raden vid musen frågar vad saken heter (HintAt). Varje sak är en Secret i en egen fil; listan och hur man hittar dem
/// står i docs/gomt.md.
///
/// Från kommandoraden, efter "--": --gomt=alg får älgen att komma med en gång (flera med komma mellan), och --datum=1224,
/// --datum=midsommar eller --datum=pask låtsas att det är en annan dag. --timme=23 gör det natt.
/// I en följd för Regi.cs: gomt:alg.
/// </summary>
public sealed partial class Secrets : Node2D
{
    private readonly Hud _hud;
    private readonly List<Secret> _all = new();
    private readonly Dictionary<int, Pastime> _pastimes = new();
    private readonly string[] _wanted;
    private float _started;

    public WorldView World { get; }
    public IMatch Match { get; }
    public GameState State => Match.State;
    public SecretTexts Texts { get; }

    /// <summary>
    /// Dagens datum på datorn för den som spelar. En match från kommandoraden har en vanlig måndag, eller den dag som den låtsas:
    /// annars står det tomtar på bilderna i handboken om de tas på julafton.
    /// </summary>
    public Almanac Today { get; }

    /// <summary>Kortaste vägen på kartan, för det som ska gå runt husen och sjön.</summary>
    public Pathfinder Paths { get; }

    /// <summary>Lagret ovanför gården, för det som flyger.</summary>
    public Node2D Sky => this;

    /// <summary>
    /// Marken som kan synas bredvid panelen, och hur inzoomad den är. Marken är lyft efter höjden i bilden (Lay), så det
    /// är lite mer än det som syns: det som står på en kulle strax nedanför bildens kant är med.
    /// </summary>
    public Rect2 View { get; private set; }

    /// <summary>Det som syns bredvid panelen, i bilden.</summary>
    private Rect2 _seen;
    public float Zoom { get; private set; } = 0.5f;

    /// <summary>Syns punkten, utan att topplisten, ställningen eller rådgivarens bubbla ligger över den? Måtten är i skärmens enheter.</summary>
    public bool InTheClear(Vector2 at)
    {
        var (p, size) = ((Lay.Point(at) - _seen.Position) * Zoom, _seen.Size * Zoom);
        if (p.X < 40 || p.X > size.X - 40 || p.Y < 90 || p.Y > size.Y - 40) return false;
        return p.X < size.X - 300 || p.Y > 120 && p.Y < size.Y - 250;
    }

    /// <summary>En plats i bild (Lay) som den ligger på skärmen, och tillbaka.</summary>
    public Rect2 OnScreen(Rect2 at) => GetCanvasTransform() * at;
    public Vector2 FromScreen(Vector2 at) => GetCanvasTransform().AffineInverse() * at;

    /// <summary>Ligger platsen i den mellersta tredjedelen av det som syns av kartan, i båda leden?</summary>
    public bool IsInTheMiddle(Vector2 at) => _seen.GrowIndividual(-_seen.Size.X / 3, -_seen.Size.Y / 3, -_seen.Size.X / 3, -_seen.Size.Y / 3).HasPoint(at);

    /// <summary>Är rutan på skärmen fri från knappar, lappar och bubblor, och innanför kartans kanter?</summary>
    public bool IsFree(Rect2 at) => OnScreen(_seen).Encloses(at) && !_hud.OverMap.Any(o => o.Intersects(at));

    /// <summary>Finns det något annat att läsa: ett råd, en rad från berättaren, loggen, en ruta eller menyn?</summary>
    public bool HasWords => _hud.HasWords;

    /// <summary>Spelaren har varken något att läsa eller något för sig, och tittar bara på gården.</summary>
    public bool HasNothingElse => !_hud.HasWords && !_hud.HasHandsFull;

    /// <summary>Hur länge kameran har stått still, i sekunder.</summary>
    public float Still { get; private set; }

    /// <summary>Muspekaren i världen.</summary>
    public Vector2 Mouse => _hud.Tools.Mouse;

    /// <summary>Det är besök på gården (tomtarna). Då är radion avstängd: det hör till.</summary>
    public bool HasVisitors { get; set; }

    /// <summary>Ingen slåss på skärmen, och ingen meny ligger över den.</summary>
    public bool IsCalm => !_hud.SeesFight && !_hud.Blocked;

    public Secrets(WorldView world, Hud hud, Dictionary<string, string> args)
    {
        (World, Match, _hud) = (world, world.Match, hud);
        Name = "Gomt";
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        Texts = SecretTexts.Parse(GameFiles.ReadText("gomt.json"));
        Today = args.TryGetValue("datum", out var date) && Almanac.Parse(date, Almanac.Today.Year) is { } pretended ? pretended : args.Count == 0 && !Regi.Active ? Almanac.Today : Almanac.Ordinary;
        Paths = new Pathfinder(State.Map);
        _wanted = args.TryGetValue("gomt", out var names) ? names.Split(',', StringSplitOptions.RemoveEmptyEntries) : Array.Empty<string>();
        // Var och en för sig: går en sönder finns de andra kvar (Ornaments).
        foreach (var make in new Func<Secret>[]
        {
            // Det man klickar på
            () => new PetSecret(this), () => new YardSecret(this), () => new ScarecrowSecret(this), () => new WeathercockSecret(this), () => new WellSecret(this), () => new LaundrySecret(this), () => new MillSecret(this),
            // Sommaren 1958
            () => new RadioSecret(this), () => new SatelliteSecret(this), () => new DairyTruckSecret(this), () => new AdvertSecret(this), () => new AeroplaneSecret(this),
            // Det sällsynta
            () => new ElkSecret(this), () => new LakeSecret(this), () => new SkvaderSecret(this), () => new HatSecret(this),
            // För den som har spelat förr
            () => new LabourerSecret(this), () => new CrabSecret(this),
            // Årets dagar
            () => new MidsummerSecret(this), () => new ChristmasSecret(this), () => new CrayfishSecret(this), () => new DayOfWarSecret(this), () => new LuciaSecret(this),
        })
        {
            try
            {
                _all.Add(make());
            }
            catch (Exception why)
            {
                Ornaments.Broke("gomt", why);
            }
        }
        // En film som någon ska titta på får inte avslöja något. Startas matchen från menyn eller lobbyn når argumenten inte hit.
        if (args.ContainsKey("utan-gomt") || Arguments.Parse().ContainsKey("utan-gomt")) _all.Clear();
        foreach (string name in _wanted)
            if (Find(name) is null) GD.PrintErr($"--gomt={name} finns inte. Det finns {string.Join(", ", _all.Select(s => s.Name))}.");
    }

    public override void _Ready() => Match.Ticked += OnTick;
    public override void _ExitTree()
    {
        Match.Ticked -= OnTick;
        // Ljuden bor i GameAudio, som är kvar i huvudmenyn.
        if (Audio.GameAudio.Instance is not { } audio) return;
        audio.Aeroplane = null;
        audio.Radio(null, float.MaxValue);
    }

    private void OnTick()
    {
        _pastimes.Clear();
        foreach (var s in _all) Ornaments.Let(s.Name, s, 0, static (it, _) => it.Tick());
    }

    public override void _Process(double delta)
    {
        var view = GetCanvasTransform().AffineInverse() * GetViewportRect();
        Zoom = GetCanvasTransform().X.Length();
        view = view.GrowIndividual(-Hud.MapLeft / Zoom, 0, 0, 0);
        Still = view.GetCenter().DistanceTo(_seen.GetCenter()) < 3 && Mathf.IsEqualApprox(view.Size.X, _seen.Size.X) ? Still + (float)delta : 0;
        (_seen, View) = (view, Lay.Reach(view));
        float seconds = Mathf.Min((float)delta, 0.25f) * Match.Speed;
        foreach (var s in _all) Ornaments.Let(s.Name, s, seconds, static (it, t) => it.Show(t));
        // En sekund in, så att kameran står där den ska.
        if (_wanted.Length == 0 || _started > 1 || (_started += (float)delta) <= 1) return;
        foreach (string name in _wanted) Force(name);
    }

    public void Force(string name)
    {
        if (Find(name) is { } s) Ornaments.Let(s.Name, s, 0, static (it, _) => it.Force());
    }

    /// <summary>Början av namnet räcker: alg är algen.</summary>
    private Secret? Find(string name) => _all.Find(s => s.Name.StartsWith(name));

    /// <summary>Ett klick på kartan, utan verktyg i handen.</summary>
    public void Click(Vector2 at)
    {
        foreach (var s in _all) Ornaments.Let(s.Name, s, at, static (it, p) => it.Click(p));
    }

    /// <summary>Raden vid musen, eller null.</summary>
    public (string Name, string Text)? HintAt(Vector2 at)
    {
        foreach (var s in _all)
            if (Ornaments.Ask(s.Name, s, (at, Texts.Hints), static (it, w) => it.HintAt(w.at) is { } key ? w.Hints[key] : ((string, string)?)null) is { } hint) return hint;
        return null;
    }

    /// <summary>Det den som står still på from måste titta på, eller null.</summary>
    public Sight? Sight(Vector2 from, bool fights)
    {
        foreach (var s in _all)
            if (Ornaments.Ask(s.Name, s, (from, fights), static (it, w) => it.SightFrom(w.from, w.fights)) is { } sight) return sight;
        return null;
    }

    /// <summary>De gömda texterna som syns just nu och var, i bild (Lay).</summary>
    public IEnumerable<(string Name, Rect2 At)> Words => _all.Where(s => s.Words is not null).Select(s => (s.Name, s.Words!.Value));

    /// <summary>Den som kör förbi och ska ha en vinkning, eller null.</summary>
    public Vector2? Greeted
    {
        get
        {
            foreach (var s in _all)
                if (Ornaments.Ask(s.Name, s, 0, static (it, _) => it.Greeted) is { } at) return at;
            return null;
        }
    }

    // ---- Det sakerna behöver ----

    /// <summary>En tärning som bara beror på matchens frö, så att samma match har samma saker gömda. Mot andra ser alla inte samma.</summary>
    public TileRandom Dice(int salt) => new((int)(Match.Replay.Seed % 1000003), Match.IsNetwork ? Match.LocalPlayer + 1 : 0, 9000 + salt);

    /// <summary>Det personen har för sig, så länge hen är ledig. Sätts om i varje tick av den som hittar på det.</summary>
    public Pastime? PastimeOf(int person) => _pastimes.GetValueOrDefault(person);
    public void Occupy(int person, Pastime with) => _pastimes.TryAdd(person, with);

    /// <summary>En rad i loggen, bredvid kriget. Berättaren säger den inte: det som ligger över kartan ska vara sådant man har nytta av.</summary>
    public void Report(string line, TilePoint? at = null) => _hud.Report(line, at);

    public string ClockNow => _hud.ClockNow();

    /// <summary>Ett ljud från platsen, om den hörs. quieter är i dB och pitch höjer eller sänker tonen.</summary>
    public static void Sound(string name, Vector2 at, float quieter = 0, float pitch = 1) => Audio.GameAudio.Instance?.PlayFrom(name, at, quieter, pitch);

    /// <summary>Gårdens första hus, eller null när det inte står kvar.</summary>
    public Building? HomeOf(byte player)
    {
        foreach (var b in State.Buildings)
            if (b.Owner == player && b.Def.StartPeople.Length > 0) return b.Stage == BuildingStage.Done && !b.IsTaken ? b : null;
        return null;
    }

    /// <summary>En tom rektangel på gräset, så nära near som möjligt och högst within bort. Svarar mitten av den, i världen.</summary>
    public Vector2? Lawn(TilePoint near, int within, int width, int height)
    {
        var map = State.Map;
        for (int r = 1; r <= within; r++)
        for (int dy = -r; dy <= r; dy++)
        for (int dx = -r; dx <= r; dx++)
        {
            if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r) continue;
            var p = new TilePoint(near.X + dx - width / 2, near.Y + dy - height / 2);
            if (IsLawn(p, width, height)) return new Vector2(p.X + width / 2f, p.Y + height / 2f) * T;
        }
        return null;
    }

    private const float T = WorldView.Tile;

    /// <summary>Gräs utan hus, stigar, dörrar eller träd framför.</summary>
    public bool IsLawn(TilePoint p, int width, int height)
    {
        var map = State.Map;
        for (int y = p.Y; y < p.Y + height; y++)
        for (int x = p.X; x < p.X + width; x++)
        {
            var q = new TilePoint(x, y);
            if (!map.Inside(q) || map.TerrainAt(q) != Terrain.Clearing || map.OccupantAt(q) != 0 || map.PathAt(q) != PathState.None) return false;
            var above = new TilePoint(x, y - 1);
            if (y == p.Y && map.Inside(above) && map.OccupantAt(above) != 0) return false;
        }
        return true;
    }

    /// <summary>Vägen mellan två rutor som en mjuk linje i världen, eller null när det inte går att komma fram.</summary>
    public List<Vector2>? Way(TilePoint from, params TilePoint[] stops)
    {
        var tiles = new List<TilePoint>();
        var line = new List<Vector2> { WorldView.TileCenter(from) };
        foreach (var stop in stops)
        {
            if (!Paths.FindPath(from, stop, MoveClass.Foot, tiles)) return null;
            foreach (var p in tiles.Skip(1)) line.Add(WorldView.TileCenter(p));
            from = stop;
        }
        return Trail.Smooth(line);
    }
}

/// <summary>En linje att gå längs, mätt i pixlar från början.</summary>
public sealed class Trail
{
    private readonly List<Vector2> _points;
    private readonly float[] _at;

    public Trail(List<Vector2> points)
    {
        _points = points;
        _at = new float[points.Count];
        for (int i = 1; i < points.Count; i++) _at[i] = _at[i - 1] + points[i].DistanceTo(points[i - 1]);
    }

    public float Length => _at[^1];

    public Vector2 At(float distance)
    {
        distance = Mathf.Clamp(distance, 0, Length);
        int i = Array.BinarySearch(_at, distance);
        if (i < 0) i = ~i;
        if (i <= 0) return _points[0];
        return _points[i - 1].Lerp(_points[i], Mathf.InverseLerp(_at[i - 1], _at[i], distance));
    }

    /// <summary>Åt vilket håll det går där, över en bit så att det inte rycker.</summary>
    public Vector2 Heading(float distance) => At(distance + 40) - At(distance - 10);

    /// <summary>Hur långt längs linjen man är närmast punkten.</summary>
    public float Nearest(Vector2 to)
    {
        int best = 0;
        for (int i = 1; i < _points.Count; i++)
            if (_points[i].DistanceSquaredTo(to) < _points[best].DistanceSquaredTo(to)) best = i;
        return _at[best];
    }

    /// <summary>Rundar hörnen: två varv av att skära av dem (Chaikin).</summary>
    public static List<Vector2> Smooth(List<Vector2> line)
    {
        for (int round = 0; round < 2 && line.Count > 2; round++)
        {
            var next = new List<Vector2> { line[0] };
            for (int i = 0; i + 1 < line.Count; i++)
            {
                next.Add(line[i].Lerp(line[i + 1], 0.25f));
                next.Add(line[i].Lerp(line[i + 1], 0.75f));
            }
            next.Add(line[^1]);
            line = next;
        }
        return line;
    }
}

/// <summary>En klippdocka som bara det gömda har. Position är fötterna.</summary>
public partial class SecretDoll : Node2D
{
    public Klippdocka Doll { get; }
    private Vector2? _drawn;

    public SecretDoll(string figure, float scale = PersonView.FigureScale)
    {
        Doll = new Klippdocka(figure) { Scale = Vector2.One * scale };
        AddChild(Doll);
    }

    public Vector2 Middle => Position + Doll.Position - new Vector2(0, Doll.Figure.Height * Doll.Scale.Y * 0.5f);

    /// <summary>Flyttar figuren dit och låter benen gå så långt som den kom. motion är gångarten, eller null för att stå still med rest.</summary>
    public void MoveTo(Vector2 at, float seconds, string? motion, string rest = "vila")
    {
        float moved = _drawn is { } from ? at.DistanceTo(from) : 0;
        _drawn = Position = at;
        Doll.Play(motion ?? rest);
        Doll.Advance(seconds, motion is null ? 0 : moved / Doll.Scale.X);
    }
}
