using System;
using System.Collections.Generic;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim;

/// <summary>
/// Närstriden, man mot man, som i förebilden: en soldat per ruta, och ingen går igenom en fiende. Den som har en fiende intill
/// sig stannar och slåss. Annars går hen kortaste vägen till en ledig ruta intill någon, runt sina egna och runt fiendens led,
/// så att den som inte får plats framför kommer i flanken. Vem som slår vem jämnas ut så att det blir par.
/// Slagen räknas i GameState.Combat.cs.
/// </summary>
public sealed partial class GameState
{
    /// <summary>Så långt runt sig letar en soldat en plats i närstriden, i rutor.</summary>
    private const int MeleeReach = 9;

    private const int Window = 2 * MeleeReach + 1;

    // ---- Vem som är var ----

    /// <summary>
    /// Soldaten på rutan (id + 1), hur många som är där, och vems. Den som är på väg in räknas dit. Görs om i början av varje tick
    /// och hålls i takt medan soldaterna går, så det behövs inte i Hash().
    /// </summary>
    private int[] _soldierAt = Array.Empty<int>();
    private byte[] _soldiersOn = Array.Empty<byte>(), _soldierOwner = Array.Empty<byte>();

    /// <summary>Rutan i närstriden som en soldat är på väg till (id + 1), så att två av samma sida inte väljer samma.</summary>
    private int[] _claimed = Array.Empty<int>();

    /// <summary>Rutorna där något står i de fyra ovanför. Bara de nollställs i nästa tick: på en stor karta kostade det annars mer än striden.</summary>
    private readonly List<int> _noted = new();

    private void NoteSoldiers()
    {
        if (_soldierAt.Length == 0)
        {
            _soldierAt = new int[Map.TileCount];
            _soldiersOn = new byte[Map.TileCount];
            _soldierOwner = new byte[Map.TileCount];
            _claimed = new int[Map.TileCount];
        }
        else
        {
            foreach (int tile in _noted) _soldierAt[tile] = _soldiersOn[tile] = 0;
            foreach (int tile in _noted) _claimed[tile] = 0;
            _noted.Clear();
        }
        foreach (var p in _people) p.Pursuers = 0;
        foreach (var p in _people)
        {
            if (!TakesRoom(p)) continue;
            Enter(p, Map.Index(p.Tile));
            if (p.Foe < 0) continue;
            if (FindPerson(p.Foe) is { } foe) foe.Pursuers++;
            if (PathGoal(p) is { } goal && p.PathIndex < p.Path.Count - 1) Claim(p, goal);
        }
    }

    /// <summary>En soldat ute på kartan. Den som har gett upp är bara på väg hem och är inte i vägen för någon.</summary>
    private static bool TakesRoom(Person p) => p.Role == PersonRole.Soldier && !p.Inside && p.Job is not (PersonJob.ToHome or PersonJob.Resting);

    private void Enter(Person p, int tile)
    {
        if (_soldiersOn[tile]++ == 0) _noted.Add(tile);
        if (_soldierAt[tile] != 0) return;
        _soldierAt[tile] = p.Id + 1;
        _soldierOwner[tile] = p.Owner;
    }

    private void Claim(Person p, TilePoint t)
    {
        ref int who = ref _claimed[Map.Index(t)];
        if (who != 0) return;
        who = p.Id + 1;
        _noted.Add(Map.Index(t));
    }

    /// <summary>Soldaten tar ett steg: kartan över vem som är var följer med.</summary>
    private void NoteStep(Person p, TilePoint from, TilePoint to)
    {
        int a = Map.Index(from), b = Map.Index(to);
        if (_soldiersOn[a] > 0) _soldiersOn[a]--;
        if (_soldierAt[a] == p.Id + 1) _soldierAt[a] = 0;
        Enter(p, b);
        p.Facing = Group.DirectionTo(from, to, p.Facing);
        p.LastStepAt = TickCount;
    }

