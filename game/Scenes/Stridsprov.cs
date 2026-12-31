using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using Godot;
using Hallonkriget.Game.Net;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;
using SimReplay = Hallonkriget.Sim.Replay.Replay;

namespace Hallonkriget.Game;

/// <summary>
/// Provscen för striden i vyn: små uppställda slag på en röjd äng mitt på grannarna, utan gränssnitt.
/// Tillståndet ställs upp med reflektion, förbi spelets regler, och spelas sedan av den vanliga simuleringen.
///
///     godot --path game res://Scenes/Stridsprov.tscn -- --visa=rafsor|lodrat|blandad|katapult|kaffe|hus|inbrott|klockan|fallor|traktor|hund|hund_runt|marsch|vila|klunga|storma|matt, armeer|moter|tjugo|nya (Armeprov.cs), nya_runt|nya_ring|nya_lodrat (Stridsprov.Runt.cs), riktningar_slinga|riktningar_kolonn (Stridsprov.Riktningar.cs), hjul_cyklar|... (Stridsprov.Hjul.cs), strid_cyklar|... (Stridsprov.Strid.cs) vaxt_snaret|vaxt_ga|vaxt_saden|vaxt_graset|vaxt_ovrigt (Stridsprov.Vaxt.cs), film_monstring|... (Stridsprov.Film.cs), platser|platser_hissar|... (Stridsprov.Platser.cs) och tar_emot|tar_emot_sida|tar_emot_hall|tar_emot_ensamma (Stridsprov.Falld.cs)
///
/// --tick=120 spolar innan första bilden, --skarmbild=fil.png tar en bild och --filma=60 en bild var tredje
/// bildruta (kör Godot med --fixed-fps 30). --vanta=5 bildrutor före bilden, --glest ritar bara det som blir en bild, --zoom=1, --folj=traktorn följer den enheten (striden: där flest slåss), --flytta=x,y rutor från
/// scenens mitt, --humor=55 procent humör från början, --valj=0 markerar en grupp, --matt=5 mäter bilder per sekund, --lista skriver ut soldaterna,
/// --sikt=ser är regeln Bara det man ser, från Torpets håll,
/// --smasaker skriver ut varje småsak den som väntar gör, med ticket och var i fönstret (Fidgets).
/// </summary>
public partial class Stridsprov : Node2D
{
    private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private const int North = 0, East = 2, South = 4, West = 6;
    private static TilePoint Middle { get; set; } = new(40, 24);

    private LocalMatch _match = null!;
    private Camera2D _camera = null!;
    private string? _screenshot;
    private int _wait = 5, _film, _filmed, _counter, _frames, _slow;
    private double _measure, _measured, _worst;
    private WorldView? _ridden, _bouncing, _world;
    private string? _followed;
    private int _rideTo;

    private GameState State => _match.State;
    private GameData Data => _match.Data;

