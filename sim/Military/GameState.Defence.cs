using System.Collections.Generic;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim;

/// <summary>
/// Försvaret och belägringen, designdokumentet (Strid): gärdsgård och staket som bara katapulten,
/// traktorn och fläskkavalleriet slår sönder och som hantlangarna lagar, vedtraven, hundkojan,
/// råttfällorna, att ta en byggnad och segern.
/// </summary>
public sealed partial class GameState
{
    /// <summary>Högst så här många råttfällor per spelare.</summary>
    public const int MaxTraps = 10;

    /// <summary>Det en råttfälla tar.</summary>
    public const int TrapDamage = 15;

    /// <summary>En hantlangare lagar 10 hållfasthet per 10 sekunder.</summary>
    public const int RepairTicksPerPoint = 10;

    /// <summary>Fiender inom så många rutor från dörren hindrar att byggnaden tas, och håller den tagen.</summary>
    public const int CaptureRadius = 4;

    /// <summary>
    /// Så länge ska någon ha stått vid dörren innan huset byter ägare. Vanliga hus och förråd har var sin tid i units.json, och ägaren tar tillbaka sitt eget fortare.
    /// Hur många som står där och hur många gårdar som är med spelar ingen roll.
    /// </summary>
    public int TicksToTake(Building b) =>
        b.IsTaken ? Data.Combat.RetakeTicks : b.Def.IsStorage ? Data.Combat.StoreCaptureTicks : Data.Combat.CaptureTicks;

    private readonly List<Trap> _traps = new();

    /// <summary>Utlagda och planerade råttfällor. Fienden ska inte få se dem.</summary>
    public IReadOnlyList<Trap> Traps => _traps;

    /// <summary>Spelaren som har vunnit, eller -1 medan matchen pågår.</summary>
    public int Winner { get; private set; } = -1;

    /// <summary>Hur mycket byggnaden tål: gärdsgårdens hållfasthet eller humöret hos enheten i den.</summary>
    public int MaxStrength(Building b) =>
        b.Def.IsWall ? b.Def.Wall : b.Def.FixedUnit >= 0 ? Data.Units[b.Def.FixedUnit].Mood : 0;

    // ---- Gärdsgård, vedtrave och hundkoja ----

    /// <summary>Spelarens byggnader av slaget, byggplatser inräknade. Hundkojan har en gräns per läger.</summary>
    private int CountOf(byte player, BuildingDef def)
    {
        int n = 0;
        foreach (var b in _buildings)
            if (b.Owner == player && b.Def == def && b.Stage != BuildingStage.Ruined) n++;
        return n;
    }

    /// <summary>Kan soldaten slå på byggnaden? Gärdsgård och vedtrave bara den som slår sönder sånt, hunden alla.</summary>
    private bool CanHit(Person p, UnitDef u, Building b)
    {
        if (!AreEnemies(p.Owner, b.Owner) || u.Attack == 0) return false;
        if (b.Id == p.Breach) return b.Stage != BuildingStage.Ruined;
        if (b.Stage != BuildingStage.Done) return false;
        if (b.Def.IsWall) return u.BreaksWalls;
        if (b.Def.FixedUnit < 0) return false;
        var fixedUnit = Data.Units[b.Def.FixedUnit];
        if (fixedUnit.Eats >= 0) return b.AwayUntil == 0;
        return u.BreaksWalls;
    }

    /// <summary>Närmaste fiendebyggnad soldaten kan slå på inom räckhåll.</summary>
    private Building? BuildingFoeInReach(Person p, UnitDef u)
    {
        int reach = u.IsRanged ? RangeOf(p, u) : u.Reach;
        if (u.IsRanged && p.Shots <= 0) return null;
        if (p.Breach >= 0)
        {
            if (!IsBreaching(p)) p.Breach = -1;
            else if (DistanceTo(_buildings[p.Breach], p.Tile) <= reach) return _buildings[p.Breach];
        }
        Building? best = null;
        int bestDistance = int.MaxValue;
        foreach (var b in _targets)
        {
            if (!CanHit(p, u, b)) continue;
            int d = Chebyshev(p.Tile, b.Origin);
            if (d <= reach && d < bestDistance) (bestDistance, best) = (d, b);
        }
        return best;
    }

