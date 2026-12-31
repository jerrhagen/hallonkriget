using System.Collections.Generic;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim;

/// <summary>
/// Logen, rekryterna, grupperna och hur soldaterna rör sig, designdokumentet (Enheter, Strid).
/// Rekryter utbildas i Lillstugan och väntar inne i logen. Spelaren beställer en enhet i logen,
/// som förbrukar rekryter och utrustning ur sitt lager. Soldaten ställer sig i en grupp utanför.
/// Slagen, skotten och skrämseln ligger i GameState.Combat.cs.
/// </summary>
public sealed partial class GameState
{
    private readonly List<Group> _groups = new();

    /// <summary>Alla grupper som funnits. Id är platsen i listan; tomma grupper ligger kvar.</summary>
    public IReadOnlyList<Group> Groups => _groups;

    /// <summary>Standard bredd på en ny grupp.</summary>
    public const int DefaultColumns = 5;

    // ---- Logen ----

    private void Equip(byte player, int building, int unit, int count)
    {
        if (OwnBuilding(player, building) is not { Def.Barracks: true, Stage: BuildingStage.Done } b) return;
        if (unit < 0 || unit >= Data.Units.Count) return;
        var u = Data.Units[unit];
        if (!CanOrder(player, u)) return;
        for (int k = 0; k < count; k++)
            if (!EquipOne(b, u)) break;
    }

    /// <summary>Gör spelarens loge enheten alls?</summary>
    private bool CanOrder(byte player, UnitDef u) => u.Fixed is null && !u.Household && u.AllowedFor(_players[player].Faction) && IsUnlocked(player, u);

    /// <summary>Rekryterna som väntar inne i logen, äldst först. Katapultens andra man är upptagen redan samma tick.</summary>
    public List<Person> RecruitsIn(Building barracks)
    {
        var list = new List<Person>();
        foreach (var p in _people)
            if (p.Role == PersonRole.Recruit && p.Job == PersonJob.InBarracks && p.Target == barracks.Id && !_leaving.Contains(p.Id)) list.Add(p);
        return list;
    }

    /// <summary>Har gården redan så många av enheten som den får ha? Nästa får vänta tills den förra har gått hem.</summary>
    public bool HasMost(byte player, UnitDef u) => u.MostPerFarm > 0 && UnitCount(player, u.Index) + u.Squad > u.MostPerFarm;

    /// <summary>Kan logen göra en beställning av enheten just nu?</summary>
    public bool CanEquip(Building barracks, UnitDef u)
    {
        return !HasMost(barracks.Owner, u) && RecruitsIn(barracks).Count >= u.Recruits && HasGear(barracks, u);
    }

    /// <summary>Ligger all utrustning till en beställning av enheten i logen?</summary>
    private static bool HasGear(Building barracks, UnitDef u)
    {
        foreach (var a in u.Gear)
            if (barracks.InputCount(a.Good) < a.Count * u.Squad) return false;
        return true;
    }

    private bool EquipOne(Building b, UnitDef u)
    {
        if (!CanEquip(b, u)) return false;
        var recruits = RecruitsIn(b);
        foreach (var a in u.Gear)
            for (int i = 0; i < a.Count * u.Squad; i++) b.TakeInput(a.Good);

        if (u.Recruits > 0)
        {
            // Katapultens andra man sitter i maskinen och syns inte mer.
            for (int i = 1; i < u.Recruits; i++) RemovePerson(recruits[i]);
            MakeSoldier(recruits[0], u, b);
        }
        else
        {
            for (int i = 0; i < u.Squad; i++)
            {
                var animal = SpawnPerson(b.Owner, PersonRole.Soldier, b.Entrance);
                MakeSoldier(animal, u, b);
            }
        }
        LetInAmmo(b, u);
        _players[b.Owner].Equipped[u.Index] += u.Squad;
        return true;
    }

    /// <summary>
    /// Ammunition och bränsle som logen spärrar från början (katapultens och ångpiskans ved) börjar den hämta när det
    /// första som ska ha det är på plats, så att katapulten rullar ut med något att kasta. Har spelaren själv valt gäller det.
    /// </summary>
    private static void LetInAmmo(Building barracks, UnitDef u)
    {
        if (u.Ammo is { } ammo && !barracks.IsLockChosen(ammo.Good)) barracks.SetBlocked(ammo.Good, false);
        if (u.Fuel is { } fuel && !barracks.IsLockChosen(fuel.Good)) barracks.SetBlocked(fuel.Good, false);
    }

    private void WelcomeGear(Building to, int good)
    {
        if (!to.Def.Barracks || to.Stage != BuildingStage.Done) return;
        foreach (var u in Data.Units)
        foreach (var a in u.Gear)
            if (a.Good == good && u.AllowedFor(_players[to.Owner].Faction) && IsUnlocked(to.Owner, u)) LetInAmmo(to, u);
    }

    /// <summary>Gör personen till en soldat av enheten och ställer hen utanför logen.</summary>
    private void MakeSoldier(Person p, UnitDef u, Building? at)
    {
        if (p.Inside)
        {
            p.Inside = false;
            PeopleOnTile[Map.Index(p.Tile)]++;
        }
        p.Role = PersonRole.Soldier;
        p.Unit = u.Index;
        p.Speed = u.Speed;
        p.Mood = MaxMood(p);
        p.MoodTimer = MoodTicks(p);
        p.Group = -1;
        p.Foe = -1;
        p.Clashes = 0;
        p.Medal = false;
        p.Shots = 0;
        if (at is null) p.Shots = MaxShots(u);
        else TopUpShots(p, u, at);
        if (u.Fuel is { } fuel)
        {
            foreach (var a in u.Gear)
                if (a.Good == fuel.Good) p.Fuel = a.Count * fuel.Ticks;
        }
        MakeIdle(p);
        StopWalking(p);
    }

