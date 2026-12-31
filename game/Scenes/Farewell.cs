using System;
using System.Diagnostics;
using Godot;
using Hallonkriget.Game.View;

namespace Hallonkriget.Game;

/// <summary>
/// Det sista spelet gör innan motorn stängs. När trädet är borta stänger motorn av C#: den går igenom allt som C# har haft hand om,
/// ett i taget, på huvudtråden. Skräpsamlarens städare gör samma sak på sin egen tråd och får inte veta att det är slut. Har den
/// en hög kvar framför sig då släpper de två samma saker samtidigt, och spelet dör i dörren ("rc_owner is true" och kod 134, eller
/// signal 11, docs/granskning/stabilitet.md).
///
/// Därför blir allt klart här först, i den här ordningen: det som spelet gör på andra trådar, bilderna som är på väg in, och sedan
/// städaren. Ny skräpsamling får inte börja efter det, så städaren får inget nytt att göra medan motorn stänger av.
///
/// Det är ett eget autoload, så att det gäller varje scen och varje väg ut.
/// </summary>
public partial class Farewell : Node
{
    /// <summary>Så länge väntar vi som mest, i millisekunder, på spelets egna trådar och på städaren. Det tar nästan alltid bråkdelar av det.</summary>
    private const int LongestWork = 1_000, LongestCleaning = 3_000;

    /// <summary>Så mycket får C# ta i minnet under avstängningen utan att skräpsamlaren vaknar.</summary>
    private const long RoomToClose = 32 << 20;

    // Roten lämnar trädet sist, när alla noder har fått sitt _ExitTree.
    public override void _EnterTree() => GetTree().Root.TreeExited += Finish;

    private static void Finish()
    {
        Background.Finish(LongestWork);
        Pictures.FinishReading();
        HousePictures.FinishReading();
        // Först nu, när inga bilder läses längre (se Pictures om varför).
        StopCollecting();
        LetTheCleanerFinish();
    }

    /// <summary>
    /// Att vänta in städaren räcker inte. När motorn har släppt noderna blir nästan allt som C# har skräp på en gång, och samlas det
    /// medan motorn stänger av är städaren igång igen.
    /// </summary>
    private static void StopCollecting()
    {
        try
        {
            if (GC.TryStartNoGCRegion(RoomToClose)) return;
        }
        catch (Exception e) when (e is NotImplementedException or NotSupportedException or InvalidOperationException or ArgumentOutOfRangeException)
        {
            // På Android är det en annan skräpsamlare, som inte kan stå still.
        }
        // Samlas allt nu räcker minnet en stund, och det finns knappast något att samla medan motorn stänger av.
        GC.Collect();
    }

    /// <summary>
    /// Städaren kan behöva huvudtråden: det den släpper åt ritaren läggs i en kö som töms härifrån. Därför väntar vi inte rakt av.
    /// </summary>
    private static void LetTheCleanerFinish()
    {
        var clock = Stopwatch.StartNew();
        var cleaning = Background.Run(GC.WaitForPendingFinalizers);
        while (!cleaning.Wait(1) && clock.ElapsedMilliseconds < LongestCleaning) RenderingServer.ForceSync();
    }
}
