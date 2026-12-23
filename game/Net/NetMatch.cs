using System;
using System.IO;
using System.Linq;
using Godot;
using Hallonkriget.Game.View;
using Hallonkriget.Net;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using SimReplay = Hallonkriget.Sim.Replay.Replay;

namespace Hallonkriget.Game.Net;

/// <summary>
/// En match mot andra datorer, med samma yta som LocalMatch. Sessionen har kommit förbi lobbyn: skapa
/// den här när session.MatchStarted kommer. Kommandona körs två steg senare, hos alla samtidigt.
/// Går spelen isär sparas reprisen genast i user://spara/.
/// </summary>
public sealed class NetMatch : IMatch, IDisposable
{
    private const int ShowWaitAfterMs = 1_000;
    private const ulong ShowTakeoverMs = 10_000;

    private readonly Lockstep _game;
    private readonly Func<long>? _clock;
    private string? _news;
    private ulong _newsUntil;
    private bool _skippedTick;

    public NetSession Session { get; }
    public GameState State => _game.State;
    public GameData Data => _game.Data;
    public SimReplay Replay => _game.Replay;
    public byte LocalPlayer => _game.LocalPlayer;
    public bool IsNetwork => true;
    public float Alpha => Session.TickProgress / 1000f;

    /// <summary>Efter varje tick, men bara det sista i varje bildruta medan matchen räknar ikapp.</summary>
    public event Action? Ticked;

    /// <summary>Reprisen som sparades när spelen gick isär, eller null.</summary>
    public string? DesyncFile { get; private set; }

    /// <summary>1 när spelet går, 0 när det har stått still så länge att det märks. Går inte att ändra.</summary>
    public int Speed
    {
        get => Session.Phase == SessionPhase.Playing && Session.StalledMs < ShowWaitAfterMs ? 1 : 0;
        set { }
    }

    /// <param name="session">En session där matchen har börjat.</param>
    /// <param name="clock">Klockan i millisekunder. Bara provet byter ut den.</param>
    public NetMatch(NetSession session, Func<long>? clock = null)
    {
        Session = session;
        _clock = clock;
        _game = session.Game ?? throw new InvalidOperationException("Matchen har inte börjat");
        session.Ticked += () =>
        {
            // Vyn behöver inte rita varje tick när tusentals ska köras ikapp. Den får det sista.
            _skippedTick = session.CatchingUp;
            if (!_skippedTick) Ticked?.Invoke();
        };
        session.Desynced += SaveDesync;
        session.TakenOver += p =>
        {
            _news = $"{session.Names[p]} har lämnat. Datorn sköter gården nu.";
            _newsUntil = Time.GetTicksMsec() + ShowTakeoverMs;
        };
    }

    public string? Notice
    {
        get
        {
            // Sedan spelen gått isär är det viktigast, också när de andra har gått.
            if (DesyncFile is not null) return $"Spelen gick isär vid tick {Session.DesyncTick}. Reprisen är sparad: {DesyncFile}";
            if (Session.Phase == SessionPhase.Ended) return $"{NetGame.Explain(Session.EndReason)} Matchen är slut. Lämna den i menyn (Esc).";
            if (!Session.Connected) return "Tappade kontakten med värden. Försöker igen.";
            if (Session.StalledMs >= ShowWaitAfterMs)
            {
                var names = string.Join(" och ", Session.WaitingFor.Select(p => Session.Names[p]));
                return $"Väntar på {names}, {Math.Max(0, (NetSession.PatienceMs - Session.StalledMs) / 1000)} s";
            }
            if (Session.CatchingUp) return "Räknar ikapp.";
            return Time.GetTicksMsec() < _newsUntil ? _news : null;
        }
    }

    public void Submit(CommandType type, int a = 0, int b = 0, int c = 0) => Session.Submit(type, a, b, c);

    /// <summary>Tiden tas från klockan och inte från delta, så att en seg bildruta inte gör oss sena.</summary>
    public void Update(double delta)
    {
        NetGame.Update(Session, _clock);
        if (!_skippedTick) return;
        _skippedTick = false;
        Ticked?.Invoke();
    }

    public void Save(string path) => File.WriteAllBytes(path, Replay.ToBytes());

    private void SaveDesync(int tick)
    {
        string name = $"avvikelse_{DateTime.Now:yyyy-MM-dd_HHmmss}_tick{tick}_spelare{LocalPlayer}.hkr";
        DesyncFile = Path.Combine(GameFiles.SaveDir, name);
        Save(DesyncFile);
        GD.PrintErr($"Spelen gick isär vid tick {tick}. Reprisen: {DesyncFile}");
    }

    /// <summary>Lämnar matchen och stänger förbindelsen.</summary>
    public void Dispose() => Session.Dispose();
}