    /// <summary>
    /// Fyller på skotten ur logens lager. Ett ägg är tio skott, så den som har hälften kvar eller mindre tar ett nytt och
    /// låter resten vara. Gubben laddar om hemma i stugan och tar inget ur lagret.
    /// </summary>
    private void TopUpShots(Person p, UnitDef u, Building at)
    {
        if (u.ReloadsAtHome)
        {
            p.Shots = u.MaxShots;
            p.ReloadTicks = 0;
            return;
        }
        if (u.Ammo is not { } ammo) return;
        while (p.Shots + ammo.ShotsPerGood <= u.MaxShots || p.Shots * 2 <= u.MaxShots)
        {
            if (!at.TakeInput(ammo.Good)) break;
            p.Shots = IntMath.Min(u.MaxShots, p.Shots + ammo.ShotsPerGood);
        }
    }

    /// <summary>Rekryten går till närmaste färdiga loge och väntar där.</summary>
    private void FindBarracks(Person p)
    {
        Building? best = null;
        int bestDistance = int.MaxValue;
        foreach (var b in OwnBuildings(p.Owner))
        {
            if (!b.Def.Barracks || b.Stage != BuildingStage.Done || b.IsTaken) continue;
            int d = Distance(p.Tile, b.Entrance);
            if (d < bestDistance && CanReach(p, b.Entrance)) (bestDistance, best) = (d, b);
        }
        if (best is null || !WalkTo(p, best.Entrance)) return;
        p.Job = PersonJob.ToWorkplace;
        p.Target = best.Id;
    }

    private void EnterBarracks(Person p)
    {
        var b = _buildings[p.Target];
        if (p.Tile != b.Entrance || !b.Def.Barracks)
        {
            MakeIdle(p);
            return;
        }
        p.Job = PersonJob.InBarracks;
        p.Inside = true;
        PeopleOnTile[Map.Index(p.Tile)]--;
    }

    /// <summary>En hungrig rekryt går ut ur logen och äter, och kommer sedan tillbaka.</summary>
    private void LeaveBarracksToEat(Person p)
    {
        if (!Hungry(p) || FindTable(p) is null) return;
        p.Inside = false;
        PeopleOnTile[Map.Index(p.Tile)]++;
        MakeIdle(p);
        TryGoEat(p);
    }

    // ---- Grupper och order ----

    private Group? OwnGroup(byte player, int id) =>
        id >= 0 && id < _groups.Count && _groups[id].Owner == player && !_groups[id].IsEmpty ? _groups[id] : null;

    private void MoveGroup(byte player, int id, TilePoint to)
    {
        if (OwnGroup(player, id) is not { } g || !Map.Inside(to)) return;
        EndRetreat(g);
        g.Facing = Group.DirectionTo(GroupMiddle(g), to, g.Facing);
        g.Anchor = to;
        g.Order = GroupOrder.Move;
        g.AtOnce = false;
        g.Target = -1;
        JoinMarch(g);
    }

    private void AttackGroup(byte player, int id, int target)
    {
        if (OwnGroup(player, id) is not { } g || target < 0 || target >= _groups.Count) return;
        var t = _groups[target];
        if (t.IsEmpty || !AreEnemies(player, t.Owner)) return;
        StartAttack(g, t);
    }

    private void StartAttack(Group g, Group target)
    {
        EndRetreat(g);
        g.Order = GroupOrder.AttackGroup;
        g.Target = target.Id;
        g.OrderedFrom = GroupMiddle(g);
        g.OrderedTo = StandsAt(g, target, anywhere: true);
        JoinMarch(g);
        AimAtTarget(g);
    }

    /// <summary>
    /// Var fienden står: hos ledaren, eller hos den första som är kvar om ledaren har gått hem för att äta. Annars följde anfallet
    /// henne till bordet medan de andra stod kvar.
    /// </summary>
    private TilePoint StandsAt(Group g, Group target, bool anywhere = false)
    {
        foreach (int m in target.Members)
            if (FindPerson(m) is { Job: PersonJob.Soldiering } p && (anywhere || !IsAway(g, p.Tile))) return p.Tile;
        return GroupCenter(target);
    }

    /// <summary>
    /// Har alla i gruppen som anfalls flytt? Den som är mer än ChaseRadius rutor längre bort än när ordern gavs, räknat från där den
    /// som anfaller stod då, är på väg hem. Den som kommer emot eller går förbi räknas inte, och inte den som står kvar och slåss.
    /// </summary>
    private bool HasFled(Group g, Group target)
    {
        foreach (int m in target.Members)
            if (FindPerson(m) is { } p && !IsAway(g, p.Tile)) return false;
        return true;
    }

    private bool IsAway(Group g, TilePoint at) => Chebyshev(g.OrderedFrom, at) - Chebyshev(g.OrderedFrom, g.OrderedTo) > Data.Combat.ChaseRadius;

    /// <summary>
    /// Fienden har flytt: gruppen ställer sig där han stod när ordern gavs, med ansiktet dit han försvann. Är platsen nära håller hon
    /// den på en gång och slåss med dem som är kvar där, annars marscherar hon dit.
    /// </summary>
    private void LetFlee(Group g)
    {
        int facing = g.Facing;
        if (Chebyshev(GroupMiddle(g), g.OrderedTo) > 2 * Data.Combat.HoldRadius) MoveGroup(g.Owner, g.Id, g.OrderedTo);
        else
        {
            g.Order = GroupOrder.Idle;
            g.Target = -1;
            g.Anchor = g.OrderedTo;
            DropRoute(g);
        }
        g.Facing = facing;
    }

    private void AttackBuilding(byte player, int id, int building)
    {
        if (OwnGroup(player, id) is not { } g || building < 0 || building >= _buildings.Count) return;
        var b = _buildings[building];
        if (!AreEnemies(player, b.Owner)) return;
        EndRetreat(g);
        g.Order = GroupOrder.AttackBuilding;
        g.Target = building;
        JoinMarch(g);
        AimAtTarget(g);
    }

    private int _marches;

