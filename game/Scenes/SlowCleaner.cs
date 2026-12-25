using System;
using System.Threading;
using Godot;

namespace Hallonkriget.Game;

/// <summary>
/// Skräpsamlaren går hela tiden och den som städar efter den är långsam, för prov (--skrap i Regi). Mellan att ett objekt har
/// samlats och att det är bortstädat är Godots koppling till det trasig, och då syns det om något läser samma fil igen.
/// Provet slutar när spelet stängs: en städare som är kvar när motorn är borta ropar rakt ut i intet, och då dör programmet.
/// </summary>
internal sealed class SlowCleaner
{
    private static volatile bool _over;
    private readonly int _hold;

    private SlowCleaner(int hold) => _hold = hold;

    ~SlowCleaner()
    {
        if (!_over) Thread.Sleep(_hold);
    }

    public static void Start(int hold)
    {
        ((SceneTree)Engine.GetMainLoop()).Root.TreeExiting += () =>
        {
            _over = true;
            GC.Collect();
            GC.WaitForPendingFinalizers();
        };
        new Thread(() =>
        {
            while (!_over)
            {
                Leave(hold);
                GC.Collect();
                GC.WaitForPendingFinalizers();
            }
        }) { IsBackground = true, Name = "Skräp" }.Start();
    }

    private static void Leave(int hold) => _ = new SlowCleaner(hold);
}
