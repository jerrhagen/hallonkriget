using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Hallonkriget.Game.Net;
using Hallonkriget.Game.Ui;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game;

/// <summary>
/// Kameramannen: en tagning till filmen om spelet. Godot skriver själva filmen (--write-movie), och
/// tools/trailer.py sätter ihop argumenten ur en liten fil per tagning. Reglerna och matchen är orörda.
///
/// --film filmar gården utan gränssnitt och utan musik, som läggs på i klippningen. --film=allt låter gränssnittet synas, och
/// --film=person bara personens sida, som ett kort bredvid motivet: --klick=1.3 är sekunden då musen klickar på personen, och 1.1;3.4 klickar på någon mer.
/// --motiv=sort:id:antal är det tagningen handlar om. Matchen spolas fram tills det finns, och kamerans väg räknas
/// från det i stället för från kartans hörn. Då håller tagningen också när reglerna ändras och matchen går annorlunda:
///     hus:kvarnen          det färdiga huset (hus::12 är när gården har tolv, och då är stugan motivet)
///     arbete:smedjan       huset medan någon arbetar där, med minst sex sekunder kvar
///     arbete:stickstugan:4:stickad_mossa   och de har minst fyra färdiga framme, så att de syns i husets bild
///     bygge:kvarnen        huset medan det byggs
///     tomt:kvarnen         huset så fort tomten är utstakad
///     bord:kafferepet:5    huset medan så många sitter till bords där
///     strid::10            tio soldater i strid, där de är som tätast
///     enhet:gubben:1       så många av enheten ute på kartan
///     yrke:smed            någon med yrket, utomhus
///     bar:agg              en bärare med varan i händerna
///     bar                  någon bärare med något
///     snaret, stugan       hallonsnåret närmast gården, och gården själv
///     sixten, major        katten och hunden
/// --sida=1 letar hos grannen i stället för hos Torpet (0 är den egna gården). --drojsmal=20 låter så många sekunder till gå.
/// --bana=0:-2,1,0.5;6:3,0,0.8 är kamerans väg: sekund:x,y,zoom, i rutor. Den börjar och slutar mjukt; med jamn; först
/// håller den farten rakt igenom, vilket är bättre när bilden klipps bort mitt i rörelsen. Motivet är där det syns, också uppe på
/// en kulle, och banan räknas i bilden: kameran går rakt och jämnt hur marken än lutar.
/// --folja låter kameran gå med motivet (en person, Sixten eller Major) och banan läggs ovanpå.
/// --hopp=0.7:+1;1.4:12 hoppar i matchen vid den sekunden: +1 är tills ett hus till står klart, 12 är minut tolv.
/// --tempo=0.5 är halva farten, och --hastighet=4 (Gard.cs) fyra gånger så fort. --forsprang=15 är bildrutor innan klockan
/// startar, så att marken hinner ritas. De klipps bort. Med --meny filmas bilden bakom huvudmenyn.
/// </summary>
public partial class Filmning : Node
{
    private readonly record struct Key(double At, Vector2 Place, float Zoom);

    private readonly Dictionary<string, string> _args;
    private readonly List<Key> _path = new();
    private readonly Queue<(double At, string To)> _jumps = new();
    private readonly bool _steady, _bare;
    private readonly PersonCard? _card;
    private readonly Motiv? _motif;
    private readonly float _tempo = 1;
    private Vector2 _origin;
    private int _lead, _followed = -1;
    private Vector2? _follow;
    private Camera2D? _still;
    private double _clock;

    /// <summary>Sekunden i tagningen, för den scen som ska hända i takt med musiken (Stridsprov.Film.cs).</summary>
    public static double Clock { get; private set; }

    public Filmning(Dictionary<string, string> args)
    {
        _args = args;
        ProcessPriority = 100; // Efter gården, som annars flyttar tillbaka kameran och tänder rådgivaren.
        _bare = args.GetValueOrDefault("film") != "allt";
        if (args.GetValueOrDefault("film") == "person") _card = new PersonCard(args.GetValueOrDefault("klick", "1.3").Split(';').Select(at => (double)Number(at)).ToArray());
        _lead = int.Parse(args.GetValueOrDefault("forsprang", "15"));
        if (args.TryGetValue("tempo", out var tempo)) _tempo = Number(tempo);
        _motif = Motiv.From(args);
        foreach (var part in args.GetValueOrDefault("bana", "0:0,0,0.5").Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            if (part == "jamn")
            {
                _steady = true;
                continue;
            }
            var (at, rest) = Split(part);
            var n = rest.Split(',').Select(Number).ToArray();
            _path.Add(new Key(at, new Vector2(n[0], n[1]), n[2]));
        }
        foreach (var part in args.GetValueOrDefault("hopp", "").Split(';', StringSplitOptions.RemoveEmptyEntries)) _jumps.Enqueue(Split(part));
    }