    public override void _Ready()
    {
        var args = new Dictionary<string, string>();
        foreach (var arg in OS.GetCmdlineUserArgs())
        {
            var a = arg.TrimStart('-').Split('=', 2);
            args[a[0]] = a.Length > 1 ? a[1] : "";
        }
        Daylight.Read(args);
        string scene = args.GetValueOrDefault("visa", "rafsor");
        // Arméerna behöver mer plats än de små slagen, och ingen gränsmur tvärs igenom.
        if (IsArmyScene(scene)) Middle = new(31, 24);
        if (args.TryGetValue("sekunder", out var playFor)) _playFor = Number(playFor);
        if (args.TryGetValue("slag", out var beat)) _beat = Number(beat);
        StagePlaces(scene);
        _match = Empty(ShowsPlanned(scene) || scene == "platser_egenskap", args.TryGetValue("fro", out var seed) ? ulong.Parse(seed) : 1, args.GetValueOrDefault("sikt") == "ser");
        if (scene.StartsWith("riktningar")) Middle = Flattest();
        if (args.GetValueOrDefault("visa") == "matt") Uppvisning.Fill(_match, "klara");
        // Filmens scener röjer själva, var och en på sitt ställe (Stridsprov.Film.cs)
        if (!scene.StartsWith("film_") && scene != "platser_betalar") Clear(args.GetValueOrDefault("visa") == "matt" ? 9 : 14, 9);
        if (!Armies(scene)) switch (scene)
        {
            case "lodrat": Rakes(true); break;
            case "blandad": Mixed(); break;
            case "katapult": Catapult(); break;
            case "kaffe": Coffee(); break;
            case "hus": Capture(); break;
            case "inbrott": Capture(taker: 1); break;
            case "klockan": LastMinute(); break;
            case "fallor": Traps(); break;
            case "marsch": March(); break;
            case "traktor": Tractor(); break;
            case "hund": Dog(); break;
            case "hund_runt": DogAround(); break;
            case "matt": Crowd(); break;
            case "vila": Waiting(); break;
            case "klunga": Cluster(); break;
            case "storma": Storm(); break;
            case var around when Around(around): break;
            case var ways when Directions(ways): break;
            case var trailer when FilmScene(trailer): break;
            case var growth when GrowthScene(growth): break;
            case var wheels when WheelScene(wheels): break;
            case var fight when FightScene(fight): break;
            case var tricks when FlourishScene(tricks, args): break;
            case var noticed when NoticeScene(noticed): break;
            case var places when PlaceScene(places, args): break;
            case var forks when ForkScene(forks, args): break;
            default: Rakes(); break;
        }
        // --humor=55: alla börjar med så många procent, så att man hinner se någon ge upp i ett kort klipp.
        if (args.TryGetValue("humor", out var mood))
            foreach (var p in State.People.Where(p => p.Unit >= 0)) Set(p, nameof(Person.Mood), State.MaxMood(p) * int.Parse(mood) / 100 + p.Id % 5);
        for (int left = int.Parse(args.GetValueOrDefault("tick", "0")); left > 0; left--)
        {
            _match.FastForward(1);
            OrderRounds();
        }
        if (args.ContainsKey("film"))
        {
            // Med gården runt slaget hörs det också, och kameran är filmens (Filmning.cs).
            AddChild(new Gard { Name = "Gard", Loaded = _match, Args = args });
            AddChild(new Regi(args) { Name = "Regi" });
            _onlyOrders = true;
            return;
        }

        var world = new WorldView();
        AddChild(world);
        world.Attach(_match);
        _world = world;
        if (scene.StartsWith("riktningar")) SetOut(scene, world, args);
        _followed = args.GetValueOrDefault("folj");
        if (args.TryGetValue("jamnhet", out var ride)) (_ridden, _rideTo) = (world, (int)(Number(ride) * 30));
        if (args.TryGetValue("studs", out var bounce)) (_bouncing, _bounceTo) = (world, (int)(Number(bounce) * 30));
        Audio.GameAudio.Staged = _match;
        if (args.TryGetValue("valj", out var chosen)) world.SelectedGroup = int.Parse(chosen);
        if (args.ContainsKey("lista"))
            foreach (var p in State.People.Where(p => p.Unit >= 0))
                GD.Print($"{p.Id} ägare {p.Owner} {Data.Units[p.Unit].Id} grupp {p.Group} ruta {p.Tile.X},{p.Tile.Y} humör {p.Mood} fiende {p.Foe} hus {p.FoeBuilding} slag {p.StrikeTimer}");

        float zoom = Number(args.GetValueOrDefault("zoom", "1"));
        var shift = args.GetValueOrDefault("flytta", "0,0").Split(',').Select(Number).ToArray();
        AddChild(_camera = new Camera2D { Zoom = new Vector2(zoom, zoom), Position = WorldView.TileCenter(Middle) + new Vector2(shift[0], shift[1]) * WorldView.Tile });
        // Provet med riktningarna ska stå mitt i bild, hur högt ängen än ligger
        if (scene.StartsWith("riktningar") || scene.StartsWith("konster") || scene.StartsWith("marker") || scene.StartsWith("tar_emot") || scene.StartsWith("beredda") || _staged is not null) _camera.Position = Lay.Point(WorldView.TileCenter(Middle)) + new Vector2(shift[0], shift[1] - 0.25f) * WorldView.Tile;
        if (args.ContainsKey("smasaker"))
            Fidgets.Watch = (doll, motion, at) =>
            {
                var seen = (Lay.Point(at) - _camera.Position) * zoom + new Vector2(640, 360);
                if (new Rect2(0, 0, 1280, 720).HasPoint(seen)) GD.Print($"småsak {State.TickCount} {doll.Figure.Name} {motion} {seen.X:F0},{seen.Y:F0} {(doll.Mirrored ? "vänster" : "höger")} {doll.View}");
            };
        CountFlourishes(args, zoom);
        AddPaper();
        AddSign();
        if (args.ContainsKey("akning")) PlanRide();
        if (args.TryGetValue("skarmbild", out var shot)) _screenshot = shot;
        _sparse = args.ContainsKey("glest");
        if (args.TryGetValue("filma", out var film)) _film = int.Parse(film);
        if (args.TryGetValue("vanta", out var wait)) _wait = int.Parse(wait);
        if (args.TryGetValue("matt", out var seconds))
        {
            _measure = Number(seconds);
            DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        }
    }

