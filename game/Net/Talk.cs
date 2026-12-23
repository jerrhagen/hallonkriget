using System;
using System.Collections.Generic;
using Godot;
using Hallonkriget.Net;

namespace Hallonkriget.Game.Net;

/// <summary>
/// Det som har sagts mellan spelarna, och det som har hänt dem (någon pausade, någon tappade kontakten). Samma från lobbyn
/// genom matchen och tillbaka till lobbyn.
/// </summary>
public sealed class Talk
{
    private const int Most = 200;

    /// <param name="Name">Den som sa det, eller tom för det som bara har hänt.</param>
    /// <param name="Color">Spelarens färg, eller -1.</param>
    public readonly record struct Line(ulong At, string Name, int Color, bool Team, string Text);

    private readonly List<Line> _lines = new();

    public IReadOnlyList<Line> Lines => _lines;
    public event Action<Line>? Added;

    public void Listen(NetSession session)
    {
        session.Said += said =>
        {
            Add(said.Name, ColorOf(session, said.Player), said.Team, said.Text);
        };
    }

    private static int ColorOf(NetSession session, int player)
    {
        if (session.Game is { } game) return player < game.Replay.Colors.Count ? game.Replay.Colors[player] : player;
        return player < session.Lobby.Slots.Count ? session.Lobby.Slots[player].Color : -1;
    }

    /// <summary>Något som har hänt, som "Kalle pausade."</summary>
    public void Tell(string text) => Add("", -1, false, text);

    private void Add(string name, int color, bool team, string text)
    {
        if (_lines.Count >= Most) _lines.RemoveAt(0);
        var line = new Line(Time.GetTicksMsec(), name, color, team, text);
        _lines.Add(line);
        Added?.Invoke(line);
    }
}
