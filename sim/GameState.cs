using System;
using System.Collections.Generic;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim;

/// <summary>
/// Hela spelets tillstånd. Kärnan är en funktion: Tick(kommandon). Samma tillstånd och samma
/// kommandon ger exakt samma nya tillstånd på alla datorer. Se determinismreglerna i CLAUDE.md.
/// </summary>
public sealed partial class GameState
{
    public const int TicksPerSecond = 10;

    private readonly List<Player> _players = new();
    private readonly List<Building> _buildings = new();
    private List<Building>[]? _ownBuildings;

    public int TickCount { get; private set; }

    /// <summary>Klockan när matchen började, i tick sedan måndag klockan noll (GameClock).</summary>
    public int ClockStart { get; private init; } = GameClock.At(0, GameClock.StartHour);

    /// <summary>Klockan just nu, för GameClock.</summary>
    public int Clock => ClockStart + TickCount;

    /// <summary>Klockan vid ett tick i matchen.</summary>
    public int ClockAt(int tick) => ClockStart + tick;
    public Rng Rng { get; }
    public GameData Data { get; }
    public GameMap Map { get; }
    public int MapWidth => Map.Width;
    public int MapHeight => Map.Height;
    public IReadOnlyList<Player> Players => _players;

    /// <summary>Hur matchen började. Det påverkar inget efter starten, men rådgivaren säger andra saker.</summary>
    public MatchStart Start { get; private init; }

    /// <summary>Hur matchen går att vinna.</summary>
    public VictoryRule Victory { get; private init; }

    /// <summary>Alla byggnader i den ordning de placerades. Id är platsen i listan.</summary>
    public IReadOnlyList<Building> Buildings => _buildings;

    private GameState(ulong seed, int mapWidth, int mapHeight, GameData data)
    {
        Rng = new Rng(seed);
        Data = data;
        Map = new GameMap(mapWidth, mapHeight);
    }

    public static GameState NewMatch(MatchSetup setup)
    {
        if (setup.MapWidth <= 0 || setup.MapHeight <= 0) throw new ArgumentException("Kartan måste ha en storlek");
        if (setup.Players.Count is 0 or > 8) throw new ArgumentException("1–8 spelare");

        if (setup.Map is { } mapDef && (mapDef.Width != setup.MapWidth || mapDef.Height != setup.MapHeight))
            throw new ArgumentException("Kartans storlek stämmer inte");
        bool battle = setup.Map is { IsBattlefield: true };
        if (battle && setup.Mission is not null) throw new ArgumentException("Ett uppdrag spelas inte på ett slagfält");
        var state = new GameState(setup.Seed, setup.MapWidth, setup.MapHeight, setup.Data ?? GameData.Empty) { Start = battle ? MatchStart.Normal : setup.Start, Victory = setup.Victory, Sight = setup.Mission is null ? setup.Sight : SightRule.All, PlaceRule = setup.Mission is null && !battle ? setup.Places : PlaceRule.None, Thicket = setup.Map?.Thicket, ClockStart = setup.Mission?.ClockStart ?? GameClock.At(0, GameClock.StartHour) };
        setup.Map?.Apply(state.Map);
        for (int i = 0; i < setup.Players.Count; i++)
        {
            var p = setup.Players[i];
            state._computers.Add(p.IsComputer ? new ComputerState { Grudges = state.DrawGrudges(setup.Players.Count), Taste = state.DrawTaste() } : null);
            state._players.Add(new Player((byte)i, p.Faction, p.IsComputer, state.Data.Goods.Count, state.Data.Units.Count, p.Difficulty, p.Team, state.Data.Heroes.Abilities.Length, state.Data.EquippedUnits));
        }
        setup.Map?.ApplyTerritories(state.Map, setup.Players.Count);
        state.SetUpPlaces(setup.Map);
        if (setup.Mission is { } mission) state.Mission = new Campaign.MissionState(mission);
        if (battle)
        {
            state.SetUpBattlefield(setup.Map!, setup.Players);
            state.SetUpSight();
            return state;
        }
        for (int i = 0; i < setup.Players.Count; i++)
        {
            if (setup.Players[i].Start is not { } start) continue;
            var def = state.StartBuildingFor(setup.Players[i].Faction);
            if (!state.CanPlace((byte)i, def, start, ignoreBuildable: true))
                throw new ArgumentException($"Spelare {i} kan inte börja på {start}");
            var home = state.AddBuilding((byte)i, def, start);
            var side = state.SideOf(i);
            var quick = state.QuickStartOf(setup, i);
            home.CompleteAtOnce(side?.Stock ?? (quick is { Stock.Length: > 0 } ? quick.Stock : def.StartStock));
            state.LevelAtOnce(home);
            var startPeople = side?.People ?? (quick is { People.Length: > 0 } ? quick.People : def.StartPeople);
            if (startPeople.Length == 0 && side is null)
            {
                // Designdokumentet: tre bärare och två hantlangare från start.
                for (int k = 0; k < 3; k++) state.SpawnPerson((byte)i, PersonRole.Carrier, home.Entrance);
                for (int k = 0; k < 2; k++) state.SpawnPerson((byte)i, PersonRole.Laborer, home.Entrance);
            }
            // De som finns från start är olika hungriga, så att inte alla går till kafferepet samtidigt.
            int seated = 0;
            foreach (var group in startPeople)
                for (int k = 0; k < group.Count; k++)
                    state.SpawnProfession((byte)i, state.Data.Professions[group.Profession], home.Entrance).Mood -= state.Data.Mood.StartSpread * seated++;
            if (side?.Hero ?? true) state.SpawnHero((byte)i, home);
            state.SpawnGang((byte)i, home);
            state.SpawnScout((byte)i, home);
        }
        if (state.Mission is not null) state.SetUpMission();
        // Först när alla stugor står, så att ingen bygger där grannens ska vara.
        for (int i = 0; i < setup.Players.Count; i++)
            if (state.QuickStartOf(setup, i) is { } farm) state.SetUpQuickStart((byte)i, farm);
        state.SetUpSight();
        return state;
    }