    // ---- Scenerna ----

    /// <summary>Två räfsbrigader om femton som går mot varandra, från var sin sida eller uppifrån och nerifrån.</summary>
    private void Rakes(bool upright = false)
    {
        var a = Squad(0, "rafsbrigaden", 15, upright ? At(0, -4) : At(-4, 0), upright ? South : East, 5);
        var b = Squad(1, "rafsbrigaden", 15, upright ? At(0, 4) : At(4, 0), upright ? North : West, 5);
        Attack(a, b);
        Attack(b, a);
        // Två veteraner med korken på snöret
        foreach (var g in new[] { a, b }) Set(State.People.First(p => p.Id == g.Members[2]), nameof(Person.Medal), true);
    }

    /// <summary>Högafflar, slangbellor och höns mot en gård med vedtrave, hundkoja, gardister, gäss och gubben.</summary>
    private void Mixed()
    {
        House(1, "vedtraven", At(4, -2), staffed: true);
        House(1, "boden", At(7, -4));
        House(1, "snickarboden", At(6, 0), staffed: true);
        foreach (int y in new[] { -4, -3 }) House(1, "gardsgard", At(5, y));
        House(1, "hundkojan", At(3, 1));
        var forks = Squad(0, "hogaffelgardet", 9, At(-3, -1), East, 5);
        var slings = Squad(0, "slangbellepojkarna", 8, At(-6, 0), East, 6);
        var hens = Squad(0, "honschocktruppen", 10, At(-3, 3), East, 5);
        var guard = Squad(1, "hogaffelgardet", 8, At(3, 0), West, 5);
        var geese = Squad(1, "gasskvadronen", 5, At(4, 3), West, 5);
        Squad(1, "gubben", 1, At(5, -1), West, 1);
        Attack(forks, guard);
        Attack(slings, guard);
        Attack(hens, geese);
        Attack(guard, forks);
        Attack(geese, hens);
    }

    /// <summary>Katapulten slår sönder en gärdsgård, med en räfsbrigad som väntar på att få gå igenom.</summary>
    private void Catapult()
    {
        // Simuleringen skjuter på den mur som byggdes först av dem inom håll, så de i mitten byggs först
        foreach (int y in new[] { 0, -1, 1, -2, 2, -3, 3, -4, 4 }) House(1, y < 1 ? "gardsgard" : "staket", At(3, y));
        Squad(0, "vedkatapulten", 1, At(-3, 0), East, 1);
        Squad(0, "rafsbrigaden", 9, At(-2, 2), East, 3);
        Squad(1, "hogaffelgardet", 6, At(8, 0), West, 6);
    }

    /// <summary>Traktorn och suggorna går på Torpets staket.</summary>
    private void Tractor()
    {
        // Tvärs över hela kartan, annars går de runt
        foreach (int y in Enumerable.Range(-Middle.Y, State.Map.Height).OrderBy(y => Math.Abs(y - 1))) House(0, "staket", At(-1, y));
        Squad(1, "traktorn", 1, At(0, -1), West, 1);
        var pigs = Squad(1, "flaskkavalleriet", 3, At(1, 1), West, 3);
        // Utom synhåll: en fiende de ser men inte når får dem att stå still i stället för att slå på staketet
        var rakes = Squad(0, "rafsbrigaden", 8, At(-10, 1), East, 4);
        Attack(pigs, rakes);
    }

