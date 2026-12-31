using System;
using System.Collections.Generic;
using System.Text.Json;
using Hallonkriget.Sim.Events;

namespace Hallonkriget.Sim.Advice;

/// <summary>
/// Det rådgivaren förklarar första gången det händer den egna gården: drängen som röker, pysslingen som tappar det hen bär,
/// katten på bordet. Varje sak sägs en gång per match. Raderna står under "forsta" i data/radgivare.json.
/// </summary>
public sealed class FirstTimes
{
    /// <summary>Så länge väntar rådgivaren innan han berättar att han går att skicka.</summary>
    public const int IntroduceAfter = 4 * 60 * GameState.TicksPerSecond;

    private readonly List<(string Key, string Text)> _lines = new();
    private readonly List<string> _said = new();
    private readonly Queue<string> _waiting = new();
    private readonly byte _player;

    public FirstTimes(string json, Faction faction, byte player)
    {
        _player = player;
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.GetProperty(faction == Faction.Torpet ? "sixten" : "major").TryGetProperty("forsta", out var lines)) return;
        foreach (var l in lines.EnumerateObject()) _lines.Add((l.Name, l.Value.GetString()!));
    }

    /// <summary>Läser händelserna i ticket. Ska anropas varje tick: händelserna finns bara då.</summary>
    public void Read(GameState s)
    {
        if (s.TickCount == IntroduceAfter && s.Mission is null && s.ScoutOf(_player) is not null) Note("skicka");
        foreach (var e in s.Events)
        {
            bool mine = e.Player == _player;
            switch (e.Kind)
            {
                case GameEventKind.ScoutSent when mine && !_said.Contains("skicka"): _said.Add("skicka"); break;
                case GameEventKind.LitPipe when mine: Note("pipa"); break;
                case GameEventKind.Frightened when mine && e.Good >= 0: Note("tappat"); break;
                case GameEventKind.AteTreat when mine: Note(s.Data.Goods[e.Good].Id); break;
                case GameEventKind.FellAsleep when mine: Note("somnat"); break;
                case GameEventKind.Stole when !mine && e.Good >= 0 && s.Buildings[e.Building].Owner == _player: Note("stulet"); break;
                case GameEventKind.CatOnTable when !mine && s.Buildings[e.Building].Owner == _player: Note("bordet"); break;
                case GameEventKind.ChasedOff when mine: Note("bortjagad"); break;
                case GameEventKind.ChurchBegan when mine: Note("kyrktid"); break;
                case GameEventKind.GuestServed when mine: Note("gast"); break;
            }
        }
        // Pannkakorna bärs utan att något händer.
        if (s.TickCount % 50 != 0 || _said.Contains("pannkakor")) return;
        foreach (var p in s.People)
            if (p.Owner == _player && s.IsHappy(p))
            {
                Note("pannkakor");
                return;
            }
    }

    private void Note(string key)
    {
        if (_said.Contains(key)) return;
        _said.Add(key);
        foreach (var l in _lines) if (l.Key == key) _waiting.Enqueue(l.Text);
    }

    /// <summary>Vad raden handlar om, eller null när den inte är en av de här.</summary>
    public string? KeyOf(string text)
    {
        foreach (var l in _lines) if (l.Text == text) return l.Key;
        return null;
    }

    /// <summary>Raden som är på tur, eller null.</summary>
    public string? Next() => _waiting.Count > 0 ? _waiting.Dequeue() : null;
}