    /// <summary>Står det en fiende på rutan, eller är på väg in i den?</summary>
    private bool IsHeldByEnemy(Person p, TilePoint t)
    {
        int i = Map.Index(t);
        return _soldiersOn[i] > 0 && AreEnemies(_soldierOwner[i], p.Owner);
    }

    /// <summary>Ledig för den här soldaten: ingen annan soldat är där.</summary>
    private bool IsFree(Person p, int tile) => _soldiersOn[tile] == 0 || (_soldiersOn[tile] == 1 && _soldierAt[tile] == p.Id + 1);

    /// <summary>
    /// Får soldaten kliva dit? Aldrig in till en fiende, och inte snett mellan två rutor där någon av dem är en fiendes: det
    /// vore att tränga sig igenom ledet.
    /// </summary>
    private bool IsBarred(Person p, TilePoint from, TilePoint to)
    {
        if (IsHeldByEnemy(p, to)) return true;
        if (from.X == to.X || from.Y == to.Y) return false;
        return IsHeldByEnemy(p, new TilePoint(from.X, to.Y)) || IsHeldByEnemy(p, new TilePoint(to.X, from.Y));
    }

    // ---- Motståndaren ----

    /// <summary>
    /// Den bästa fienden inom räckhåll för den som slåss på nära håll, eller null. Helst den som redan slåss med mig, rakt framför och
    /// utan andra på sig. Den man har byter man bara om en annan passar tydligt bättre, så att leden löser upp sig i par.
    /// </summary>
    private Person? OpponentInReach(Person p, UnitDef u)
    {
        Person? best = null;
        int bestScore = int.MaxValue;
        for (int dy = -u.Reach; dy <= u.Reach; dy++)
        for (int dx = -u.Reach; dx <= u.Reach; dx++)
        {
            var t = new TilePoint(p.Tile.X + dx, p.Tile.Y + dy);
            if (!Map.Inside(t) || !IsHeldByEnemy(p, t) || _soldierAt[Map.Index(t)] is not (> 0 and var who)) continue;
            if (FindPerson(who - 1) is not { } q || !IsTarget(p, q)) continue;
            int others = q.Pursuers - (p.Foe == q.Id ? 1 : 0);
            int score = 4 * others + (dx != 0 && dy != 0 ? 3 : 0) - (q.Foe == p.Id ? 7 : 0) - (p.Foe == q.Id ? 4 : 0);
            // Lika bra: den lägsta. Rutorna gås igenom i samma ordning för alla, så ordningen får inte avgöra vems sida som gynnas.
            if (score < bestScore || (score == bestScore && best is not null && Turn(p, q) < Turn(p, best))) (bestScore, best) = (score, q);
        }
        return best;
    }

    /// <summary>Hur långt soldaten måste vända sig för att se den andre, i åttondels varv.</summary>
    private static int Turn(Person p, Person q)
    {
        int d = IntMath.Abs(Group.DirectionTo(p.Tile, q.Tile, p.Facing) - p.Facing);
        return IntMath.Min(d, 8 - d);
    }

    /// <summary>
    /// Två par som slår i kors, snett förbi varandra, byter motståndare så att alla fyra får någon rakt framför sig.
    /// </summary>
    private void Uncross(Person p, Person foe)
    {
        int dx = foe.Tile.X - p.Tile.X, dy = foe.Tile.Y - p.Tile.Y;
        if (IntMath.Abs(dx) != 1 || IntMath.Abs(dy) != 1 || foe.Foe != p.Id || p.StrikeTimer <= SwingTicks) return;
        var (a, b) = (StandingAt(new TilePoint(p.Tile.X + dx, p.Tile.Y)), StandingAt(new TilePoint(p.Tile.X, p.Tile.Y + dy)));
        if (a is null || b is null || a.Foe != b.Id || b.Foe != a.Id || (a.Owner == p.Owner) == (b.Owner == p.Owner)) return;
        var (mate, other) = a.Owner == p.Owner ? (a, b) : (b, a);
        if (other.Owner != foe.Owner) return;
        (p.Foe, other.Foe) = (other.Id, p.Id);
        (mate.Foe, foe.Foe) = (foe.Id, mate.Id);
    }