    private static (double At, string Text) Split(string part)
    {
        int colon = part.IndexOf(':');
        return (Number(part[..colon]), part[(colon + 1)..]);
    }

    private static float Number(string s) => float.Parse(s, CultureInfo.InvariantCulture);

    public override void _Ready()
    {
        AudioServer.SetBusMute(AudioServer.GetBusIndex("Musik"), true);
        Engine.TimeScale = _tempo;
        if (Gard.Open is not { } farm)
        {
            AddChild(_still = new Camera2D { Name = "Kamera" });
            return;
        }
        if (_motif is { } motif)
        {
            var found = motif.Find(farm);
            if (found.Count == 0)
            {
                GD.PrintErr($"Filmning: motivet {_args["motiv"]} finns inte");
                GetTree().Quit(1);
                return;
            }
            (_origin, _followed) = Motiv.Densest(found);
            if (motif.Pet is null) _origin = Lay.Point(_origin * WorldView.Tile) / WorldView.Tile;
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"Filmning: {_args["motiv"]}{(motif.Pet is null ? $" vid {_origin.X:F1},{_origin.Y:F1}" : "")}, minut {farm.Match.State.TickCount / 600.0:F1}"));
        }
        Aim(farm, 0);
    }

    public override void _Process(double delta)
    {
        if (_lead > 0) _lead--;
        else _clock += delta / _tempo;
        Clock = _clock;
        if (Gard.Open is not { } farm)
        {
            FilmMenu();
            return;
        }
        if (_bare) Undress(farm);
        // Sixten och Major ställer sig först när matchen har gått ett tick.
        if (_lead > 0 && _motif is { Pet: not null } && Followed(farm) is { } pet) _origin = pet;
        while (_jumps.TryPeek(out var jump) && _clock >= jump.At) Jump(farm, _jumps.Dequeue().To);
        Aim(farm, delta);
        if (_card is not null && farm.Match.State.People.FirstOrDefault(p => p.Id == _followed) is { } person) _card.Show(this, farm, person, _clock, delta / _tempo);
    }

    /// <summary>Allt som inte är gården släcks. Gården tänder rådgivaren i varje bildruta, så det görs om varje gång.</summary>
    private static void Undress(Gard farm)
    {
        foreach (var layer in farm.GetChildren().OfType<CanvasLayer>())
            if (layer is Hud or AdvisorCorner) layer.Visible = false;
        foreach (var overlay in farm.World.GetChildren().OfType<MapOverlay>()) overlay.Visible = false;
    }

    /// <summary>Bilden bakom huvudmenyn (--meny). Den fyller fönstret vid zoom 1, och platsen är hundradelar av fönstret från mitten. Bilden är större än fönstret åt höger och nedåt.</summary>
    private void FilmMenu()
    {
        foreach (var node in GetTree().Root.FindChildren("Lager", "CanvasLayer", owned: false)) ((CanvasLayer)node).Visible = false;
        if (_still is null) return;
        var (place, zoom) = At(_clock);
        var size = GetViewport().GetVisibleRect().Size;
        var half = size / 2 / zoom;
        var end = GetTree().Root.FindChildren("Bild", "Node2D", owned: false).OfType<MenuPicture>().FirstOrDefault()?.End ?? size;
        _still.Zoom = Vector2.One * zoom;
        _still.Position = (size * (Vector2.One / 2 + place / 100)).Clamp(half, (end - half).Max(half));
        _still.ForceUpdateScroll();
    }

    // ---- Kameran ----

    private void Aim(Gard farm, double delta)
    {
        var (place, zoom) = At(_clock);
        var origin = _origin;
        if (_args.ContainsKey("folja") && Followed(farm) is { } at)
        {
            // Den mjuka handen: kameran hinner nästan ikapp men stannar inte vid varje steg. Lika mjuk vid sex bilder i sekunden som vid trettio.
            _follow = _follow is { } was ? was.Lerp(at, _lead > 0 ? 1 : 1 - Mathf.Pow(0.88f, (float)delta * 30)) : at;
            origin = _follow.Value;
        }
        var map = farm.Match.State.Map;
        var half = GetViewport().GetVisibleRect().Size / 2 / zoom / WorldView.Tile;
        var middle = origin + place;
        // Aldrig utanför kartan, om inte hela kartan får plats. Där marken är hög når den högre upp i bilden.
        middle = new Vector2(Inside(middle.X, half.X, map.Width), Inside(middle.Y, half.Y, map.Height));
        farm.Camera.Zoom = Vector2.One * zoom;
        farm.Camera.Position = middle * WorldView.Tile;
        farm.Camera.ForceUpdateScroll();
    }

    private static float Inside(float at, float half, float size) => 2 * half >= size ? size / 2 : Mathf.Clamp(at, half, size - half);

    private Vector2? Followed(Gard farm)
    {
        // Där den syns, också i en backe: den som går runt huset går upp och ner.
        if (_motif is { Pet: { } cat }) return farm.World.Mascots.All.FirstOrDefault(m => m.IsCat == cat) is { } pet ? Lay.Point(pet.Position) / WorldView.Tile : null;
        return farm.Match.State.People.FirstOrDefault(p => p.Id == _followed) is { } person && farm.World.PositionOf(person) is { } at ? Lay.Point(at) / WorldView.Tile : null;
    }

    /// <summary>Platsen och zoomen vid en sekund: en mjuk kurva genom punkterna.</summary>
    private (Vector2 Place, float Zoom) At(double t)
    {
        if (t <= _path[0].At || _path.Count == 1) return (_path[0].Place, _path[0].Zoom);
        if (t >= _path[^1].At)
        {
            // En jämn bana håller farten också medan nästa klipp tonas in.
            float over = _steady ? (float)(t - _path[^1].At) : 0;
            return (_path[^1].Place + over * new Vector2(Speed(_path.Count - 1, k => k.Place.X), Speed(_path.Count - 1, k => k.Place.Y)),
                _path[^1].Zoom * Mathf.Exp(over * Speed(_path.Count - 1, k => Mathf.Log(k.Zoom))));
        }
        int i = _path.FindLastIndex(k => k.At <= t);
        var (a, b) = (_path[i], _path[i + 1]);
        float span = (float)(b.At - a.At), s = (float)(t - a.At) / span;
        float x = Curve(k => k.Place.X), y = Curve(k => k.Place.Y);
        // Zoomen på logaritmisk skala, annars ser den ut att rusa på slutet.
        return (new Vector2(x, y), Mathf.Exp(Curve(k => Mathf.Log(k.Zoom))));

        float Curve(Func<Key, float> of)
        {
            float from = Speed(i, of) * span, to = Speed(i + 1, of) * span, s2 = s * s, s3 = s2 * s;
            return (2 * s3 - 3 * s2 + 1) * of(a) + (s3 - 2 * s2 + s) * from + (3 * s2 - 2 * s3) * of(b) + (s3 - s2) * to;
        }
    }

    /// <summary>Farten genom en punkt: rakt mellan grannarna, och stilla i ändarna om banan inte är jämn.</summary>
    private float Speed(int i, Func<Key, float> of)
    {
        bool end = i == 0 || i == _path.Count - 1;
        if (end && !_steady) return 0;
        var (a, b) = (_path[Math.Max(i - 1, 0)], _path[Math.Min(i + 1, _path.Count - 1)]);
        return (of(b) - of(a)) / (float)(b.At - a.At);
    }

    // ---- Klockan ----

    /// <summary>
    /// Matchen spolas utan att vyn ser på, och sedan ritas allt om. Annars kommer allt damm, alla fallande träd och alla
    /// ljud från flera minuter i samma bildruta.
    /// </summary>
    private void Jump(Gard farm, string to)
    {
        if (farm.Match is not LocalMatch match) return;
        var world = farm.World;
        farm.RemoveChild(world);
        if (to[0] == '+')
        {
            int goal = Houses(match.State, 0) + int.Parse(to[1..]);
            for (int i = 0; i < Motiv.LongestWait && Houses(match.State, 0) < goal; i++) match.Step();
        }
        else match.FastForward(Math.Max(0, (int)(Number(to) * 600) - match.State.TickCount));
        farm.AddChild(world);
        farm.MoveChild(world, 0);
        farm.Replace(match);
        if (_bare) Undress(farm);
        GD.Print(string.Create(CultureInfo.InvariantCulture, $"Filmning: sekund {_clock:F2} är minut {match.State.TickCount / 600.0:F1}, {Houses(match.State, 0)} hus"));
    }

    public static int Houses(GameState state, int side) => state.Buildings.Count(b => b.Owner == side && b.Stage == BuildingStage.Done && !b.Demolished && !b.Def.IsWall);
}

