using System.Collections.Generic;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;
using Hallonkriget.Sim.Scouts;

namespace Hallonkriget.Sim;

/// <summary>
/// Sixten och Major i reglerna (designdokumentet, Enheter: Spejare). Spelaren skickar sin någonstans, och den går hem av
/// sig själv när den är klar. Siffrorna står i data/humor.json.
///
///     Sixten    hos grannen tar han en vara ur ett hus och bär hem den, högst en i minuten; på kafferepet sätter han sig på
///               bordet, och då äter ingen; det som ligger på marken tar han med sig
///     Major     där han är tappar pysslingar det de bär, höns blir rädda och drängar blir bitna; skickad till en egen
///               hundkoja tar han hundarna i närheten med sig, och då krävs det fler soldater för att jaga honom
///     Båda      springer hem för en fientlig soldat eller en hund i kedja, och är borta en stund
///     Varandra  den som är på sin egen mark jagar den andra, och annars jagar hunden katten; den som jagar glömmer sitt ärende
/// </summary>
public sealed partial class GameState
{
    private readonly List<Scout?> _scouts = new();

    /// <summary>Spelarens katt eller hund, eller null för den som inte har någon gård.</summary>
    public Scout? ScoutOf(int player) => player >= 0 && player < _scouts.Count ? _scouts[player] : null;

    private void SpawnScout(byte player, Building home)
    {
        if (Data.Humor is null) return;
        while (_scouts.Count <= player) _scouts.Add(null);
        _scouts[player] = new Scout(player, _players[player].Faction == Faction.Torpet, home.Entrance);
    }

    /// <summary>Går den att skicka just nu? Inte när den är bortjagad eller jagar.</summary>
    public bool CanSendScout(int player) => ScoutOf(player) is { State: not (ScoutState.Fleeing or ScoutState.Hiding or ScoutState.Chasing) } && !_players[player].Defeated;

    private void SendScout(byte player, TilePoint tile, int building)
    {
        if (!CanSendScout(player) || ScoutOf(player) is not { } s || !Map.Inside(tile)) return;
        var house = building >= 0 && building < _buildings.Count && _buildings[building] is { Def.IsWall: false, Stage: BuildingStage.Done } b ? b : null;
        if (house is not null && house.Owner == player && house.Def.IsStorage)
        {
            if (s.State != ScoutState.Home) GoBack(s);
            return;
        }
        var to = house?.Entrance ?? NearestTile(tile, 3, t => Map.IsWalkable(t, MoveClass.Foot) && Map.OccupantAt(t) == 0 && Connected(s.Tile, t));
        if (to is not { } goal || !LeadAround(s, goal)) return;
        s.State = ScoutState.Going;
        s.Goal = goal;
        s.House = house?.Id ?? -1;
        s.Timer = s.Waited = 0;
        Emit(new GameEvent(GameEventKind.ScoutSent, player, Building: s.House, At: goal));
    }

    /// <summary>Vägen dit från rutan den är på väg in på: ett påbörjat steg går den klart.</summary>
    private bool Lead(Scout s, TilePoint to)
    {
        s.Path.Clear();
        s.PathIndex = 0;
        if (s.Tile == to || Paths.FindPath(s.Tile, to, MoveClass.Foot, s.Path, IsInTheEast(s.Owner))) return true;
        s.Path.Clear();
        return false;
    }