    /// <summary>
    /// Grupper som skickas tillsammans marscherar tillsammans, som en hopslagen här i förebilden: samma spelare, samma slags
    /// order till samma mål, i samma tick. Spelaren ger en order var åt grupperna hen har valt, och datorn gör likadant.
    /// </summary>
    private void JoinMarch(Group g)
    {
        g.March = ++_marches;
        g.OrderedAt = TickCount;
        g.IsNewOrder = true;
        DropRoute(g);
        foreach (var o in _groups)
        {
            if (o == g || o.IsEmpty || o.Owner != g.Owner || o.OrderedAt != TickCount || o.Order != g.Order || o.Target != g.Target) continue;
            g.March = o.March;
            return;
        }
    }

    /// <summary>Farten som en marsch håller: den långsammaste gruppens. Den som är ensam på väg går i sin egen takt.</summary>
    private void SetPace()
    {
        // Tomma grupper ligger kvar i listan, och sent i en lång match är de många fler än de andra.
        _marching.Clear();
        foreach (var g in _groups)
        {
            g.Pace = 0;
            if (!g.IsEmpty && g.Order != GroupOrder.Idle && g.March != 0) _marching.Add(g);
        }
        foreach (var g in _marching)
        {
            foreach (var o in _marching)
            {
                if (o == g || o.March != g.March) continue;
                int slowest = IntMath.Min(Data.Units[g.Unit].Speed, Data.Units[o.Unit].Speed);
                g.Pace = g.Pace == 0 ? slowest : IntMath.Min(g.Pace, slowest);
            }
        }
    }

    private readonly List<Group> _marching = new();

    private void SetFormation(byte player, int id, int columns)
    {
        if (OwnGroup(player, id) is { } g) g.Columns = IntMath.Clamp(columns, 1, Data.Units[g.Unit].GroupMax);
    }

    private void TurnGroup(byte player, int id, int facing)
    {
        if (OwnGroup(player, id) is { } g && facing is >= 0 and < 8) g.Facing = facing;
    }

    private void HaltGroup(byte player, int id)
    {
        if (OwnGroup(player, id) is not { } g) return;
        EndRetreat(g);
        // Ledaren står längst ut på flanken. Med ankaret där skulle hela gruppen kliva åt sidan.
        var leader = GroupCenter(g);
        var (fx, fy) = Group.Directions[g.Facing];
        int side = (IntMath.Max(1, IntMath.Min(g.Columns, g.Members.Count)) - 1) / 2;
        // Spegelvänt står ledaren på den andra flanken.
        if (g.Mirrored) side = -side;
        var middle = new TilePoint(leader.X - side * fy, leader.Y + side * fx);
        g.Anchor = Map.Inside(middle) && Map.IsWalkable(middle, MoveClass.Foot) ? middle : leader;
        g.Order = GroupOrder.Idle;
        g.Target = -1;
        DropRoute(g);
    }

    /// <summary>Delar gruppen: den bakre halvan blir en ny grupp bredvid.</summary>
    private void SplitGroup(byte player, int id)
    {
        if (OwnGroup(player, id) is not { } g || g.Members.Count < 2) return;
        var (fx, fy) = Group.Directions[g.Facing];
        var anchor = new TilePoint(g.Anchor.X - fy * (g.Columns + 1), g.Anchor.Y + fx * (g.Columns + 1));
        if (!Map.Inside(anchor)) anchor = g.Anchor;
        var split = NewGroup(g.Owner, g.Unit, anchor, g.Facing);
        split.Columns = g.Columns;
        // Rasten och vilan efter en stormning eller en reträtt följer med. Annars slapp den halva man delade av dem.
        (split.StillUntil, split.StormReadyAt, split.RetreatReadyAt) = (g.StillUntil, g.StormReadyAt, g.RetreatReadyAt);
        int keep = (g.Members.Count + 1) / 2;
        while (g.Members.Count > keep)
        {
            int m = g.Members[keep];
            g.Members.RemoveAt(keep);
            split.Members.Add(m);
            if (FindPerson(m) is { } p) p.Group = split.Id;
        }
        // Den som delas på vägen fortsätter gå. Annars är det ingen order att gå, och den som skjuter skjuter klart först.
        split.AtOnce = g.Order == GroupOrder.Move && g.AtOnce;
        split.Order = GroupOrder.Move;
    }

    /// <summary>Slår ihop: den andra gruppen ställer sig bakom den första, så många som får plats.</summary>
    private void MergeGroups(byte player, int id, int other)
    {
        if (id == other || OwnGroup(player, id) is not { } g || OwnGroup(player, other) is not { } o || o.Unit != g.Unit) return;
        int max = Data.Units[g.Unit].GroupMax;
        if (g.Members.Count < max)
        {
            g.StillUntil = IntMath.Max(g.StillUntil, o.StillUntil);
            g.StormReadyAt = IntMath.Max(g.StormReadyAt, o.StormReadyAt);
            g.RetreatReadyAt = IntMath.Max(g.RetreatReadyAt, o.RetreatReadyAt);
        }
        while (o.Members.Count > 0 && g.Members.Count < max)
        {
            int m = o.Members[0];
            o.Members.RemoveAt(0);
            g.Members.Add(m);
            if (FindPerson(m) is { } p) p.Group = g.Id;
        }
    }

    private Group NewGroup(byte owner, int unit, TilePoint anchor, int facing)
    {
        var g = new Group(_groups.Count, owner, unit, anchor, facing, IntMath.Min(DefaultColumns, Data.Units[unit].GroupMax)) { Mirrored = IsInTheEast(owner) != IsInTheSouth(owner), FromTheEast = IsInTheEast(owner) };
        _groups.Add(g);
        return g;
    }

