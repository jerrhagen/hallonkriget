using System.Collections.Generic;
using Hallonkriget.Sim.Events;

namespace Hallonkriget.Sim;

/// <summary>
/// Händelserna i det senaste ticket, för vyn och ljudet: vem som slog vem, var ett skott slog ner, vem som
/// håller på att ta ett hus. De följer av tillståndet och kommandona och är därför desamma på alla datorer,
/// men de är inte en del av tillståndet: inget i simuleringen läser dem och de ingår inte i Hash().
/// </summary>
public sealed partial class GameState
{
    private readonly List<GameEvent> _events = new();

    /// <summary>Det som hände i det senaste ticket, i den ordning det hände. Töms när nästa tick börjar.</summary>
    public IReadOnlyList<GameEvent> Events => _events;

    private void Emit(GameEvent e) => _events.Add(e);
}
