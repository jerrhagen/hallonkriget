using System.Collections.Generic;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim;

/// <summary>
/// Personerna: hur de går och vad de gör när de inte bär. Bärarnas leveranser ligger i
/// sim/Economy/GameState.Deliveries.cs.
/// </summary>
public sealed partial class GameState
{
    /// <summary>1,2 rutor per sekund på upptrampad stig, i kostnadsenheter × 10 per tick.</summary>
    public const int WalkSpeed = 48;

    /// <summary>Så länge en hantlangare står på en stigruta innan den är upptrampad.</summary>
    public const int TreadTicks = 4 * TicksPerSecond;

    /// <summary>Designdokumentet: två kan mötas på en stigruta, den tredje väntar.</summary>
    public const int PeoplePerPathTile = 2;

    /// <summary>Efter så här lång väntan tränger sig personen förbi ändå, så att ingen fastnar för alltid.</summary>
    public const int MaxWaitTicks = TicksPerSecond;

    /// <summary>Högst så här många hantlangare på samma bygge.</summary>
    public const int LaborersPerSite = 2;

    private readonly List<Person> _people = new();
    private readonly List<(byte Owner, TilePoint Tile)> _plannedPaths = new();
    private int _nextPersonId;
    [Replay.NotSaved] private Pathfinder? _pathfinder;
    private int[]? _peopleOnTile;

    public IReadOnlyList<Person> People => _people;

    private Pathfinder Paths => _pathfinder ??= new Pathfinder(Map) { Meter = _meter };

    internal int[] PeopleOnTile => _peopleOnTile ??= new int[Map.TileCount];

    internal Person SpawnPerson(byte owner, PersonRole role, TilePoint tile, string profession = "")
    {
        var person = new Person(_nextPersonId++, owner, role, profession, tile, WalkSpeed, Data.Mood.Max, Data.Mood.TicksPerPoint);
        person.PipeTimer = FirstPipe(person.Id);
        _people.Add(person);
        PeopleOnTile[Map.Index(tile)]++;
        return person;
    }

    private Person? FindPerson(int id)
    {
        int i = PersonIndex(id);
        return i >= 0 ? _people[i] : null;
    }

    /// <summary>Platsen i listan. Personerna ligger i id-ordning, så det går att söka binärt.</summary>
    private int PersonIndex(int id)
    {
        int lo = 0, hi = _people.Count - 1;
        while (lo <= hi)
        {
            int mid = (lo + hi) / 2;
            int m = _people[mid].Id;
            if (m == id) return mid;
            if (m < id) lo = mid + 1;
            else hi = mid - 1;
        }
        return -1;
    }

    private void PlanPath(byte player, TilePoint tile)
    {
        if (player >= _players.Count || !Map.CanLayPath(tile) || Map.PathAt(tile) != PathState.None) return;
        if (Map.OwnerAt(tile) != GameMap.NoOwner && Map.OwnerAt(tile) != player) return;
        Map.SetPath(tile, PathState.Planned);
        // Rutan blir spelarens, så att ingen annan kan ta bort stigen.
        Map.SetOwner(tile, player);
        _plannedPaths.Add((player, tile));
    }

    private void UpdatePeople()
    {
        StopThoseWhoCannotArrive();
        UpdateGroups();
        NoteStandingSoldiers();
        NoteSoldiers();
        CountGuests();
        FadeTraffic();
        foreach (var p in _people)
        {
            if (p.HurryTicks > 0) p.HurryTicks--;
            if (p.Inside)
            {
                if (p.Job == PersonJob.AtWork)
                {
                    LeaveWorkToEat(p);
                    if (p.Inside) WorkOutdoors(p);
                }
                else if (p.Job == PersonJob.InBarracks) LeaveBarracksToEat(p);
                continue;
            }
            if (StandsStill(p)) continue;
            if (p.Role == PersonRole.Soldier && p.Job is PersonJob.Idle or PersonJob.Soldiering)
            {
                UpdateSoldier(p);
                continue;
            }
            if (p.IsMoving)
            {
                Step(p);
                if (p.Job == PersonJob.ToField) p.TripTicks++;
                if (p.IsMoving) continue;
            }
            Act(p);
        }
    }