    /// <summary>
    /// Kör ett tick. Kommandona ska alla gälla det här ticket. De tillämpas sorterade per spelare,
    /// och i given ordning inom samma spelare, så att ankomstordningen i nätverket inte spelar roll.
    /// </summary>
    public void Tick(IReadOnlyList<Command> commands)
    {
        _events.Clear();
        ApplyCommands(commands);
        // Smällarna är ett kommando, och en gås utan humör går hem av dem. Hon har ingen grupp längre och får inte vara med när folket går.
        RemoveLeavers();
        Meter?.Done(TickPart.Commands);
        // Bärarna och de som arbetar ute frågar efter gårdens utrustning innan produktionen har räknat den. Utan den här
        // räkningen svarade förra tickets, och den står inte i Hash().
        CountGear();
        UpdatePeople();
        Meter?.Done(TickPart.People);
        UpdateScouts();
        Meter?.Done(TickPart.Scouts);
        UpdateProduction();
        Meter?.Done(TickPart.Production);
        MatchDeliveries();
        UpdateParcels();
        Meter?.Done(TickPart.Deliveries);
        UpdateMood();
        Meter?.Done(TickPart.Mood);
        ResolveCombat();
        Meter?.Done(TickPart.Combat);
        UpdatePlaces();
        UpdateTricks();
        Meter?.Done(TickPart.Places);
        UpdateThicket();
        UpdateBattlefield();
        Meter?.Done(TickPart.Thicket);
        RunComputerPlayers();
        Meter?.Done(TickPart.Computers);
        UpdateMission();
        // Datorn rustar efter striden. Den som då går upp i en katapult ska vara borta innan ticket är slut: listan står inte i Hash().
        RemoveLeavers();
        Meter?.Done(TickPart.Mission);
        UpdateSight();
        Meter?.Done(TickPart.Sight);
        TickCount++;
    }

    /// <summary>Den som tar tid på ticken, eller null. Hör inte till tillståndet.</summary>
    public ITickMeter? Meter
    {
        get => _meter;
        set
        {
            _meter = value;
            if (_pathfinder is not null) _pathfinder.Meter = value;
        }
    }
    [Replay.NotSaved] private ITickMeter? _meter;

    /// <summary>Kontrollsumma över hela tillståndet. Nya fält i tillståndet ska läggas till här.</summary>
    public ulong Hash()
    {
        var h = new StateHasher();
        AddToHash(ref h);
        AddSightToHash(ref h);
        return h.Value;
    }