/// <summary>Det en tagning handlar om. Se Filmning.</summary>
public sealed record Motiv(string Kind, string Id, int Least, int Side, int Dwell, string Good = "")
{
    /// <summary>Så länge letar matchen, i tick: två timmar.</summary>
    public const int LongestWait = 2 * 60 * 600;

    private const int LongEnough = 60;

    /// <summary>Är motivet katten (true) eller hunden (false)? De finns bara i vyn.</summary>
    public bool? Pet => Kind switch { "sixten" => true, "major" => false, _ => null };

    public static Motiv? From(Dictionary<string, string> args)
    {
        if (!args.TryGetValue("motiv", out var text)) return null;
        var parts = text.Split(':');
        return new Motiv(parts[0], parts.Length > 1 ? parts[1] : "", parts.Length > 2 ? int.Parse(parts[2]) : 1,
            int.Parse(args.GetValueOrDefault("sida", "0")), (int)(float.Parse(args.GetValueOrDefault("drojsmal", "0"), CultureInfo.InvariantCulture) * GameState.TicksPerSecond), parts.Length > 3 ? parts[3] : "");
    }

    /// <summary>Spolar matchen tills motivet finns, och drojsmal sekunder till. Görs innan gården ritas.</summary>
    public void Await(LocalMatch match)
    {
        for (int i = 0; i < LongestWait && Pet is null && Find(match.State, match.Data).Count < Math.Max(1, Kind is "hus" or "bord" or "arbete" ? 1 : Least); i++) match.Step();
        for (int i = 0; i < Dwell; i++) match.Step();
    }

