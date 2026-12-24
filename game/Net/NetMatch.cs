using System;
using System.Collections.Generic;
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

/// <summary>Vad som är med förbindelserna just nu. NetSign visar det och knapparna som hör till.</summary>
public enum Trouble : byte
{
    None,

    /// <summary>Någon har pausat.</summary>
    Paused,

    /// <summary>Matchen väntar på någons lista.</summary>
    Waiting,

    /// <summary>Vi har tappat kontakten med värden och försöker igen, eller söker en ny värd.</summary>
    Lost,

    /// <summary>Vi är värd nu och väntar på att de andra ska hitta hit.</summary>
    Gathering,

    /// <summary>Ingen av de andra svarar.</summary>
    Alone,

    /// <summary>Vi räknar ikapp de andra.</summary>
    CatchingUp,

    /// <summary>Värden har öppnat lobbyn igen.</summary>
    LobbyOpen,

    /// <summary>Spelen har gått isär, och matchen står still för gott.</summary>
    Apart,

    /// <summary>Förbindelsen är slut.</summary>
    Ended,
}

/// <summary>
/// En match mot andra datorer, med samma yta som LocalMatch. Sessionen har kommit förbi lobbyn: skapa
/// den här när session.MatchStarted kommer. Kommandona körs när försprånget har gått, hos alla samtidigt.
/// Går spelen isär, eller tar matchen slut för att förbindelsen gör det, sparas reprisen genast i user://spara/.
///
/// Försvinner värden byts Session mot en där vi eller någon annan är värd, och matchen går vidare. Har vi varit borta så
/// länge att datorn tog över börjar matchen om från början här, och då finns en ny NetMatch i Next: byt till den.
/// </summary>
public sealed class NetMatch : IMatch, IDisposable
{
    private const int ShowWaitAfterMs = 700;

    private readonly Lockstep _game;
    private readonly Func<long>? _clock;
    private bool _skippedTick, _leaving, _retired;
    private int _host, _pausedBy = -1;
    private LinkState[] _links = Array.Empty<LinkState>();

    public NetSession Session { get; private set; }
    public GameState State => _game.State;
    public GameData Data => _game.Data;
    public SimReplay Replay => _game.Replay;
    public byte LocalPlayer => _game.LocalPlayer;
    public bool IsNetwork => true;
    public MatchMemory Memory { get; }
    public float Alpha => _retired ? 0 : Session.TickProgress / 1000f;

    /// <summary>Samma match räknad från början, när vi har varit borta. Den här är slut då.</summary>
    public NetMatch? Next { get; private set; }

    /// <summary>Efter varje tick, men bara det sista i varje bildruta medan matchen räknar ikapp.</summary>
    public event Action? Ticked;

    /// <summary>Någon pekade på kartan.</summary>
    public event Action<Mark>? Marked;

    /// <summary>Reprisen som sparades när spelen gick isär, eller null.</summary>
    public string? DesyncFile { get; private set; }

    /// <summary>Reprisen som sparades när förbindelsen tog slut mitt i matchen, eller null.</summary>
    public string? EndFile { get; private set; }

