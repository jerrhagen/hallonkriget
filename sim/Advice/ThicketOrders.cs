using Hallonkriget.Sim.Military;

namespace Hallonkriget.Sim.Advice;

/// <summary>
/// Vad ett högerklick på en fiende i hallonsnåret betyder. Ett anfall släpper den som flyr (GameState.HasFled), men först en
/// bit bort, och så länge är snåret inte bevakat. En låtsad nybörjare som anföll grannen i ringen vann 27 procent av matcherna
/// på Skogstjärnen, mot 34 för den som klickade på marken bredvid (Grannarna: 54 mot 68).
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
        s.HasThicketVictory && !enemy.IsEmpty && s.IsAtThicket(s.GroupCenter(enemy)) && s.Data.Units[own.Unit] is { IsRanged: false, Household: false };
}
