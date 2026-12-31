using System;
using System.Collections.Generic;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Campaign;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim;

/// <summary>
/// Kampanjens uppdrag i en match: det som står från början, målen, händelserna och vågorna. Sist i varje tick, en
/// gång i sekunden. En vanlig match har inget uppdrag, och då gör inget av det här någonting.
/// </summary>
public sealed partial class GameState
{
    /// <summary>Uppdraget som spelas, eller null i en vanlig match.</summary>
    public MissionState? Mission { get; private set; }

    /// <summary>Spelaren i kampanjen, och grannen som vågorna tillhör.</summary>
    private const byte MissionPlayer = 0, MissionNeighbour = 1;

    private MissionSide? SideOf(int player) => Mission is null ? null : player == MissionPlayer ? Mission.Mission.Player : Mission.Mission.Neighbour;

    // ---- Början ----

    /// <summary>Husen, stigarna och soldaterna som uppdraget börjar med. Startbyggnaderna står redan.</summary>
    private void SetUpMission()
    {
        for (byte player = 0; player < _players.Count; player++)
        {
            if (SideOf(player) is not { } side) continue;
            foreach (var b in side.Buildings) AddStartBuilding(player, b);
            foreach (var path in side.Paths)
                for (int i = 1; i < path.Length; i++) AddStartPath(path[i - 1], path[i]);
            foreach (var s in side.Soldiers) SpawnGroup(player, Data.Units[s.Unit], s.Count, s.At, s.Facing);
            if (_computers[player] is { } ai) _computers[player] = new ComputerState { Inherited = CountBuildings(player), Grudges = ai.Grudges, Taste = ai.Taste };
        }
        var goals = Mission!.Mission.Goals;
        for (int i = 0; i < goals.Length; i++)
            if (goals[i].Kind == GoalKind.Clear) Mission.Counters[i] = TilesLeft(goals[i]);
    }

    private void AddStartBuilding(byte player, StartBuilding b)
    {
        var def = Data.Buildings[b.Building];
        if (!CanPlace(player, def, b.At, ignoreBuildable: true))
            throw new ArgumentException($"{Mission!.Mission.Id}: {def.Id} får inte plats på {b.At}");
        var building = AddBuilding(player, def, b.At);
        building.CompleteAtOnce(b.Stock);
        LevelAtOnce(building);
        foreach (var a in b.Input)
            for (int i = 0; i < a.Count; i++) building.PutInput(a.Good);
        if (b.Recipe >= -1) building.SelectRecipe(b.Recipe);
        if (def.Worker is { } job) SpawnProfession(player, Data.Professions[Data.ProfessionIndex(job)], building.Entrance);
    }

    private void AddStartPath(TilePoint from, TilePoint to)
    {
        int x = from.X, y = from.Y;
        while (true)
        {
            var p = new TilePoint(x, y);
            if (Map.CanLayPath(p)) Map.SetPath(p, PathState.Trodden);
            if (p == to) return;
            x += IntMath.Sign(to.X - x);
            y += IntMath.Sign(to.Y - y);
        }
    }

    private int[] CountBuildings(byte player)
    {
        var count = new int[Data.Buildings.Count];
        foreach (var b in _buildings)
            if (b.Owner == player && b.Stage != BuildingStage.Ruined) count[b.Def.Index]++;
        return count;
    }

    /// <summary>Soldater som ställer upp vid en ruta, i en egen grupp. Större än en grupp får vara blir flera.</summary>
    private Group SpawnGroup(byte owner, UnitDef u, int count, TilePoint at, int facing)
    {
        var group = NewGroup(owner, u.Index, at, facing);
        for (int i = 0; i < count; i++)
        {
            var tile = NearestTile(at, 8, t => Map.IsWalkable(t, u.Vehicle ? MoveClass.Vehicle : MoveClass.Foot) && PeopleOnTile[Map.Index(t)] == 0) ?? at;
            var p = SpawnPerson(owner, PersonRole.Soldier, tile);
            MakeSoldier(p, u, null);
            if (u.Fuel is { } fuel) p.Fuel = 3 * fuel.Ticks;
            group.Members.Add(p.Id);
            p.Group = group.Id;
        }
        return group;
    }

    /// <summary>För tester: en hel grupp på en gång.</summary>
    internal Group SpawnGroupForTest(byte owner, UnitDef u, int count, TilePoint at) => SpawnGroup(owner, u, count, at, 4);

    // ---- Reglerna som ett uppdrag ändrar ----