    /// <summary>
    /// Vägen dit, helst inte förbi grannens dörr, en hund i kedja eller en soldat som står där nu. Går den raka vägen för nära
    /// prövas omvägar runt grannens hus. Ett mål som ligger mitt i faran går han till ändå.
    /// </summary>
    private bool LeadAround(Scout s, TilePoint to)
    {
        if (!Lead(s, to)) return false;
        var risky = MarkRisks(s);
        int best = Exposed(s.Path, risky);
        if (best == 0) return true;
        int length = s.Path.Count;
        bool mirrored = IsInTheEast(s.Owner);

        // Hörnen runt grannarnas hus. En sökväg över halva kartan är det dyraste som finns i ett tick, och det är två per hörn.
        // Därför går kartan igenom en gång från varje ände: då syns det hur bra omvägen över varje hörn som mest kan bli, och
        // bara de lovande räknas ut, den bästa först.
        var detours = new List<(int Exposed, int Length, TilePoint Corner)>();
        _fromHere ??= new Pathfinder.Survey(Map.TileCount);
        _toThere ??= new Pathfinder.Survey(Map.TileCount);
        Paths.Explore(s.Tile, MoveClass.Foot, backwards: false, risky, _fromHere);
        Paths.Explore(to, MoveClass.Foot, backwards: true, risky, _toThere);
        foreach (var other in _players)
        {
            if (other.Id == s.Owner || HomeOf(other.Id) is not { } farm) continue;
            foreach (var (dx, dy) in Group.Directions)
            {
                var via = new TilePoint(farm.Entrance.X + dx * DetourTiles, farm.Entrance.Y + dy * DetourTiles);
                if (NearestTile(via, 3, t => Map.IsWalkable(t, MoveClass.Foot) && Map.OccupantAt(t) == 0 && Connected(s.Tile, t), mirrored) is not { } corner) continue;
                int at = Map.Index(corner);
                if (!_fromHere.Reaches(at) || !_toThere.Reaches(at)) continue;
                detours.Add((_fromHere.Marked[at] + _toThere.Marked[at] - (risky[at] ? 1 : 0), _fromHere.Steps[at] + _toThere.Steps[at] + 1, corner));
            }
        }

        // Av lika bra vinner den raka vägen, och sedan hörnet som kommer först.
        List<TilePoint> first = new(), second = new(), way = new();
        for (int chosen = -1; ;)
        {
            int next = -1;
            for (int i = 0; i < detours.Count; i++)
                if (Better(detours[i], i, best, length, chosen) && (next < 0 || Better(detours[i], i, detours[next].Exposed, detours[next].Length, next))) next = i;
            if (next < 0) break;
            var corner = detours[next].Corner;
            detours[next] = (int.MaxValue, 0, corner);
            if (!Paths.FindPath(s.Tile, corner, MoveClass.Foot, first, mirrored) || !Paths.FindPath(corner, to, MoveClass.Foot, second, mirrored)) continue;
            for (int i = 1; i < second.Count; i++) first.Add(second[i]);
            int exposed = Exposed(first, risky);
            if (!Better((exposed, first.Count, corner), next, best, length, chosen)) continue;
            (best, length, chosen) = (exposed, first.Count, next);
            (way, first) = (first, way);
        }
        if (way.Count == 0) return true;
        s.Path.Clear();
        s.Path.AddRange(way);
        return true;

        static bool Better((int Exposed, int Length, TilePoint) a, int index, int exposed, int length, int other) =>
            a.Exposed != exposed ? a.Exposed < exposed : a.Length != length ? a.Length < length : index < other;
    }

    [Replay.NotSaved] private Pathfinder.Survey? _fromHere, _toThere;
    [Replay.NotSaved] private bool[]? _risky;

    private const int DetourTiles = 11;

    /// <summary>Rutorna där den kan bli jagad: för nära en grannes dörr, en hund i kedja eller en soldat som står stilla.</summary>
    private bool[] MarkRisks(Scout s)
    {
        var rules = Data.Humor!.Scouts;
        _risky ??= new bool[Map.TileCount];
        System.Array.Clear(_risky);
        foreach (var other in _players)
            if (AreEnemies(s.Owner, other.Id) && !other.Defeated && HomeOf(other.Id) is { } farm) Mark(farm.Entrance, rules.HomeRadius + 1);
        foreach (var b in _targets)
            if (AreEnemies(s.Owner, b.Owner) && IsKennel(b) && b.Stage == BuildingStage.Done) Mark(b.Origin, rules.DogRadius);
        foreach (var p in _people)
            if (AreEnemies(s.Owner, p.Owner) && p.Role == PersonRole.Soldier && p.Job == PersonJob.Soldiering && !p.IsMoving) Mark(p.Tile, rules.SoldierRadius);
        return _risky;

        void Mark(TilePoint at, int radius)
        {
            for (int y = IntMath.Max(0, at.Y - radius); y <= IntMath.Min(MapHeight - 1, at.Y + radius); y++)
            for (int x = IntMath.Max(0, at.X - radius); x <= IntMath.Min(MapWidth - 1, at.X + radius); x++)
                _risky[Map.Index(new TilePoint(x, y))] = true;
        }
    }

