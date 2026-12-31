using System.Collections.Generic;
using System.Linq;
using Hallonkriget.Sim.Events;

namespace Hallonkriget.Game.Ui;

/// <summary>Berättarens rader om de andra spelarna: den som är ute, och lasset från en lagkamrat.</summary>
public partial class Narrator
{
    private IEnumerable<byte> Out() => _hud.State.Players.Where(p => p.Id != _hud.Me && p.Defeated).Select(p => p.Id);

    private void TellOut()
    {
        string how = _hud.IsField ? "_falt" : "";
        foreach (byte gone in Out().Where(_out.Add).ToList())
        {
            // När den sista är ute tar slutscenen vid.
            if (_hud.State.Winner >= 0) continue;
            if (_hud.NameOf(gone) is { } name) Tell(_hud.State.AreTeammates(gone, _hud.Me) ? $"lagkamrat_ute{how}" : $"spelare_ute{how}", null, ("namn", name));
            else Tell($"granne_ute{how}", null);
        }
    }

    private void TellParcel(GameEvent e)
    {
        if (e.Kind != GameEventKind.ParcelArrived || e.Player != _hud.Me) return;
        string what = $"{e.Count} {NarratorLines.Small(_hud.Data.Goods[e.Good].Name)}", where = NarratorLines.Small(_hud.State.Buildings[e.Building].Def.Name);
        // Fanns det ingen kvar att lämna det hos vänder lasset hem.
        if (e.Target == _hud.Me) Tell("lass_tillbaka", e.At, ("varor", what));
        else Tell("lass_kom", e.At, ("namn", _hud.Called(e.Target)), ("varor", what), ("hus", where));
    }
}