    /// <summary>En ny loge hämtar bara det som uppdragets enheter har användning för.</summary>
    private void BlockUselessGear(Building b)
    {
        if (!b.Def.Barracks || b.Owner != MissionPlayer) return;
        foreach (int good in b.Accepts)
            if (!IsGear(b.Owner, good)) b.SetBlocked(good, true);
    }

    /// <summary>Kan spelarens loge använda varan till någon enhet som får göras?</summary>
    public bool IsGear(byte player, int good)
    {
        foreach (var u in Data.Units)
        {
            if (u.Household || u.Fixed is not null || !u.AllowedFor(_players[player].Faction) || !IsUnlocked(player, u)) continue;
            if (u.Ammo?.Good == good || u.Fuel?.Good == good) return true;
            foreach (var a in u.Gear) if (a.Good == good) return true;
        }
        return false;
    }

    /// <summary>Får spelaren bygga huset? Bara uppdragen låser något.</summary>
    public bool IsUnlocked(byte player, BuildingDef def) => player != MissionPlayer || Mission is null || Mission.Mission.Allows(def);

    public bool IsUnlocked(byte player, UnitDef unit) => player != MissionPlayer || Mission is null || Mission.Mission.Allows(unit);

    /// <summary>Får spelaren grusa sina stigar? Ett uppdrag kan låsa det.</summary>
    public bool IsGravelUnlocked(byte player) => player != MissionPlayer || Mission is null || Mission.Mission.Gravel;

    /// <summary>Har lanthandeln varan? I ett uppdrag kan den ha tagit slut.</summary>
    public bool IsSold(byte player, Recipe trade) => player != MissionPlayer || Mission is null || Mission.Mission.Sells(trade);

    /// <summary>Lanthandeln är stängd på söndagar, och när uppdraget säger det.</summary>
    public bool IsTradeClosed(byte player) => GameClock.IsSunday(Clock) || (player == MissionPlayer && Mission is { TradeClosed: true });

    /// <summary>Finns det en vara som uppdragets mål räknar?</summary>
    private bool HasWantedGoods(byte owner) => owner == MissionPlayer && Mission is not null;

    private bool IsWantedGood(int good)
    {
        foreach (var g in Mission!.Mission.Goals)
        {
            if (g.Kind is GoalKind.Make or GoalKind.Have && g.Index == good) return true;
            if (g.Kind == GoalKind.Clear && GrowsOn(good, g.Index)) return true;
        }
        return false;
    }

    /// <summary>Hämtas varan från terrängen? Den som ska röja stenbacken måste få undan stenen.</summary>
    private bool GrowsOn(int good, int terrain)
    {
        foreach (var b in Data.Buildings)
        foreach (var r in b.Recipes)
            if ((r.Gather ?? b.Gather) is { } g && (int)g.Terrain == terrain && r.Out[0].Good == good) return true;
        return false;
    }

    /// <summary>Folk som inte blir hungrigt: en grannes gård som ingen sköter, och alla på ett slagfält.</summary>
    private bool IsFed(byte owner) => IsBattlefield || SideOf(owner) is { Fed: true };

    /// <summary>Dit den som ger upp går när hen inte har något hem på kartan: ut där hen kom in.</summary>
    private TilePoint? WayOut(Person p)
    {
        if (Battle is { } field) return field.Exits[p.Owner];
        if (Mission is null || p.Owner != MissionNeighbour) return null;
        TilePoint? best = null;
        int bestDistance = int.MaxValue;
        foreach (var (e, i, _) in Mission.Waves)
        {
            var at = Mission.Mission.Events[e].Wave[i].At;
            int d = Distance(p.Tile, at);
            if (d < bestDistance) (bestDistance, best) = (d, at);
        }
        return best;
    }

    // ---- Varje sekund ----

    private void UpdateMission()
    {
        if (Mission is not { Outcome: MissionOutcome.Ongoing } state || TickCount % TicksPerSecond != 0) return;
        var mission = state.Mission;
        CountHeldPlaces(state);
        // Den som har gått ut ur kartan är borta.
        foreach (var p in _people)
            if (p.Owner == MissionNeighbour && p.Job == PersonJob.Resting && HomeOf(p.Owner) is null) RemovePerson(p);
        RemoveLeavers();
        for (int i = 0; i < mission.Events.Length; i++)
        {
            var e = mission.Events[i];
            if (state.FiredAt[i] >= 0 || TickCount < e.Tick || !MeetsAll(MissionPlayer, e.When)) continue;
            state.FiredAt[i] = TickCount;
            if (e.Trade != EventDef.TradeSame) state.TradeClosed = e.Trade == EventDef.TradeCloses;
            for (int k = 0; k < e.Wave.Length; k++) SendWave(state, i, k);
        }
        LeadWaves(state);
        Decide(state);
    }