    /// <summary>Kafferasten: två grupper med en kaffedräng som bara har fyra koppar.</summary>
    private void Coffee()
    {
        Squad(0, "rafsbrigaden", 8, At(1, 0), East, 4);
        Squad(0, "slangbellepojkarna", 4, At(-2, 1), East, 4);
        var server = Squad(0, "kaffedrangen", 1, At(-1, -2), East, 1);
        Set(State.People.First(q => q.Id == server.Members[0]), nameof(Person.TrayCoffee), 4);
        // Strax före rasten
        Set(State, nameof(GameState.TickCount), Data.Combat.BreakEveryTicks - 20);
    }

    /// <summary>taker är gården som tar husen: 0 vi, 1 grannen (inbrott).</summary>
    private void Capture(byte taker = 0)
    {
        byte owner = (byte)(1 - taker);
        var bakery = House(owner, "bagarstugan", At(-3, -3), staffed: true);
        var store = House(owner, "boden", At(1, -3));
        var a = Squad(taker, "rafsbrigaden", 8, At(-2, 2), North, 4);
        var b = Squad(taker, "hogaffelgardet", 4, At(2, 2), North, 4);
        Call(State, "AttackBuilding", taker, a.Id, bakery.Id);
        Call(State, "AttackBuilding", taker, b.Id, store.Id);
    }

    /// <summary>Fyra räfsor vid hallonsnåret, och sex sekunder innan den sista minuten på klockan börjar.</summary>
    private void LastMinute()
    {
        Squad(0, "rafsbrigaden", 4, At(4, -2), South, 4);
        Set(State.Players[0], nameof(Player.ThicketTicks), Data.Thicket!.HoldTicks - 66 * GameState.TicksPerSecond);
    }

    private void Traps()
    {
        foreach (var (x, y) in new[] { (0, 0), (1, -1), (0, 2) })
        {
            Call(State, "PlanTrap", (byte)0, At(x, y));
            Set(State.Traps[^1], nameof(Trap.Armed), true);
        }
        var g = Squad(1, "rafsbrigaden", 6, At(3, 0), West, 6);
        Call(State, "MoveGroup", (byte)1, g.Id, At(-3, 0));
        Squad(0, "slangbellepojkarna", 6, At(-6, 0), East, 6);
    }

    /// <summary>Hunden och vedtraven mot en räfsbrigad som kommer för nära.</summary>
    private void Dog()
    {
        House(1, "hundkojan", At(1, 0));
        House(1, "vedtraven", At(2, -2), staffed: true);
        var g = Squad(0, "rafsbrigaden", 6, At(-4, 0), East, 3);
        Call(State, "MoveGroup", (byte)0, g.Id, At(-1, 0));
        Squad(0, "slangbellepojkarna", 4, At(-4, 2), East, 4);
    }

    /// <summary>Hunden ensam: en i taget kommer för nära, från vart sitt håll, så att den rusar uppåt, nedåt och åt sidorna.</summary>
    private void DogAround()
    {
        House(1, "hundkojan", At(0, 0));
        (int X, int Y, int From)[] way = { (0, 1, South), (0, -1, North), (1, 0, East), (-1, 0, West) };
        for (int i = 0; i < way.Length; i++)
        {
            var (x, y, from) = way[i];
            var g = Squad(0, "hogaffelgardet", 1, At(x * (4 + i * 3), y * (4 + i * 3)), (from + 4) % 8, 1);
            Call(State, "MoveGroup", (byte)0, g.Id, At(x * 2, y * 2));
        }
    }

    /// <summary>Kavalleriet och en räfsbrigad stormar ett led räfsor. Längre ner springer några rakt på ett garde som väntar.</summary>
    private void Storm()
    {
        var line = Squad(0, "rafsbrigaden", 10, At(-2, -1), East, 5);
        var guard = Squad(0, "hogaffelgardet", 3, At(-2, 3), East, 3);
        var pigs = Squad(1, "flaskkavalleriet", 5, At(6, -1), West, 5);
        var rash = Squad(1, "rafsbrigaden", 3, At(6, 3), West, 3);
        // De väntar in dem.
        foreach (var g in new[] { line, guard }) Set(g, nameof(Group.StillUntil), 75);
        foreach (var (g, target) in new[] { (pigs, line), (rash, guard) })
        {
            Attack(g, target);
            _storms.Add(g);
        }
    }

