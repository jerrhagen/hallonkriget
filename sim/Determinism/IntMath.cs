namespace Hallonkriget.Sim.Determinism;

/// <summary>Heltalsmatematik som annars skulle ha gått via Math och double.</summary>
public static class IntMath
{
    /// <summary>Kvadratroten av ett icke-negativt tal, avrundad nedåt.</summary>
    public static long Sqrt(long value)
    {
        if (value < 0) throw new System.ArgumentOutOfRangeException(nameof(value));
        if (value < 2) return value;

        // Newtons metod med heltal, uppifrån och ner. Talet är mindre än två upphöjt till antalet bitar, så två upphöjt till
        // hälften av dem ligger över roten, och nära den: fyra eller fem varv räcker.
        long x = long.MaxValue;
        long y = 1L << ((65 - System.Numerics.BitOperations.LeadingZeroCount((ulong)value)) / 2);
        while (y < x)
        {
            x = y;
            y = (x + value / x) / 2;
        }
        return x;
    }

    public static int Max(int a, int b) => a > b ? a : b;

    public static int Min(int a, int b) => a < b ? a : b;

    public static int Abs(int value) => value < 0 ? -value : value;
    public static int Sign(int value) => value > 0 ? 1 : value < 0 ? -1 : 0;

    public static int Clamp(int value, int min, int max) =>
        value < min ? min : value > max ? max : value;
}