    private void Decide(MissionState state)
    {
        var goals = state.Mission.Goals;
        bool all = true;
        for (int i = 0; i < goals.Length; i++)
        {
            var progress = Progress(i);
            all &= progress.Met;
            if (!progress.Failed) continue;
            state.FailedGoal = i;
            End(state, MissionOutcome.Lost);
            return;
        }
        if (all) End(state, MissionOutcome.Won);
        else if (_players[MissionPlayer].Defeated || state.TimeLeft(TickCount) == 0) End(state, MissionOutcome.Lost);
    }

    private void End(MissionState state, MissionOutcome outcome)
    {
        state.Outcome = outcome;
        state.EndedAt = TickCount;
    }

    // ---- Målen ----

    /// <summary>Hur det går med mål nummer index just nu.</summary>
    public GoalProgress Progress(int index)
    {
        var state = Mission!;
        var g = state.Mission.Goals[index];
        int done = 0, need = g.Count;
        switch (g.Kind)
        {
            case GoalKind.Make: done = _players[MissionPlayer].Produced[g.Index]; break;
            case GoalKind.Have: done = Stored(MissionPlayer, g.Index); break;
            case GoalKind.Build: done = Standing(MissionPlayer, g.Index); break;
            case GoalKind.Equip: done = _players[MissionPlayer].Equipped[g.Index]; break;
            case GoalKind.Clear: done = state.Counters[index] - TilesLeft(g); break;
            case GoalKind.Endure: (done, need) = (state.EndedAt > 0 ? state.EndedAt : TickCount, g.Ticks); break;
            case GoalKind.Hold: (done, need) = (state.Counters[index], g.Ticks); break;
            case GoalKind.Repel: done = WavesGone(state); break;
            case GoalKind.Take:
                foreach (var b in _buildings)
                    if (b.Def.Index == g.Index && b.TakenBy == MissionPlayer) done++;
                break;
            case GoalKind.Keep:
                // Den som river sitt sista själv har också förlorat det, om inget nytt är på väg. Annars går uppdraget varken att vinna eller förlora.
                bool taken = false, demolished = false, coming = false;
                foreach (var b in _buildings)
                {
                    if (b.Owner != MissionPlayer || b.Def.Index != g.Index) continue;
                    demolished |= b.Demolished;
                    coming |= b.Stage is BuildingStage.Construction or BuildingStage.Demolishing;
                    if (b.Stage != BuildingStage.Done) continue;
                    if (b.IsTaken || (g.Ticks > 0 && b.SiegeTicks >= g.Ticks)) taken = true;
                    else done = 1;
                }
                return new GoalProgress(done, 1, done == 1, done == 0 && (taken || (demolished && !coming)));
        }
        return new GoalProgress(IntMath.Min(done, need), need, done >= need, false);
    }

    /// <summary>Räknar uppdraget huset som förlorat när djur har hållit dörren länge nog? Svarar tiden i tick, eller noll.</summary>
    public int TicksToLoseToAnimals(Building b)
    {
        if (Mission is null || b.Owner != MissionPlayer) return 0;
        foreach (var g in Mission.Mission.Goals)
            if (g.Kind == GoalKind.Keep && g.Index == b.Def.Index) return g.Ticks;
        return 0;
    }

    public bool CanLoseToAnimals(Building b) => TicksToLoseToAnimals(b) > 0;

    private int Standing(byte player, int building)
    {
        int n = 0;
        foreach (var b in _buildings)
            if (b.Owner == player && b.Def.Index == building && b.Stage == BuildingStage.Done && !b.IsTaken) n++;
        return n;
    }

    private int TilesLeft(GoalDef g)
    {
        int n = 0;
        for (int y = g.Area.Y0; y <= g.Area.Y1; y++)
        for (int x = g.Area.X0; x <= g.Area.X1; x++)
            if (Map.TerrainAt(new TilePoint(x, y)) == (Terrain)g.Index) n++;
        return n;
    }