    /// <summary>Summan utan det spelarna ser: lika i två matcher som bara skiljer sig i valet Sikt, så länge ingen har gett order.</summary>
    internal ulong HashWithoutSight()
    {
        var h = new StateHasher();
        AddToHash(ref h);
        return h.Value;
    }

    private void AddToHash(ref StateHasher h)
    {
        h.Add(TickCount);
        h.Add(ClockStart);
        h.Add(Rng.State);
        Map.AddToHash(ref h);
        h.Add(_players.Count);
        foreach (var p in _players) p.AddToHash(ref h);
        h.Add(Data.Fingerprint);
        h.Add(_buildings.Count);
        foreach (var b in _buildings) b.AddToHash(ref h);
        AddPeopleToHash(ref h);
        AddDeliveriesToHash(ref h);
        AddGravelToHash(ref h);
        AddMilitaryToHash(ref h);
        AddSlingsToHash(ref h);
        AddDefenceToHash(ref h);
        AddThicketToHash(ref h);
        AddComputersToHash(ref h);
        AddHumorToHash(ref h);
        Mission?.AddToHash(ref h);
        AddParcelsToHash(ref h);
        AddPlacesToHash(ref h);
        if (Battle is not null)
        {
            Battle.AddToHash(ref h);
            Data.Battlefield.AddToHash(ref h);
        }
    }

    private void ApplyCommands(IReadOnlyList<Command> commands)
    {
        var ordered = SortByPlayer(commands);
        foreach (var c in ordered)
        {
            if (c.Tick != TickCount)
                throw new ArgumentException($"Kommando för tick {c.Tick} kom till tick {TickCount}");
            if (c.Player >= _players.Count) continue;
            // Den som är ute ger inga fler order. Datorn får ändå ta över platsen, så att nätspelet slipper vänta på den som går.
            if (_players[c.Player].Defeated && c.Type is not (CommandType.ComputerTakeover or CommandType.HumanReturns)) continue;
            // På ett slagfält byggs ingenting.
            if (IsBattlefield && c.Type is CommandType.PlaceBuilding or CommandType.PlanPath or CommandType.PlanGravel or CommandType.PlaceTrap) continue;

            switch (c.Type)
            {
                case CommandType.PlaceBuilding:
                    if (c.A >= 0 && c.A < Data.Buildings.Count)
                        TryPlaceBuilding(c.Player, Data.Buildings[c.A], new TilePoint(c.B, c.C));
                    break;
                case CommandType.PlanPath:
                    PlanPath(c.Player, new TilePoint(c.A, c.B));
                    break;
                case CommandType.SelectRecipe:
                    SelectRecipe(c.Player, c.A, c.B);
                    break;
                case CommandType.Train:
                    Train(c.Player, c.A, c.B);
                    break;
                case CommandType.CancelTraining:
                    if (OwnBuilding(c.Player, c.A) is { } school) school.CancelTraining(c.B);
                    break;
                case CommandType.BlockGood:
                    if (OwnBuilding(c.Player, c.A) is { } blocked) blocked.ChooseBlocked(c.B, c.C != 0);
                    break;
                case CommandType.Equip:
                    if (OwnBuilding(c.Player, c.A) is { IsTaken: false }) Equip(c.Player, c.A, c.B, c.C);
                    break;
                case CommandType.OrderUnits:
                    OrderUnits(c.Player, c.A, c.B, c.C);
                    break;
                case CommandType.MoveGroup:
                    if (OwnGroup(c.Player, c.A) is { } sent && PlaceToStop(sent, new TilePoint(c.B, c.C)) is { } stop)
                    {
                        MoveGroup(c.Player, c.A, stop);
                        sent.AtOnce = true;
                    }
                    break;
                case CommandType.AttackGroup:
                    if (CanAimAtGroup(c.Player, c.B)) AttackGroup(c.Player, c.A, c.B);
                    break;
                case CommandType.AttackBuilding:
                    if (CanAimAtHouse(c.Player, c.B)) AttackBuilding(c.Player, c.A, c.B);
                    break;
                case CommandType.SetFormation:
                    SetFormation(c.Player, c.A, c.B);
                    break;
                case CommandType.TurnGroup:
                    TurnGroup(c.Player, c.A, c.B);
                    break;
                case CommandType.SplitGroup:
                    SplitGroup(c.Player, c.A);
                    break;
                case CommandType.MergeGroups:
                    MergeGroups(c.Player, c.A, c.B);
                    break;
                case CommandType.HaltGroup:
                    HaltGroup(c.Player, c.A);
                    break;
                case CommandType.PlaceTrap:
                    PlanTrap(c.Player, new TilePoint(c.A, c.B));
                    break;
                case CommandType.ComputerTakeover:
                    HandOverToComputer(c.Player, c.A);
                    break;
                case CommandType.HumanReturns:
                    TakeBackFromComputer(c.A);
                    break;
                case CommandType.SendGoods:
                    SendGoods(c.Player, c.A, c.B, c.C);
                    break;
                case CommandType.Demolish:
                    Demolish(c.Player, c.A);
                    break;
                case CommandType.RemovePath:
                    RemovePath(c.Player, new TilePoint(c.A, c.B));
                    break;
                case CommandType.SetPriority:
                    if (OwnBuilding(c.Player, c.A) is { } ranked) ranked.SetPriority(c.B);
                    break;
                case CommandType.HoldGood:
                    if (OwnBuilding(c.Player, c.A) is { } store) store.SetHeld(c.B, c.C != 0);
                    break;
                case CommandType.StormGroup:
                    StormGroup(c.Player, c.A);
                    break;
                case CommandType.RetreatGroup:
                    RetreatGroup(c.Player, c.A);
                    break;
                case CommandType.FeedGroup:
                    FeedGroup(c.Player, c.A);
                    break;
                case CommandType.CancelFeeding:
                    CancelFeeding(c.Player, c.A);
                    break;
                case CommandType.UseAbility:
                    UseAbility(c.Player, c.A);
                    break;
                case CommandType.UsePocket:
                    UsePocket(c.Player);
                    break;
                case CommandType.PlanGravel:
                    PlanGravel(c.Player, new TilePoint(c.A, c.B));
                    break;
                case CommandType.SendScout:
                    SendScout(c.Player, new TilePoint(c.A, c.B), CanAimAtHouse(c.Player, c.C) ? c.C : -1);
                    break;
            }
        }
    }

