using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim;

/// <summary>Kan gruppen storma nu, och annars varför inte?</summary>
public enum StormStatus : byte { Ready, NotThisUnit, Resting, OnBreak, InChurch, NoFoeNear, Locked }

/// <summary>
/// Att storma. Gruppen springer de sista rutorna mot fienden, var och en så fort hen kan, och det första slaget är mycket
/// hårdare. Kavalleriet knuffar dessutom den träffade ett steg bakåt. Priset: ledet löses upp, de är andfådda efteråt (långsammare
/// och lättare att slå), och gruppen måste vila innan den kan göra om det. Räcker inte språnget fram är det bara priset kvar.
/// Den som springer rakt på ett garde som står still med högafflarna fram, in i en gärdsgård eller i en råttfälla gör sig illa.
/// Siffrorna står i data/units.json (rules.storm, storm, pushes, braces).
/// </summary>
public sealed partial class GameState
{
    private StormRules Storming => Data.Combat.Storm;

    /// <summary>Så länge måste den som tar emot ett språng ha stått still.</summary>
    private const int BraceTicks = 15;

    public bool CanStorm(byte player, int group) => StormStatusOf(player, group) == StormStatus.Ready;

    public StormStatus StormStatusOf(byte player, int group)
    {
        if (OwnGroup(player, group) is not { } g) return StormStatus.NotThisUnit;
        if (RestStatusOf(g) is var rest && rest != StormStatus.Ready) return rest;
        return NearestFoe(g, out bool free) > Storming.Reach ? StormStatus.NoFoeNear : free ? StormStatus.Ready : StormStatus.Locked;
    }

    /// <summary>Hindrar något gruppen från att storma, hur nära fienden än är?</summary>
    private StormStatus RestStatusOf(Group g)
    {
        if (Data.Units[g.Unit].Storm <= 0 || Storming.Ticks <= 0) return StormStatus.NotThisUnit;
        if (TickCount < g.StormReadyAt) return StormStatus.Resting;
        if (g.StillUntil > TickCount) return StormStatus.OnBreak;
        return IsChurchTime ? StormStatus.InChurch : StormStatus.Ready;
    }

    /// <summary>
    /// Står soldaten redo att storma, om en fiende kommer nära nog? Bilden visar det med hållningen (PersonView.Falld.cs), och
    /// StormStatusOf frågar samma sak om gruppen, så att de aldrig säger olika. Hur nära fienden är vet den som frågar: bilden får bara
    /// räkna dem som syns. Frågan ändrar ingenting.
    /// </summary>
    public bool IsPoised(Person p) =>
        p.Role == PersonRole.Soldier && p.Job == PersonJob.Soldiering && p.Group >= 0 && p.StepProgress >= p.StepTotal && p.StormTicks == 0
        && p.WindedTicks == 0 && p.Pause != PauseKind.LinedUp && RestStatusOf(_groups[p.Group]) == StormStatus.Ready;

    /// <summary>Rutorna till den fiendesoldat som är närmast någon i gruppen. free är sant när någon i gruppen inte har en fiende intill sig.</summary>
    private int NearestFoe(Group g, out bool free)
    {
        int nearest = int.MaxValue;
        free = false;
        foreach (int m in g.Members)
        {
            if (FindPerson(m) is not { Job: PersonJob.Soldiering } p) continue;
            int near = int.MaxValue;
            foreach (var q in _people)
                if (AreEnemies(q.Owner, p.Owner) && TakesRoom(q)) near = IntMath.Min(near, Chebyshev(p.Tile, q.Tile));
            free |= near > 1;
            nearest = IntMath.Min(nearest, near);
        }
        return nearest;
    }

    private void StormGroup(byte player, int id)
    {
        if (!CanStorm(player, id)) return;
        var g = _groups[id];
        if (g.Order == GroupOrder.Move)
        {
            if (NearestEnemyOf(g) is not { } enemy) return;
            StartAttack(g, enemy);
        }
        g.StormReadyAt = TickCount + Storming.RestTicks;
        foreach (int m in g.Members)
        {
            if (FindPerson(m) is not { Job: PersonJob.Soldiering } p || p.Pause == PauseKind.LinedUp || HasFoeBeside(p)) continue;
            StartStorm(p, signal: false);
        }
        Emit(new GameEvent(GameEventKind.Storm, player, Target: g.Id, At: GroupCenter(g), Unit: g.Unit));
    }