    private int Exposed(List<TilePoint> path, bool[] risky)
    {
        int n = 0;
        foreach (var t in path)
            if (risky[Map.Index(t)]) n++;
        return n;
    }

    private void UpdateScouts()
    {
        if (Data.Humor?.Scouts is not { } rules) return;
        MeetEachOther(rules);
        foreach (var s in _scouts)
            if (s is not null) UpdateScout(s, rules);
    }

    private void UpdateScout(Scout s, ScoutRules rules)
    {
        if (s.State == ScoutState.Home) return;
        if (s.State == ScoutState.Hiding)
        {
            if (--s.Timer <= 0) s.State = ScoutState.Home;
            return;
        }
        if (s.State is not (ScoutState.Fleeing or ScoutState.Charging) && TickCount % 5 == s.Owner % 5 && ChasedBy(s, rules) is var (soldier, dog) && (soldier >= 0 || dog >= 0))
            Flee(s, soldier, dog, -1);
        if (!s.IsCat && s.State != ScoutState.Fleeing) Menace(s, rules);
        if (s.State == ScoutState.Charging && Chebyshev(s.Tile, s.Goal) <= 2 * ChargeReach)
        {
            // Tiden räknas från det att han är framme.
            s.Timer--;
            BiteSoldiers(s);
        }
        bool runs = s.State is ScoutState.Fleeing or ScoutState.Chasing or ScoutState.Charging;
        if (s.StepProgress < s.StepTotal)
        {
            s.StepProgress += runs ? rules.FleeSpeed : rules.Speed;
            return;
        }
        if (s.State == ScoutState.Chasing && !KeepChasing(s)) return;
        if (s.PathIndex < s.Path.Count - 1)
        {
            var next = s.Path[s.PathIndex + 1];
            // Ställs ett hus ut där den sitter går vägen ut genom huset, som för folket (Step).
            bool wayOut = Map.OccupantAt(s.Tile) != 0 && Map.OccupantAt(next) == Map.OccupantAt(s.Tile);
            if (!Map.IsWalkable(next, MoveClass.Foot) && next != s.Path[^1] && !wayOut)
            {
                // Någon har byggt i vägen.
                if (!Lead(s, s.Path[^1])) s.PathIndex = 0;
                return;
            }
            bool diagonal = next.X != s.Tile.X && next.Y != s.Tile.Y;
            (s.From, s.Tile) = (s.Tile, next);
            s.PathIndex++;
            s.StepProgress -= s.StepTotal;
            s.StepTotal = (diagonal ? Pathfinder.Diagonal : Pathfinder.Straight) * Map.StepCost(next, MoveClass.Foot) * 10;
            s.StepProgress += runs ? rules.FleeSpeed : rules.Speed;
            return;
        }
        (s.StepProgress, s.StepTotal) = (0, 0);
        switch (s.State)
        {
            case ScoutState.Going:
                Arrive(s, rules);
                break;
            case ScoutState.Busy:
                Work(s, rules);
                break;
            case ScoutState.Returning:
                ComeBack(s);
                break;
            case ScoutState.Fleeing:
                ReleasePack(s);
                s.State = ScoutState.Hiding;
                s.Timer = rules.AwayTicks;
                break;
            case ScoutState.Charging:
                KeepCharging(s);
                break;
        }
    }