    /// <summary>
    /// En spelares byggnader, också ruinerna, i samma ordning som bland alla. Byggnader byter aldrig ägare och försvinner aldrig,
    /// så listan följer av _buildings. Den som bara frågar om sina egna slipper gå igenom grannarnas.
    /// </summary>
    private List<Building> OwnBuildings(byte player)
    {
        if (_ownBuildings is null)
        {
            _ownBuildings = new List<Building>[_players.Count];
            for (int i = 0; i < _ownBuildings.Length; i++) _ownBuildings[i] = new List<Building>();
        }
        return _ownBuildings[player];
    }

    private Building? OwnBuilding(byte player, int id) =>
        id >= 0 && id < _buildings.Count && _buildings[id].Owner == player ? _buildings[id] : null;

    /// <summary>Välj recept, eller byte i lanthandeln. Byten som bara finns för det andra lägret går inte att välja.</summary>
    private void SelectRecipe(byte player, int building, int recipe)
    {
        if (OwnBuilding(player, building) is not { } b) return;
        if (recipe >= 0 && recipe < b.Def.Recipes.Length)
        {
            var rule = b.Def.Recipes[recipe].Faction;
            if (rule == FactionRule.Torpet && _players[player].Faction != Faction.Torpet) return;
            if (rule == FactionRule.Storgarden && _players[player].Faction != Faction.Storgarden) return;
            if (b.Def.IsTrade && !IsSold(player, b.Def.Recipes[recipe])) return;
        }
        b.SelectRecipe(recipe);
    }

    /// <summary>Stabil sortering på spelare. Egen insättningssortering: List.Sort är inte stabil.</summary>
    private static Command[] SortByPlayer(IReadOnlyList<Command> commands)
    {
        var arr = new Command[commands.Count];
        for (int i = 0; i < arr.Length; i++)
        {
            var c = commands[i];
            int j = i - 1;
            while (j >= 0 && arr[j].Player > c.Player)
            {
                arr[j + 1] = arr[j];
                j--;
            }
            arr[j + 1] = c;
        }
        return arr;
    }