    private void StartStorm(Person p, bool signal)
    {
        EndPause(p);
        p.RetreatTicks = 0;
        p.StormTicks = Storming.Ticks;
        p.OnSignal = signal;
        p.WindedTicks = p.StrikeTimer = p.Timer = p.WaitTicks = 0;
    }

    private Group? NearestEnemyOf(Group g)
    {
        Group? best = null;
        int nearest = int.MaxValue;
        var from = GroupMiddle(g);
        foreach (var q in _people)
        {
            if (!AreEnemies(q.Owner, g.Owner) || !TakesRoom(q) || q.Group < 0 || Distance(from, q.Tile) is var d && d >= nearest) continue;
            (nearest, best) = (d, _groups[q.Group]);
        }
        return best;
    }

    private bool HasFoeBeside(Person p)
    {
        foreach (var q in _people)
            if (AreEnemies(q.Owner, p.Owner) && TakesRoom(q) && Chebyshev(p.Tile, q.Tile) <= 1) return true;
        return false;
    }

    /// <summary>Ett tick av språnget, framåt eller bakåt, eller av att hämta andan.</summary>
    private void CatchBreath(Person p)
    {
        if (p.WindedTicks > 0) p.WindedTicks--;
        if (p.StormTicks > 0 && --p.StormTicks == 0) EndStorm(p);
        if (p.RetreatTicks == 1) EndRetreat(p);
        else if (p.RetreatTicks > 0) p.RetreatTicks--;
    }

    private void EndStorm(Person p)
    {
        p.StormTicks = 0;
        p.WindedTicks = p.OnSignal ? 0 : Storming.WindedTicks;
        p.OnSignal = false;
    }

    /// <summary>
    /// Står soldaten så att en stormning framifrån får högafflarna emot sig? Bilden visar det med den fällda gaffeln (PersonView), och
    /// IsMetByForks frågar samma sak när någon kommer springande, så att de aldrig säger olika. Den som redan måttar mot en som är på väg fram i språng är fortfarande beredd på den. Frågan ändrar ingenting.
    /// </summary>
    public bool IsBraced(Person p) => IsBraced(p, against: p.Foe >= 0 && FindPerson(p.Foe) is { StormTicks: > 0 } comes ? comes : null);

    /// <summary>against: den som kommer springande. Den som redan slåss med någon annan har inte tid, men med just den går det bra.</summary>
    private bool IsBraced(Person p, Person? against) =>
        p.Role == PersonRole.Soldier && Data.Units[p.Unit].Braces && p.StepProgress >= p.StepTotal && TickCount - p.LastStepAt >= BraceTicks
        && p.WindedTicks == 0 && p.Pause != PauseKind.LinedUp
        && !(p.Foe >= 0 && p.Foe != against?.Id && p.CombatTicks > 0 && FindPerson(p.Foe) is { } other && Chebyshev(other.Tile, p.Tile) <= 1);

    /// <summary>
    /// Fram till fienden i språng. Svarar ja när den andre tog emot med vapnet: då är det den som sprang som får slaget, och hens eget
    /// blir inget av.
    /// </summary>
    internal bool IsMetByForks(Person p, Person foe)
    {
        if (!IsBraced(foe, against: p) || IsFlanked(foe, p.Tile)) return false;
        Emit(new GameEvent(GameEventKind.Crash, p.Owner, p.Id, foe.Id, At: p.Tile));
        Emit(new GameEvent(GameEventKind.Strike, foe.Owner, foe.Id, p.Id, At: p.Tile));
        foe.CombatTicks = CombatHold;
        foe.StrikeTimer = Data.Combat.StrikeTicks;
        p.StrikeTimer = Data.Combat.StrikeTicks;
        Hurt(p, OnField(Damage(foe, 2 * Data.Units[foe.Unit].Attack + 2, p, flank: false)), foe);
        return true;
    }