    private readonly List<Group> _storms = new();
    private bool _onlyOrders;

    /// <summary>De som ska storma gör det när fienden är fem rutor bort.</summary>
    private void OrderStorms()
    {
        foreach (var g in _storms)
            if (State.CanStorm(g.Owner, g.Id) && State.People.Any(p => p.Group == g.Id && State.People.Any(q => q.Owner != p.Owner && Math.Abs(q.Tile.X - p.Tile.X) <= 5 && Math.Abs(q.Tile.Y - p.Tile.Y) <= 2)))
                Call(State, "StormGroup", g.Owner, g.Id);
    }

    /// <summary>Folk som väntar: två högar arbetslösa, en hungrig, en sur, arbetare utan varor och en grupp i givakt.</summary>
    private void Waiting()
    {
        House(0, "boden", At(-4, -2));
        foreach (var (id, x, y) in new[] { ("sagboden", -1, -2), ("bagarstugan", 2, -2) })
        {
            var house = House(0, id, At(x, y), staffed: true);
            for (int g = 0; g < Data.Goods.Count; g++) while (house.TakeInput(g)) { }
        }
        void Stand(byte owner, PersonRole role, int x, int y, int mood = 90) => Set((Person)Call(State, "SpawnPerson", owner, role, At(x, y))!, nameof(Person.Mood), mood);
        foreach (int i in Enumerable.Range(0, 6)) Stand(0, PersonRole.Carrier, -4 + i % 3, 0 + i / 3);
        foreach (int i in Enumerable.Range(0, 6)) Stand(1, i % 3 == 0 ? PersonRole.Laborer : PersonRole.Carrier, 1 + i % 3, 0 + i / 3);
        Stand(0, PersonRole.Carrier, -5, 1, 32);
        Stand(1, PersonRole.Carrier, 4, 1, 14);
        Squad(0, "rafsbrigaden", 8, At(-2, 3), East, 4);
        Squad(0, "hogaffelgardet", 4, At(2, 3), South, 4);
    }

    /// <summary>Tätt med folk, som utanför stugan när matchen börjar: tio från Torpet och tio från Storgården på var sin ruta, och en grupp från varje gård.</summary>
    private void Cluster()
    {
        foreach (int i in Enumerable.Range(0, 20))
            Set((Person)Call(State, "SpawnPerson", (byte)(i / 10), i % 5 == 4 ? PersonRole.Laborer : PersonRole.Carrier, At(i < 10 ? -3 : 2, -1))!, nameof(Person.Mood), 90);
        Squad(0, "rafsbrigaden", 6, At(-4, 2), East, 3);
        Squad(1, "hogaffelgardet", 6, At(4, 2), South, 3);
    }

    private void March()
    {
        var a = Squad(0, "rafsbrigaden", 12, At(-6, -4), East, 4);
        var b = Squad(0, "slangbellepojkarna", 10, At(-6, 3), East, 5);
        var c = Squad(1, "hogaffelgardet", 12, At(9, -4), South, 6);
        var d = Squad(1, "gasskvadronen", 10, At(9, 3), West, 5);
        Call(State, "MoveGroup", (byte)0, a.Id, At(1, -3));
        Call(State, "MoveGroup", (byte)0, b.Id, At(-2, 5));
        _ = (c, d);
    }

    /// <summary>Två arméer om 40 mitt på en fullbyggd karta, för mätningen.</summary>
    private void Crowd()
    {
        var a = Squad(0, "rafsbrigaden", 20, At(-3, -3), East, 8);
        var b = Squad(0, "hogaffelgardet", 12, At(-3, 4), East, 6);
        var c = Squad(0, "slangbellepojkarna", 8, At(-7, 0), East, 8);
        var d = Squad(1, "rafsbrigaden", 20, At(3, -3), West, 8);
        var e = Squad(1, "hogaffelgardet", 12, At(3, 4), West, 6);
        var f = Squad(1, "slangbellepojkarna", 8, At(7, 0), West, 8);
        Attack(a, d);
        Attack(d, a);
        Attack(b, e);
        Attack(e, b);
        Attack(c, d);
        Attack(f, a);
    }