    /// <summary>
    /// En soldat utan grupp går in i en stillastående grupp av samma slag i närheten med plats kvar,
    /// annars blir hen en ny grupp några rutor framför där hen står. Den som hör till gubbens gäng går till de andra i det, var de än är.
    /// </summary>
    private void JoinGroup(Person p)
    {
        var u = Data.Units[p.Unit];
        foreach (var g in _groups)
        {
            if (g.Owner != p.Owner || g.Unit != p.Unit || g.IsEmpty || g.Members.Count >= u.GroupMax) continue;
            if (!u.Gang && (g.Order != GroupOrder.Idle || Chebyshev(g.Anchor, p.Tile) > 8)) continue;
            g.Members.Add(p.Id);
            p.Group = g.Id;
            return;
        }
        var start = new TilePoint(p.Tile.X, p.Tile.Y + 3);
        var anchor = NearestTile(start, 8, t => CanStand(t, p) && !GroupAnchorNear(t, 4), IsInTheEast(p.Owner)) ?? p.Tile;
        var group = NewGroup(p.Owner, p.Unit, anchor, 4);
        group.Members.Add(p.Id);
        p.Group = group.Id;
    }

    private bool GroupAnchorNear(TilePoint t, int radius)
    {
        foreach (var g in _groups)
            if (!g.IsEmpty && Chebyshev(g.Anchor, t) <= radius) return true;
        return false;
    }

    private void LeaveGroup(Person p)
    {
        if (p.Group < 0) return;
        _groups[p.Group].Members.Remove(p.Id);
        p.Group = -1;
    }

    /// <summary>Där ledaren står, eller gruppens främsta ruta om ledaren inte finns.</summary>
    public TilePoint GroupCenter(Group g) =>
        g.Members.Count > 0 && FindPerson(g.Members[0]) is { } leader ? leader.Tile : g.Anchor;

    /// <summary>Mitten av gruppen: snittet av var soldaterna står. Riktningen räknas härifrån, eftersom ledaren står på flanken.</summary>
    public TilePoint GroupMiddle(Group g)
    {
        int x = 0, y = 0, n = 0;
        foreach (int m in g.Members)
        {
            if (FindPerson(m) is not { } p) continue;
            x += p.Tile.X;
            y += p.Tile.Y;
            n++;
        }
        // Avrundat till närmaste ruta, och mitt emellan två till den på gårdens egen sida.
        return n == 0 ? g.Anchor : new TilePoint((2 * x + (g.FromTheEast ? n : n - 1)) / (2 * n), (2 * y + n) / (2 * n));
    }

    private void AimAtTarget(Group g)
    {
        var target = g.Order switch
        {
            GroupOrder.AttackGroup => StandsAt(g, _groups[g.Target]),
            GroupOrder.AttackBuilding => _buildings[g.Target].Entrance,
            _ => g.Anchor,
        };
        g.Facing = Group.DirectionTo(GroupMiddle(g), target, g.Facing);
        g.Anchor = target;
    }

    private void UpdateGroups()
    {
        FormMarches();
        foreach (var g in _groups)
        {
            if (g.IsEmpty) continue;
            g.InBattle = false;
            foreach (int m in g.Members) g.InBattle |= FindPerson(m) is { CombatTicks: > 0 };
            FollowRoute(g);
            switch (g.Order)
            {
                case GroupOrder.AttackGroup:
                    if (_groups[g.Target].IsEmpty) HaltAfterFight(g);
                    else if ((TickCount + g.Id) % 10 != 0) break;
                    else if (HasLostSight(g)) MoveGroup(g.Owner, g.Id, g.Anchor);
                    else if (HasFled(g, _groups[g.Target])) LetFlee(g);
                    else AimAtTarget(g);
                    break;
                case GroupOrder.AttackBuilding:
                    // Med fler än två spelare kan någon annan ha hunnit före.
                    // Huset kan också vara slaget i bitar eller rivet av ägaren.
                    if (_buildings[g.Target] is { IsTaken: true } or { Stage: BuildingStage.Ruined } && !IsYetToFindOut(g, _buildings[g.Target])) HaltAfterFight(g);
                    break;
                case GroupOrder.Move:
                    if (AllInPlace(g)) g.Order = GroupOrder.Idle;
                    break;
            }
        }
        SetPace();
    }

    private void HaltAfterFight(Group g)
    {
        g.Order = GroupOrder.Idle;
        g.Target = -1;
        g.Anchor = GroupCenter(g);
        DropRoute(g);
    }

    private bool AllInPlace(Group g)
    {
        // Den som ser en fiende lämnar sin plats för att slåss. Är det hälften av gruppen långt före målet fortsätter
        // marschen, men ett par som har fastnat i en strid på vägen håller inte kvar de andra.
        if (AllAtTheTable(g)) return false;
        int behind = 0;
        for (int i = 0; i < g.Members.Count; i++)
        {
            if (FindPerson(g.Members[i]) is not { Job: PersonJob.Soldiering } p) continue;
            var slot = SlotFor(g, i, p);
            if (p.Tile == slot) continue;
            // Gubben går hela vägen när han är tillsagd.
            if (p.Foe < 0 || IsHero(p)) return false;
            // Den som skjuter siktar fortfarande på någon när ordern kommer, men ska gå på en gång, också ett kort stycke.
            if (g.AtOnce && p.Shots > 0 && Data.Units[p.Unit].IsRanged && !IsLocked(p)) return false;
            if (Chebyshev(p.Tile, slot) > Data.Combat.Sight) behind++;
        }
        return behind * 2 < g.Members.Count || behind == 0;
    }

    /// <summary>Ingen av gruppen är i fält, men någon äter eller är på väg till bordet. En order väntar tills de har rest sig.</summary>
    private bool AllAtTheTable(Group g)
    {
        bool eats = false;
        foreach (int m in g.Members)
        {
            if (FindPerson(m) is not { } p) continue;
            if (p.Job is PersonJob.Soldiering or PersonJob.Idle) return false;
            eats |= p.Job is PersonJob.ToEat or PersonJob.Eating;
        }
        return eats;
    }

