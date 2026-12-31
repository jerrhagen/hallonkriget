using System.Collections.Generic;
using System.Linq;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;

namespace Hallonkriget.Sim.Replay;

/// <summary>
/// Jämför två repriser av samma match och säger var de skiljer sig först. Efter en avvikelse i
/// multiplayer har varje spelare sin egen reprisfil; det här är sättet att hitta felet i dem.
///
/// Tre saker jämförs: kommandona, kontrollsummorna som spelarna sparade, och en ny uppspelning av båda
/// här. Är kommandona lika men de sparade summorna olika räknade en av datorerna fel, och uppspelningen
/// visar vilken: den vars summor inte går att få fram igen. Alla tick är GameState.TickCount efter ticket,
/// utom FirstCommandTick, som är ticket då kommandot körs. -1 betyder att ingen skillnad finns.
/// </summary>
public sealed class ReplayComparison
{
    /// <summary>Varför repriserna inte är från samma match, eller null.</summary>
    public string? DifferentMatch { get; private init; }

    /// <summary>Första tick där spelarna inte har samma kommandon.</summary>
    public int FirstCommandTick { get; private init; } = -1;

    /// <summary>Första tick där de sparade kontrollsummorna skiljer sig.</summary>
    public int FirstChecksumTick { get; private init; } = -1;

    /// <summary>Sista tick före den första skillnaden där båda sparade samma kontrollsumma. Felet ligger däremellan.</summary>
    public int LastEqualChecksumTick { get; private init; }

    /// <summary>Om repriserna gick att spela upp med speldatan här.</summary>
    public bool Played { get; private init; }

    /// <summary>Första tick där tillstånden skiljer sig när båda spelas upp här. Bara olika kommandon ger det.</summary>
    public int FirstStateTick { get; private init; } = -1;

    /// <summary>Första sparade kontrollsumma i den första reprisen som uppspelningen inte får fram.</summary>
    public int FirstWrongInA { get; private init; } = -1;

    /// <summary>Samma för den andra reprisen.</summary>
    public int FirstWrongInB { get; private init; } = -1;

    /// <summary>Hur långt båda repriserna räcker.</summary>
    public int ComparedTicks { get; private init; }

    /// <summary>Det första ticket där något skiljer sig, eller -1.</summary>
    public int FirstDifference
    {
        get
        {
            int first = -1;
            foreach (int t in new[] { FirstCommandTick, FirstStateTick, FirstChecksumTick })
                if (t >= 0 && (first < 0 || t < first)) first = t;
            return first;
        }
    }

    public static ReplayComparison Compare(Replay a, Replay b, GameData? data)
    {
        if (SetupDifference(a, b) is { } why) return new ReplayComparison { DifferentMatch = why };

        int end = IntMath.Min(a.EndTick, b.EndTick);
        int command = FirstDifferentCommand(a, b, end);
        var (checksum, lastEqual) = FirstDifferentChecksum(a, b);

        // Fits och inte speldatans egen kontrollsumma: ett uppdrags repris har uppdragets.
        bool play = data is not null && a.Fits(data);
        int state = -1, wrongA = -1, wrongB = -1;
        if (play)
        {
            var sa = GameState.NewMatch(a.Setup(data!));
            var sb = GameState.NewMatch(b.Setup(data!));
            var playA = new Player(a);
            var playB = new Player(b);
            while (sa.TickCount < end)
            {
                bool stopped = state >= 0 && wrongA >= 0 && wrongB >= 0;
                if (stopped) break;
                playA.Tick(sa, ref wrongA);
                playB.Tick(sb, ref wrongB);
                if (state < 0 && command >= 0 && sa.TickCount > command && sa.Hash() != sb.Hash()) state = sa.TickCount;
            }
        }
        return new ReplayComparison
        {
            ComparedTicks = end,
            FirstCommandTick = command,
            FirstChecksumTick = checksum,
            LastEqualChecksumTick = lastEqual,
            Played = play,
            FirstStateTick = state,
            FirstWrongInA = wrongA,
            FirstWrongInB = wrongB,
        };
    }

    private static string? SetupDifference(Replay a, Replay b)
    {
        if (a.Rules != b.Rules) return $"olika regelversion ({a.Rules} och {b.Rules})";
        if (a.DataFingerprint != b.DataFingerprint) return "olika speldata";
        if (a.Seed != b.Seed) return "olika frö";
        if (a.Map.Id != b.Map.Id || a.Map.Width != b.Map.Width || a.Map.Height != b.Map.Height
            || !a.Map.Starts.SequenceEqual(b.Map.Starts) || !a.Map.Areas.SequenceEqual(b.Map.Areas)
            || !a.Map.Territories.SequenceEqual(b.Map.Territories) || a.Map.Thicket != b.Map.Thicket || !a.Map.Heights.SequenceEqual(b.Map.Heights) || !a.Map.Troops.SequenceEqual(b.Map.Troops)) return "olika karta";
        if (!a.Players.SequenceEqual(b.Players)) return "olika spelare";
        if (a.MissionId != b.MissionId) return "olika uppdrag";
        if (a.Start != b.Start) return "den ena med snabbstart";
        if (a.Victory != b.Victory) return "den ena utan hallonsnåret";
        return null;
    }

    /// <summary>Kommandona jämförs per spelare: ordningen mellan spelare spelar ingen roll för GameState.</summary>
    private static int FirstDifferentCommand(Replay a, Replay b, int end)
    {
        var ca = a.Commands.OrderBy(c => c.Tick).ThenBy(c => c.Player).ToList();
        var cb = b.Commands.OrderBy(c => c.Tick).ThenBy(c => c.Player).ToList();
        for (int i = 0; ; i++)
        {
            int ta = i < ca.Count ? ca[i].Tick : int.MaxValue;
            int tb = i < cb.Count ? cb[i].Tick : int.MaxValue;
            int tick = IntMath.Min(ta, tb);
            if (tick >= end) return -1;
            if (ta != tb || ca[i] != cb[i]) return tick;
        }
    }

    private static (int First, int LastEqual) FirstDifferentChecksum(Replay a, Replay b)
    {
        int i = 0, j = 0, lastEqual = 0;
        while (i < a.Checksums.Count && j < b.Checksums.Count)
        {
            var (ta, ha) = a.Checksums[i];
            var (tb, hb) = b.Checksums[j];
            if (ta < tb) i++;
            else if (tb < ta) j++;
            else if (ha != hb) return (ta, lastEqual);
            else
            {
                lastEqual = ta;
                i++;
                j++;
            }
        }
        return (-1, lastEqual);
    }

    /// <summary>Spelar upp en repris ett tick i taget och minns första summan som inte stämmer.</summary>
    private sealed class Player
    {
        private readonly Replay _replay;
        private readonly List<Command> _commands = new();
        private int _next, _check;

        public Player(Replay replay) => _replay = replay;

        public void Tick(GameState state, ref int firstWrong)
        {
            _commands.Clear();
            while (_next < _replay.Commands.Count && _replay.Commands[_next].Tick == state.TickCount) _commands.Add(_replay.Commands[_next++]);
            state.Tick(_commands);
            while (_check < _replay.Checksums.Count && _replay.Checksums[_check].Tick < state.TickCount) _check++;
            if (firstWrong < 0 && _check < _replay.Checksums.Count && _replay.Checksums[_check].Tick == state.TickCount
                && _replay.Checksums[_check].Hash != state.Hash()) firstWrong = state.TickCount;
        }
    }
}
