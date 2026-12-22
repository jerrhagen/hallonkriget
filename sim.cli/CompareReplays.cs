using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Replay;

/// <summary>
/// Jämför två reprisfiler av samma match och skriver första tick där de skiljer sig.
///
///   dotnet run --project sim.cli -- jamfor a.hkr b.hkr
///
/// Svarar med 0 om repriserna är lika, 1 om de skiljer sig och 2 om de inte går att jämföra.
/// </summary>
internal static class CompareReplays
{
    public static int Run(string[] args, string dataDir)
    {
        if (args.Length != 2)
        {
            Console.Error.WriteLine("Användning: jamfor <a.hkr> <b.hkr>");
            return 2;
        }
        Replay a, b;
        try
        {
            a = Replay.FromBytes(File.ReadAllBytes(args[0]));
            b = Replay.FromBytes(File.ReadAllBytes(args[1]));
        }
        catch (Exception e) when (e is IOException or InvalidDataException)
        {
            Console.Error.WriteLine($"Kan inte läsa reprisen: {e.Message}");
            return 2;
        }

        var data = GameData.FromFiles(name => File.ReadAllText(Path.Combine(dataDir, name)));
        var c = ReplayComparison.Compare(a, b, data);
        Console.WriteLine($"A: {args[0]}, {a.EndTick} tick, {a.Commands.Count} kommandon");
        Console.WriteLine($"B: {args[1]}, {b.EndTick} tick, {b.Commands.Count} kommandon");
        if (c.DifferentMatch is { } why)
        {
            Console.WriteLine($"Repriserna är inte från samma match: {why}.");
            return 2;
        }

        if (!c.Played) Console.WriteLine("Speldatan eller reglerna här är andra än i repriserna, så de spelas inte upp. Bara det sparade jämförs.");
        if (c.FirstCommandTick >= 0)
        {
            Console.WriteLine($"Kommandona skiljer sig först vid tick {c.FirstCommandTick}:");
            foreach (var (name, replay) in new[] { ("A", a), ("B", b) })
            {
                var commands = replay.Commands.Where(x => x.Tick == c.FirstCommandTick).ToList();
                Console.WriteLine($"  {name}: {(commands.Count == 0 ? "inga" : string.Join("; ", commands.Select(x => $"spelare {x.Player} {x.Type} {x.A} {x.B} {x.C}")))}");
            }
        }
        if (c.FirstStateTick >= 0) Console.WriteLine($"Uppspelade här skiljer sig tillstånden först efter tick {c.FirstStateTick}.");
        if (c.FirstChecksumTick >= 0)
            Console.WriteLine($"De sparade kontrollsummorna skiljer sig först vid tick {c.FirstChecksumTick}. Vid tick {c.LastEqualChecksumTick} var de lika.");
        if (c.FirstWrongInA >= 0) Console.WriteLine($"A stämmer inte med uppspelningen här från tick {c.FirstWrongInA}.");
        if (c.FirstWrongInB >= 0) Console.WriteLine($"B stämmer inte med uppspelningen här från tick {c.FirstWrongInB}.");

        bool same = c.FirstDifference < 0 && c.FirstWrongInA < 0 && c.FirstWrongInB < 0;
        Console.WriteLine(same
            ? $"Repriserna är lika i alla {c.ComparedTicks} tick."
            : c.FirstDifference >= 0 ? $"Första skillnaden: tick {c.FirstDifference}." : "Repriserna är lika, men stämmer inte med uppspelningen här.");
        return same ? 0 : 1;
    }
}