    /// <summary>Platsen i formationen, eller närmaste ruta som går att stå på.</summary>
    private TilePoint SlotFor(Group g, int index, Person p)
    {
        var slot = g.SlotTile(index);
        if (Map.Inside(slot) && CanStand(slot, p)) return slot;
        bool mirrored = IsInTheEast(p.Owner);
        // Den som ska ta ett hus måste stå intill dörren, också när det är stig på alla sidor om den.
        if (g.Order == GroupOrder.AttackBuilding && slot == _buildings[g.Target].Entrance
            && (NearestTile(slot, 2, t => Chebyshev(t, slot) <= 1 && CanStand(t, p), mirrored) ?? NearestTile(slot, 2, t => t != slot && Chebyshev(t, slot) <= 1 && Map.IsWalkable(t, MoveOf(p)), mirrored)) is { } beside) return beside;
        return NearestTile(slot, 2, t => CanStand(t, p), mirrored) ?? NearestTile(slot, 2, t => Map.IsWalkable(t, MoveOf(p)), mirrored) ?? g.Anchor;
    }

    /// <summary>Soldater ställer sig inte på stigar och dörrar, så att bärarna kommer fram.</summary>
    private bool CanStand(TilePoint t, Person p)
    {
        return Map.IsWalkable(t, MoveOf(p)) && Map.PathAt(t) == PathState.None && !Doors[Map.Index(t)] && !IsClosedTower(t, p);
    }

    /// <summary>Rutorna framför en dörr, och byggnaderna soldater kan slå på. Följer av _buildings, så de behövs inte i Hash().</summary>
    private bool[] Doors => _doors ??= new bool[Map.TileCount];
    private bool[]? _doors;
    private readonly List<Building> _targets = new();

    // ---- Soldaten ----

    internal static int Chebyshev(TilePoint a, TilePoint b) => IntMath.Max(IntMath.Abs(a.X - b.X), IntMath.Abs(a.Y - b.Y));

    private MoveClass MoveOf(Person p) => p.Unit >= 0 && Data.Units[p.Unit].Vehicle ? MoveClass.Vehicle : MoveClass.Foot;

    /// <summary>
    /// Ett tick för en soldat i fält. Mitt i ett steg går hen klart. Annars: stå still under rasten,
    /// slåss med fienden inom räckhåll (slagen räknas i ResolveCombat), jaga fiender inom synhåll om
    /// gruppen inte marscherar, hämta skott eller äta, och annars gå till sin plats i formationen.
    /// </summary>
    private void UpdateSoldier(Person p)
    {
        var u = Data.Units[p.Unit];
        CatchBreath(p);
        if (u.Household) LookAfterHero(p, u);
        if (p.Job == PersonJob.Idle)
        {
            p.Job = PersonJob.Soldiering;
            p.Target = -1;
            if (p.Group < 0) JoinGroup(p);
        }
        if (u.Server)
        {
            UpdateServer(p, u);
            return;
        }
        if (p.StepProgress < p.StepTotal)
        {
            p.StepProgress += EffectiveSpeed(p);
            BurnFuel(p, u);
            return;
        }

        if (StopsToEat(p) || FallsAsleep(p, u)) return;
        var g = _groups[p.Group];
        bool canMove = u.Fuel is null || p.Fuel > 0 || TryRefuel(p, u);
        // Den som har rast eller har slut på bränsle kommer ingenstans, och slåss hellre än att bara stå där.
        bool leaves = WalksAway(p) && (u.Hero || (canMove && g.StillUntil <= TickCount));
        int aimedAt = p.Foe;
        bool goes = !leaves && GoesAtOnce(p, u, g);

        if (leaves || goes) p.Foe = -1;
        else if (u.Attack > 0)
        {
            // Den som står uppe i tornet klättrar inte ner för att komma åt någon.
            bool mayMove = canMove && g.Order != GroupOrder.Move && g.StillUntil <= TickCount && !(u.Hero && g.Order == GroupOrder.Idle && TowerOf(p) is not null);
            if (!u.IsRanged || (p.Shots <= 0 && u.Melee > 0 && !AmmoNearby(p, u)))
            {
                if (FightHandToHand(p, u, mayMove)) return;
            }
            else if (FightFromAfar(p, u, mayMove)) return;
        }

        p.FoeBuilding = -1;
        if (leaves && IsTurningToRetreat(p))
        {
            StopWalking(p);
            p.Facing = (g.Facing + 4) % 8;
            return;
        }
        // Den som ska gå på en gång låter hus och stängsel stå, om de inte stänger den enda vägen.
        bool clear = goes && CanReach(p, PlaceFor(p, g));
        if (!leaves && !clear && BuildingFoeInReach(p, u) is { } wall)
        {
            p.FoeBuilding = wall.Id;
            StopWalking(p);
            return;
        }

        if (g.StillUntil > TickCount || !canMove)
        {
            StopWalking(p);
            return;
        }

        if (p.RetreatTicks == 0 && WantsAmmo(p, u, g))
        {
            GoForAmmo(p, u);
            return;
        }

        if (p.MealDue && p.Foe < 0 && p.RetreatTicks == 0 && GoForMeal(p)) return;
        if (p.Foe < 0 && p.RetreatTicks == 0 && g.Order != GroupOrder.Move && !u.Household && SoldierWantsFood(p, g) && TryGoEat(p)) return;

        var slot = PlaceFor(p, g);
        if (p.Tile == slot)
        {
            EndRetreat(p);
            StopWalking(p);
            p.Facing = g.Facing;
            p.MealTrip = MealTrip.None;
            return;
        }
        // På väg mot en gärdsgård som står i vägen: fortsätt dit.
        bool towardWall = !clear && PathGoal(p) is { } goal && Map.OccupantAt(goal) > 0 && CanHit(p, u, _buildings[Map.OccupantAt(goal) - 1]);
        if (PathGoal(p) != slot && !towardWall && !WalkTo(p, slot) && !WalkToObstacle(p, u, slot))
        {
            StopWalking(p);
            p.MealTrip = MealTrip.None;
            // Den som inte kommer fram skjuter där den står.
            if (goes)
            {
                p.Foe = aimedAt;
                FightFromAfar(p, u, mayMove: false);
            }
            return;
        }
        FollowPath(p, u);
    }

