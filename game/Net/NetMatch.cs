using System;
using System.IO;
using System.Linq;
using Godot;
using Hallonkriget.Game.Ui;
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
/// Går spelen isär, eller tar matchen slut för att förbindelsen gör det, sparas reprisen genast i user://spara/.
///
/// Försvinner värden byts Session mot en där vi eller någon annan är värd, och matchen går vidare.
/// </summary>
public sealed class NetMatch : IMatch, IDisposable
{
    private const int ShowWaitAfterMs = 1_000;
    private const ulong ShowTakeoverMs = 10_000;

    private readonly Lockstep _game;
    private readonly Func<long>? _clock;
    private readonly System.Collections.Generic.List<string> _left = new();
    private string? _news;
    private ulong _newsUntil;
    private bool _skippedTick;

    public NetSession Session { get; private set; }
    public GameState State => _game.State;
    public GameData Data => _game.Data;
    public SimReplay Replay => _game.Replay;
    public byte LocalPlayer => _game.LocalPlayer;
    public bool IsNetwork => true;
    public MatchMemory Memory { get; }
    public float Alpha => Session.TickProgress / 1000f;

    /// <summary>Efter varje tick, men bara det sista i varje bildruta medan matchen räknar ikapp.</summary>
    public event Action? Ticked;

    /// <summary>Reprisen som sparades när spelen gick isär, eller null.</summary>
    public string? DesyncFile { get; private set; }

    /// <summary>Reprisen som sparades när förbindelsen tog slut mitt i matchen, eller null.</summary>
    public string? EndFile { get; private set; }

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
        _host = session.HostPlayer;
        Memory = new MatchMemory(_game.State, _game.LocalPlayer);
        Listen();
    }

    private int _host;
    private bool _leaving, _newHost;

    private void Listen()
    {
        var session = Session;
        session.Ticked += () =>
        {
            Memory.Update(State);
            // Vyn behöver inte rita varje tick när tusentals ska köras ikapp. Den får det sista.
            _skippedTick = session.CatchingUp;
            if (!_skippedTick) Ticked?.Invoke();
        };
        session.Desynced += SaveDesync;
        session.TakenOver += p =>
        {
            // Går flera samtidigt, som när ingen kom till den nya värden, nämns alla.
            if (Time.GetTicksMsec() >= _newsUntil)
            {
                _left.Clear();
                _newHost = false;
            }
            _left.Add(session.Names[p]);
            _newHost |= session.HostPlayer != _host;
            _host = session.HostPlayer;
            string text = string.Join(" och ", _left) + (_left.Count > 1 ? " har lämnat. Datorn sköter gårdarna nu." : " har lämnat. Datorn sköter gården nu.");
            bool others = Enumerable.Range(0, _game.PlayerCount).Any(q => q != LocalPlayer && _game.IsHuman(q));
            if (_newHost && others) text += session.IsHost ? " Du är värd." : $" {session.Names[_host]} är värd.";
            Tell(text);
        };
        session.Ended += _ => SaveEnd();
        session.BecameHost += host =>
        {
            Session = host;
            Listen();
        };
    }

    private void Tell(string news)
    {
        _news = news;
        _newsUntil = Time.GetTicksMsec() + ShowTakeoverMs;
    }

    public string? Notice
    {
        get
        {
            // Sedan spelen gått isär är det viktigast, också när de andra har gått.
            if (DesyncFile is not null) return $"Spelen gick isär vid tick {Session.DesyncTick}. Reprisen är sparad: {DesyncFile}";
            if (Session.Phase == SessionPhase.Ended) return $"{NetGame.Explain(Session.EndReason)} Matchen är slut. Lämna den i menyn (Esc)." + (EndFile is null ? "" : $" Reprisen är sparad: {EndFile}");
            if (Session is ClientSession { Heir: >= 0 and var heir }) return $"{Session.Names[Session.HostPlayer]} är borta. {Session.Names[heir]} blir värd. Ansluter dit.";
            if (Session is HostSession { GatheringFor: { Count: > 0 } coming }) return $"{Session.Names[_host]} är borta, och du är värd nu. Väntar på {string.Join(" och ", coming.Select(p => Session.Names[p]))}.";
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

    /// <summary>Bara reprisen: en match mot andra går inte att fortsätta ensam.</summary>
    public Func<byte[]> Pack()
    {
        byte[] bytes = Replay.ToBytes();
        return () => bytes;
    }

    private void Save(string path) => File.WriteAllBytes(path, Pack()());

    private void SaveDesync(int tick)
    {
        string name = $"avvikelse_{DateTime.Now:yyyy-MM-dd_HHmmss}_tick{tick}_spelare{LocalPlayer}.hkr";
        DesyncFile = Path.Combine(GameFiles.SaveDir, name);
        Save(DesyncFile);
        GD.PrintErr($"Spelen gick isär vid tick {tick}. Reprisen: {DesyncFile}");
    }

    /// <summary>Värden sa hej då, eller förbindelsen bröts för gott, innan någon hade vunnit. Den som själv lämnar har inget att spara.</summary>
    private void SaveEnd()
    {
        if (_leaving || DesyncFile is not null || State.Winner >= 0) return;
        EndFile = Path.Combine(GameFiles.SaveDir, $"avbruten_{DateTime.Now:yyyy-MM-dd_HHmmss}_spelare{LocalPlayer}.hkr");
        Save(EndFile);
    }

    /// <summary>Lämnar matchen och stänger förbindelsen.</summary>
    public void Dispose()
    {
        _leaving = true;
        Session.Dispose();
    }
}
