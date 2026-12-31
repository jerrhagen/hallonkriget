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
/// Striden, designdokumentet (Strid). Varje soldat slår var 2:a sekund mot sin fiende. Skada är
/// anfall minus försvar, minst 1, och dubbel i flank och rygg. Avståndsvapen träffar slumpvis inom
/// en ruta från målet. Skräms sänker humöret utan att slå, dubbelt för höns och pysslingar.
/// En soldat som överlever tre sammanstötningar får en medalj och +1 i anfall.
/// </summary>
public sealed partial class GameState
{
    /// <summary>Så länge efter ett slag räknas man som i strid.</summary>
    private int CombatHold => Data.Combat.StrikeTicks * 2;

    private void ResolveCombat()
    {
        CoffeeBreak();
        ChurchTime();
        foreach (var p in _people)
        {
            if (p.Role != PersonRole.Soldier) continue;
            if (p.StrikeTimer > 0) p.StrikeTimer--;
            if (p.CombatTicks > 0 && --p.CombatTicks == 0 && p.Job == PersonJob.Soldiering) SurvivedClash(p);
        }

        foreach (var p in _people)
        {
            if (p.Role != PersonRole.Soldier || p.Job != PersonJob.Soldiering || p.StrikeTimer > 0) continue;
            if (p.StepProgress < p.StepTotal || p.PauseTicks > 0 || IsInChurch(p)) continue;
            var u = Data.Units[p.Unit];
            if (p.Foe < 0)
            {
                if (p.FoeBuilding < 0) continue;
                var b = _buildings[p.FoeBuilding];
                if (!CanHit(p, u, b) || (b.Id == p.Breach ? DistanceTo(b, p.Tile) : Chebyshev(p.Tile, b.Origin)) > (u.IsRanged ? RangeOf(p, u) : u.Reach) || (u.IsRanged && p.Shots <= 0)) continue;
                Emit(new GameEvent(u.IsRanged ? GameEventKind.Shot : GameEventKind.Strike, p.Owner, p.Id, Building: b.Id, At: b.Origin));
                HitBuilding(p, u, b);
                p.StrikeTimer = Data.Combat.StrikeTicks;
                BurnFuel(p, u);
                continue;
            }
            if (FindPerson(p.Foe) is not { } foe || !IsTarget(p, foe)) continue;
            int d = Chebyshev(p.Tile, foe.Tile);
            if (u.IsRanged && p.Shots > 0)
            {
                if (d > RangeOf(p, u) || TakesAim(p, foe)) continue;
                Shoot(p, u, foe);
            }
            else
            {
                int attack = u.IsRanged ? u.Melee : u.Attack;
                bool storm = p.StormTicks > 0;
                if (attack == 0 || d > u.Reach || !HasFooting(p) || (!storm && TakesAim(p, foe))) continue;
                TurnTo(p, foe.Tile);
                if (storm)
                {
                    EndStorm(p);
                    p.CombatTicks = CombatHold;
                    if (IsMetByForks(p, foe)) continue;
                    attack += u.Storm;
                    Emit(new GameEvent(GameEventKind.Shock, p.Owner, p.Id, foe.Id, At: foe.Tile));
                }
                Emit(new GameEvent(GameEventKind.Strike, p.Owner, p.Id, foe.Id, At: foe.Tile));
                Hurt(foe, Damage(p, attack, foe, flank: true), p);
                if (storm && u.Pushes) Push(p, foe, u.Storm);
                // Den som just fick ett slag av sin motståndare hinner inte slå i samma ögonblick: de slår varannan gång.
                if (foe.Foe == p.Id && foe.StrikeTimer <= SwingTicks) foe.StrikeTimer = SwingTicks + 1;
            }
            // Lite olika långt mellan slagen, annars slår ledet i takt. I snitt är det strike_seconds.
            p.StrikeTimer = Data.Combat.StrikeTicks + Rng.Range(-2, 2);
            p.CombatTicks = CombatHold;
            BurnFuel(p, u);
        }

        FixedDefenders();
        SpringTraps();
        if (TickCount % TicksPerSecond == 0)
        {
            Scare();
            Captures();
            CheckVictory();
        }
        RemoveLeavers();
    }