    public List<(Vector2 At, int Person)> Find(Gard farm) =>
        Pet is { } cat ? farm.World.Mascots.All.Where(m => m.IsCat == cat).Select(m => (m.Position / WorldView.Tile, -1)).ToList() : Find(farm.Match.State, farm.Match.Data);

    private List<(Vector2 At, int Person)> Find(GameState s, GameData data)
    {
        IEnumerable<(Vector2, int)> People(Func<Person, bool> which) => s.People.Where(p => !p.Inside && which(p)).Select(p => (Middle(p.Tile), p.Id));
        IEnumerable<(Vector2, int)> Houses(Func<Building, bool> which) => s.Buildings.Where(b => b.Owner == Side && !b.Demolished && which(b))
            .Select(b => (new Vector2(b.Origin.X + b.Def.Width / 2f, b.Origin.Y + b.Def.Height / 2f), -1));
        int Ready(Building b) => Enumerable.Range(0, data.Goods.Count).Where(g => data.Goods[g].Id == Good).Sum(b.OutputCount);
        var home = Houses(_ => true).Take(1);
        return (Kind switch
        {
            "hus" when Id == "" => Filmning.Houses(s, Side) >= Least ? home : Array.Empty<(Vector2, int)>(),
            "hus" => Houses(b => b.Def.Id == Id && b.Stage == BuildingStage.Done).Skip(Least - 1).Take(1),
            "arbete" => Houses(b => b.Def.Id == Id && b.CurrentRecipe >= 0 && b.CycleTicksLeft > LongEnough && (Good == "" || Ready(b) >= Least)).Take(1),
            "bygge" => Houses(b => (Id == "" || b.Def.Id == Id) && b.Stage != BuildingStage.Done && b.WorkDone > 0).Take(1),
            "tomt" => Houses(b => b.Def.Id == Id && b.Stage == BuildingStage.Construction).Take(1),
            "bord" => Houses(b => b.Def.Id == Id && s.SeatsTaken(b) >= Least).Take(1),
            "strid" => People(p => p.CombatTicks > 0 && p.Unit >= 0),
            "enhet" => People(p => p.Owner == Side && p.Unit >= 0 && data.Units[p.Unit].Id == Id),
            "yrke" => People(p => p.Owner == Side && p.Profession == Id),
            "bar" => People(p => p.Owner == Side && p.Role == PersonRole.Carrier && p.Carrying >= 0 && (Id == "" || data.Goods[p.Carrying].Id == Id)),
            "snaret" => s.Map.AllTiles().Where(p => s.Map.TerrainAt(p) == Terrain.RaspberryThicket).Select(Middle).OrderBy(p => p.DistanceSquaredTo(home.First().Item1)).Take(1).Select(p => (p, -1)),
            "stugan" => home,
            "rutan" => new[] { (new Vector2(Id.Split(',')[0].ToFloat(), Id.Split(',')[1].ToFloat()), -1) },
            _ => throw new ArgumentException($"Okänt motiv: {Kind}"),
        }).ToList();
    }

    private static Vector2 Middle(TilePoint p) => new(p.X + 0.5f, p.Y + 0.5f);

    /// <summary>Mitten av den tätaste klungan, och den som står närmast mitten av den.</summary>
    public static (Vector2 At, int Person) Densest(List<(Vector2 At, int Person)> found)
    {
        const float near = 5;
        var crowd = found.Select(a => found.Where(b => a.At.DistanceTo(b.At) < near).ToList()).MaxBy(c => c.Count)!;
        var middle = crowd.Aggregate(Vector2.Zero, (sum, x) => sum + x.At) / crowd.Count;
        return (middle, crowd.MinBy(x => x.At.DistanceTo(middle)).Person);
    }
}
