using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim;

/// <summary>Kan gruppen göra reträtt nu, och annars varför inte?</summary>
public enum RetreatStatus : byte { Ready, NotThisUnit, Resting, OnBreak, InChurch, NoFuel, NoFoeNear, NoRoom }

/// <summary>Vad som håller kvar en soldat som får en vanlig order att gå: ingenting, någon som står intill, eller någon att skjuta på.</summary>
public enum Hold : byte { None, Melee, Shooting }

/// <summary>
/// Reträtten: en omvänd stormning, och det enda som får loss en grupp som har låst sig i en strid. Alla vänder ryggen till och springer
/// rakt bort från fienden, var och en för sig, och ställer upp sig igen en bit bort med ansiktet mot fienden. Det tar en stund att vända
/// sig om, och då slår fienden fritt i ryggen: den som träffas stannar och slåss igen. Den som är snabbare hinner ifatt på vägen, och
/// efteråt är de andfådda som efter en stormning. Gruppen måste vila innan den kan göra om det.
///
/// Den som skjuter går inte heller på en vanlig order, så länge en fiende är inom skotthåll. Därför kan den göra reträtt redan på det
/// avståndet, och då hinner den ofta undan innan någon är framme. Annars gäller detsamma för den som för de andra.
///
/// Farten och andfåddheten är stormningens (rules.storm i data/units.json), resten står i rules.retreat. En vanlig order att gå får ingen
/// loss, och datorn använder inte reträtten (docs/beslut.md, 31 december 2026).
/// </summary>
public sealed partial class GameState
{
    private RetreatRules Retreating => Data.Combat.Retreat;

    public bool CanRetreat(byte player, int group) => RetreatStatusOf(player, group) == RetreatStatus.Ready;

    public RetreatStatus RetreatStatusOf(byte player, int group)
    {
        if (OwnGroup(player, group) is not { } g || Data.Units[g.Unit] is { Hero: true } or { Server: true } or { Fixed: not null } || Retreating.Ticks <= 0) return RetreatStatus.NotThisUnit;
        if (TickCount < g.RetreatReadyAt) return RetreatStatus.Resting;
        if (g.StillUntil > TickCount) return RetreatStatus.OnBreak;
        if (IsChurchTime) return RetreatStatus.InChurch;
        if (!IsLocked(g) && !IsFoeNear(g, RetreatReach(g))) return RetreatStatus.NoFoeNear;
        if (OutOfFuel(g)) return RetreatStatus.NoFuel;
        return RetreatPlace(g, AwayFromTheFoe(g)) is null ? RetreatStatus.NoRoom : RetreatStatus.Ready;
    }

    /// <summary>
    /// Är det någon i gruppen som inte går på en vanlig order? Då går det alltid att göra reträtt, om de inte vilar, har rast eller är
    /// instängda. Knappen, raden om gruppen och krysset på kartan frågar alla efter samma sak (HoldOf).
    /// </summary>
    public bool IsLocked(Group g)
    {
        foreach (int m in g.Members)
            if (FindPerson(m) is { } p && HoldOf(p) != Hold.None) return true;
        return false;
    }

    /// <summary>
    /// Vad som skulle hålla kvar soldaten om gruppen fick order att gå nu. Det ska vara samma svar som UpdateSoldier ger: den som har en
    /// fiende inom räckhåll står kvar och slåss, den som skjuter står kvar så länge den den siktar på är inom skotthåll, och någon som
    /// arbetar håller bara kvar den som inte har någon soldat i sikte (FindFoe).
    /// </summary>
    public Hold HoldOf(Person p)
    {
        if (p.Role != PersonRole.Soldier || p.Job != PersonJob.Soldiering || p.RetreatTicks > 0) return Hold.None;
        var u = Data.Units[p.Unit];
        if (u.Hero || u.Server || u.Attack <= 0) return Hold.None;
        bool shoots = u.IsRanged && p.Shots > 0;
        // Den som inte kan slåss utan skott går, vem som än står intill, och den som har nya skott i närheten.
        if (u.IsRanged && !shoots && (u.Melee <= 0 || AmmoNearby(p, u))) return Hold.None;
        bool beside = false, worker = false, seen = false, inRange = false;
        foreach (var q in _people)
        {
            if (!IsTarget(p, q)) continue;
            int d = Chebyshev(p.Tile, q.Tile);
            if (q.Role != PersonRole.Soldier)
            {
                worker |= d <= CivilianReach;
                continue;
            }
            beside |= d <= u.Reach;
            seen |= d <= IntMath.Max(Data.Combat.Sight, u.Range) || q.Id == p.Foe;
            inRange |= d <= u.Range;
        }
        if (p.Foe >= 0 && FindPerson(p.Foe) is { } foe && IsTarget(p, foe))
        {
            // Den som redan slåss med någon som arbetar fortsätter med det, också när det kommer soldater.
            if (foe.Role != PersonRole.Soldier) seen &= Chebyshev(p.Tile, foe.Tile) > CivilianReach;
            // Den som redan siktar på en soldat byter inte, och går när den är utom skotthåll.
            else if (shoots) beside &= inRange = Chebyshev(p.Tile, foe.Tile) <= u.Range;
        }
        if (beside || worker && !seen) return Hold.Melee;
        return shoots && inRange ? Hold.Shooting : Hold.None;
    }

