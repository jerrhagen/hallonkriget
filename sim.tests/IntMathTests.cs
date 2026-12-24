using Hallonkriget.Sim.Determinism;

namespace Hallonkriget.Sim.Tests;

public class IntMathTests
{
    /// <summary>Roten avrundad nedåt, för små tal, för tal kring varje kvadrat och tvåpotens, och för de största som finns.</summary>
    [Fact]
    public void TheSquareRootIsRoundedDown()
    {
        for (long v = 0; v < 200_000; v++) Check(v);
        for (int bit = 0; bit < 63; bit++)
        for (long d = -3; d <= 3; d++)
            if ((1L << bit) + d >= 0) Check((1L << bit) + d);
        var rng = new Rng(7);
        for (int i = 0; i < 200_000; i++)
        {
            long root = (long)(rng.NextULong() >> (33 + i % 31)); // upp till 2^31, i alla storlekar
            Check(root * root);
            Check(root * root + 2 * root);
            if (root > 0) Check(root * root - 1);
        }
        Check(long.MaxValue);
        Check(3037000499L * 3037000499L);
        Check(3037000499L * 3037000499L - 1);
    }

    private static void Check(long value)
    {
        long r = IntMath.Sqrt(value);
        Assert.True(r >= 0 && (System.UInt128)r * (ulong)r <= (ulong)value && (System.UInt128)(r + 1) * (ulong)(r + 1) > (ulong)value, $"{value}: {r}");
    }
}