    private Person? StandingAt(TilePoint t) => Map.Inside(t) && _standing[Map.Index(t)] is > 0 and var who ? FindPerson(who - 1) : null;

    /// <summary>Så nära fienden, i rutor, lämnar en anfallande grupp sin formation och var och en söker upp en motståndare.</summary>
    private const int ChargeDistance = 3;

    /// <summary>Fienden byts inte mitt i en ansats.</summary>
    private const int SwingTicks = 6;

    /// <summary>
    /// Slåss på nära håll. Svarar ja när soldaten är upptagen med det, och nej när hen ska följa gruppens order. mayMove är falskt när
    /// gruppen marscherar eller har rast: då slåss hen bara med den som står intill.
    /// </summary>
    private bool FightHandToHand(Person p, UnitDef u, bool mayMove)
    {
        var old = p.Foe >= 0 && FindPerson(p.Foe) is { } had && IsTarget(p, had) && Chebyshev(p.Tile, had.Tile) <= u.Reach ? had : null;
        var close = old is not null && p.StrikeTimer is > 0 and <= SwingTicks && old.Role == PersonRole.Soldier ? old
            // Den som står lugnt ser sig bara om då och då (CurrentFoe), så det går att överrumpla någon bakifrån.
            : p.Foe < 0 && p.CombatTicks == 0 && p.Timer > 0 ? null : OpponentInReach(p, u);
        close ??= old ?? CurrentFoe(p, u);
        p.Foe = close?.Id ?? -1;
        if (close is null) return false;
        if (Chebyshev(p.Tile, close.Tile) <= u.Reach && (!mayMove || HasFooting(p)))
        {
            StopWalking(p);
            Uncross(p, close);
            TurnTo(p, FindPerson(p.Foe)!.Tile);
            return true;
        }
        // På väg till anfall håller ledet ihop tills det är nära eller någon har börjat slåss.
        // Den som stormar springer på en gång, och ett garde som står kvar väntar in dem med högafflarna fram.
        var g = _groups[p.Group];
        if (p.StormTicks > 0) return mayMove && CloseIn(p, u, close);
        if (u.Braces && g.Order == GroupOrder.Idle && !g.InBattle && Chebyshev(p.Tile, close.Tile) > u.Reach && close is { Role: PersonRole.Soldier, CombatTicks: 0 }) return false;
        if (g.Order is GroupOrder.AttackGroup or GroupOrder.AttackBuilding && !g.InBattle && Chebyshev(p.Tile, close.Tile) > ChargeDistance
            && Paths.CanReach(p.Tile, close.Tile, MoveOf(p)) && (!u.BreaksWalls || BuildingFoeInReach(p, u) is null)) return false;
        return mayMove && CloseIn(p, u, close);
    }

    private static void TurnTo(Person p, TilePoint to) => p.Facing = Group.DirectionTo(p.Tile, to, p.Facing);

    // ---- Vägen fram ----

    private readonly int[] _cost = new int[Window * Window];
    private readonly int[] _cameFrom = new int[Window * Window];
    private readonly bool[] _done = new bool[Window * Window];
    private readonly List<int>[] _byCost = NewBuckets();

    /// <summary>Den dyraste vägen som är värd att gå: ungefär tolv rutor.</summary>
    private const int LongestWay = 130;

    private static List<int>[] NewBuckets()
    {
        var b = new List<int>[LongestWay + Pathfinder.Diagonal + 1];
        for (int i = 0; i < b.Length; i++) b[i] = new List<int>();
        return b;
    }

    /// <summary>Så många tick väntar den som inte får plats innan hen letar igen.</summary>
    private const int LookAgain = 5;

