using Hallonkriget.Sim.Military;

namespace Hallonkriget.Sim.Advice;

/// <summary>
/// Vad ett högerklick på en fiende i hallonsnåret betyder. Den som har fått ett anfall jagar den anfallna ända hem, och då
/// står snåret tomt och de egna kommer fram en och en. En låtsad nybörjare som klickade på grannen i ringen vann 6,5 procent
/// av matcherna på Skogstjärnen, mot 32 för den som klickade på marken bredvid (Grannarna: 13,5 mot 47,5).
///
/// Bara en fråga från gränssnittet, som sedan skickar vanliga order.
/// </summary>
public static class ThicketOrders
{
    /// <summary>
    /// Ska gruppen gå till platsen och stanna där, i stället för att anfalla? De som skjuter håller avståndet bäst när de
    /// anfaller, och gubben gör som han blir tillsagd.
    /// </summary>
    public static bool TakesThePlace(GameState s, Group own, Group enemy) =>
        s.HasThicketVictory && !enemy.IsEmpty && s.IsAtThicket(s.GroupCenter(enemy)) && s.Data.Units[own.Unit] is { IsRanged: false, Hero: false };
}