    /// <summary>
    /// Den som just har kommit i strid måttar först, olika länge. Den som smyger sig på någon som är vänd åt ett annat håll slår direkt.
    /// </summary>
    private bool TakesAim(Person p, Person foe)
    {
        if (p.CombatTicks > 0) return false;
        p.CombatTicks = CombatHold;
        if (foe.Role != PersonRole.Soldier || IsFlanked(foe, p.Tile)) return false;
        p.StrikeTimer = Rng.Range(SwingTicks, 2 * SwingTicks);
        return true;
    }

    /// <summary>Ligger rutan vid sidan av eller bakom soldaten?</summary>
    private static bool IsFlanked(Person p, TilePoint from)
    {
        var (fx, fy) = Group.Directions[p.Facing];
        return (from.X - p.Tile.X) * fx + (from.Y - p.Tile.Y) * fy <= 0;
    }

    /// <summary>Anfall minus försvar, minst 1. Medaljen och syltens bonus lägger till. Flank och rygg ger dubbelt.</summary>
    private int Damage(Person attacker, int strength, Person target, bool flank)
    {
        int attack = strength + (attacker.Medal ? 1 : 0) + (attacker.AttackBonusTicks > 0 ? Data.BonusPercent(FoodBonus.Attack) : 0);
        int defence = target.Unit >= 0 ? Data.Units[target.Unit].Defence : 0;
        if (target.WindedTicks > 0) defence = IntMath.Max(0, defence - Storming.WindedDefence);
        int damage = IntMath.Max(1, attack - defence);
        if (flank && target.Group >= 0 && IsFlanked(target, attacker.Tile)) damage *= 2;
        return damage;
    }

    /// <summary>
    /// Ett skott: träffar en slumpad ruta inom en ruta från målet, och den första fienden som står där.
    /// Katapultens vedlass sprider sig och träffar alla fiender inom Splash rutor från nedslaget.
    /// Salthagelbössan träffar målet en gång av tre, och då ger den träffade upp direkt. Den andra gubben tål mer (HeroHit).
    /// </summary>
    private void Shoot(Person p, UnitDef u, Person foe)
    {
        p.Shots--;
        if (u.HitOneIn > 0)
        {
            bool hit = Rng.Next(u.HitOneIn) == 0;
            Emit(new GameEvent(GameEventKind.Shot, p.Owner, p.Id, hit ? foe.Id : -1, At: foe.Tile));
            if (hit) Hurt(foe, IsHero(foe) ? u.HeroHit : foe.Mood, p);
            return;
        }
        bool hitAny = false;
        var tile = new TilePoint(foe.Tile.X + Rng.Range(-1, 1), foe.Tile.Y + Rng.Range(-1, 1));
        foreach (var q in _people)
        {
            if (Chebyshev(q.Tile, tile) > u.Splash || !IsTarget(p, q)) continue;
            Emit(new GameEvent(GameEventKind.Shot, p.Owner, p.Id, q.Id, At: tile));
            hitAny = true;
            Hurt(q, Damage(p, u.Attack, q, flank: false), p);
            if (u.Splash == 0) return;
        }
        if (!hitAny) Emit(new GameEvent(GameEventKind.Shot, p.Owner, p.Id, At: tile));
    }

    /// <summary>Drar humör. En soldat som blir slagen slår tillbaka. Vid noll ger man upp.</summary>
    private void Hurt(Person target, int damage, Person? attacker)
    {
        if (target.Mood <= 0 || target.Job is PersonJob.ToHome or PersonJob.Resting) return;
        if (target.Pause != PauseKind.LinedUp) EndPause(target);
        target.Mood -= damage;
        if (target.Role == PersonRole.Soldier)
        {
            // Överrumplad: hen måste få upp räfsan innan hen kan slå tillbaka.
            if (target.Job == PersonJob.Eating || target is { Job: PersonJob.ToEat, IsMoving: false }) MakeIdle(target); // reser sig från bordet
            if (target.CombatTicks == 0) target.StrikeTimer = IntMath.Max(target.StrikeTimer, Rng.Range(SwingTicks, SwingTicks + 3));
            target.CombatTicks = CombatHold;
            // Kaffedrängen slår inte tillbaka. Med en fiende hon aldrig släpper räknades hon som i strid för alltid, och spärrade sin ruta.
            if (attacker is not null && target.Foe < 0 && !Data.Units[target.Unit].Server && !WalksAway(target)) target.Foe = attacker.Id;
        }
        if (target.Mood <= 0) GiveUp(target);
    }