    /// <summary>
    /// Har den som skjuter fått order att gå av en spelare? Då går den på en gång, fast någon är inom skotthåll, och skjuter igen när den
    /// är framme. Står någon intill är den låst som alla andra, och slåss med den. Den som arbetar håller bara kvar den som inte har någon
    /// soldat i sikte, så långt bort som den fortsätter att sikta på någon (CurrentFoe): IsLocked räknar likadant.
    /// </summary>
    private bool GoesAtOnce(Person p, UnitDef u, Group g)
    {
        if (!g.AtOnce || g.Order != GroupOrder.Move || !u.IsRanged || p.Shots <= 0 || g.StillUntil > TickCount) return false;
        if (p.Tile == PlaceFor(p, g)) return false;
        if (FindFoe(p, u, KeepsInSight(u)) is not { } near || Chebyshev(p.Tile, near.Tile) > IntMath.Max(u.Reach, CivilianReach)) return true;
        p.Foe = near.Id;
        return false;
    }

    private TilePoint PlaceFor(Person p, Group g) => PlaceOnRoute(g, p) ?? SlotFor(g, g.Members.IndexOf(p.Id), p);

    /// <summary>
    /// Skjuter på den närmaste inom synhåll, från en egen ruta på avstånd. Den som är utan skott gör inget här: hen hämtar nya. Svarar
    /// nej när soldaten ska följa gruppens order.
    /// </summary>
    private bool FightFromAfar(Person p, UnitDef u, bool mayMove)
    {
        var foe = CurrentFoe(p, u);
        p.Foe = foe?.Id ?? -1;
        if (foe is null || p.Shots <= 0) return false;
        int range = RangeOf(p, u);
        if (Chebyshev(p.Tile, foe.Tile) <= range && (!mayMove || HasFooting(p)))
        {
            StopWalking(p);
            TurnTo(p, foe.Tile);
            return true;
        }
        if (!mayMove) return false;
        var spot = ShootingSpot(p, foe, range);
        if (spot is null || spot == p.Tile)
        {
            StopWalking(p);
            TurnTo(p, foe.Tile);
            return true;
        }
        if (PathGoal(p) != spot && !WalkTo(p, spot.Value))
        {
            // Fienden står bakom en stängd mur. Den som kan slår sönder muren, de andra följer gruppens order.
            p.Foe = -1;
            if (!u.BreaksWalls || BuildingFoeInReach(p, u) is not null || !WalkToObstacle(p, u, foe.Tile)) return false;
        }
        FollowPath(p, u);
        return true;
    }

    // ---- Skotten ----

    /// <summary>Så långt bort hämtar en soldat nya skott mitt i ett anfall. Längre bort slåss hen vidare utan.</summary>
    private const int AmmoReach = 25;

    /// <summary>Den som redan är på väg till logen går klart, också när vägen dit först leder längre bort än räckvidden.</summary>
    private bool AmmoNearby(Person p, UnitDef u) =>
        u.Ammo is { } ammo && NearestBarracks(p) is { } barn && barn.InputCount(ammo.Good) > 0 && (Chebyshev(barn.Entrance, p.Tile) <= AmmoReach || PathGoal(p) == barn.Entrance);

    /// <summary>
    /// Slut på skott: den som inte kan slåss utan (katapulten) går hem, de andra bara om logen
    /// är nära och har ammunition. Den som står hemma fyller på redan när hälften är borta.
    /// </summary>
    private bool WantsAmmo(Person p, UnitDef u, Group g)
    {
        if (!u.IsRanged) return false;
        if (u.Hero) return GoesHomeToReload(p, g);
        if (p.Shots == 0) return u.Melee == 0 || AmmoNearby(p, u);
        return u.Ammo is not null && g.Order == GroupOrder.Idle && p.Shots * 2 <= u.MaxShots && AmmoNearby(p, u);
    }

    // ---- En soldat per ruta ----

    /// <summary>Vem som står på rutan: soldatens id + 1, eller noll. Räknas om i början av varje tick, så det behövs inte i Hash().</summary>
    private int[] _standing = System.Array.Empty<int>();
    private readonly List<int> _stoodOn = new(); // rutorna där det står någon

    /// <summary>
    /// Soldater som står still håller sin ruta: bara en får plats att slåss på varje. Den som kom först
    /// (lägst id) har rutan, och de andra måste flytta sig. Därför betyder bredden på en grupp något.
    /// </summary>
    private void NoteStandingSoldiers()
    {
        if (_standing.Length == 0) _standing = new int[Map.TileCount];
        foreach (int tile in _stoodOn) _standing[tile] = 0;
        _stoodOn.Clear();
        foreach (var p in _people)
        {
            if (p.Role != PersonRole.Soldier || p.Job != PersonJob.Soldiering || p.Inside || p.StepProgress < p.StepTotal) continue;
            int tile = Map.Index(p.Tile);
            if (_standing[tile] != 0) continue;
            _standing[tile] = p.Id + 1;
            _stoodOn.Add(tile);
        }
    }

    private bool HasFooting(Person p) => _standing[Map.Index(p.Tile)] == p.Id + 1;

    /// <summary>
    /// Den närmaste lediga rutan att skjuta från, eller null när alla är upptagna. Helst ingen intill en fiende: skyttar håller sig ur
    /// närstriden. Av två lika nära tar soldaten den på sin egen sida.
    /// </summary>
    private TilePoint? ShootingSpot(Person p, Person foe, int reach)
    {
        // Den som slår sönder murar går mot fienden också bakom en stängd mur: då är det muren som är i vägen.
        bool breaks = Data.Units[p.Unit].BreaksWalls;
        TilePoint? best = null;
        int bestDistance = int.MaxValue;
        bool mirrored = IsInTheEast(p.Owner);
        for (int dy = -reach; dy <= reach; dy++)
        for (int dx = -reach; dx <= reach; dx++)
        {
            var t = new TilePoint(mirrored ? foe.Tile.X - dx : foe.Tile.X + dx, foe.Tile.Y + dy);
            if (!Map.Inside(t) || !Map.IsWalkable(t, MoveOf(p)) || IsHeldByEnemy(p, t) || IsClosedTower(t, p)) continue;
            int who = _standing[Map.Index(t)];
            if (who != 0 && who != p.Id + 1) continue;
            int d = Distance(p.Tile, t);
            if (d < bestDistance && Beside(p, t, out _, out _)) d += CloseCombatPenalty;
            if (d < bestDistance && (breaks || CanReach(p, t))) (bestDistance, best) = (d, t);
        }
        return best;
    }

