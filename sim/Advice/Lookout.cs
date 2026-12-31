using System.Collections.Generic;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Sim.Advice;

/// <summary>
/// En grannes armé på väg mot spelaren. Groups är dess grupper, Men och Animals hur många, At den största gruppen, House
/// huset de flesta ska ta (eller -1) och Seconds ungefär när de första är framme. ToThicket: de ska till snåret som ett uppdrag
/// gäller, och inte till gården.
/// </summary>
public sealed record Approach(byte Enemy, IReadOnlyList<int> Groups, int Men, int Animals, TilePoint At, int House, int Seconds, bool ToThicket = false)
{
    public int Count => Men + Animals;
}

/// <summary>Ett varsel. IsNew: armén har just lämnat sin gård. Annars har den valt vilket hus den går mot.</summary>
public sealed record Warning(Approach Army, bool IsNew);

/// <summary>
/// Utkiken: säger till när en grannes armé lämnar sin gård på väg mot spelarens, och när den går mot ett visst hus. Gäller
/// både datorn och människor, och var och en ser bara det som är på väg mot den egna gården. Som rådgivaren läser den bara,
/// och samma tillstånd i samma ordning ger samma varsel. Vad som är "på väg" står i GameState.IsApproaching. Med valet Bara det
/// man ser räknas bara de grupper som någon av de egna ser.
/// </summary>
public sealed class Lookout
{
    /// <summary>Så länge efter ett varsel kommer inget nytt om samma granne, och så länge gäller ett varsel om ett hus.</summary>
    public const int Quiet = 90 * GameState.TicksPerSecond, HouseQuiet = 45 * GameState.TicksPerSecond;

    /// <summary>Färre än så är en utflykt, om de inte har fått order att ta ett hus. En dator går inte på utflykt.</summary>
    public const int Least = 3;

    private readonly byte _player;
    private readonly List<int> _seen = new();             // grupper som är varslade
    private readonly List<(int House, int Tick)> _houses = new();
    private readonly int[] _last = NewClock(), _lastHouse = NewClock(), _lastSeen = NewClock(); // per granne

    public Lookout(byte player) => _player = player;

    private static int[] NewClock()
    {
        var ticks = new int[8];
        System.Array.Fill(ticks, -Quiet);
        return ticks;
    }

    /// <summary>Arméerna som är på väg just nu, en per granne.</summary>
    public static List<Approach> Approaching(GameState s, byte player)
    {
        var found = new List<Approach>();
        for (byte enemy = 0; enemy < s.Players.Count; enemy++)
        {
            if (!s.AreEnemies(player, enemy) || s.Players[enemy].Defeated) continue;
            var groups = new List<int>();
            int men = 0, animals = 0, most = 0, seconds = int.MaxValue, house = -1, sent = 0;
            TilePoint at = default;
            bool elsewhere = true;
            foreach (var g in s.Groups)
            {
                if (g.Owner != enemy || !s.IsApproaching(g, player) || !s.Sees(player, g)) continue;
                groups.Add(g.Id);
                elsewhere &= s.IsGoingToHeldPlace(g, player);
                if (s.Data.Units[g.Unit].Retinue) continue;
                if (s.Data.Units[g.Unit].TakesHouses) men += g.Members.Count;
                else animals += g.Members.Count;
                if (g.Members.Count > most) (most, at) = (g.Members.Count, s.GroupCenter(g));
                int away = s.SecondsAway(g, player);
                if (away < seconds) seconds = away;
                if (g.Order == Military.GroupOrder.AttackBuilding && g.Members.Count > sent) (sent, house) = (g.Members.Count, g.Target);
            }
            if (groups.Count > 0) found.Add(new Approach(enemy, groups, men, animals, at, house, seconds, elsewhere));
        }
        return found;
    }

    /// <summary>Anropas ungefär en gång i sekunden. Svarar ett varsel när det finns ett nytt.</summary>
    public Warning? Update(GameState s, List<Approach> approaching)
    {
        int tick = s.TickCount;
        Warning? result = null;
        foreach (var army in approaching)
        {
            // Ingen har varit på väg på en stund: nästa gång är ett nytt anfall.
            if (tick - _lastSeen[army.Enemy] >= Quiet) _seen.RemoveAll(id => s.Groups[id].Owner == army.Enemy);
            _lastSeen[army.Enemy] = tick;
            if (result is not null) continue;

            bool fresh = false;
            foreach (int id in army.Groups) fresh |= !_seen.Contains(id);
            if (fresh && (army.Count >= Least || army.House >= 0 || s.Computer(army.Enemy) is not null))
            {
                foreach (int id in army.Groups) if (!_seen.Contains(id)) _seen.Add(id);
                if (tick - _last[army.Enemy] >= Quiet)
                {
                    _last[army.Enemy] = tick;
                    if (army.House >= 0) Note(army, tick);
                    result = new Warning(army, IsNew: true);
                    continue;
                }
            }
            if (army.House < 0 || tick - _lastHouse[army.Enemy] < HouseQuiet || _houses.Exists(h => h.House == army.House && tick - h.Tick < Quiet)) continue;
            Note(army, tick);
            result = new Warning(army, IsNew: false);
        }
        return result;
    }

    private void Note(Approach army, int tick)
    {
        _lastHouse[army.Enemy] = tick;
        _houses.RemoveAll(h => h.House == army.House);
        _houses.Add((army.House, tick));
    }
}
