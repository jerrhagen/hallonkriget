using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Net;
using Hallonkriget.Sim.Map;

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
    /// <param name="To">Vilka som såg det, när det inte var alla: "laget", eller "gården" när de bara delar den.</param>
    /// <param name="Place">Rutan på kartan som raden handlar om, när någon har pekat.</param>
    public readonly record struct Line(ulong At, string Name, int Color, string To, string Text, TilePoint? Place = null);

    private readonly List<Line> _lines = new();

    public IReadOnlyList<Line> Lines => _lines;
    public event Action<Line>? Added;

    public void Listen(NetSession session)
    {
        session.Said += said =>
        {
            Add(said.Name, ColorOf(session, said.Player), !said.Team ? "" : HasTeam(session, said.Player) ? "laget" : "gården", said.Text);
        };
    }

    private static bool HasTeam(NetSession session, int seat) =>
        session.Game is not { } game || seat >= game.SeatCount || game.State.Players.Any(p => game.State.AreTeammates(p.Id, game.FarmOf(seat)));

    private static int ColorOf(NetSession session, int player)
    {
        if (session.Game is { } game) return player < game.SeatCount && game.FarmOf(player) is var farm && farm < game.Replay.Colors.Count ? game.Replay.Colors[farm] : player;
        return player < session.Lobby.Slots.Count ? session.Lobby.Slots[player].Color : -1;
    }

    /// <summary>Något som har hänt, som "Kalle pausade."</summary>
    public void Tell(string text) => Add("", -1, "", text);

    /// <summary>Någon har pekat på kartan.</summary>
    public void Point(string name, int color, string text, TilePoint place) => Add(name, color, "", text, place);

    private void Add(string name, int color, string to, string text, TilePoint? place = null)
    {
        if (_lines.Count >= Most) _lines.RemoveAt(0);
        var line = new Line(Time.GetTicksMsec(), name, color, to, text, place);
        _lines.Add(line);
        Added?.Invoke(line);
    }
}