    /// <summary>Så mycket längre går en skytt hellre än att ställa sig intill en fiende.</summary>
    private const int CloseCombatPenalty = 200;

    /// <summary>
    /// Soldater äter innan de är riktigt hungriga när de står hemma, så att de är mätta när ordern kommer.
    /// I fält går ingen hem över halva kartan för att äta: där bjuder kaffedrängen.
    /// </summary>
    private bool SoldierWantsFood(Person p, Group g)
    {
        if (p.Mood * 100 > MaxMood(p) * Data.Combat.SoldierEatAt || p.MealTrip == MealTrip.CalledBack) return false;
        if (IsGuarding(g) && TooFewWouldStay(g)) return false;
        return FindTable(p) is { } table && Chebyshev(table.Entrance, p.Tile) <= (g.Order == GroupOrder.Idle ? SoldierTableReach * 2 : SoldierTableReach);
    }

    /// <summary>Står gruppen på sin plats i hallonsnåret, där det går att vinna?</summary>
    private bool IsGuarding(Group g) => HasThicketVictory && g.Order == GroupOrder.Idle && IsAtThicket(g.Anchor);

    /// <summary>
    /// I snåret går högst hälften och äter åt gången, räknat över alla gårdens grupper där, så att platsen aldrig står tom för en
    /// måltid. Den som står där ensam får gå.
    /// </summary>
    private bool TooFewWouldStay(Group guard)
    {
        int all = 0, away = 0;
        foreach (var g in _groups)
        {
            if (g.Owner != guard.Owner || g.IsEmpty || Data.Units[g.Unit].Server || !IsGuarding(g)) continue;
            foreach (int id in g.Members)
            {
                all++;
                if (FindPerson(id) is { Job: PersonJob.ToEat or PersonJob.Eating }) away++;
            }
        }
        return all > 1 && (away + 1) * 2 > all;
    }

    /// <summary>Så långt går en soldat i fält till kafferepet. Den som står still går dubbelt så långt.</summary>
    private const int SoldierTableReach = 15;

    private static TilePoint? PathGoal(Person p) => p.Path.Count > 0 ? p.Path[^1] : null;

    private void FollowPath(Person p, UnitDef u)
    {
        if (p.PathIndex >= p.Path.Count - 1) return;
        Step(p);
        BurnFuel(p, u);
    }

    private void BurnFuel(Person p, UnitDef u)
    {
        if (u.Fuel is not null && p.Fuel > 0 && !IsBattlefield) p.Fuel--;
    }

    /// <summary>Traktorn tankar i en egen loge inom tre rutor, en dunk i taget, högst tre dunkar.</summary>
    private bool TryRefuel(Person p, UnitDef u)
    {
        if (u.Fuel is not { } fuel) return true;
        foreach (var b in OwnBuildings(p.Owner))
        {
            if (!b.Def.Barracks || b.Stage != BuildingStage.Done || Chebyshev(b.Entrance, p.Tile) > 3) continue;
            while (p.Fuel <= 2 * fuel.Ticks && b.TakeInput(fuel.Good)) p.Fuel += fuel.Ticks;
        }
        return p.Fuel > 0;
    }

    /// <summary>Skotten är slut: gubben går hem till stugan, de andra till närmaste loge, och fyller på där.</summary>
    private void GoForAmmo(Person p, UnitDef u)
    {
        var place = u.Hero ? HomeOf(p.Owner) : NearestBarracks(p);
        if (place is null)
        {
            StopWalking(p);
            return;
        }
        if (p.Tile == place.Entrance)
        {
            StopWalking(p);
            // Gubben får sina av att vara hemma (LookAfterHero).
            if (!u.Hero && (TickCount + p.Id) % 50 == 0) TopUpShots(p, u, place);
            return;
        }
        if (PathGoal(p) != place.Entrance && !WalkTo(p, place.Entrance)) return;
        FollowPath(p, u);
    }

    /// <summary>Logen soldaten redan går till, annars den närmaste. Mitt emellan två byter hen alltså inte i varje steg.</summary>
    private Building? NearestBarracks(Person p)
    {
        Building? best = null;
        int bestDistance = int.MaxValue;
        foreach (var b in OwnBuildings(p.Owner))
        {
            if (!b.Def.Barracks || b.Stage != BuildingStage.Done) continue;
            if (PathGoal(p) == b.Entrance) return b;
            int d = Distance(p.Tile, b.Entrance);
            if (d < bestDistance) (bestDistance, best) = (d, b);
        }
        return best;
    }

    /// <summary>Så långt bort håller den som skjuter kvar någon den siktar på: lite längre än den ser när den letar.</summary>
    private int KeepsInSight(UnitDef u) => IntMath.Max(Data.Combat.Sight, u.Range) + SightLinger;

    private const int SightLinger = 2;

    /// <summary>Fienden soldaten redan slåss med om hen fortfarande går att nå, annars den närmaste inom synhåll.</summary>
    private Person? CurrentFoe(Person p, UnitDef u)
    {
        int sight = IntMath.Max(p.StormTicks > 0 ? Storming.Reach : Data.Combat.Sight, RangeOf(p, u));
        if (p.Foe >= 0 && FindPerson(p.Foe) is { } old && IsTarget(p, old) && !LetsGo(p, u, old)
            && Chebyshev(p.Tile, old.Tile) <= (old.Role == PersonRole.Soldier ? sight + SightLinger : CivilianReach)) return old;
        if (p.Foe < 0)
        {
            // Att leta är dyrt: var femte gång soldaten står mellan två steg.
            if (p.Timer > 0)
            {
                p.Timer--;
                return null;
            }
            p.Timer = 4;
        }
        return FindFoe(p, u, sight);
    }