    /// <summary>Ett tick framåt längs vägen.</summary>
    private void Step(Person p)
    {
        if (p.StepProgress < p.StepTotal)
        {
            p.StepProgress += EffectiveSpeed(p);
            return;
        }

        if (LightsPipe(p)) return;
        var next = p.Path[p.PathIndex + 1];
        var goal = p.Path[^1];
        var move = MoveOf(p);
        bool wayOut = Map.OccupantAt(p.Tile) != 0 && Map.OccupantAt(next) == Map.OccupantAt(p.Tile);
        if (next != goal && !Map.IsWalkable(next, move) && !wayOut)
        {
            // Något har byggts i vägen sedan vägen räknades ut.
            if (!WalkTo(p, goal)) StopWalking(p);
            return;
        }

        if (TakesRoom(p) && IsInTheWay(p, next)) return;

        int nextIndex = Map.Index(next);
        if (p.WaitTicks < PatienceAt(nextIndex) && CrowdAt(nextIndex) >= RoomOnPath(next))
        {
            p.WaitTicks++;
            NoteCrowding(next);
            return;
        }

        p.WaitTicks = 0;
        PeopleOnTile[Map.Index(p.Tile)]--;
        PeopleOnTile[nextIndex]++;
        if (TakesRoom(p)) NoteStep(p, p.Tile, next);
        NoteTraffic(next);
        bool diagonal = next.X != p.Tile.X && next.Y != p.Tile.Y;
        p.From = p.Tile;
        p.Tile = next;
        p.PathIndex++;
        // Det som blev över från förra steget följer med, så att farten blir rätt över långa sträckor.
        int carry = p.StepProgress - p.StepTotal;
        p.StepTotal = (diagonal ? Pathfinder.Diagonal : Pathfinder.Straight) * Map.StepCost(next, move) * 10;
        p.StepProgress = carry + EffectiveSpeed(p);
    }

    /// <summary>
    /// Farten just nu: pannkakor ger 10 procent mer i tre minuter. Den som marscherar med andra grupper går inte ifrån den
    /// långsammaste, utom mot en fiende som hen har sett.
    /// </summary>
    public int EffectiveSpeed(Person p)
    {
        int speed = p.SpeedBonusTicks > 0 ? p.Speed * (100 + Data.BonusPercent(FoodBonus.Speed)) / 100 : p.Speed;
        speed = HumorSpeed(p, speed);
        if (p.WindedTicks > 0) speed = speed * Storming.WindedSpeedPercent / 100;
        if (p.StormTicks > 0 || p.RetreatTicks > 0) return speed * Storming.SpeedPercent / 100;
        if (p.Group >= 0 && p.Foe < 0 && p.Job == PersonJob.Soldiering && _groups[p.Group].Pace is > 0 and var pace) speed = IntMath.Min(speed, pace);
        // Dragspelet gäller också den som håller takten med andra: annars märktes det inte i en marsch.
        return p.HurryTicks > 0 ? speed * Data.Heroes.HurryPercent / 100 : speed;
    }

    /// <summary>Kommer personen dit? Den som väljer det närmaste av flera mål frågar först, se Pathfinder.CanReach.</summary>
    private bool CanReach(Person p, TilePoint destination) => Paths.CanReach(p.Tile, destination, MoveOf(p));

    /// <summary>Går det en väg mellan två dörrar, för den som går till fots?</summary>
    private bool Connected(TilePoint a, TilePoint b) => Paths.CanReach(a, b, MoveClass.Foot);

    /// <summary>Räknar ut vägen dit. Står personen redan där är den framme direkt. Bäraren tar hellre stigen än genar över gräset.</summary>
    private bool WalkTo(Person p, TilePoint destination)
    {
        p.Path.Clear();
        p.PathIndex = 0;
        p.StepProgress = p.StepTotal = 0;
        p.From = p.Tile;
        if (p.Tile == destination) return true;
        if (!Paths.FindPath(p.Tile, destination, MoveOf(p), p.Path, IsInTheEast(p.Owner), p.Role == PersonRole.Carrier ? Data.CarrierOffPath : 0))
        {
            p.Path.Clear();
            return false;
        }
        return true;
    }

    private static void StopWalking(Person p)
    {
        p.Path.Clear();
        p.PathIndex = 0;
        p.StepProgress = p.StepTotal = 0;
    }

