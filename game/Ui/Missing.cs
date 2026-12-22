namespace Hallonkriget.Game.Ui;

/// <summary>
/// Knappar som har sin plats i panelen men vars kommando inte finns i kärnan än: riv och prioritet.
/// De är avstängda. När kommandot finns i CommandType byts innehållet här mot ett Submit.
/// </summary>
public static class Missing
{
    public static IconButton Demolish(Hud hud, float side, float icon) => Button(hud, "riv", "Riv", side, icon);

    public static IconButton Priority(Hud hud, float side, float icon) => Button(hud, "prioritet_2", "Prioritet", side, icon);

    private static IconButton Button(Hud hud, string symbol, string name, float side, float icon)
    {
        var b = new IconButton(Icons.Symbol(symbol), side, Style.BigButton) { IconSize = icon, Disabled = true };
        hud.Card.Explain(b, c => c.Title(name).Line("Går inte att göra än."));
        return b;
    }
}
