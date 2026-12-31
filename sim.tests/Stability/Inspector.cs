using System.Reflection;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;
using Hallonkriget.Sim.Scouts;

namespace Hallonkriget.Sim.Tests.Stability;

/// <summary>
/// Det Watchdog inte ser. Check är sådant som ska gälla efter varje tick: det som inte står i kontrollsumman för att det
/// "följer av" annat ska verkligen följa av det (rök, dörrar, mål för soldater), kartan och husen ska säga samma sak,
/// ingen ska stå där ingen kan stå, och inget ska peka på något som inte finns. Linger anropas en gång i sekunden och
/// letar efter sådant som har hängt sig för gott: ett hus som tror att arbetaren är ute, en vara som blivit kvar i
/// händerna på någon, en hund som aldrig kommer hem till kojan.
/// </summary>
public sealed class Inspector
{
    private const int Second = GameState.TicksPerSecond, Minute = 60 * Second;

    private readonly GameState _s;
    private readonly HashSet<string> _said = new();
    private readonly Dictionary<string, int> _since = new();
    private readonly HashSet<string> _seen = new();

    public List<string> Found { get; } = new();

    public Inspector(GameState state) => _s = state;

    private static T Private<T>(object o, string field) =>
        (T)o.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(o)!;

    private static T? PrivateOrNull<T>(object o, string field) where T : class =>
        (T?)o.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(o);

    private void Say(string what, string key)
    {
        if (_said.Add(key)) Found.Add($"{_s.TickCount / Minute}:{_s.TickCount / Second % 60:00} {what}");
    }

    /// <summary>Säger till först när det har varit så i mer än ticks tick i sträck. Anropas med samma nyckel varje gång det gäller.</summary>
    private void SayIfItLasts(string what, string key, int ticks)
    {
        _seen.Add(key);
        if (!_since.TryGetValue(key, out int since)) _since[key] = since = _s.TickCount;
        if (_s.TickCount - since > ticks) Say(what, key);
    }

    private string Name(Building b) => $"{b.Def.Id} {b.Id} ({b.Entrance.X},{b.Entrance.Y}) hos {b.Owner}";
    private string Name(Person p) => $"{(p.Unit >= 0 ? _s.Data.Units[p.Unit].Id : p.Profession.Length > 0 ? p.Profession : p.Role)} {p.Id} hos {p.Owner} vid ({p.Tile.X},{p.Tile.Y})";

    // ---- Efter varje tick ----

