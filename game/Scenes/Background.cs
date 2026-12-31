using System;
using System.Threading;
using System.Threading.Tasks;
using Godot;

namespace Hallonkriget.Game;

/// <summary>
/// Allt som spelet gör på en annan tråd börjar här. Fyra regler gäller för det (docs/granskning/stabilitet.md):
///
/// 1. Det räknar och läser filer, och rör ingen nod och ingenting som trädet äger.
/// 2. Det det gör lämnas över till huvudtråden, som hämtar det när det är klart.
/// 3. Det tål att gården det började för är borta när det blir klart.
/// 4. Det räknar aldrig vidare på matchen som visas, utan på en kopia (ReplayMatch.At): gården och ljudet läser den varje bildruta.
///
/// Med --skrap=40 får varje sådan uppgift vänta upp till fyrtio millisekunder innan den börjar, så att det som bara går fel när
/// en uppgift blir sen går fel ofta (tools/slumpklick.py --skrap 40). sim.tests/Release/ThreadTests.cs ser till att ingen går förbi.
/// </summary>
internal static class Background
{
    /// <summary>Så länge väntar en uppgift som längst, i millisekunder. Noll i vanliga fall.</summary>
    private static readonly int Late = Array.Find(OS.GetCmdlineUserArgs(), a => a.StartsWith("--skrap=", StringComparison.Ordinal)) is { } arg ? int.Parse(arg["--skrap=".Length..]) : 0;

    /// <summary>Det som är på gång just nu, för Finish.</summary>
    private static int _working;

    public static Task Run(Action work) => Run<bool>(() =>
    {
        work();
        return true;
    });

    public static Task<T> Run<T>(Func<T> work)
    {
        Interlocked.Increment(ref _working);
        return Task.Run(() =>
        {
            try
            {
                if (Late > 0) Wait();
                return work();
            }
            finally
            {
                Interlocked.Decrement(ref _working);
            }
        });
    }

    /// <summary>När spelet stängs: väntar tills allt är klart, men inte hur länge som helst (Farewell). Tiden är i millisekunder.</summary>
    public static void Finish(int longest) => SpinWait.SpinUntil(() => Volatile.Read(ref _working) == 0, longest);

    private static void Wait() => Thread.Sleep(Random.Shared.Next(Late + 1));
}