    /// <summary>Vägen är stängd: den som slår sönder gärdsgårdar går mot närmaste fiendegärdsgård.</summary>
    private bool WalkToNearestWall(Person p, UnitDef u)
    {
        if (!u.BreaksWalls) return false;
        Building? best = null;
        int bestDistance = int.MaxValue;
        foreach (var b in _targets)
        {
            if (!b.Def.IsWall || !CanHit(p, u, b)) continue;
            int d = Distance(p.Tile, b.Origin);
            if (d < bestDistance) (bestDistance, best) = (d, b);
        }
        return best is not null && Chebyshev(best.Origin, p.Tile) <= 20 && WalkTo(p, best.Origin);
    }

    private void HitBuilding(Person p, UnitDef u, Building b)
    {
        if (b.Id == p.Breach && MaxStrength(b) == 0)
        {
            HitObstacle(p, u, b);
            return;
        }
        int defence = b.Def.FixedUnit >= 0 ? Data.Units[b.Def.FixedUnit].Defence : 0;
        int damage = IntMath.Max(1, u.Attack + (p.Medal ? 1 : 0) - defence);
        if (u.IsRanged) p.Shots--;
        DamageBuilding(b, damage);
    }

    private void DamageBuilding(Building b, int damage)
    {
        b.Damage += damage;
        if (b.Damage < MaxStrength(b)) return;
        b.Damage = MaxStrength(b);
        var fixedUnit = b.Def.FixedUnit >= 0 ? Data.Units[b.Def.FixedUnit] : null;
        if (fixedUnit is { Eats: >= 0 })
        {
            // Hunden går hem och lägger sig, och kommer tillbaka utvilad.
            b.AwayUntil = TickCount + Data.Mood.RestTicks;
            return;
        }
        RuinBuilding(b);
    }

    private void RuinBuilding(Building b)
    {
        if (b.WorkerId >= 0 && FindPerson(b.WorkerId) is { } worker)
        {
            LeaveBuilding(worker);
            MakeIdle(worker);
        }
        b.WorkerId = -1;
        b.HasWorker = false;
        b.Ruin();
        for (int y = b.Origin.Y; y < b.Origin.Y + b.Def.Height; y++)
        for (int x = b.Origin.X; x < b.Origin.X + b.Def.Width; x++)
            Map.SetOccupant(new TilePoint(x, y), 0);
    }

    /// <summary>Vedtraven kastar ved på närmaste fiende inom räckhåll, hunden biter den som kommer nära.</summary>
    private void FixedDefenders()
    {
        foreach (var b in _buildings)
        {
            if (b.Def.FixedUnit < 0 || b.Stage != BuildingStage.Done || b.IsTaken) continue;
            var u = Data.Units[b.Def.FixedUnit];
            if (u.Eats >= 0)
            {
                if (b.AwayUntil > 0)
                {
                    if (TickCount < b.AwayUntil) continue;
                    b.AwayUntil = 0;
                    b.Damage = 0;
                }
                // Korv ibland: hunden äter när den har tappat mer än korven ger.
                if (Data.Food(u.Eats) is { } food && b.Damage >= food.Mood && b.TakeInput(u.Eats)) b.Damage -= food.Mood;
            }
            else if ((b.Def.Worker is not null && !b.HasWorker) || IsChurchTime) continue;
            if (b.StrikeTimer > 0)
            {
                b.StrikeTimer--;
                continue;
            }
            if (u.Ammo is { } ammo && b.InputCount(ammo.Good) == 0) continue;
            var foe = NearestEnemy(b.Owner, b.Origin, u.IsRanged ? u.Range : u.Reach);
            if (foe is null) continue;
            if (u.Ammo is { } used) b.TakeInput(used.Good);
            int defence = foe.Unit >= 0 ? Data.Units[foe.Unit].Defence : 0;
            Emit(new GameEvent(GameEventKind.HouseStrike, b.Owner, Target: foe.Id, Building: b.Id, At: foe.Tile));
            Hurt(foe, IntMath.Max(1, u.Attack - defence), null);
            b.StrikeTimer = Data.Combat.StrikeTicks;
        }
    }

    private Person? NearestEnemy(byte owner, TilePoint at, int radius)
    {
        Person? best = null;
        int bestDistance = int.MaxValue;
        foreach (var q in _people)
        {
            int d = Chebyshev(at, q.Tile);
            if (d > radius || d >= bestDistance) continue;
            if (!AreEnemies(owner, q.Owner) || q.Inside || q.Job is PersonJob.Resting or PersonJob.ToHome || q.Mood <= 0) continue;
            (bestDistance, best) = (d, q);
        }
        return best;
    }