    /// <summary>
    /// Går mot en ledig ruta intill en fiende. Vägen går aldrig förbi någon som står intill, så den som är på väg runt till flanken
    /// håller sig utanför ledet. Är allt fullt ställer hen sig så nära hen kommer och väntar på sin tur.
    /// </summary>
    private bool CloseIn(Person p, UnitDef u, Person foe)
    {
        if (p.PathIndex >= p.Path.Count - 1 && p.Timer > 0)
        {
            p.Timer--;
            TurnTo(p, foe.Tile);
            return true;
        }
        var (spot, against, wait, full) = FindPlace(p, foe);
        if (spot is { } place)
        {
            if (against is not null && against.Id != p.Foe)
            {
                foe.Pursuers--;
                against.Pursuers++;
                p.Foe = against.Id;
            }
            Claim(p, place);
            TakeWay(p, place);
            FollowPath(p, u);
            return true;
        }
        bool open = Paths.CanReach(p.Tile, foe.Tile, MoveOf(p));
        if (!open && p.StormTicks > 0 && RunBlindly(p, u, foe)) return true;
        if (open && full)
        {
            if (wait is { } near && near != p.Tile)
            {
                TakeWay(p, near);
                FollowPath(p, u);
            }
            else Await(p, foe);
            return true;
        }
        // En mur eller sjön är emellan, men det går en väg runt.
        if (open && (PathGoal(p) == foe.Tile && p.PathIndex < p.Path.Count - 1 || WalkTo(p, foe.Tile)))
        {
            if (p.PathIndex < p.Path.Count - 1 && _standing[Map.Index(p.Path[p.PathIndex + 1])] != 0) Await(p, foe);
            else FollowPath(p, u);
            return true;
        }
        // Fienden står bakom en stängd mur. Den som kan slår sönder muren, de andra följer gruppens order.
        p.Foe = -1;
        if (!u.BreaksWalls || BuildingFoeInReach(p, u) is not null || !WalkToObstacle(p, u, foe.Tile)) return false;
        FollowPath(p, u);
        return true;
    }

    /// <summary>Får inte plats: står kvar, vänd mot fienden, och letar igen om en stund.</summary>
    private static void Await(Person p, Person foe)
    {
        StopWalking(p);
        p.Timer = LookAgain;
        TurnTo(p, foe.Tile);
    }

    /// <summary>
    /// Letar i rutorna runt omkring, billigast väg först. Spot är rutan att slåss från och Against den som är där, Wait den ruta som är närmast
    /// fienden när alla sådana är upptagna, och Full säger att det är de egna som är i vägen.
    /// </summary>
    private (TilePoint? Spot, Person? Against, TilePoint? Wait, bool Full) FindPlace(Person p, Person foe)
    {
        var move = MoveOf(p);
        // Gården i öster letar spegelvänt, så att ingen sida oftare kommer runt.
        int mirror = IsInTheEast(p.Owner) ? -1 : 1;
        int left = p.Tile.X - mirror * MeleeReach, top = p.Tile.Y - MeleeReach;
        Array.Fill(_cost, int.MaxValue);
        Array.Clear(_done);
        foreach (var b in _byCost) b.Clear();
        int start = MeleeReach * Window + MeleeReach;
        _cost[start] = 0;
        _cameFrom[start] = -1;
        _byCost[0].Add(start);

        int spot = -1, wait = -1, bestScore = int.MaxValue, bestWait = int.MaxValue;
        Person? against = null;
        bool full = false;
        for (int c = 0; c <= LongestWay && c < bestScore; c++)
        for (int k = 0; k < _byCost[c].Count; k++)
        {
            int n = _byCost[c][k];
            if (_done[n]) continue;
            _done[n] = true;
            var t = At(n);
            int tile = Map.Index(t);
            bool free = IsFree(p, tile) && !IsClosedTower(t, p) && _claimed[tile] is var who && (who == 0 || who == p.Id + 1 || !IsMine(p, who - 1));
            if (Beside(p, t, out var enemy, out int pressure))
            {
                full = true;
                if (free && c + pressure < bestScore) (spot, bestScore, against) = (n, c + pressure, enemy);
                // Den som står intill en fiende slåss. Härifrån går ingen vidare.
                if (n != start) continue;
            }
            else if (free && Chebyshev(t, foe.Tile) * 100 + c is var near && near < bestWait) (wait, bestWait) = (n, near);

            int x = n % Window, y = n / Window;
            for (int d = 0; d < 8; d++)
            {
                int dx = StepX[d], dy = StepY[d];
                if (x + dx is < 0 or >= Window || y + dy is < 0 or >= Window) continue;
                int m = n + dy * Window + dx;
                int cost = c + (dx != 0 && dy != 0 ? Pathfinder.Diagonal : Pathfinder.Straight);
                if (_done[m] || cost >= _cost[m] || cost > LongestWay) continue;
                var to = At(m);
                if (!Map.Inside(to) || !Map.IsWalkable(to, move)) continue;
                if (dx != 0 && dy != 0 && (!Map.IsWalkable(new TilePoint(t.X, to.Y), move) || !Map.IsWalkable(new TilePoint(to.X, t.Y), move))) continue;
                // Den som går räknas inte: hen är borta när jag kommer dit. Utom på nästa steg.
                if (IsBarred(p, t, to)) continue;
                if (_soldiersOn[Map.Index(to)] > 0 && (n == start || _standing[Map.Index(to)] != 0))
                {
                    full |= Chebyshev(to, foe.Tile) <= 3;
                    continue;
                }
                _cost[m] = cost;
                _cameFrom[m] = n;
                _byCost[cost].Add(m);
            }
        }
        return (spot >= 0 ? At(spot) : null, against, wait >= 0 ? At(wait) : null, full);

        TilePoint At(int n) => new(left + mirror * (n % Window), top + n / Window);
    }

