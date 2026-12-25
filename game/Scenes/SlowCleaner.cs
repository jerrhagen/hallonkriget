using System;
using System.Threading;

namespace Hallonkriget.Game;

/// <summary>
/// Skräpsamlaren går hela tiden och den som städar efter den är långsam, för prov (--skrap i Regi). Mellan att ett objekt har
/// samlats och att det är bortstädat är Godots koppling till det trasig, och då syns det om något läser samma fil igen.
/// </summary>
internal sealed class SlowCleaner
{
    private readonly int _hold;

    private SlowCleaner(int hold) => _hold = hold;

    ~SlowCleaner() => Thread.Sleep(_hold);

    public static void Start(int hold)
    {
        new Thread(() =>
        {
            while (true)
            {
                Leave(hold);
                GC.Collect();
                GC.WaitForPendingFinalizers();
            }
        }) { IsBackground = true, Name = "Skräp" }.Start();
    }

    private static void Leave(int hold) => _ = new SlowCleaner(hold);
}