    private BuildingDef StartBuildingFor(Faction faction)
    {
        foreach (var b in Data.Buildings)
            if (!b.Buildable && b.IsStorage && b.AllowedFor(faction) && b.Faction != FactionRule.Both) return b;
        throw new ArgumentException($"Datan saknar startbyggnad för {faction}");
    }

    /// <summary>
    /// Kan spelaren placera byggnaden här? Hela fotavtrycket ska vara glänta som ingen annan äger
    /// och där inget står, marken får inte vara för brant (IsTooSteep), och dörren ska gå att nå. Ingen byggnad
    /// får stå på en annans dörr.
    /// </summary>
    public bool CanPlace(byte player, BuildingDef def, TilePoint origin, bool ignoreBuildable = false)
    {
        if (player >= _players.Count || !def.AllowedFor(_players[player].Faction)) return false;
        if (!ignoreBuildable && !(def.Buildable && IsUnlocked(player, def))) return false;

        for (int y = origin.Y; y < origin.Y + def.Height; y++)
        for (int x = origin.X; x < origin.X + def.Width; x++)
            if (!FreeToBuild(player, new TilePoint(x, y))) return false;
        foreach (var p in Building.FieldTiles(def, origin))
            if (!FreeToBuild(player, p)) return false;

        // Det som ställs ut när matchen börjar står där det står: marken jämnas på en gång.
        if (!ignoreBuildable && IsTooSteep(def, origin)) return false;
        if (def.MaxFor(_players[player].Faction) is > 0 and var most && CountOf(player, def) >= most) return false;
        var door = Building.EntranceFor(def, origin);
        if (!Map.Inside(door) || !Map.IsWalkable(door, MoveClass.Foot)) return false;
        if (def.NextTo is { } terrain && !TerrainAround(def, origin, terrain)) return false;
        return true;
    }

    /// <summary>Glänta som ingen annan äger, där inget står och som inte är någons dörr eller hör till en plats.</summary>
    private bool FreeToBuild(byte player, TilePoint p)
    {
        // En stig får ge plats åt ett hus, men inte en grusväg som har kostat sten.
        if (!Map.Inside(p) || !TerrainRules.IsBuildable(Map.TerrainAt(p)) || Map.OccupantAt(p) != 0 || Map.PathAt(p) == PathState.Gravel || BelongsToPlace(p)) return false;
        if (Map.OwnerAt(p) != GameMap.NoOwner && Map.OwnerAt(p) != player) return false;
        foreach (var other in _buildings)
            if (other.Entrance == p && other.Stage != BuildingStage.Ruined) return false;
        return true;
    }

    /// <summary>Ligger terrängen på någon ruta runt fotavtrycket, diagonalt också?</summary>
    private bool TerrainAround(BuildingDef def, TilePoint origin, Terrain terrain)
    {
        for (int y = origin.Y - 1; y <= origin.Y + def.Height; y++)
        for (int x = origin.X - 1; x <= origin.X + def.Width; x++)
        {
            var p = new TilePoint(x, y);
            if (Map.Inside(p) && Map.TerrainAt(p) == terrain) return true;
        }
        return false;
    }

    private void TryPlaceBuilding(byte player, BuildingDef def, TilePoint origin)
    {
        if (CanPlace(player, def, origin)) AddBuilding(player, def, origin);
    }

    /// <summary>För tester: ställer ut en byggnad utan att fråga om platsen.</summary>
    internal Building PlaceForTest(byte player, BuildingDef def, TilePoint origin) => AddBuilding(player, def, origin);

    private Building AddBuilding(byte player, BuildingDef def, TilePoint origin)
    {
        var building = new Building(_buildings.Count, def, player, _players[player].Faction, origin, Data.Goods.Count);
        _buildings.Add(building);
        OwnBuildings(player).Add(building);
        if (!def.IsWall) Doors[Map.Index(building.Entrance)] = true;
        if (def.IsWall || def.FixedUnit >= 0) _targets.Add(building);
        for (int y = origin.Y; y < origin.Y + def.Height; y++)
        for (int x = origin.X; x < origin.X + def.Width; x++)
        {
            var p = new TilePoint(x, y);
            ClearPath(p);
            Map.SetOccupant(p, building.Id + 1);
            Map.SetOwner(p, player);
        }
        foreach (var p in Building.FieldTiles(def, origin))
        {
            ClearPath(p);
            Map.SetTerrain(p, Terrain.Field);
            Map.SetOwner(p, player);
        }
        MoveDroppedFromUnder(building);
        if (Mission is not null) BlockUselessGear(building);
        SetUsefulRecipes(building);
        PlanGroundWork(building);
        return building;
    }