    private void Arrive(Scout s, ScoutRules rules)
    {
        // Den som inte kom ända fram, för att vägen är stängd, vänder.
        if (s.Tile != s.Goal)
        {
            GoBack(s);
            return;
        }
        s.State = ScoutState.Busy;
        s.Timer = rules.WaitTicks;
        var house = s.House >= 0 ? _buildings[s.House] : null;
        if (s.IsCat && house is not null && house.Def.Table > 0)
        {
            s.Timer = rules.TableTicks;
            Emit(new GameEvent(GameEventKind.CatOnTable, s.Owner, Building: house.Id, At: s.Tile));
        }
        else if (s.IsCat && CanStealFrom(s, house)) s.Timer = rules.TheftTicks;
        if (!s.IsCat) CallDogs(s, rules);
    }

    /// <summary>Ett tick på platsen.</summary>
    private void Work(Scout s, ScoutRules rules)
    {
        if (--s.Timer > 0) return;
        if (!s.IsCat)
        {
            GoBack(s);
            return;
        }
        if (s.Carrying < 0 && DroppedNear(s.Tile, 1) is { } found)
        {
            s.Carrying = found.Good;
            s.TakenFrom = GameMap.NoOwner;
            TakeDropped(found, 1);
            GoBack(s);
            return;
        }
        // En sak i taget. Den som skickades vidare med något i munnen tog förut en sak till, och den första var borta.
        if (s.Carrying >= 0 || s.House < 0 || !CanStealFrom(s, _buildings[s.House]))
        {
            GoBack(s);
            return;
        }
        var house = _buildings[s.House];
        int good = TickCount >= s.NextTheft ? BestLoot(house, rules) : -1;
        if (good < 0 && s.Waited < rules.WaitTicks)
        {
            // Det finns inget framme, eller så är det för tätt inpå. Han sitter kvar och ser ointresserad ut.
            s.Timer = TicksPerSecond;
            s.Waited += TicksPerSecond;
            return;
        }
        if (good >= 0 && house.TakeOutput(good))
        {
            s.Carrying = good;
            s.TakenFrom = house.Owner;
            s.NextTheft = TickCount + rules.TheftEveryTicks;
        }
        Emit(new GameEvent(GameEventKind.Stole, s.Owner, Building: house.Id, At: s.Tile, Good: s.Carrying));
        GoBack(s);
    }

    /// <summary>Förråden är låsta. Allt annat hos grannen har ett utlager som står öppet.</summary>
    private bool CanStealFrom(Scout s, Building? b) => b is { Def: { IsStorage: false, Table: 0 }, Stage: BuildingStage.Done, IsTaken: false } && AreEnemies(s.Owner, b.Owner);

    /// <summary>Det han tycker bäst om, annars det sista i listan: det längst fram i kedjan. Det som någon redan är på väg efter får vara.</summary>
    private int BestLoot(Building house, ScoutRules rules)
    {
        foreach (int g in rules.Likes) if (Available(house, g) > 0) return g;
        for (int g = Data.Goods.Count - 1; g >= 0; g--) if (Available(house, g) > 0) return g;
        return -1;
    }

    private void GoBack(Scout s)
    {
        s.House = -1;
        s.Quarry = -1;
        s.State = ScoutState.Returning;
        if (HomeOf(s.Owner) is not { } home || !LeadAround(s, home.Entrance)) s.PathIndex = s.Path.Count;
    }

    /// <summary>Hemma vid dörren: det han har med sig läggs i förrådet, och hundarna går till sina kojor.</summary>
    private void ComeBack(Scout s)
    {
        ReleasePack(s);
        s.State = ScoutState.Home;
        if (HomeOf(s.Owner) is { } home && s.Tile != home.Entrance) (s.Tile, s.From) = (home.Entrance, home.Entrance);
        if (s.Carrying < 0) return;
        int good = s.Carrying;
        s.Carrying = -1;
        if (HomeOf(s.Owner)?.PutOnTop(good) != true) Drop(s.Tile, good, 1);
        CountStolenJar(s, good);
        Emit(new GameEvent(GameEventKind.BroughtHome, s.Owner, At: s.Tile, Good: good));
    }

    // ---- Bortjagad ----