    /// <summary>--folj=striden: kameran glider dit där flest slåss tätt ihop.</summary>
    private void FollowFight(float delta)
    {
        var fighting = State.People.Where(p => p.Unit >= 0 && p.Foe >= 0 && p.CombatTicks > 0).Select(p => WorldView.TileCenter(p.Tile)).ToList();
        if (fighting.Count == 0) return;
        var clusters = fighting.Select(at => fighting.Where(o => o.DistanceTo(at) < WorldView.Tile * 2.2f).ToList());
        var most = clusters.MaxBy(c => c.Count)!;
        var middle = Lay.Point(most.Aggregate(Vector2.Zero, (a, b) => a + b) / most.Count) - new Vector2(0, WorldView.Tile * 0.25f);
        _camera.Position = _camera.Position.Lerp(middle, 1 - Mathf.Exp(-delta * 0.8f));
    }

    // ---- Uppställningen ----

    private static TilePoint At(int dx, int dy) => new(Middle.X + dx, Middle.Y + dy);

    /// <summary>En match utan datorspelare. En sparfil är det enda sättet att få en sådan.</summary>
    private static LocalMatch Empty(bool everything, ulong seed = 1, bool seen = false)
    {
        var data = GameFiles.LoadData(everything);
        var map = GameFiles.LoadMap("grannarna");
        if (_staged is not null) map = map with { Places = _staged };
        var setup = MatchSetup.OnMap(seed, map, data, new PlayerSetup(Faction.Torpet, false), new PlayerSetup(Faction.Storgarden, false)) with { Places = _staged is null ? PlaceRule.None : PlaceRule.Places, Sight = seen ? SightRule.Seen : SightRule.All };
        var path = Path.Combine(OS.GetUserDataDir(), $"stridsprov_{OS.GetProcessId()}.sparat");
        File.WriteAllBytes(path, (_staged is null && !seen ? new SimReplay(seed, map, setup.Players, data.Fingerprint) : SimReplay.For(setup)).ToBytes());
        var match = LocalMatch.Load(path, data);
        File.Delete(path);
        return match;
    }

    private void Clear(int halfWidth, int halfHeight)
    {
        for (int y = -halfHeight; y <= halfHeight; y++)
        for (int x = -halfWidth; x <= halfWidth; x++)
            if (State.Map.OccupantAt(At(x, y)) == 0) State.Map.SetTerrain(At(x, y), Terrain.Clearing);
    }

    private Group Squad(byte owner, string unit, int count, TilePoint anchor, int facing, int columns)
    {
        var def = Data.Units.First(u => u.Id == unit);
        var group = (Group)Call(State, "NewGroup", owner, def.Index, anchor, facing)!;
        Set(group, nameof(Group.Columns), columns);
        // Platserna räknas på hela gruppen, så medlemmarna läggs till först och ställs ut sedan.
        for (int i = 0; i < count; i++) group.Members.Add(-1);
        var tiles = Enumerable.Range(0, count).Select(group.SlotTile).ToList();
        for (int i = 0; i < count; i++)
        {
            var p = (Person)Call(State, "SpawnSoldier", owner, def, tiles[i])!;
            group.Members[i] = p.Id;
            Set(p, nameof(Person.Group), group.Id);
        }
        return group;
    }

    private void Attack(Group who, Group target) => Call(State, "AttackGroup", who.Owner, who.Id, target.Id);

    private Building House(byte owner, string id, TilePoint at, bool staffed = false)
    {
        var def = Data.Building(id);
        Call(State, "AddBuilding", owner, def, at);
        var b = State.Buildings[^1];
        Call(b, "CompleteAtOnce", (object)Array.Empty<GoodAmount>());
        Call(State, "LevelAtOnce", b);
        Furnish(b, staffed);
        return b;
    }

    /// <summary>Allt huset behöver ligger framme, och någon står redan vid arbetet.</summary>
    private void Furnish(Building b, bool staffed = true)
    {
        var def = b.Def;
        for (int g = 0; g < Data.Goods.Count && !def.IsStorage; g++)
            for (int i = 0; i < Building.StockLimit; i++) b.PutInput(g);
        if (!staffed || def.Worker is not { } worker) return;
        Call(State, "SpawnProfession", b.Owner, Data.Professions[Data.ProfessionIndex(worker)], b.Entrance);
        var person = State.People[^1];
        Set(person, nameof(Person.Inside), true);
        Set(person, nameof(Person.Job), PersonJob.AtWork);
        Set(person, nameof(Person.Target), b.Id);
        (b.WorkerId, b.HasWorker) = (person.Id, true);
    }