    private static readonly int[] StepX = { 1, 0, 0, -1, 1, 1, -1, -1 }, StepY = { 0, 1, -1, 0, 1, -1, 1, -1 };

    private bool IsMine(Person p, int id) => FindPerson(id) is { } q && !AreEnemies(q.Owner, p.Owner);

    /// <summary>
    /// Står någon fiende intill rutan? enemy är den som är bäst att ta sig an därifrån, och pressure hur mycket sämre rutan är för att den fienden
    /// redan har andra på sig, eller för att man står snett.
    /// </summary>
    private bool Beside(Person p, TilePoint t, out Person? enemy, out int pressure)
    {
        (enemy, pressure) = (null, int.MaxValue);
        for (int d = 0; d < 8; d++)
        {
            var at = new TilePoint(t.X + StepX[d], t.Y + StepY[d]);
            if (!Map.Inside(at) || !IsHeldByEnemy(p, at) || _soldierAt[Map.Index(at)] is not (> 0 and var who)) continue;
            if (FindPerson(who - 1) is not { } q || !IsTarget(p, q)) continue;
            int others = q.Pursuers - (p.Foe == q.Id ? 1 : 0);
            int score = 12 * others + (d >= 4 ? 6 : 0);
            if (score < pressure) (enemy, pressure) = (q, score);
        }
        return enemy is not null;
    }

    /// <summary>Tar vägen som FindPlace just hittade till rutan.</summary>
    private void TakeWay(Person p, TilePoint to)
    {
        p.Path.Clear();
        p.PathIndex = 0;
        p.StepProgress = p.StepTotal = 0;
        p.From = p.Tile;
        int mirror = IsInTheEast(p.Owner) ? -1 : 1;
        int left = p.Tile.X - mirror * MeleeReach, top = p.Tile.Y - MeleeReach;
        for (int n = (to.Y - top) * Window + mirror * (to.X - left); n >= 0; n = _cameFrom[n]) p.Path.Add(new TilePoint(left + mirror * (n % Window), top + n / Window));
        p.Path.Reverse();
    }

    // ---- Att gå förbi ----

    /// <summary>Så länge väntar en soldat på att en av de egna flyttar sig, innan hen tränger sig förbi.</summary>
    private const int Patience = 25;