    /// <summary>Personen står still: antingen framme, mitt i ett arbete eller ledig.</summary>
    private void Act(Person p)
    {
        if (Hungry(p) && p.Job is PersonJob.Idle or PersonJob.Building or PersonJob.Treading or PersonJob.LayingGravel or PersonJob.Repairing && TryGoEat(p)) return;

        switch (p.Job)
        {
            case PersonJob.Idle:
                if (p.Role == PersonRole.Laborer) FindLaborerJob(p);
                else if (p.Role == PersonRole.Worker) FindWorkplace(p);
                else if (p.Role == PersonRole.Recruit) FindBarracks(p);
                break;

            case PersonJob.ToSite:
                p.Job = PersonJob.Building;
                goto case PersonJob.Building;

            case PersonJob.Building:
            {
                var site = _buildings[p.Target];
                // Först marken, sedan huset. Marken behöver inget material.
                if (site.GroundWork > 0)
                {
                    WorkTheGround(site);
                    if (site.GroundWork == 0) site.GroundLevelled();
                }
                else if (site.AddWork())
                {
                    InheritLocks(site);
                    Emit(new GameEvent(GameEventKind.Built, site.Owner, Building: site.Id, At: site.Entrance));
                }
                if (site.Stage != BuildingStage.Construction || (site.GroundWork == 0 && site.WorkDone >= site.WorkAllowed)) MakeIdle(p);
                break;
            }

            case PersonJob.ToPathTile:
                p.Job = PersonJob.Treading;
                p.Timer = TreadTicks;
                break;

            case PersonJob.Treading:
                if (Map.PathAt(p.TargetTile) != PathState.Planned)
                {
                    MakeIdle(p);
                    break;
                }
                if (--p.Timer > 0) break;
                Map.SetPath(p.TargetTile, PathState.Trodden);
                RemovePlannedPath(p.TargetTile);
                MakeIdle(p);
                break;

            case PersonJob.ToGravel:
            case PersonJob.LayingGravel:
                LayGravel(p);
                break;

            case PersonJob.ToWorkplace:
            {
                if (p.Role == PersonRole.Recruit)
                {
                    if (_buildings[p.Target].IsTaken) MakeIdle(p);
                    else EnterBarracks(p);
                    break;
                }
                var work = _buildings[p.Target];
                if (work.WorkerId != p.Id || p.Tile != work.Entrance)
                {
                    MakeIdle(p);
                    break;
                }
                work.HasWorker = true;
                p.Job = PersonJob.AtWork;
                p.Inside = true;
                PeopleOnTile[Map.Index(p.Tile)]--;
                break;
            }

            case PersonJob.ToPickup:
                ArriveAtPickup(p);
                break;

            case PersonJob.Scared:
                MakeIdle(p);
                break;

            case PersonJob.ToDropped:
                PickUp(p);
                break;

            case PersonJob.ToRepair:
                p.Job = PersonJob.Repairing;
                p.Timer = 0;
                break;

            case PersonJob.Repairing:
                Repair(p);
                break;

            case PersonJob.ToTrap:
                ArmTrap(p);
                break;

            case PersonJob.ToDropoff:
                ArriveAtDropoff(p);
                break;

            case PersonJob.ToEat:
                ArriveAtTable(p);
                break;

            case PersonJob.Eating:
                Eat(p);
                break;

            case PersonJob.ToHome:
                LieDown(p);
                break;

            case PersonJob.ToField:
                ArriveOutdoors(p);
                break;

            case PersonJob.Gathering:
                WorkOnTile(p);
                break;

            case PersonJob.FromField:
                ComeHome(p);
                break;
        }
    }

    private static void MakeIdle(Person p)
    {
        p.Job = PersonJob.Idle;
        p.Target = -1;
        p.Timer = 0;
    }

    private void RemovePlannedPath(TilePoint tile)
    {
        for (int i = 0; i < _plannedPaths.Count; i++)
        {
            if (_plannedPaths[i].Tile != tile) continue;
            _plannedPaths.RemoveAt(i);
            return;
        }
    }

    /// <summary>
    /// Stigar och byggen delar på hantlangarna: finns det en planerad stig trampar en av dem den, eller lägger grus där
    /// stenen ligger framme, och de andra tar närmaste bygge som kan byggas vidare på, där det som har väntat med allt sitt
    /// virke framme räknas som närmare. När inget går att bygga går alla till stigarna.
    /// </summary>
    private void FindLaborerJob(Person p)
    {
        if (!IsAnyoneOnThePaths(p.Owner) && (FindPathToTread(p) || FindGravelToLay(p))) return;

        Building? bestSite = null;
        int best = int.MaxValue;
        foreach (var b in _buildings)
        {
            if (b.Owner != p.Owner || b.Stage != BuildingStage.Construction || (b.GroundWork == 0 && b.WorkDone >= b.WorkAllowed)) continue;
            if (CountWithTarget(PersonJob.ToSite, PersonJob.Building, b.Id) >= LaborersPerSite) continue;
            int d = Distance(p.Tile, b.Entrance) - Waited(b);
            if (d < best && CanReach(p, b.Entrance))
            {
                best = d;
                bestSite = b;
            }
        }
        if (bestSite is not null && WalkTo(p, bestSite.Entrance))
        {
            p.Job = PersonJob.ToSite;
            p.Target = bestSite.Id;
            return;
        }
        if (FindRepair(p) || FindTrapToLay(p) || FindPathToTread(p) || FindGravelToLay(p)) return;
        FindHandWork(p);
    }