    /// <summary>1 när spelet går, 0 när det har stått still så länge att det märks. Pausen är allas och går genom Pause.</summary>
    public int Speed
    {
        get => Session.Phase == SessionPhase.Playing && Session.StalledMs < ShowWaitAfterMs && !Paused ? 1 : 0;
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

    public string NameOf(int player) => player >= 0 && player < Replay.Names.Count ? Replay.Names[player] : "Någon";

    /// <summary>Finns gruppen kvar, så att den kan spela igen?</summary>
    public bool InLobby => Session.Phase == SessionPhase.Lobby;

    private void Listen()
    {
        var session = Session;
        // Det som hände medan vi var borta har de andra redan fått veta.
        void Tell(string text)
        {
            if (!session.CatchingUp) NetGame.Talk.Tell(text);
        }
        session.Ticked += () =>
        {
            if (_retired) return;
            Memory.Update(State);
            // Vyn behöver inte rita varje tick när tusentals ska köras ikapp. Den får det sista.
            _skippedTick = session.CatchingUp;
            if (!_skippedTick) Ticked?.Invoke();
        };
        session.Desynced += tick => { if (!_retired) SaveDesync(tick); };
        session.TakenOver += p =>
        {
            if (!_retired && p != LocalPlayer) Tell($"{NameOf(p)} är borta. Datorn sköter gården.");
        };
        session.Returned += p =>
        {
            if (!_retired) Tell(p == LocalPlayer ? "Du har din gård igen." : $"{NameOf(p)} är tillbaka på sin gård.");
        };
        session.StatusChanged += () => { if (!_retired) FollowStatus(session.Status); };
        session.Marked += mark => { if (!_retired) Marked?.Invoke(mark); };
        session.BackInLobby += () =>
        {
            if (!_retired && !session.IsHost) NetGame.Talk.Tell($"{session.Lobby.Slots[0].Name} har öppnat lobbyn igen.");
        };
        session.Ended += _ => { if (!_retired) SaveEnd(); };
        session.Restarted += () =>
        {
            if (_retired) return;
            _retired = true;
            Next = new NetMatch(session, _clock);
        };
        session.MovedTo += next =>
        {
            if (_retired) return;
            Session = next;
            NetGame.Talk.Listen(next);
            Listen();
        };
    }

    /// <summary>Paus, avbrott och ny värd blir en rad i pratet, så att alla ser vad som hände och vem det gällde.</summary>
    private void FollowStatus(Status status)
    {
        if (Session.Phase != SessionPhase.Playing) return;
        if (status.PausedBy != _pausedBy)
        {
            if (status.PausedBy >= 0) NetGame.Talk.Tell(status.PausedBy == LocalPlayer ? "Du pausade." : $"{NameOf(status.PausedBy)} pausade.");
            _pausedBy = status.PausedBy;
        }
        if (Session.HostPlayer != _host)
        {
            _host = Session.HostPlayer;
            NetGame.Talk.Tell(_host == LocalPlayer ? "Du är värd nu." : $"{NameOf(_host)} är värd nu.");
        }
        for (int p = 0; p < status.Players.Count; p++)
        {
            var (before, now) = (p < _links.Length ? _links[p] : LinkState.Here, status.Players[p].State);
            if (p == LocalPlayer || before == now || !_game.IsHuman(p)) continue;
            if (now == LinkState.Gone) NetGame.Talk.Tell($"{NameOf(p)} har tappat kontakten.");
            else if (before == LinkState.Gone) NetGame.Talk.Tell($"{NameOf(p)} är tillbaka.");
        }
        _links = status.Players.Select(p => p.State).ToArray();
    }

    // ---- Pausen, och det man kan göra åt väntan ----

    public bool Paused => Session.PausedBy >= 0 && Session.Position >= Session.Status.PausedAt - 100;

    /// <summary>Pausar för alla, eller sätter igång igen med en nedräkning. Ett tryck under nedräkningen pausar på nytt.</summary>
    public void TogglePause()
    {
        if (State.Winner < 0) Session.Request(Session.PausedBy >= 0 && Session.ResumeInMs < 0 ? Wish.Resume : Wish.Pause);
    }

    /// <summary>Vad spelaren behöver veta om förbindelserna just nu, viktigast först.</summary>
    public (Trouble Kind, string Text, string Detail) Situation
    {
        get
        {
            // Sedan spelen gått isär är det viktigast, också när de andra har gått.
            if (DesyncFile is not null && !InLobby)
                return (Trouble.Apart, "Spelen räknade olika, och matchen kan inte fortsätta.", $"Reprisen är sparad och visar var det gick fel: {Path.GetFileName(DesyncFile)}");
            if (InLobby) return (Trouble.LobbyOpen, Session.IsHost ? "Lobbyn är öppen igen." : $"{Session.Lobby.Slots[0].Name} har öppnat lobbyn för en ny match.", "");
            if (Session.Phase == SessionPhase.Ended)
            {
                var (what, advice) = NetGame.Explain(Session);
                return (Trouble.Ended, what, advice);
            }
            if (Session is HostSession { Alone: true })
                return (Trouble.Alone, "Ingen av de andra svarar.", "Troligen är det ditt internet som är borta, och de andra spelar vidare. Spelet letar efter dem och går tillbaka dit så fort det går.");
            if (Session is HostSession { GatheringFor: { Count: > 0 } coming })
                return (Trouble.Gathering, "Du är värd nu.", $"Väntar på {string.Join(" och ", coming.Select(NameOf))}.{Left()}");
            if (Session is ClientSession { Heir: >= 0 and var heir }) return (Trouble.Lost, $"{NameOf(Session.HostPlayer)} är borta.", $"{NameOf(heir)} blir värd. Ansluter dit.");
            if (!Session.Connected) return (Trouble.Lost, $"Tappade kontakten med {NameOf(Session.HostPlayer)}.", "Försöker igen.");
            if (Session.CatchingUp || !_game.IsHuman(LocalPlayer))
            {
                int host = Session.Status.Players.Count > LocalPlayer ? Session.Status.Players[LocalPlayer].Progress / 10 : 0;
                return (Trouble.CatchingUp, $"Räknar ikapp{(host is > 0 and < 100 ? $", {host} %" : "")}.", _game.IsHuman(LocalPlayer) ? "" : "Datorn sköter din gård så länge.");
            }
            if (Paused)
            {
                if (Session.ResumeInMs is >= 0 and var ms) return (Trouble.Paused, $"Fortsätter om {ms / 1000 + 1}", "");
                return (Trouble.Paused, Session.PausedBy == LocalPlayer ? "Du har pausat." : $"{NameOf(Session.PausedBy)} har pausat.", "Vem som helst kan sätta igång det igen.");
            }
            if (Session.StalledMs >= ShowWaitAfterMs)
            {
                var missing = Session.WaitingFor;
                var link = missing.Count == 1 && missing[0] < Session.Status.Players.Count ? Session.Status.Players[missing[0]] : default;
                string who = string.Join(" och ", missing.Select(NameOf));
                return link.State == LinkState.CatchingUp ? (Trouble.Waiting, $"{who} är tillbaka och räknar ikapp, {link.Progress / 10} %.", "") : (Trouble.Waiting, $"Väntar på {who}.", Left().Trim());
            }
            return default;
        }
    }

    private string Left() => Session.PatienceLeftMs is >= 0 and var ms ? $" Datorn tar över gården om {ms / 1000 + 1} s." : "";

    public string? Notice => Situation is { Kind: not Trouble.None } s ? $"{s.Text} {s.Detail}".Trim() : null;

    public void Submit(CommandType type, int a = 0, int b = 0, int c = 0) => Session.Submit(type, a, b, c);

    /// <summary>Tiden tas från klockan och inte från delta, så att en seg bildruta inte gör oss sena.</summary>
    public void Update(double delta)
    {
        NetGame.Update(Session, _clock);
        if (!_skippedTick || _retired) return;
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
        if (Session is ClientSession guest) NetGame.Remember(guest);
        if (_leaving || DesyncFile is not null || State.Winner >= 0) return;
        EndFile = Path.Combine(GameFiles.SaveDir, $"avbruten_{DateTime.Now:yyyy-MM-dd_HHmmss}_spelare{LocalPlayer}.hkr");
        Save(EndFile);
    }

    // ---- Efter matchen ----

    /// <summary>Värden öppnar lobbyn för en ny match med samma grupp. Går när matchen är avgjord eller har gått isär.</summary>
    public bool CanOpenLobby => Session is HostSession { Phase: SessionPhase.Playing or SessionPhase.Desynced } && (State.Winner >= 0 || DesyncFile is not null);

    /// <summary>Lämnar matchen men inte gruppen: lobbyn tar över sessionen. Svarar false om lobbyn inte är öppen.</summary>
    public bool GoToLobby()
    {
        if (CanOpenLobby) ((HostSession)Session).BackToLobby();
        if (!InLobby) return false;
        _retired = true;
        NetGame.SetLobby(Session);
        return true;
    }

    /// <summary>Lämnar matchen och stänger förbindelsen, om den inte har lämnats vidare.</summary>
    public void Dispose()
    {
        if (_retired) return;
        _leaving = true;
        Session.Dispose();
    }
}