    private static void Set(object target, string property, object value) => target.GetType().GetProperty(property, Any)!.SetValue(target, value);

    private static object? Call(object target, string method, params object[] args) =>
        target.GetType().GetMethods(Any).First(m => m.Name == method && m.GetParameters().Length >= args.Length
            && m.GetParameters().Skip(args.Length).All(p => p.IsOptional)).Invoke(target,
            args.Concat(target.GetType().GetMethods(Any).First(m => m.Name == method && m.GetParameters().Length >= args.Length
                && m.GetParameters().Skip(args.Length).All(p => p.IsOptional)).GetParameters().Skip(args.Length).Select(p => p.DefaultValue!)).ToArray());

    private static float Number(string s) => float.Parse(s, CultureInfo.InvariantCulture);

    private void AddPaper()
    {
        var layer = new CanvasLayer { Layer = 10 };
        AddChild(layer);
        var material = new ShaderMaterial { Shader = Pictures.Shader("papper") };
        material.SetShaderParameter("paper_texture", Pictures.Get("res://art/ui/papper.png"));
        var rect = new ColorRect { Material = material, MouseFilter = Control.MouseFilterEnum.Ignore };
        rect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        layer.AddChild(rect);
    }

    // ---- Bilderna ----

    /// <summary>--glest: bara bildrutorna strax före en bild ritas, så att ett prov utan grafikkort går flera gånger så fort. Kräver --fixed-fps.</summary>
    private bool _sparse;

    public override void _Process(double delta)
    {
        Step(delta);
        if (_sparse) RenderingServer.RenderLoopEnabled = _wait <= 4 && (_film == 0 || _wait > 0 || _counter % 3 == 0);
    }

    private void Step(double delta)
    {
        if (_onlyOrders)
        {
            // Gården sköter matchen.
            OrderStorms();
            OrderRounds();
            OrderHome();
            GrowFarm();
            OrderTricks();
            return;
        }
        _match.Update(delta);
        Play(delta);
        OrderStorms();
        OrderRounds();
        OrderHome();
        if (_ridden is not null && Ridden(_ridden, _rideTo)) GetTree().Quit();
        if (_bouncing is not null && Bounced(_bouncing)) GetTree().Quit();
        if (Perform() || Counted()) GetTree().Quit();
        PlayNotices();
        PlayPlaces();
        PlayForks();
        OrderLaps();
        WalkOn((float)delta);
        // --folj=traktorn: kameran sitter på den första av den enheten
        if (_followed is not null && State.People.FirstOrDefault(p => p.Unit >= 0 && Data.Units[p.Unit].Id == _followed) is { } followed && _world!.ViewOf(followed.Id) is { } it)
            _camera.Position = Lay.Point(it.Position) - new Vector2(0, it.Tall * 0.4f);
        if (_followed == "striden") FollowFight((float)delta);
        if (--_wait > 0) return;
        if (_measure > 0)
        {
            _measured += delta;
            _worst = Math.Max(_worst, delta);
            _frames++;
            if (delta > 1 / 60.0) _slow++;
            if (_measured < _measure) return;
            GD.Print($"{_frames / _measured:F0} bilder/s i snitt, {_slow} av {_frames} över 16,7 ms, sämsta {_worst * 1000:F1} ms, "
                + $"{State.People.Count(p => p.Unit >= 0)} soldater kvar, {Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame)} ritanrop");
            GetTree().Quit();
            _measure = 0;
            return;
        }
        if (_screenshot is null) return;
        if (_film > 0)
        {
            if (_counter++ % 3 != 0) return;
            GetViewport().GetTexture().GetImage().SavePng(_screenshot.Replace(".png", $"_{_filmed++:D3}.png"));
            if (_filmed >= _film) GetTree().Quit();
            return;
        }
        GetViewport().GetTexture().GetImage().SavePng(_screenshot);
        GetTree().Quit();
    }
}