    // ---- Hantlangarna lagar ----

    /// <summary>Närmaste skadade egna gärdsgård eller vedtrave som ingen redan lagar.</summary>
    private bool FindRepair(Person p)
    {
        Building? best = null;
        int bestDistance = int.MaxValue;
        foreach (var b in OwnBuildings(p.Owner))
        {
            if (b.Stage != BuildingStage.Done || b.Damage == 0) continue;
            if (!b.Def.IsWall && (b.Def.FixedUnit < 0 || Data.Units[b.Def.FixedUnit].Eats >= 0)) continue;
            if (CountWithTarget(PersonJob.ToRepair, PersonJob.Repairing, b.Id) > 0) continue;
            int d = Distance(p.Tile, b.Origin);
            if (d < bestDistance && CanReach(p, b.Origin)) (bestDistance, best) = (d, b);
        }
        if (best is null || !WalkTo(p, best.Origin)) return false;
        p.Job = PersonJob.ToRepair;
        p.Target = best.Id;
        return true;
    }

    private void Repair(Person p)
    {
        var b = _buildings[p.Target];
        if (b.Def.IsStorage)
        {
            WorkByHand(p, b);
            return;
        }
        if (b.Stage != BuildingStage.Done || b.Damage == 0)
        {
            MakeIdle(p);
            return;
        }
        if (++p.Timer < RepairTicksPerPoint) return;
        p.Timer = 0;
        b.Damage--;
    }

    // ---- Råttfällor ----

    private void PlanTrap(byte player, TilePoint tile)
    {
        if (!Map.Inside(tile) || !Map.IsWalkable(tile, MoveClass.Foot)) return;
        if (Map.OwnerAt(tile) != GameMap.NoOwner && Map.OwnerAt(tile) != player) return;
        int mine = 0;
        foreach (var t in _traps)
        {
            if (t.Owner == player) mine++;
            if (t.Tile == tile) return;
        }
        if (mine >= MaxTraps) return;
        _traps.Add(new Trap(player, tile));
    }

    private bool FindTrapToLay(Person p)
    {
        int best = -1, bestDistance = int.MaxValue;
        for (int i = 0; i < _traps.Count; i++)
        {
            var t = _traps[i];
            if (t.Owner != p.Owner || t.Armed || TrapTaken(t.Tile)) continue;
            int d = Distance(p.Tile, t.Tile);
            if (d < bestDistance && CanReach(p, t.Tile)) (bestDistance, best) = (d, i);
        }
        if (best < 0 || !WalkTo(p, _traps[best].Tile)) return false;
        p.Job = PersonJob.ToTrap;
        p.TargetTile = _traps[best].Tile;
        return true;
    }

    private bool TrapTaken(TilePoint tile)
    {
        foreach (var q in _people)
            if (q.Job == PersonJob.ToTrap && q.TargetTile == tile) return true;
        return false;
    }

    private void ArmTrap(Person p)
    {
        foreach (var t in _traps)
            if (t.Tile == p.TargetTile && t.Owner == p.Owner) t.Armed = true;
        MakeIdle(p);
    }

    /// <summary>Den första fienden som kliver på en gillrad fälla tappar 15 humör, och fällan är förbrukad.</summary>
    private void SpringTraps()
    {
        for (int i = _traps.Count - 1; i >= 0; i--)
        {
            var t = _traps[i];
            if (!t.Armed) continue;
            foreach (var q in _people)
            {
                if (!AreEnemies(t.Owner, q.Owner) || q.Inside || q.Tile != t.Tile || q.Job is PersonJob.Resting or PersonJob.ToHome) continue;
                Emit(new GameEvent(GameEventKind.Trap, t.Owner, Target: q.Id, At: t.Tile));
                // I språng är den dubbelt så elak, och språnget är slut.
                int damage = q.StormTicks > 0 ? 2 * TrapDamage : TrapDamage;
                if (q.StormTicks > 0) EndStorm(q);
                Hurt(q, damage, null);
                _traps.RemoveAt(i);
                break;
            }
        }
    }

    // ---- Att ta en byggnad, och segern ----

    private readonly List<Person> _inTheField = new();