    /// <summary>Knuffar den träffade ett steg bakåt. Finns det ingen plats bakom tar det i stället hårdare.</summary>
    private void Push(Person by, Person q, int storm)
    {
        if (q.Role != PersonRole.Soldier || q.Mood <= 0 || Data.Units[q.Unit].Vehicle || Data.Units[q.Unit].Hero || q.StepProgress < q.StepTotal) return;
        var back = new TilePoint(q.Tile.X + IntMath.Sign(q.Tile.X - by.Tile.X), q.Tile.Y + IntMath.Sign(q.Tile.Y - by.Tile.Y));
        if (!Map.Inside(back) || !Map.IsWalkable(back, MoveClass.Foot) || _soldiersOn[Map.Index(back)] > 0)
        {
            Hurt(q, OnField(storm / 2), by);
            return;
        }
        int facing = q.Facing;
        StopWalking(q);
        PeopleOnTile[Map.Index(q.Tile)]--;
        PeopleOnTile[Map.Index(back)]++;
        NoteStep(q, q.Tile, back);
        (q.From, q.Tile, q.Facing) = (q.Tile, back, facing);
        (q.StepProgress, q.StepTotal) = (0, PushSteps * EffectiveSpeed(q));
        q.StrikeTimer = IntMath.Max(q.StrikeTimer, SwingTicks + PushSteps);
    }

    /// <summary>Så många tick tar det att bli knuffad en ruta.</summary>
    private const int PushSteps = 4;

    /// <summary>
    /// Den som stormar mot en fiende som inte går att nå springer rakt fram, och tar det stopp i en gärdsgård gör det ont. Svarar nej när något
    /// annat är i vägen.
    /// </summary>
    private bool RunBlindly(Person p, UnitDef u, Person foe)
    {
        var next = new TilePoint(p.Tile.X + IntMath.Sign(foe.Tile.X - p.Tile.X), p.Tile.Y + IntMath.Sign(foe.Tile.Y - p.Tile.Y));
        if (Map.OccupantAt(next) is > 0 and var occupant && _buildings[occupant - 1].Def.IsWall)
        {
            StopWalking(p);
            TurnTo(p, next);
            EndStorm(p);
            Emit(new GameEvent(GameEventKind.Crash, p.Owner, p.Id, At: p.Tile));
            Hurt(p, OnField(Storming.CrashMood), null);
            return true;
        }
        if (!Map.IsWalkable(next, MoveOf(p)) || !WalkTo(p, next)) return false;
        FollowPath(p, u);
        return true;
    }

    // ---- Datorn ----

    /// <summary>
    /// Datorn stormar när den närmaste fienden är tre till fem rutor bort och minst halva gruppen är med, men inte rakt på ett garde som
    /// står och väntar. Aldrig på väg till samlingsplatsen: då skulle marschen bli ett anfall, och gruppen ge sig av utan de andra.
    /// onlyBusy: bara mot en fiende som redan slåss eller själv kommer i språng.
    /// </summary>
    internal void StormWhenItPays(byte player, bool onlyBusy = false)
    {
        foreach (var g in _groups)
        {
            if (g.Owner != player || g.IsEmpty || g.InBattle || g.Order == GroupOrder.Move || !CanStorm(player, g.Id) || NearestFoe(g, out _) is < 3 or > 5) continue;
            if (NearestEnemyOf(g) is not { } enemy || (Data.Units[enemy.Unit].Braces && enemy is { Order: GroupOrder.Idle, InBattle: false })) continue;
            if (onlyBusy && !enemy.InBattle && !IsStorming(enemy)) continue;
            var at = GroupMiddle(enemy);
            int near = 0;
            foreach (int m in g.Members)
                if (FindPerson(m) is { } p && Chebyshev(p.Tile, at) <= Storming.Reach) near++;
            if (near * 2 >= g.Members.Count) StormGroup(player, g.Id);
        }
    }

    private bool IsStorming(Group g)
    {
        foreach (int m in g.Members)
            if (FindPerson(m) is { StormTicks: > 0 }) return true;
        return false;
    }
}