    /// <summary>
    /// En fråga från vyn: så många turer till som målet om röjd mark kostar, om de rutor som är närmast klara blir klara
    /// först. En ruta är många turer, så räknat i rutor står målet still i flera minuter.
    /// </summary>
    public int TripsLeft(int goal)
    {
        if (Mission is null || goal < 0 || goal >= Mission.Mission.Goals.Length || Mission.Mission.Goals[goal] is not { Kind: GoalKind.Clear } g) return 0;
        var (done, need, _, _) = Progress(goal);
        int perTile = 0;
        foreach (var b in Data.Buildings)
            if (b.Gather is { } gather && gather.Terrain == (Terrain)g.Index) perTile = gather.PerTile;
        var left = new List<int>();
        for (int y = g.Area.Y0; y <= g.Area.Y1; y++)
        for (int x = g.Area.X0; x <= g.Area.X1; x++)
            if (Map.TerrainAt(new TilePoint(x, y)) == (Terrain)g.Index) left.Add(perTile - Map.TakenAt(new TilePoint(x, y)));
        left.Sort();
        int trips = 0;
        for (int i = 0; i < need - done && i < left.Count; i++) trips += left[i];
        return trips;
    }

    /// <summary>En sekund till för varje plats där spelaren har en soldat och ingen fiende är.</summary>
    private void CountHeldPlaces(MissionState state)
    {
        var goals = state.Mission.Goals;
        for (int i = 0; i < goals.Length; i++)
            if (goals[i].Kind == GoalKind.Hold && IsHeld(goals[i])) state.Counters[i] += TicksPerSecond;
    }

    /// <summary>Håller spelaren platsen just nu?</summary>
    public bool IsHeld(GoalDef hold)
    {
        bool ours = false;
        foreach (var p in _people)
        {
            if (p.Role != PersonRole.Soldier || p.Job != PersonJob.Soldiering || Chebyshev(p.Tile, hold.At) > hold.Radius) continue;
            if (p.Owner != MissionPlayer) return false;
            ours = true;
        }
        return ours;
    }

    // ---- Vågorna ----

    private void SendWave(MissionState state, int index, int part)
    {
        var w = state.Mission.Events[index].Wave[part];
        var u = Data.Units[w.Unit];
        for (int left = w.Count; left > 0; left -= u.GroupMax)
        {
            var g = SpawnGroup(MissionNeighbour, u, IntMath.Min(left, u.GroupMax), w.At, 4);
            state.Waves.Add((index, part, g.Id));
            if (w.GoTo is { } to) MoveGroup(MissionNeighbour, g.Id, to);
        }
    }

    /// <summary>En våg som har tagit sitt hus går till nästa. Den som skulle till en plats står kvar där.</summary>
    private void LeadWaves(MissionState state)
    {
        foreach (var (e, i, id) in state.Waves)
        {
            var g = _groups[id];
            var w = state.Mission.Events[e].Wave[i];
            if (g.IsEmpty || g.Order != GroupOrder.Idle || w.GoTo is not null) continue;
            if (NextTarget(w, GroupCenter(g)) is { } b) AttackBuilding(MissionNeighbour, g.Id, b.Id);
        }
    }

    private Building? NextTarget(WaveGroup w, TilePoint from)
    {
        Building? Nearest(int def)
        {
            Building? best = null;
            int bestDistance = int.MaxValue;
            foreach (var b in _buildings)
            {
                if (b.Owner != MissionPlayer || b.Stage != BuildingStage.Done || b.IsTaken || b.Def.IsWall) continue;
                if (def >= 0 ? b.Def.Index != def : b.Def.FixedUnit >= 0) continue;
                int d = Distance(from, b.Entrance);
                if (d < bestDistance) (bestDistance, best) = (d, b);
            }
            return best;
        }
        foreach (int def in w.Targets)
            if (Nearest(def) is { } wanted) return wanted;
        return Nearest(-1);
    }

    /// <summary>Hur många vågor som har kommit och där ingen är kvar.</summary>
    private int WavesGone(MissionState state)
    {
        int gone = 0;
        for (int e = 0; e < state.FiredAt.Length; e++)
        {
            if (state.FiredAt[e] < 0 || state.Mission.Events[e].Wave.Length == 0) continue;
            bool left = false;
            foreach (var (from, _, id) in state.Waves) left |= from == e && !_groups[id].IsEmpty;
            if (!left) gone++;
        }
        return gone;
    }

    // ---- Villkoren ----

    public bool MeetsAll(byte player, IReadOnlyList<MissionCondition> conditions)
    {
        foreach (var c in conditions) if (!Meets(player, c)) return false;
        return true;
    }