    /// <summary>Den som jagar bort spejaren: soldatens id och hundkojans, eller -1. Höns och kaffedrängar jagar ingen. Har Major hundar med sig krävs fler soldater än hundar.</summary>
    private (int Soldier, int Dog) ChasedBy(Scout s, ScoutRules rules)
    {
        int near = 0, soldier = -1;
        foreach (var p in _people)
        {
            if (!AreEnemies(s.Owner, p.Owner) || p.Role != PersonRole.Soldier || p.Job != PersonJob.Soldiering || p.Mood <= 0 || p.PauseTicks > 0 || Data.Units[p.Unit] is { Timid: true } or { Server: true }) continue;
            if (Chebyshev(p.Tile, s.Tile) > rules.SoldierRadius) continue;
            near++;
            if (soldier < 0) soldier = p.Id;
        }
        if (near > s.Pack.Count) return (soldier, -1);
        foreach (var b in _targets)
            if (AreEnemies(s.Owner, b.Owner) && b.Stage == BuildingStage.Done && !b.IsTaken && b.AwayUntil == 0 && b.Def.FixedUnit >= 0 && Data.Units[b.Def.FixedUnit].Eats >= 0
                && Chebyshev(b.Origin, s.Tile) <= rules.DogRadius && s.Pack.Count == 0) return (-1, b.Id);
        return (-1, -1);
    }

    /// <summary>Springer raka vägen hem och tappar det den bär. Där gömmer den sig en stund.</summary>
    private void Flee(Scout s, int soldier, int dog, int scout)
    {
        Emit(new GameEvent(GameEventKind.ChasedOff, s.Owner, soldier, scout, dog, s.Tile, s.Carrying));
        Drop(s.Tile, s.Carrying, 1);
        s.Carrying = -1;
        GoBack(s);
        if (HomeOf(s.Owner) is { } home) Lead(s, home.Entrance);
        s.State = ScoutState.Fleeing;
    }

    // ---- Katten och hunden ----

    private bool IsOnOwnLand(Scout s, ScoutRules rules)
    {
        foreach (var b in _buildings)
            if (b.Owner == s.Owner && b.Stage == BuildingStage.Done && !b.IsTaken && Chebyshev(b.Entrance, s.Tile) <= rules.LandRadius) return true;
        return false;
    }

    private void MeetEachOther(ScoutRules rules)
    {
        if (TickCount % 5 != 0) return;
        for (int i = 0; i < _scouts.Count; i++)
        for (int j = i + 1; j < _scouts.Count; j++)
        {
            if (_scouts[i] is not { } a || _scouts[j] is not { } b || !AreEnemies(a.Owner, b.Owner) || !CanMeet(a) || !CanMeet(b) || !(a.IsOut || b.IsOut)) continue;
            if (Chebyshev(a.Tile, b.Tile) > (a.IsOut && b.IsOut ? rules.MeetRadius : rules.HomeRadius)) continue;
            bool mine = IsOnOwnLand(a, rules), theirs = IsOnOwnLand(b, rules);
            // Hemma är man modig. På ingens mark jagar hunden katten, och två av samma slag ser åt varsitt håll.
            if (mine == theirs && a.IsCat == b.IsCat) continue;
            var (hunter, prey) = mine != theirs ? mine ? (a, b) : (b, a) : a.IsCat ? (b, a) : (a, b);
            // Den som har munnen full jagar ingen.
            if (hunter.Carrying >= 0) continue;
            Flee(prey, -1, -1, hunter.Owner);
            hunter.State = ScoutState.Chasing;
            hunter.Quarry = prey.Owner;
            hunter.House = -1;
            hunter.Timer = rules.ChaseTicks;
        }

        static bool CanMeet(Scout s) => s.State is not (ScoutState.Fleeing or ScoutState.Hiding or ScoutState.Chasing or ScoutState.Charging);
    }