    /// <summary>
    /// Så länge väntar ett bygge med allt virke framme för att räknas som en ruta närmare. Tiden är mätt: då väntade byggena
    /// kortast tid och hantlangarna gick minst. Räknat enbart efter ålder gick de lika mycket som förut, och utan väntan stod
    /// första skogshuggarkojan orörd i tre minuter medan husen närmare stugan byggdes.
    /// </summary>
    private const int WaitPerTile = 20 * TicksPerSecond;

    /// <summary>Hur mycket närmare ett bygge räknas för att det har väntat på folk. Murar och staket tas som de ligger.</summary>
    private int Waited(Building b) => b.TimberSince < 0 || b.Def.IsWall ? 0 : (TickCount - b.TimberSince) * Pathfinder.Straight / WaitPerTile;

    private bool IsAnyoneOnThePaths(byte owner)
    {
        foreach (var q in _people)
            if (q.Owner == owner && q.Job is PersonJob.ToPathTile or PersonJob.Treading or PersonJob.ToGravel or PersonJob.LayingGravel) return true;
        return false;
    }

    /// <summary>Närmaste planerade stigruta som ingen annan är på väg till.</summary>
    private bool FindPathToTread(Person p)
    {
        int bestTile = -1, best = int.MaxValue;
        for (int i = 0; i < _plannedPaths.Count; i++)
        {
            var (owner, tile) = _plannedPaths[i];
            if (owner != p.Owner || TileTaken(tile)) continue;
            int d = Distance(p.Tile, tile);
            if (d < best && CanReach(p, tile))
            {
                best = d;
                bestTile = i;
            }
        }
        if (bestTile < 0 || !WalkTo(p, _plannedPaths[bestTile].Tile)) return false;
        p.Job = PersonJob.ToPathTile;
        p.TargetTile = _plannedPaths[bestTile].Tile;
        return true;
    }

    /// <summary>
    /// Arbetaren går tillbaka till sin arbetsplats, eller till närmaste byggnad av eget slag som
    /// saknar arbetare. Platsen är hens också när hen är ute och äter.
    /// </summary>
    private void FindWorkplace(Person p)
    {
        Building? bestWork = null;
        int best = int.MaxValue;
        foreach (var b in _buildings)
        {
            if (b.WorkerId == p.Id)
            {
                // Är vägen dit stängd släpper hen platsen, så att den som står på rätt sida kan ta den.
                if (!CanReach(p, b.Entrance))
                {
                    b.WorkerId = -1;
                    b.HasWorker = false;
                    continue;
                }
                bestWork = b;
                break;
            }
            if (b.Owner != p.Owner || b.Stage != BuildingStage.Done || b.IsTaken || b.WorkerId >= 0 || b.Def.Worker != p.Profession) continue;
            int d = Distance(p.Tile, b.Entrance);
            if (d < best && CanReach(p, b.Entrance))
            {
                best = d;
                bestWork = b;
            }
        }
        if (bestWork is not null && WalkTo(p, bestWork.Entrance))
        {
            bestWork.WorkerId = p.Id;
            p.Job = PersonJob.ToWorkplace;
            p.Target = bestWork.Id;
        }
    }

    private int CountWithTarget(PersonJob a, PersonJob b, int target)
    {
        int n = 0;
        foreach (var q in _people)
            if ((q.Job == a || q.Job == b) && q.Target == target) n++;
        return n;
    }

    private bool TileTaken(TilePoint tile)
    {
        foreach (var q in _people)
            if (q.Job is PersonJob.ToPathTile or PersonJob.Treading or PersonJob.ToGravel or PersonJob.LayingGravel && q.TargetTile == tile) return true;
        return false;
    }

    /// <summary>Uppskattat avstånd i rutor × 10, utan hänsyn till terräng. Används för att välja närmast.</summary>
    internal static int Distance(TilePoint a, TilePoint b)
    {
        int dx = IntMath.Abs(a.X - b.X), dy = IntMath.Abs(a.Y - b.Y);
        int diag = IntMath.Min(dx, dy);
        return Pathfinder.Straight * (IntMath.Max(dx, dy) - diag) + Pathfinder.Diagonal * diag;
    }

    private void AddPeopleToHash(ref StateHasher h)
    {
        h.Add(_nextPersonId);
        h.Add(_people.Count);
        foreach (var p in _people) p.AddToHash(ref h);
        h.Add(_plannedPaths.Count);
        foreach (var (owner, tile) in _plannedPaths)
        {
            h.Add(owner);
            h.Add(tile.X);
            h.Add(tile.Y);
        }
    }
}