    /// <summary>
    /// Har gården bara vakten från start att ställa upp med? Den slåss vid snåret och vid platserna, men tar inga hus och har ingen
    /// kafferast. Det gör först de som gården har rustat i en egen loge, och då räknas vakten till dem. Annars gick den som ville vinna
    /// på två minuter rakt på grannens stuga med alla fem från start.
    /// </summary>
    public bool HasOnlyTheWatch(byte player) => _players[player].Watch > 0 && Armed(player) == 0 && !HasBarn(player);

    /// <summary>Har gården en färdig loge? En som är tagen räknas.</summary>
    private bool HasBarn(byte player) => _buildings.Exists(b => b.Owner == player && b.Def.Barracks && b.Stage == BuildingStage.Done);

    /// <summary>
    /// Var sekund: en fiendesoldat vid dörren och ingen försvarare inom fyra rutor räknar upp mot tiden i units.json (TicksToTake),
    /// och då är byggnaden tagen. En tagen byggnad blir ägarens igen när en egen soldat har stått vid den i 20 sekunder utan att någon
    /// fiende synts.
    ///
    /// Bara människor tar hus, och tar tillbaka dem. Djuren kan stå i vägen för det ena och det andra, och jaga ut folk
    /// (Besiege), men tio gäss blir aldrig ägare till en bod. Gubben försvarar och återtar gårdens hus, men tar inga av grannens,
    /// och vakten från start gör som han (HasOnlyTheWatch).
    /// </summary>
    private void Captures()
    {
        // Soldaterna letas upp en gång, inte en gång per hus. Ingen blir soldat medan husen gås igenom.
        _inTheField.Clear();
        foreach (var q in _people)
            if (q.Role == PersonRole.Soldier && q.Job == PersonJob.Soldiering) _inTheField.Add(q);
        foreach (var b in _buildings)
        {
            if (b.Def.IsWall || b.Stage != BuildingStage.Done) continue;
            byte attacker = GameMap.NoOwner, herd = GameMap.NoOwner;
            int animal = -1;
            bool defended = false, enemyNear = false, ownNear = false;
            foreach (var q in _inTheField)
            {
                int d = Chebyshev(q.Tile, b.Entrance);
                if (d > CaptureRadius || q.Role != PersonRole.Soldier || q.Job != PersonJob.Soldiering) continue;
                bool takes = Data.Units[q.Unit].TakesHouses;
                if (!AreEnemies(q.Owner, b.Owner))
                {
                    defended = true;
                    ownNear |= takes;
                }
                else
                {
                    enemyNear = true;
                    // Gubben tar platser, och folket tar hus. Annars är matchen slut när den ena gubben har slagit den andra vid stugan.
                    if (d > 1 || Data.Units[q.Unit].Household || (takes && HasOnlyTheWatch(q.Owner))) continue;
                    if (takes) attacker = q.Owner;
                    else (herd, animal) = (q.Owner, q.Unit);
                }
            }
            if (b.Def.FixedUnit >= 0 && b.AwayUntil == 0 && (b.Def.Worker is null || b.HasWorker)) defended = true;

            Besiege(b, defended || b.IsTaken ? GameMap.NoOwner : herd, animal);
            if (b.IsTaken)
            {
                // Ägaren återtar den med en egen soldat vid dörren och ingen fiende i närheten.
                b.CaptureTicks = enemyNear || !ownNear ? 0 : b.CaptureTicks + TicksPerSecond;
                if (b.CaptureTicks >= TicksToTake(b))
                {
                    b.TakenBy = GameMap.NoOwner;
                    b.CaptureTicks = 0;
                    Emit(new GameEvent(GameEventKind.Retaken, b.Owner, Building: b.Id, At: b.Entrance));
                }
                continue;
            }
            if (attacker == GameMap.NoOwner || defended)
            {
                b.CaptureTicks = 0;
                b.CaptureBy = GameMap.NoOwner;
                continue;
            }
            if (b.CaptureBy != attacker)
            {
                // Den som kommer efter en annan börjar om på tiden.
                b.CaptureTicks = 0;
                Emit(new GameEvent(GameEventKind.CaptureStarted, attacker, Building: b.Id, At: b.Entrance));
            }
            b.CaptureBy = attacker;
            // Man tar inte ett hus medan klockorna ringer.
            if (!IsChurchTime) b.CaptureTicks += TicksPerSecond;
            if (b.CaptureTicks >= TicksToTake(b)) TakeBuilding(b, attacker);
        }
        _inTheField.Clear();
    }