    /// <summary>Ett steg till efter den andra, eller hem när det räcker.</summary>
    private bool KeepChasing(Scout s)
    {
        // Ett steg tar flera tick, så tiden räknas mellan stegen.
        s.Timer -= 3;
        if (s.Timer > 0 && ScoutOf(s.Quarry) is { State: ScoutState.Fleeing } prey && prey.Tile != s.Tile && Lead(s, prey.Tile)) return true;
        GoBack(s);
        return false;
    }

    // ---- Major ----

    /// <summary>
    /// Där Major är blir folk rädda: pysslingarna tappar det de bär, hönsen tappar humör, och andra som arbetar blir bitna. Med hundar i
    /// sällskap når det en ruta längre.
    /// </summary>
    private void Menace(Scout s, ScoutRules rules)
    {
        if (s.BiteTimer > 0) s.BiteTimer--;
        if (TickCount % TicksPerSecond != 0) return;
        int radius = rules.FearRadius + (s.Pack.Count > 0 ? 1 : 0);
        bool barked = false;
        foreach (var q in _people)
        {
            if (!AreEnemies(s.Owner, q.Owner) || q.Inside || q.Mood <= 0 || q.Job is PersonJob.ToHome or PersonJob.Resting || Chebyshev(q.Tile, s.Tile) > radius) continue;
            if (IsTimid(q))
            {
                if (q.Unit >= 0) Hurt(q, rules.HenScare, null);
                barked |= q.Unit >= 0 || Frighten(q, s.Tile);
            }
            // Var och en en gång: den som redan är biten har han gjort sin poäng för.
            else if (q.Role != PersonRole.Soldier && s.BiteTimer == 0 && TickCount >= q.CalmUntil && Chebyshev(q.Tile, s.Tile) <= 1)
            {
                s.BiteTimer = Data.Combat.StrikeTicks;
                q.CalmUntil = TickCount + Data.Humor!.Fright.CalmTicks;
                Emit(new GameEvent(GameEventKind.Bit, s.Owner, Target: q.Id, At: q.Tile));
                Hurt(q, rules.Bite, null);
            }
        }
        if (barked) Emit(new GameEvent(GameEventKind.Barked, s.Owner, At: s.Tile));
    }

    /// <summary>Hundarna i kojorna intill lyder honom och följer med. Kojorna är tomma tills han är hemma igen.</summary>
    private void CallDogs(Scout s, ScoutRules rules)
    {
        if (s.House < 0 || !IsKennel(_buildings[s.House]) || _buildings[s.House].Owner != s.Owner) return;
        GatherPack(s, s.Tile, rules.CallRadius);
    }

    /// <summary>Hundarna i de egna kojorna så nära rutan följer med.</summary>
    private void GatherPack(Scout s, TilePoint at, int radius)
    {
        foreach (var b in _targets)
        {
            if (b.Owner != s.Owner || !IsKennel(b) || b.Stage != BuildingStage.Done || b.IsTaken || b.AwayUntil != 0 || Chebyshev(b.Entrance, at) > radius) continue;
            b.AwayUntil = int.MaxValue;
            s._pack.Add(b.Id);
            Emit(new GameEvent(GameEventKind.DogJoined, s.Owner, Building: b.Id, At: b.Entrance));
        }
    }

    // ---- Visselpipan ----

    /// <summary>Så nära platsen dit han sprang söker Major efter någon att bita.</summary>
    private const int ChargeReach = 6;

    /// <summary>Så många rutor når hunden, som när den sitter i sin kedja.</summary>
    private const int DogReach = 2;

    /// <summary>
    /// Holger har blåst i pipan: Major släpper det han gör och springer till fienden som är närmast Holger, och hundarna ur kojorna är med.
    /// Den som är för långt bort från Holger hör inte, och den som är bortjagad eller jagar kommer inte.
    /// </summary>
    private void CallToCharge(Person hero, HeroTrick t)
    {
        if (ScoutOf(hero.Owner) is not { IsCat: false } s || !CanSendScout(hero.Owner) || Chebyshev(s.Tile, hero.Tile) > t.Hear) return;
        Person? foe = null;
        foreach (var p in _people)
            if (IsBitable(s, p) && Sees(s.Owner, p) && (foe is null || Distance(p.Tile, hero.Tile) < Distance(foe.Tile, hero.Tile))) foe = p;
        if (foe is null || !Lead(s, foe.Tile)) return;
        s.State = ScoutState.Charging;
        s.Goal = foe.Tile;
        s.House = -1;
        s.Timer = t.Ticks;
        s.BiteTimer = 0;
        GatherPack(s, hero.Tile, t.Hear);
    }