    /// <summary>
    /// Gäss väser, traktorn bullrar och hunden i kojan skäller, en gång per sekund. Den som hör flera
    /// blir lika rädd som av den värsta av dem: tio gäss skrämmer fler, men inte var och en mer.
    /// </summary>
    private void Scare()
    {
        var sources = new List<(byte Owner, TilePoint Tile, ScareDef Scare)>();
        foreach (var p in _people)
            if (p.Role == PersonRole.Soldier && p.Job == PersonJob.Soldiering && Data.Units[p.Unit].Scare is { } s) sources.Add((p.Owner, p.Tile, s));
        foreach (var b in _buildings)
            if (b.Def.FixedUnit >= 0 && b.Stage == BuildingStage.Done && b.AwayUntil == 0 && !b.IsTaken
                && Data.Units[b.Def.FixedUnit].Scare is { } s) sources.Add((b.Owner, b.Origin, s));
        if (sources.Count == 0) return;
        foreach (var q in _people)
        {
            if (q.Inside || q.Mood <= 0 || q.Job is PersonJob.Resting or PersonJob.ToHome) continue;
            bool timid = IsTimid(q);
            int worst = 0;
            var from = q.Tile;
            foreach (var (owner, tile, scare) in sources)
                if (owner != q.Owner && scare.PerSecond > worst && (timid || !scare.TimidOnly) && Chebyshev(tile, q.Tile) <= scare.Radius)
                    (worst, from) = (scare.PerSecond, tile);
            // Hönsen tappar dubbelt. Pysslingarna hör det andra inte bryr sig om (hunden, traktorn), men tappar inte mer än andra.
            if (worst > 0) Hurt(q, q.Unit >= 0 && timid ? worst * 2 : worst, null);
            if (worst > 0) Frighten(q, from);
        }
    }

    /// <summary>Höns och pysslingar är extra känsliga för skräms.</summary>
    private bool IsTimid(Person q) =>
        q.Unit >= 0 ? Data.Units[q.Unit].Timid : q.Role == PersonRole.Carrier && _players[q.Owner].Faction == Faction.Torpet;

    private void SurvivedClash(Person p)
    {
        p.Clashes++;
        if (p.Clashes >= Data.Combat.MedalAfter) p.Medal = true;
    }

    /// <summary>
    /// En soldat som ger upp lämnar sin grupp. Djur går hem till sitt hus och syns inte mer. Den som
    /// red eller körde blir en rekryt utan utrustning, som först vilar hemma. Gubben kommer tillbaka som gubbe.
    /// </summary>
    private void SoldierGivesUp(Person p)
    {
        var u = Data.Units[p.Unit];
        LeaveGroup(p);
        p.Foe = -1;
        p.CombatTicks = 0;
        _players[p.Owner].SoldiersLost++;
        if (IsFighter(p) && _players[p.Owner].Watch > 0) _players[p.Owner].Watch--;
        if (u.Hero)
        {
            p.StormTicks = p.WindedTicks = 0;
            p.OnSignal = false;
            HeroLeaves(p);
            return;
        }
        if (u.Recruits == 0)
        {
            _players[p.Owner].AnimalsLost++;
            RemovePerson(p);
            return;
        }
        p.Role = PersonRole.Recruit;
        p.Unit = -1;
        // Räfsan följer med hem och läggs i stugan, som det en bärare hade i händerna. Uppdragen är räknade utan det.
        if (u.KeepsGear && Mission is null && !IsBattlefield) (p.Carrying, p.CarryingCount) = (u.Gear[0].Good, u.Gear[0].Count);
        p.Speed = WalkSpeed;
        p.Shots = 0;
        p.Fuel = 0;
        p.Clashes = 0;
        p.Medal = false;
        p.StormTicks = p.WindedTicks = 0;
        p.OnSignal = false;
    }

    /// <summary>För tester: ett slag utan någon som slår.</summary>
    internal void HurtForTest(Person p, int damage)
    {
        Hurt(p, damage, null);
        RemoveLeavers();
    }
}
