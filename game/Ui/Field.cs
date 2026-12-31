using System;
using Godot;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Slagfältet i gränssnittet: det som annars frågar efter en gård frågar här efter armén. Vad som göms när det inte finns några gårdar
/// frågar Hud.IsField.
/// </summary>
public static class Field
{
    /// <summary>
    /// Mitt i spelarens armé, i världen. Syns ingen av dem, eller är ingen kvar, är det kanten där armén kom in: den vet alla.
    /// </summary>
    public static Vector2 MiddleOf(GameState state, byte player, Func<Person, bool>? sees = null)
    {
        var sum = Vector2.Zero;
        int n = 0;
        foreach (var p in state.People)
        {
            if (p.Owner != player || p.Role != PersonRole.Soldier || p.Job != PersonJob.Soldiering || sees?.Invoke(p) == false) continue;
            sum += WorldView.TileCenter(p.Tile);
            n++;
        }
        return n > 0 ? sum / n : WorldView.TileCenter(state.Battle is { } battle ? battle.Exits[player] : new TilePoint(state.Map.Width / 2, state.Map.Height / 2));
    }

    /// <summary>Så många som slåss på vår sida, eller på de andras.</summary>
    public static int Left(GameState state, byte me, bool ours)
    {
        int n = 0;
        for (byte i = 0; i < state.Players.Count; i++)
            if (state.AreEnemies(i, me) != ours) n += state.FightersLeft(i);
        return n;
    }
}