    /// <summary>
    /// Djur vid dörren och ingen som försvarar: när de har stått där en stund (chase_out_seconds) går den som arbetar i det hem,
    /// och så länge de står kvar blir ingen annan långvarig heller. Lagren rör de inte, och rekryterna i logen är
    /// inte rädda för gäss. I ett uppdrag kan huset räknas som förlorat när de har hållit det länge nog (GoalKind.Keep).
    /// </summary>
    private void Besiege(Building b, byte herd, int animal)
    {
        if (b.SiegeBy != herd) b.SiegeTicks = 0;
        b.SiegeBy = herd;
        if (herd == GameMap.NoOwner) return;
        b.SiegeTicks += TicksPerSecond;
        if (b.SiegeTicks % Data.Combat.ChaseOutTicks != 0 || b.WorkerId < 0 || FindPerson(b.WorkerId) is not { Inside: true } worker) return;
        GiveUp(worker);
        Emit(new GameEvent(GameEventKind.ChasedOut, herd, worker.Id, Building: b.Id, At: b.Entrance, Unit: animal));
    }

    /// <summary>Arbetaren går hem sur, lagren ligger på marken och byggnaden står tom.</summary>
    private void TakeBuilding(Building b, byte by)
    {
        if (b.WorkerId >= 0 && FindPerson(b.WorkerId) is { } worker)
        {
            LeaveBuilding(worker);
            GiveUp(worker);
        }
        foreach (var p in _people)
        {
            if (p.Owner != b.Owner || !p.Inside || p.Target != b.Id) continue;
            if (p.Job is PersonJob.InBarracks)
            {
                LeaveBuilding(p);
                GiveUp(p);
            }
        }
        b.Plunder(by);
        _players[by].BuildingsTaken++;
        Emit(new GameEvent(GameEventKind.Taken, by, Building: b.Id, At: b.Entrance));
    }

    /// <summary>
    /// En spelare har förlorat när alla förråd (bodarna och stugan) är tagna och inga soldater finns kvar
    /// som inte är på väg hem. När bara en spelare är kvar, eller ett lag, har den vunnit, och faller de sista samtidigt den
    /// som har tagit flest hus.
    /// </summary>
    private void CheckVictory()
    {
        if (Winner >= 0) return;
        if (IsBattlefield)
        {
            CheckLastStanding();
            return;
        }
        int last = -1;
        bool manySides = false;
        foreach (var player in _players)
        {
            if (player.Defeated) continue;
            bool hasStore = false, allTaken = true, soldiers = false;
            foreach (var b in _buildings)
            {
                if (b.Owner != player.Id || !b.Def.IsStorage || b.Stage != BuildingStage.Done) continue;
                hasStore = true;
                if (!b.IsTaken) allTaken = false;
            }
            foreach (var p in _people)
                // Gubbens följe kommer alltid tillbaka, så med det i räkningen tog en förlorad match aldrig slut.
                if (p.Owner == player.Id && p.Role == PersonRole.Soldier && p.Job is PersonJob.Soldiering or PersonJob.Idle or PersonJob.ToEat or PersonJob.Eating && !(p.Unit >= 0 && Data.Units[p.Unit].Retinue))
                {
                    soldiers = true;
                    break;
                }
            if (hasStore && allTaken && !soldiers)
            {
                player.Defeated = true;
                player.DefeatedAt = TickCount;
                continue;
            }
            if (hasStore || soldiers)
            {
                manySides |= last >= 0 && AreEnemies(last, player.Id);
                last = player.Id;
            }
        }
        bool someoneLost = false;
        foreach (var player in _players) someoneLost |= player.Defeated;
        if (!someoneLost || manySides) return;
        if (last >= 0) Winner = last;
        // De sista föll i samma sekund: den som har tagit flest hus vinner, och av lika den med lägst nummer.
        else
            foreach (var player in _players)
                if (player.Defeated && player.DefeatedAt == TickCount && (Winner < 0 || player.BuildingsTaken > _players[Winner].BuildingsTaken)) Winner = player.Id;
    }

    private void AddDefenceToHash(ref StateHasher h)
    {
        h.Add(Winner);
        h.Add(_traps.Count);
        foreach (var t in _traps)
        {
            h.Add(t.Owner);
            h.Add(t.Tile.X);
            h.Add(t.Tile.Y);
            h.Add(t.Armed);
        }
    }
}