    /// <summary>Gäller villkoret för spelaren just nu?</summary>
    public bool Meets(byte player, MissionCondition c)
    {
        int n = 0;
        switch (c.Kind)
        {
            // Hus som står, hus och byggplatser, och hus med en arbetare.
            case ConditionKind.Built: n = Standing(player, c.Index); break;
            case ConditionKind.Placed: n = CountOf(player, Data.Buildings[c.Index]); break;
            case ConditionKind.Staffed:
                foreach (var b in _buildings) if (b.Owner == player && b.Def.Index == c.Index && b.WorkerId >= 0) n++;
                break;
            case ConditionKind.Made: n = _players[player].Produced[c.Index]; break;
            case ConditionKind.Have: n = Stored(player, c.Index); break;
            // De som finns och de som står i kö i Lillstugan.
            case ConditionKind.Profession:
                var job = Data.Professions[c.Index];
                foreach (var p in _people)
                    if (p.Owner == player && p.Role == job.Role && (job.Role != PersonRole.Worker || p.Profession == job.Id)) n++;
                foreach (var b in _buildings)
                {
                    if (b.Owner != player) continue;
                    foreach (var q in b.TrainingQueue) if (q == job) n++;
                }
                break;
            // Stigrutor, planerade eller trampade.
            case ConditionKind.Paths:
                for (int y = 0; y < Map.Height; y++)
                for (int x = 0; x < Map.Width; x++)
                    if (Map.PathAt(new TilePoint(x, y)) != PathState.None) n++;
                break;
            case ConditionKind.Trades:
                foreach (var b in _buildings)
                    if (b.Owner == player && b.Def.IsTrade && Buys(b, c.Index)) n++;
                break;
            case ConditionKind.Blocked:
                foreach (var b in _buildings) if (b.Owner == player && b.IsBlocked(c.Index)) n++;
                break;
            case ConditionKind.Equipped: n = _players[player].Equipped[c.Index]; break;
            case ConditionKind.Traps:
                foreach (var t in _traps) if (t.Owner == player) n++;
                break;
            case ConditionKind.Gone: n = Mission is null ? 0 : WavesGone(Mission); break;
            // Mål nummer Count, räknat från ett.
            case ConditionKind.Goal: return Mission is not null && Progress(c.Count - 1).Met;
            // Sekunder på spelarens klocka vid hallonsnåret. Den som håller det nu har gjort som rådet säger, också om klockan väntar på sylten.
            case ConditionKind.Thicket: n = ThicketHolder != GameMap.NoOwner && !AreEnemies(ThicketHolder, player) ? c.Count : _players[player].ThicketTicks / TicksPerSecond; break;
            case ConditionKind.Minute: n = TickCount / (60 * TicksPerSecond); break;
            // Rutor grusväg, lagda och beställda, och trängseln på den värsta av spelarens stigrutor.
            case ConditionKind.Gravel:
                foreach (var s in _gravelSites) if (s.Owner == player) n++;
                for (int i = 0; i < Map.TileCount; i++)
                    if (Map.PointOf(i) is var g && Map.PathAt(g) == PathState.Gravel && Map.OwnerAt(g) == player) n++;
                break;
            case ConditionKind.Crowded:
                for (int i = 0; i < _crowding?.Length; i++)
                    if (_crowding[i] > n && Map.PointOf(i) is var t && Map.PathAt(t) == PathState.Trodden && Map.OwnerAt(t) == player) n = _crowding[i];
                break;
        }
        return n >= c.Count;
    }

    // ---- För nedskrivna byggordningar ----

    /// <summary>Platsen datorspelaren skulle välja för huset.</summary>
    internal TilePoint? FindSpot(byte player, BuildingDef def, int recipe = -1) => HomeOf(player) is { } home ? FindSpot(player, def, home, recipe) : null;

    /// <summary>Rutorna utan stig på vägen från husets dörr till stugan.</summary>
    internal List<TilePoint> PathHome(Building b)
    {
        var way = new List<TilePoint>();
        var missing = new List<TilePoint>();
        if (HomeOf(b.Owner) is not { } home || !Paths.FindPath(b.Entrance, home.Entrance, MoveClass.Foot, way, IsInTheEast(home))) return missing;
        foreach (var t in way)
            if (Map.PathAt(t) == PathState.None && Map.CanLayPath(t)) missing.Add(t);
        return missing;
    }
}