    /// <summary>
    /// Är nästa steg spärrat? En soldat går aldrig igenom en fiende, och aldrig in på en ruta där en av de egna slåss. På sista biten till ett
    /// anfall håller var och en sin ruta, så att ledet är ett led när det kommer fram; på en vanlig marsch får de gå om varandra. Den som är
    /// spärrad går runt om det går.
    /// </summary>
    private bool IsInTheWay(Person p, TilePoint next)
    {
        if (!IsBarred(p, p.Tile, next))
        {
            if (p.Job != PersonJob.Soldiering || _soldiersOn[Map.Index(next)] == 0) return false;
            bool fight = FightsSoldier(p) || FindPerson(_soldierAt[Map.Index(next)] - 1) is { } mate && FightsSoldier(mate);
            bool attack = p.Group >= 0 && _groups[p.Group] is { NextOnRoute: null, Order: GroupOrder.AttackGroup or GroupOrder.AttackBuilding };
            if (!fight && (!attack || p.WaitTicks >= Patience)) return false;
        }
        // Letar inte i varje tick: den som är i vägen flyttar sig kanske.
        if (++p.WaitTicks % LookAgain == 0) GoAround(p);
        return true;
    }

    /// <summary>Den som jagar ut arbetare räknas inte: annars stängde hen en öppning mellan två hus för hela armén.</summary>
    private bool FightsSoldier(Person p) => p.Foe >= 0 ? FindPerson(p.Foe) is { Role: PersonRole.Soldier } : p.CombatTicks > 0;

    /// <summary>Lägger om vägen förbi det som spärrar, till den första rutan därefter som är fri. Går det inte är vägen som förut.</summary>
    private void GoAround(Person p)
    {
        int free = p.PathIndex + 1;
        while (free < p.Path.Count && _soldiersOn[Map.Index(p.Path[free])] > 0) free++;
        if (free >= p.Path.Count) return;
        var rest = p.Path.GetRange(free + 1, p.Path.Count - free - 1);
        if (FindDetour(p, p.Path[free])) p.Path.AddRange(rest);
    }

    private bool FindDetour(Person p, TilePoint to)
    {
        if (Chebyshev(p.Tile, to) > MeleeReach) return false;
        var move = MoveOf(p);
        int left = p.Tile.X - MeleeReach, top = p.Tile.Y - MeleeReach;
        Array.Fill(_cameFrom, int.MinValue);
        int start = MeleeReach * Window + MeleeReach, end = (to.Y - top) * Window + to.X - left;
        var queue = new Queue<int>();
        queue.Enqueue(start);
        _cameFrom[start] = -1;
        while (queue.Count > 0 && _cameFrom[end] == int.MinValue)
        {
            int n = queue.Dequeue(), x = n % Window, y = n / Window;
            var t = new TilePoint(left + x, top + y);
            for (int d = 0; d < 8; d++)
            {
                if (x + StepX[d] is < 0 or >= Window || y + StepY[d] is < 0 or >= Window) continue;
                int m = n + StepY[d] * Window + StepX[d];
                var next = new TilePoint(t.X + StepX[d], t.Y + StepY[d]);
                if (_cameFrom[m] != int.MinValue || !Map.Inside(next) || !Map.IsWalkable(next, move) || IsBarred(p, t, next) || _soldiersOn[Map.Index(next)] > 0) continue;
                if (d >= 4 && (!Map.IsWalkable(new TilePoint(t.X, next.Y), move) || !Map.IsWalkable(new TilePoint(next.X, t.Y), move))) continue;
                _cameFrom[m] = n;
                queue.Enqueue(m);
            }
        }
        if (_cameFrom[end] == int.MinValue) return false;
        p.Path.Clear();
        p.PathIndex = 0;
        for (int n = end; n >= 0; n = _cameFrom[n]) p.Path.Add(new TilePoint(left + n % Window, top + n / Window));
        p.Path.Reverse();
        return true;
    }
}
