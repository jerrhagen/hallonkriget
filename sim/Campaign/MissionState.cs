using Hallonkriget.Sim.Determinism;

namespace Hallonkriget.Sim.Campaign;

public enum MissionOutcome : byte
{
    Ongoing,
    Won,
    Lost,
}

/// <summary>Hur det går med ett mål. Done är högst Need.</summary>
public readonly record struct GoalProgress(int Done, int Need, bool Met, bool Failed);

/// <summary>Uppdragets del av tillståndet: vad som har hänt, hur länge en plats har hållits, och hur det gick.</summary>
public sealed class MissionState
{
    public Mission Mission { get; }
    public MissionOutcome Outcome { get; internal set; }

    /// <summary>Ticket då det avgjordes, eller noll.</summary>
    public int EndedAt { get; internal set; }

    /// <summary>Målet som missades och avgjorde det, eller -1 (tiden tog slut, eller gården är tagen).</summary>
    public int FailedGoal { get; internal set; } = -1;

    public bool TimeRanOut => Outcome == MissionOutcome.Lost && FailedGoal < 0 && Mission.TimeLimit > 0 && EndedAt >= Mission.TimeLimit;
    public bool TradeClosed { get; internal set; }

    /// <summary>Ticket då varje händelse inträffade, eller -1.</summary>
    public int[] FiredAt { get; }

    /// <summary>Per mål: tick som platsen har hållits, eller rutorna som fanns att röja från början.</summary>
    internal int[] Counters { get; }

    /// <summary>Grupperna i vågorna: händelsen, gruppens plats i den och gruppens nummer i Groups.</summary>
    internal System.Collections.Generic.List<(int Event, int Index, int Group)> Waves { get; } = new();

    /// <summary>Tick kvar till tidsgränsen, eller -1 utan gräns.</summary>
    public int TimeLeft(int tick) => Mission.TimeLimit == 0 ? -1 : IntMath.Max(0, Mission.TimeLimit - tick);

    internal MissionState(Mission mission)
    {
        Mission = mission;
        TradeClosed = mission.TradeClosed;
        FiredAt = new int[mission.Events.Length];
        System.Array.Fill(FiredAt, -1);
        Counters = new int[mission.Goals.Length];
    }

    internal void AddToHash(ref StateHasher h)
    {
        h.Add(Mission.Fingerprint);
        h.Add((byte)Outcome);
        h.Add(EndedAt);
        h.Add(FailedGoal);
        h.Add(TradeClosed);
        foreach (int t in FiredAt) h.Add(t);
        foreach (int c in Counters) h.Add(c);
        h.Add(Waves.Count);
        foreach (var (e, i, g) in Waves)
        {
            h.Add(e);
            h.Add(i);
            h.Add(g);
        }
    }
}