    public void Check()
    {
        var s = _s;
        var map = s.Map;
        var people = s.People.ToDictionary(p => p.Id);

        // Det som följer av annat.
        if (PrivateOrNull<bool[]>(s, "_smoke") is { } smoke)
        {
            var smokers = new bool[map.TileCount];
            foreach (var p in s.People) if (p.Pause == PauseKind.Pipe) smokers[map.Index(p.Tile)] = true;
            for (int i = 0; i < smoke.Length; i++)
                if (smoke[i] != smokers[i]) Say($"rök på {map.PointOf(i)}: {smoke[i]}, men den som röker där: {smokers[i]}", $"rök{i}");
        }
        if (PrivateOrNull<bool[]>(s, "_doors") is { } doors)
        {
            var real = new bool[map.TileCount];
            foreach (var b in s.Buildings)
                if (!b.Def.IsWall && !b.Demolished) real[map.Index(b.Entrance)] = true;
            for (int i = 0; i < doors.Length; i++)
                if (doors[i] != real[i]) Say($"dörr på {map.PointOf(i)}: {doors[i]}, men husen säger {real[i]}", $"dörr{i}");
        }
        var targets = Private<List<Building>>(s, "_targets");
        if (!targets.SequenceEqual(s.Buildings.Where(b => b.Def.IsWall || b.Def.FixedUnit >= 0))) Say("listan med murar och vedtravar stämmer inte med husen", "mål");
        if (Private<List<int>>(s, "_leaving").Count > 0) Say("någon som skulle tas bort är kvar efter ticket", "lämnar");

        // Snåret och burkarna. En burk som katten bär hem flyttas från den ena gården till den andra, så summan är noll, och ingen
        // har färre burkar än inga. Den som håller snåret finns, och den som vann där hade tiden och burkarna.
        int jam = s.Data.GoodIndex("sylt"), moved = 0;
        foreach (var player in s.Players)
        {
            moved += player.JarsStolen;
            if (player.Produced[jam] + player.JarsStolen < 0) Say($"gård {player.Id} har kokat {player.Produced[jam]} burkar och blivit av med {-player.JarsStolen}", $"burkar{player.Id}");
            if (player.ThicketTicks < 0 || (s.Data.Thicket is { } rules && player.ThicketTicks > rules.HoldTicks)) Say($"gård {player.Id} har hållit snåret i {player.ThicketTicks} tick", $"klocka{player.Id}");
        }
        if (moved != 0) Say($"burkarna som katterna har flyttat går inte jämnt ut: {moved}", "stulna");
        if (s.ThicketHolder != GameMap.NoOwner && (s.ThicketHolder >= s.Players.Count || !s.HasThicketVictory)) Say($"snåret hålls av gård {s.ThicketHolder}", "hållare");
        if (s.WonAtThicket && (s.Winner < 0 || s.ThicketTicksLeft(s.Winner) > 0 || s.JarsMade(s.Winner) < s.Data.Thicket!.Jars)) Say($"gård {s.Winner} vann vid snåret utan tiden eller burkarna", "vann");

        // Kartan och husen.
        var stands = new int[map.TileCount];
        foreach (var b in s.Buildings)
        {
            if (b.Stage == BuildingStage.Ruined) continue;
            for (int y = b.Origin.Y; y < b.Origin.Y + b.Def.Height; y++)
            for (int x = b.Origin.X; x < b.Origin.X + b.Def.Width; x++)
                stands[map.Index(new TilePoint(x, y))] = b.Id + 1;
            foreach (var t in Building.FieldTiles(b.Def, b.Origin))
                if (map.TerrainAt(t) != Terrain.Field) Say($"åkerrutan {t} till {Name(b)} är {map.TerrainAt(t)}", $"åker{b.Id}/{t}");
        }
        for (int i = 0; i < stands.Length; i++)
        {
            var t = map.PointOf(i);
            if (map.OccupantAt(t) != stands[i]) Say($"på {t} står {map.OccupantAt(t) - 1} enligt kartan och {stands[i] - 1} enligt husen", $"står{i}");
            if (map.PathAt(t) != PathState.None && (map.OccupantAt(t) != 0 || !TerrainRules.IsBuildable(map.TerrainAt(t)))) Say($"stig under ett hus eller på {map.TerrainAt(t)} vid {t}", $"stig{i}");
            if (map.OwnerAt(t) != GameMap.NoOwner && map.OwnerAt(t) >= s.Players.Count) Say($"{t} ägs av spelare {map.OwnerAt(t)}", $"ägare{i}");
        }
        var planned = Private<List<(byte Owner, TilePoint Tile)>>(s, "_plannedPaths");
        var listed = new HashSet<TilePoint>();
        foreach (var (_, tile) in planned)
        {
            if (!listed.Add(tile)) Say($"stigen vid {tile} är planerad två gånger", $"två{tile}");
            if (map.PathAt(tile) != PathState.Planned) Say($"stigen vid {tile} står som planerad men är {map.PathAt(tile)}", $"plan{tile}");
        }
        foreach (var t in map.AllTiles())
            if (map.PathAt(t) == PathState.Planned && !listed.Contains(t)) Say($"en planerad stig vid {t} som ingen hantlangare får veta om", $"glömd{t}");
        foreach (var trap in s.Traps)
            if (!map.Inside(trap.Tile) || map.OccupantAt(trap.Tile) != 0) Say($"en råttfälla under ett hus vid {trap.Tile}", $"fälla{trap.Tile}");

        // Husen.
        var workers = new Dictionary<int, int>();
        foreach (var b in s.Buildings)
        {
            if (b.WorkerId >= 0 && !workers.TryAdd(b.WorkerId, b.Id)) Say($"{b.WorkerId} arbetar både i {Name(b)} och i hus {workers[b.WorkerId]}", $"dubbel{b.WorkerId}");
            if (b.HasWorker && (b.WorkerId < 0 || !people.TryGetValue(b.WorkerId, out var w) || w.Target != b.Id
                    || w.Job is not (PersonJob.AtWork or PersonJob.ToField or PersonJob.Gathering or PersonJob.FromField)))
                Say($"{Name(b)} säger att arbetaren {b.WorkerId} är på plats", $"plats{b.Id}");
            if (b.Training >= 0 && (b.TrainingQueue.Count == 0 || b.TrainingQueue[0].Index != b.Training)) Say($"{Name(b)} lär upp {b.Training} men kön börjar med något annat", $"kö{b.Id}");
            if (b.CurrentRecipe >= b.Def.Recipes.Length || b.SelectedRecipe >= b.Def.Recipes.Length) Say($"{Name(b)} har ett recept som inte finns", $"recept{b.Id}");
            if (b.Demolished)
            {
                for (int g = 0; g < s.Data.Goods.Count; g++)
                    if (b.InputCount(g) + b.OutputCount(g) != 0) Say($"det rivna {Name(b)} har {s.Data.Goods[g].Id}", $"rivet{b.Id}/{g}");
                if (b.WorkerId >= 0 || b.HasWorker || b.Orders.Count > 0 || b.TrainingQueue.Count > 0) Say($"det rivna {Name(b)} har arbetare eller kö", $"rivet{b.Id}");
            }
        }

        // Folket.
        foreach (var p in s.People)
        {
            if (!map.Inside(p.Tile)) continue;
            var move = p.Unit >= 0 && s.Data.Units[p.Unit].Vehicle ? MoveClass.Vehicle : MoveClass.Foot;
            if (!p.Inside && !TerrainRules.IsPassable(map.TerrainAt(p.Tile), move)) Say($"{Name(p)} står på {map.TerrainAt(p.Tile)}", $"terräng{p.Id}");
            if (p.Inside && p.Job is not (PersonJob.AtWork or PersonJob.InBarracks or PersonJob.Resting)) Say($"{Name(p)} är inne i ett hus med {p.Job}", $"inne{p.Id}");
            bool house = p.Job is PersonJob.AtWork or PersonJob.ToWorkplace or PersonJob.InBarracks or PersonJob.ToSite or PersonJob.Building or PersonJob.ToRepair or PersonJob.Repairing
                or PersonJob.ToEat or PersonJob.Eating or PersonJob.ToField or PersonJob.Gathering or PersonJob.FromField;
            if (house && (p.Target < 0 || p.Target >= s.Buildings.Count)) Say($"{Name(p)} har {p.Job} mot hus {p.Target}", $"mål{p.Id}");
            if (p.Job is PersonJob.ToPickup or PersonJob.ToDropoff && s.Deliveries.All(d => d.Id != p.Target)) Say($"{Name(p)} har {p.Job} utan leverans", $"lev{p.Id}");
            if (p.Job == PersonJob.ToDropoff && s.Deliveries.FirstOrDefault(d => d.Id == p.Target) is { } carried && (p.Carrying != carried.Good || p.CarryingCount != carried.Count))
                Say($"{Name(p)} bär {p.CarryingCount} av {p.Carrying} men leveransen är {carried.Count} av {carried.Good}", $"antal{p.Id}");
            if (p.CarryingCount < 0 || (p.CarryingCount > 0 && p.CarryingCount > p.Load)) Say($"{Name(p)} bär {p.CarryingCount} och orkar {p.Load}", $"last{p.Id}");
            if (p.PathIndex < 0 || (p.Path.Count > 0 && p.PathIndex >= p.Path.Count)) Say($"{Name(p)} är på steg {p.PathIndex} av {p.Path.Count}", $"väg{p.Id}");
            if (p.Facing is < 0 or > 7) Say($"{Name(p)} är vänd åt håll {p.Facing}", $"håll{p.Id}");
            if (p.StormTicks < 0 || p.WindedTicks < 0 || (p.StormTicks > 0 && p.Role != PersonRole.Soldier)) Say($"{Name(p)} stormar i {p.StormTicks} tick och är andfådd i {p.WindedTicks}", $"storm{p.Id}");
            if (p.RetreatTicks < 0 || (p.RetreatTicks > 0 && (p.StormTicks > 0 || p.Role != PersonRole.Soldier))) Say($"{Name(p)} har {p.RetreatTicks} tick kvar av reträtten och {p.StormTicks} av stormningen", $"reträtt{p.Id}");
            if (p.Mood < 0 || p.Mood > s.MaxMood(p)) Say($"{Name(p)} har humöret {p.Mood} av {s.MaxMood(p)}", $"humör{p.Id}");
            // Måltiden: den som äter sitter vid ett bord som finns, med en portion framför sig, och har bara ätit det som finns att äta.
            if (p.Job == PersonJob.Eating && p.Target >= 0 && p.Target < s.Buildings.Count)
            {
                var table = s.Buildings[p.Target];
                if (table.Def.Table == 0 || p.Tile != table.Entrance || p.IsMoving) Say($"{Name(p)} äter vid {Name(table)} men står på {p.Tile}", $"äter{p.Id}");
                if (p.Timer < 0 || p.Timer > s.Data.Mood.PortionTicks) Say($"{Name(p)} har {p.Timer} tick kvar av en portion på {s.Data.Mood.PortionTicks}", $"portion{p.Id}");
            }
            if (p.Plate >> s.Data.Foods.Count != 0) Say($"{Name(p)} har ätit mat som inte finns: {p.Plate}", $"tallrik{p.Id}");
        }
        // Lassen mellan lagkamrater.
        foreach (var parcel in s.Parcels)
        {
            if (parcel.From >= s.Players.Count || parcel.To >= s.Players.Count || !s.AreTeammates(parcel.From, parcel.To)) Say($"ett lass går från gård {parcel.From} till gård {parcel.To}, som inte är lagkamrater", $"lass{parcel.From}/{parcel.To}");
            if (parcel.Good < 0 || parcel.Good >= s.Data.Goods.Count || parcel.Count < 1 || parcel.Count > GameState.ParcelMax) Say($"ett lass med {parcel.Count} av vara {parcel.Good}", $"lassvara{parcel.From}/{parcel.ArrivesAt}");
            if (parcel.ArrivesAt < s.TickCount || parcel.ArrivesAt > s.TickCount + GameState.ParcelTicks) Say($"ett lass som ska vara framme vid tick {parcel.ArrivesAt}", $"lasstid{parcel.From}/{parcel.ArrivesAt}");
        }
        foreach (var b in s.Buildings)
            if (b.Def.Seats > 0 && s.SeatsTaken(b) > b.Def.Seats) Say($"{s.SeatsTaken(b)} sitter vid {Name(b)}, som har {b.Def.Seats} platser", $"platser{b.Id}");

        // Grupper, leveranser, det som ligger på marken och spejarna.
        foreach (var g in s.Groups)
        {
            if (g.IsEmpty) continue;
            if (g.Order == GroupOrder.AttackBuilding && (g.Target < 0 || g.Target >= s.Buildings.Count)) Say($"grupp {g.Id} ska ta hus {g.Target}", $"ghus{g.Id}");
            if (g.Order == GroupOrder.AttackGroup && (g.Target < 0 || g.Target >= s.Groups.Count)) Say($"grupp {g.Id} ska anfalla grupp {g.Target}", $"ggrupp{g.Id}");
            if (!map.Inside(g.Anchor)) Say($"grupp {g.Id} ska stå utanför kartan vid {g.Anchor}", $"gankare{g.Id}");
        }
        foreach (var d in s.Deliveries)
        {
            if (d.From >= s.Buildings.Count || d.To >= s.Buildings.Count || (d.To < 0 && d.Tile is null) || (d.From < 0 && !d.PickedUp)) Say($"leverans {d.Id} går från {d.From} till {d.To}", $"lev{d.Id}");
            if (d.Tile is { } road && !map.Inside(road)) Say($"leverans {d.Id} ska till {road}", $"levruta{d.Id}");
        }
        foreach (var d in s.Dropped)
            if (!map.Inside(d.Tile) || d.Count <= 0 || d.Good < 0) Say($"{d.Count} av vara {d.Good} ligger på {d.Tile}", $"mark{d.Id}");
        for (int i = 0; i < s.Players.Count; i++)
        {
            if (s.ScoutOf(i) is not { } scout) continue;
            if (!map.Inside(scout.Tile) || !map.Inside(scout.Goal)) Say($"spejaren hos {i} är utanför kartan", $"spejare{i}");
            if (scout.House >= s.Buildings.Count) Say($"spejaren hos {i} är på väg till hus {scout.House}", $"spejarhus{i}");
            foreach (int kennel in scout.Pack)
                if (kennel < 0 || kennel >= s.Buildings.Count) Say($"spejaren hos {i} har hunden från koja {kennel}", $"koja{i}/{kennel}");
        }
    }