    /// <summary>Framme där det slåss: efter den närmaste soldaten en stund, och sedan hem.</summary>
    private void KeepCharging(Scout s)
    {
        if (s.Timer <= 0 || Chebyshev(s.Tile, s.Goal) > 2 * ChargeReach)
        {
            GoBack(s);
            return;
        }
        Person? foe = null;
        int nearest = ChargeReach + 1;
        foreach (var p in _people)
        {
            if (!IsBitable(s, p) || Chebyshev(p.Tile, s.Goal) > ChargeReach + DogReach || Chebyshev(p.Tile, s.Tile) is var d && d >= nearest) continue;
            (nearest, foe) = (d, p);
        }
        if (foe is not null && nearest > 1) Lead(s, foe.Tile);
    }

    /// <summary>Major och hundarna biter var sin soldat, de närmaste i tur och ordning, lika ofta som en soldat slår.</summary>
    private void BiteSoldiers(Scout s)
    {
        if (s.BiteTimer > 0) return;
        int attack = 0;
        foreach (var t in Data.Heroes.Abilities) if (t.Kind == TrickKind.Charge && t.Faction == _players[s.Owner].Faction) attack = t.Attack;
        int bites = 1 + s.Pack.Count;
        // Den som blir biten kan ge upp, och då tappar andra humör. Listan över folket ändras inte av det förrän ticket är slut.
        foreach (var p in _people)
        {
            if (bites == 0) break;
            if (!IsBitable(s, p) || Chebyshev(p.Tile, s.Tile) > DogReach) continue;
            bites--;
            s.BiteTimer = Data.Combat.StrikeTicks;
            Emit(new GameEvent(GameEventKind.Bit, s.Owner, Target: p.Id, At: p.Tile));
            Hurt(p, IntMath.Max(1, attack - Data.Units[p.Unit].Defence), null);
        }
    }

    private bool IsBitable(Scout s, Person p) =>
        p.Role == PersonRole.Soldier && p.Job == PersonJob.Soldiering && p.Mood > 0 && AreEnemies(p.Owner, s.Owner);

    private bool IsKennel(Building b) => b.Def.FixedUnit >= 0 && Data.Units[b.Def.FixedUnit].Eats >= 0;

    private void ReleasePack(Scout s)
    {
        // Hunden är i kojan igen från nästa tick (FixedDefenders).
        foreach (int id in s._pack) if (_buildings[id].AwayUntil == int.MaxValue) _buildings[id].AwayUntil = TickCount;
        s._pack.Clear();
    }

    // ---- Katten på bordet ----

    /// <summary>Sitter det en katt på bordet? Så länge äter ingen där.</summary>
    public bool HasCatOnTable(Building table)
    {
        foreach (var s in _scouts)
            if (s is { IsCat: true, State: ScoutState.Busy } && s.House == table.Id) return true;
        return false;
    }

    /// <summary>Gästen står kvar vid bordet och tittar på katten.</summary>
    private bool WaitsForCat(Person p, Building table)
    {
        if (table.Def.Table == 0 || !HasCatOnTable(table)) return false;
        StartPause(p, PauseKind.CatOnTable, TicksPerSecond);
        return true;
    }

    private void AddHumorToHash(ref StateHasher h)
    {
        h.Add(_scouts.Count);
        foreach (var s in _scouts)
        {
            h.Add(s is not null);
            s?.AddToHash(ref h);
        }
        h.Add(_nextDroppedId);
        h.Add(_dropped.Count);
        foreach (var d in _dropped) d.AddToHash(ref h);
    }
}