    /// <summary>Stigen och råttfällan under ett nytt hus är borta, och ingen ska gå dit för att trampa eller gillra.</summary>
    private void ClearPath(TilePoint p)
    {
        for (int i = _traps.Count - 1; i >= 0; i--)
            if (_traps[i].Tile == p) _traps.RemoveAt(i);
        DropPath(p);
    }

    private void UpdateProduction()
    {
        Map.Grow(TickCount, Data.Outdoor.TreeGrowTicks, Data.Outdoor.CropGrowTicks);
        UpdateSchools();
        UpdateOrders();
        UpdateDemolitions();
        CountGear();
        UpdateTrades();
        foreach (var b in _buildings)
        {
            if (b.IsTaken) continue;
            int bonus = b.HasWorker && FindPerson(b.WorkerId) is { WorkBonusTicks: > 0 } ? Data.BonusPercent(FoodBonus.Work) : 0;
            int before = b.CurrentRecipe;
            var done = b.UpdateProduction(Clock, closed: IsTradeClosed(b.Owner), workBonus: bonus, need: _needFor ??= NeedFor, enough: _hasEnough ??= HasEnough);
            if (before < 0 && b.CurrentRecipe >= 0) NoteGear(b, b.CurrentRecipe);
            if (done is null) continue;
            foreach (var a in done.Out) _players[b.Owner].Produced[a.Good] += a.Count * b.Times;
            ChooseTrade(b);
        }
    }

    private bool CanPlantOn(byte owner, TilePoint p)
    {
        if (Map.TerrainAt(p) != Terrain.Clearing || Map.OccupantAt(p) != 0 || Map.PathAt(p) != PathState.None) return false;
        if (Map.OwnerAt(p) != GameMap.NoOwner && Map.OwnerAt(p) != owner) return false;
        foreach (var other in _buildings)
            if (Distance(other.Entrance, p) <= Pathfinder.Diagonal) return false;
        return true;
    }

    private bool NextToTerrainOrClearedForest(TilePoint p, Terrain terrain)
    {
        for (int dy = -1; dy <= 1; dy++)
        for (int dx = -1; dx <= 1; dx++)
        {
            var q = new TilePoint(p.X + dx, p.Y + dy);
            if (Map.Inside(q) && Map.TerrainAt(q) == terrain) return true;
        }
        // Skogen är borta: planteras där huggaren står och tittar, närmast dörren.
        return !AnyTerrainNear(p, terrain, 8);
    }

    private bool AnyTerrainNear(TilePoint p, Terrain terrain, int radius) =>
        NearestTile(p, radius, q => Map.TerrainAt(q) == terrain) is not null;

    /// <summary>
    /// Närmaste ruta inom radien som uppfyller villkoret. Lika nära: den första i radordning, eller med
    /// mirrored den första när raderna läses från öster till väster.
    /// </summary>
    private TilePoint? NearestTile(TilePoint center, int radius, Func<TilePoint, bool> match, bool mirrored = false)
    {
        TilePoint? best = null;
        int bestDistance = int.MaxValue, r2 = radius * radius;
        for (int dy = -radius; dy <= radius; dy++)
        for (int dx = -radius; dx <= radius; dx++)
        {
            if (dx * dx + dy * dy > r2) continue;
            var p = new TilePoint(mirrored ? center.X - dx : center.X + dx, center.Y + dy);
            if (!Map.Inside(p) || !match(p)) continue;
            int d = dx * dx + dy * dy;
            if (d < bestDistance) (bestDistance, best) = (d, p);
        }
        return best;
    }

    /// <summary>
    /// Ligger gården i kartans östra halva? Då räknar dess folk spegelvänt: där två rutor eller vägar är lika
    /// bra tar de den östra i stället för den västra. Annars står den ena gården alltid lite bättre till på en speglad karta.
    /// </summary>
    private bool IsInTheEast(byte player) => Battle is { } field ? 2 * field.Exits[player].X >= MapWidth : HomeOf(player) is { } home && IsInTheEast(home);

    private bool IsInTheEast(Building home) => 2 * home.Entrance.X >= MapWidth;
}