    /// <summary>Så nära ska fienden vara för att gruppen ska kunna göra reträtt: inom skotthåll för den som skjuter.</summary>
    public int RetreatReach(Group g) => Shoots(g) ? IntMath.Max(Retreating.Reach, Data.Units[g.Unit].Range) : Retreating.Reach;

    /// <summary>Har någon i gruppen skott kvar?</summary>
    private bool Shoots(Group g)
    {
        if (!Data.Units[g.Unit].IsRanged) return false;
        foreach (int m in g.Members)
            if (FindPerson(m) is { Job: PersonJob.Soldiering, Shots: > 0 }) return true;
        return false;
    }

    private bool IsFoeNear(Group g, int reach)
    {
        foreach (int m in g.Members)
        {
            if (FindPerson(m) is not { Job: PersonJob.Soldiering } p) continue;
            foreach (var q in _people)
                if (AreEnemies(q.Owner, p.Owner) && TakesRoom(q) && Chebyshev(p.Tile, q.Tile) <= reach) return true;
        }
        return false;
    }

    private bool OutOfFuel(Group g)
    {
        if (Data.Units[g.Unit].Fuel is null) return false;
        foreach (int m in g.Members)
            if (FindPerson(m) is { Fuel: > 0 }) return false;
        return true;
    }

    /// <summary>Hållet rakt bort från fienderna som är nära, räknat från var och en i gruppen. Står de runt om är det bort från dit gruppen är vänd.</summary>
    private int AwayFromTheFoe(Group g)
    {
        int x = 0, y = 0, reach = RetreatReach(g);
        foreach (int m in g.Members)
        {
            if (FindPerson(m) is not { Job: PersonJob.Soldiering } p) continue;
            foreach (var q in _people)
            {
                // En soldat i närheten, eller den som arbetar och står intill.
                bool soldier = q.Role == PersonRole.Soldier;
                if (!AreEnemies(q.Owner, p.Owner) || (soldier ? !TakesRoom(q) : !IsTarget(p, q)) || Chebyshev(p.Tile, q.Tile) > (soldier ? reach : CivilianReach)) continue;
                x += q.Tile.X - p.Tile.X;
                y += q.Tile.Y - p.Tile.Y;
            }
        }
        return (Group.DirectionTo(default, new TilePoint(x, y), g.Facing) + 4) % 8;
    }

