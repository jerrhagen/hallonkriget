using Hallonkriget.Sim.Events;

namespace Hallonkriget.Game.Ui;

/// <summary>Berättarens rader om platserna som Algot och Holger slåss om, och om det de får i fickan där (sim/Places).</summary>
public partial class Narrator
{
    /// <summary>Byter två platser vimpel inom samma minut sägs den första, och resten står i loggen.</summary>
    private void TellPlace(GameEvent e)
    {
        if (NarratorLines.PlaceNews(_hud.State, e, _hud.Me) is not var (key, quiet, fill)) return;
        if (quiet) Tell(key, e.At, true, fill);
        else Prank(key, e.At, fill);
    }
}