    /// <summary>
    /// Den som står på sin plats stannar där: en fiende som är för långt från platsen får gå, om hen inte är inom räckhåll. Den
    /// som har skjutit slut når bara med armen. Annars
    /// drog tre grannar som sprang hem med sig hela vakten från hallonsnåret, som ingen då höll. Den som har fått order att anfalla
    /// följer efter en bit till (HasFled), och den som stormar gör det också.
    /// </summary>
    private bool LetsGo(Person p, UnitDef u, Person foe) =>
        p.Group >= 0 && p.StormTicks == 0 && _groups[p.Group] is { Order: GroupOrder.Idle } g
        && Chebyshev(g.Anchor, foe.Tile) > Data.Combat.HoldRadius && Chebyshev(p.Tile, foe.Tile) > IntMath.Max(p.Shots > 0 ? RangeOf(p, u) : 0, u.Reach);

    /// <summary>En fiende som går att slå: ute på kartan, inte på väg hem för att lägga sig, och inte för nära för den som skjuter i båge.</summary>
    private bool IsTarget(Person p, Person q) =>
        AreEnemies(p.Owner, q.Owner) && (p.Unit < 0 || Data.Units[p.Unit].MinRange <= Chebyshev(p.Tile, q.Tile)) && !q.Inside && q.Job is not (PersonJob.Resting or PersonJob.ToHome) && q.Mood > 0;

    /// <summary>Folk som arbetar jagas inte, bara den som står i vägen: annars springer armén runt på gården i stället för att ta den.</summary>
    private const int CivilianReach = 1;

    /// <summary>
    /// Närmaste fiendesoldat inom radien, annars en fiende av annat slag alldeles intill. Den som slåss på nära håll tar hellre någon lite
    /// längre bort som ingen annan är på.
    /// </summary>
    private Person? FindFoe(Person p, UnitDef u, int radius)
    {
        Person? soldier = null, civilian = null;
        int bestSoldier = int.MaxValue, bestCivilian = int.MaxValue;
        foreach (var q in _people)
        {
            int d = Chebyshev(p.Tile, q.Tile);
            if (d > radius || !IsTarget(p, q) || LetsGo(p, u, q)) continue;
            if (q.Role == PersonRole.Soldier)
            {
                int score = 2 * d + (p.Shots > 0 ? 0 : q.Pursuers);
                if (score < bestSoldier) (bestSoldier, soldier) = (score, q);
            }
            else if (d <= CivilianReach && d < bestCivilian) (bestCivilian, civilian) = (d, q);
        }
        return soldier ?? civilian;
    }

    /// <summary>För tester: en tom grupp uppställd på rutan. Fylls på med SpawnSoldierIn.</summary>
    internal Group NewGroupForTest(byte owner, UnitDef u, TilePoint anchor, int facing, int columns)
    {
        var g = NewGroup(owner, u.Index, anchor, facing);
        g.Columns = columns;
        return g;
    }

    /// <summary>För tester: en soldat till i gruppen, på rad bakom de andra tills hen har gått till sin plats.</summary>
    internal Person SpawnSoldierIn(Group g, UnitDef u)
    {
        g.Members.Add(-1);
        var p = SpawnSoldier(g.Owner, u, g.Anchor);
        g.Members[^1] = p.Id;
        p.Group = g.Id;
        p.Facing = g.Facing;
        PeopleOnTile[Map.Index(p.Tile)]--;
        // Platserna ändras när gruppen blir större, så alla ställs om.
        for (int i = 0; i < g.Members.Count; i++)
            if (FindPerson(g.Members[i]) is { } m) (m.Tile, m.From) = (g.SlotTile(i), g.SlotTile(i));
        PeopleOnTile[Map.Index(p.Tile)]++;
        return p;
    }

    /// <summary>För tester: en soldat av enheten, direkt på rutan, utan logen.</summary>
    internal Person SpawnSoldier(byte owner, UnitDef u, TilePoint tile)
    {
        var p = SpawnPerson(owner, PersonRole.Soldier, tile);
        MakeSoldier(p, u, null);
        return p;
    }

    private bool IsHero(Person p) => p.Unit >= 0 && Data.Units[p.Unit].Hero;

    /// <summary>Gubben eller någon i hans gäng (UnitDef.Household).</summary>
    private bool IsOfTheHousehold(Person p) => p.Unit >= 0 && Data.Units[p.Unit].Household;

    /// <summary>Gubben bor i stugan, gänget är där på besök och djuren har sina hus, så de räknas inte in i befolkningen.</summary>
    private bool NeedsNoBed(Person p) => p.Unit >= 0 && (Data.Units[p.Unit].Household || Data.Units[p.Unit].Recruits == 0);

    private void SpawnHero(byte player, Building home)
    {
        foreach (var u in Data.Units)
        {
            if (!u.Hero || !u.AllowedFor(_players[player].Faction)) continue;
            var hero = SpawnPerson(player, PersonRole.Soldier, home.Entrance);
            MakeSoldier(hero, u, null);
            return;
        }
    }

    /// <summary>Tar bort personen ur spelet, i slutet av ticket så att ingen lista ändras medan den gås igenom.</summary>
    internal void RemovePerson(Person p)
    {
        LeaveGroup(p);
        if (!_leaving.Contains(p.Id)) _leaving.Add(p.Id);
    }

    private readonly List<int> _leaving = new();

    private void RemoveLeavers()
    {
        foreach (int id in _leaving)
        {
            int i = PersonIndex(id);
            if (i < 0) continue;
            var p = _people[i];
            if (!p.Inside) PeopleOnTile[Map.Index(p.Tile)]--;
            _people.RemoveAt(i);
        }
        _leaving.Clear();
    }

    private void AddMilitaryToHash(ref StateHasher h)
    {
        h.Add(_marches);
        h.Add(_groups.Count);
        foreach (var g in _groups) g.AddToHash(ref h);
    }
}