    /// <summary>
    /// Där de ställer upp sig: så långt bakåt det går, högst Distance rutor. Är det skogen, vattnet eller kartans kant bakom dem springer
    /// de snett bakåt i stället. Null när det inte går att komma ens halvvägs.
    /// </summary>
    private TilePoint? RetreatPlace(Group g, int back)
    {
        var move = Data.Units[g.Unit].Vehicle ? MoveClass.Vehicle : MoveClass.Foot;
        bool Open(TilePoint t) => Map.Inside(t) && Map.IsWalkable(t, move);
        var from = MiddleInField(g);
        TilePoint? best = null;
        int longest = Retreating.Distance / 2 - 1;
        int side = g.Mirrored ? 7 : 1;
        for (int i = 0; i < 3; i++)
        {
            int way = (back + i switch { 0 => 0, 1 => side, _ => 8 - side }) % 8;
            var ((dx, dy), (ax, ay)) = (Group.Directions[way], Group.Directions[(way + 2) % 8]);
            // Snett är varje ruta en halv gång till så lång.
            bool slant = dx != 0 && dy != 0;
            // Går det att ta sig runt rutan, på den ena eller den andra sidan? Ett träd springer man runt, men inte en gärdsgård eller en bäck.
            bool Around(TilePoint t) => slant
                ? Open(new TilePoint(t.X, t.Y - dy)) && Open(new TilePoint(t.X + dx, t.Y)) || Open(new TilePoint(t.X - dx, t.Y)) && Open(new TilePoint(t.X, t.Y + dy))
                : Open(new TilePoint(t.X + ax, t.Y + ay)) || Open(new TilePoint(t.X - ax, t.Y - ay));
            int steps = slant ? Retreating.Distance * Pathfinder.Straight / Pathfinder.Diagonal : Retreating.Distance;
            TilePoint? last = null;
            int length = 0;
            for (int k = 1; k <= steps; k++)
            {
                var t = new TilePoint(from.X + k * dx, from.Y + k * dy);
                if (Open(t)) (last, length) = (t, slant ? k * Pathfinder.Diagonal / Pathfinder.Straight : k);
                else if (!Around(t)) break;
            }
            if (last is null || length <= longest) continue;
            (best, longest) = (last, length);
        }
        return best;
    }

    /// <summary>Mitten av dem som är ute i fält. Den som är hemma och äter drar inte platsen åt sitt håll.</summary>
    private TilePoint MiddleInField(Group g)
    {
        int x = 0, y = 0, n = 0;
        foreach (int m in g.Members)
        {
            if (FindPerson(m) is not { Job: PersonJob.Soldiering } p) continue;
            x += p.Tile.X;
            y += p.Tile.Y;
            n++;
        }
        return n == 0 ? g.Anchor : new TilePoint((2 * x + (g.FromTheEast ? n : n - 1)) / (2 * n), (2 * y + n) / (2 * n));
    }

    private void RetreatGroup(byte player, int id)
    {
        if (!CanRetreat(player, id)) return;
        var g = _groups[id];
        int back = AwayFromTheFoe(g);
        if (RetreatPlace(g, back) is not { } place) return;
        // En marsch för sig, också när flera grupper får ordern på en gång: ingen håller takten med någon annan, och ingen ställer upp sig på vägen.
        (g.Order, g.Target, g.Anchor, g.Facing) = (GroupOrder.Move, -1, place, (back + 4) % 8);
        (g.March, g.OrderedAt, g.IsNewOrder) = (++_marches, -1, false);
        DropRoute(g);
        g.RetreatReadyAt = TickCount + Retreating.RestTicks;
        // Först när de har hämtat andan går det att storma.
        g.StormReadyAt = IntMath.Max(g.StormReadyAt, TickCount + Retreating.Ticks + Storming.WindedTicks);
        foreach (int m in g.Members)
        {
            if (FindPerson(m) is not { Job: PersonJob.Soldiering } p || p.Pause == PauseKind.LinedUp) continue;
            EndPause(p);
            p.RetreatTicks = Retreating.Ticks;
            p.StormTicks = p.Timer = p.WaitTicks = 0;
            p.OnSignal = false;
        }
        Emit(new GameEvent(GameEventKind.Retreat, player, Target: g.Id, At: GroupCenter(g), Unit: g.Unit));
    }

    /// <summary>Har soldaten fått ordern men inte hunnit vända sig om än?</summary>
    private bool IsTurningToRetreat(Person p) => p.RetreatTicks > Retreating.Ticks - Retreating.TurnTicks;

    /// <summary>Framme, upphunnen eller med en ny order. Den som har hunnit springa är andfådd.</summary>
    private void EndRetreat(Person p)
    {
        if (p.RetreatTicks <= 0) return;
        if (!IsTurningToRetreat(p)) p.WindedTicks = IntMath.Max(p.WindedTicks, Storming.WindedTicks);
        p.RetreatTicks = 0;
    }

    /// <summary>En ny order gäller i stället för reträtten.</summary>
    private void EndRetreat(Group g)
    {
        foreach (int m in g.Members)
            if (FindPerson(m) is { } p) EndRetreat(p);
    }
}