    private IEnumerable<TilePoint> Around(TilePoint t)
    {
        foreach (var (dx, dy) in new[] { (1, 0), (0, 1), (-1, 0), (0, -1) })
            if (_s.Map.Inside(new TilePoint(t.X + dx, t.Y + dy))) yield return new TilePoint(t.X + dx, t.Y + dy);
    }

    /// <summary>Kommer den som står i huset på rutan ut ur det? Genom husets egna rutor till en öppen ruta intill.</summary>
    private bool HasWayOut(TilePoint from)
    {
        var map = _s.Map;
        int house = map.OccupantAt(from);
        var seen = new HashSet<TilePoint> { from };
        var next = new Queue<TilePoint>(seen);
        while (next.TryDequeue(out var t))
            foreach (var n in Around(t))
            {
                if (map.IsWalkable(n, MoveClass.Foot)) return true;
                if (map.OccupantAt(n) == house && TerrainRules.IsPassable(map.TerrainAt(n), MoveClass.Foot) && seen.Add(n)) next.Enqueue(n);
            }
        return false;
    }

    // ---- En gång i sekunden: det som har hängt sig ----

    public void Linger()
    {
        var s = _s;
        var map = s.Map;
        _seen.Clear();
        var people = s.People.ToDictionary(p => p.Id);

        foreach (var b in s.Buildings)
        {
            if (b.Stage != BuildingStage.Done || b.IsTaken) continue;
            // Huset har ett recept som pågår men ingen som gör det: då börjar det aldrig om.
            if (b.Def.WorksOutside && b.CurrentRecipe >= 0
                && !(b.WorkerId >= 0 && people.TryGetValue(b.WorkerId, out var w) && w.Target == b.Id && w.Job is PersonJob.ToField or PersonJob.Gathering or PersonJob.FromField))
                SayIfItLasts($"{Name(b)} väntar på en arbetare som inte är ute", $"ute{b.Id}", 5 * Second);
            if (b.AwayUntil == int.MaxValue && !(s.ScoutOf(b.Owner) is { IsOut: true } major && major.Pack.Contains(b.Id)))
                SayIfItLasts($"hunden i {Name(b)} är ute med Major, som inte har den med sig", $"hund{b.Id}", 5 * Second);
        }
        foreach (var p in s.People)
        {
            if (s.Players[p.Owner].Defeated) continue;
            // En vara i händerna ska vara på väg någonstans.
            if (p.CarryingCount > 0 && p.Job is not (PersonJob.ToDropoff or PersonJob.ToHome))
                SayIfItLasts($"{Name(p)} står med {p.CarryingCount} {s.Data.Goods[p.Carrying].Id} i händerna och gör {p.Job}", $"händer{p.Id}", 5 * Second);
            if (p.Role != PersonRole.Soldier && p.Carrying >= 0 && p.CarryingCount == 0 && p.Job is not (PersonJob.FromField or PersonJob.ToHome or PersonJob.Gathering))
                SayIfItLasts($"{Name(p)} bär {s.Data.Goods[p.Carrying].Id} från marken men gör {p.Job}", $"skörd{p.Id}", 5 * Second);
            // I ett hus som ställdes ut där hen stod går man ut, om det går. Den som bygger eller lagar en mur står på den.
            if (!p.Inside && map.OccupantAt(p.Tile) is > 0 and var house && !s.Buildings[house - 1].Def.IsWall && (p.Job != PersonJob.Idle || !HasWayOut(p.Tile)))
                SayIfItLasts($"{Name(p)} står mitt i {Name(s.Buildings[house - 1])} med {p.Job}{(HasWayOut(p.Tile) ? "" : " och kommer inte ut")}", $"ihus{p.Id}", 3 * Minute);
            if (p.Pause != PauseKind.None && p.PauseTicks <= 0) SayIfItLasts($"{Name(p)} har pausen {p.Pause} utan tid kvar", $"paus{p.Id}", 5 * Second);
        }
        // Det som ligger på marken där ingen kommer åt det blir liggande för alltid.
        foreach (var d in s.Dropped)
            if (!TerrainRules.IsPassable(map.TerrainAt(d.Tile), MoveClass.Foot) || (map.OccupantAt(d.Tile) != 0 && !Around(d.Tile).Any(t => map.IsWalkable(t, MoveClass.Foot))))
                SayIfItLasts($"{d.Count} {s.Data.Goods[d.Good].Id} ligger mitt under ett hus vid {d.Tile}, där ingen kommer åt det", $"under{d.Id}", 5 * Second);
        for (int i = 0; i < s.Players.Count; i++)
        {
            if (s.ScoutOf(i) is not { } scout) continue;
            if (scout.State is ScoutState.Home or ScoutState.Hiding && scout.Pack.Count > 0) SayIfItLasts($"spejaren hos {i} är hemma men har hundar med sig", $"flock{i}", 5 * Second);
            if (scout.State is ScoutState.Home or ScoutState.Hiding && scout.Carrying >= 0) SayIfItLasts($"spejaren hos {i} är hemma med något i munnen", $"mun{i}", 5 * Second);
            if (scout.IsOut) SayIfItLasts($"spejaren hos {i} har varit ute i en kvart med {scout.State} vid {scout.Tile}", $"ute{i}/{scout.State}", 15 * Minute);
        }

        foreach (string key in _since.Keys.Where(k => !_seen.Contains(k)).ToList()) _since.Remove(key);
    }
}
