using System;
using System.Collections.Generic;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Advice;

/// <summary>
/// De av gårdens folk som nyss gav upp av hunger, och som rådgivaren inte har talat om än: vilka de var, och vad det betyder. Den som
/// arbetar är tillbaka efter vilan med yrket kvar, soldaten blir rekryt och ska rustas på nytt, och ett djur kommer inte ut igen. Reglerna
/// står i GameState.GiveUp; här läses bara händelserna, som finns i ett tick. Read ska därför anropas varje tick.
/// </summary>
public sealed class WentHome
{
    /// <summary>Så många slag nämns i ett råd. Är de fler nämns de första, och sedan hur många som är kvar.</summary>
    public const int MostNamed = 4;

    /// <summary>Hinner han inte säga det på så lång tid är det gammalt. Då är de snart uppe igen.</summary>
    private const int Stale = Advisor.GaveUpPause + 30 * GameState.TicksPerSecond;

    private readonly byte _player;
    private readonly List<(int Tick, int Person, int Profession, int Unit, TilePoint At)> _people = new();

    public WentHome(byte player) => _player = player;

    public int Count => _people.Count;

    public void Clear() => _people.Clear();

    public void Read(GameState s)
    {
        if (_people.Count > 0) _people.RemoveAll(p => s.TickCount - p.Tick > Stale);
        foreach (var e in s.Events)
        {
            switch (e.Kind)
            {
                case GameEventKind.GaveUp when e.Player == _player && !(e.Unit >= 0 && s.Data.Units[e.Unit].Household):
                    _people.Add((s.TickCount, e.Person, e.Unit >= 0 ? -1 : ProfessionOf(s, e.Person), e.Unit, e.At));
                    break;
                // Den som blev utkastad ur sitt hus var inte hungrig.
                case GameEventKind.ChasedOut:
                    _people.RemoveAll(p => p.Person == e.Person);
                    break;
                case GameEventKind.Taken:
                    _people.RemoveAll(p => p.Tick == s.TickCount && p.At == e.At);
                    break;
            }
        }
    }

    private static int ProfessionOf(GameState s, int person)
    {
        foreach (var p in s.People)
        {
            if (p.Id != person) continue;
            if (p.Role == PersonRole.Worker) return s.Data.ProfessionIndex(p.Profession);
            foreach (var j in s.Data.Professions) if (j.Role == p.Role) return j.Index;
        }
        return -1;
    }

    public bool AnyWorkers => _people.Exists(p => p.Unit < 0);

    /// <summary>De som blir rekryter igen.</summary>
    public int Soldiers(GameData data) => _people.FindAll(p => p.Unit >= 0 && data.Units[p.Unit].Recruits > 0).Count;

    public bool AnyAnimals(GameData data) => _people.Exists(p => p.Unit >= 0 && data.Units[p.Unit].Recruits == 0);

    /// <summary>"bagaren, två bärare och tre ur Räfsbrigaden": de med ett eget hus först, för det är där det står still.</summary>
    public string Names(GameState s, IReadOnlyList<CompanyWords> companies)
    {
        var kinds = new List<(int Order, int Profession, int Unit, int Count)>();
        foreach (var p in _people)
        {
            int i = kinds.FindIndex(k => k.Profession == p.Profession && k.Unit == p.Unit);
            if (i >= 0) kinds[i] = kinds[i] with { Count = kinds[i].Count + 1 };
            else kinds.Add((p.Unit >= 0 ? s.Data.Units[p.Unit].Recruits > 0 ? 3 : 4 : p.Profession >= 0 && s.Data.Professions[p.Profession].Role == PersonRole.Worker ? 1 : 2, p.Profession, p.Unit, 1));
        }
        var named = new List<(string, int)>();
        for (int order = 1; order <= 4; order++)
            foreach (var k in kinds)
                if (k.Order == order) named.Add((k.Unit >= 0 ? Company(companies, s.Data.Units[k.Unit], k.Count) : Trade(s, k.Profession, k.Count), k.Count));
        return Join(named, MostNamed);
    }

    /// <summary>"bagaren" när gården bara har en, annars "en bagare", och "två bagare".</summary>
    private string Trade(GameState s, int profession, int count)
    {
        if (profession < 0) return count == 1 ? "en av oss" : $"{Word(count)} av oss";
        var j = s.Data.Professions[profession];
        if (count > 1) return $"{Word(count)} {j.Many.ToLowerInvariant()}";
        int all = 0;
        foreach (var p in s.People)
            if (p.Owner == _player && p.Role == j.Role && (j.Role != PersonRole.Worker || p.Profession == j.Id)) all++;
        string name = j.Name.ToLowerInvariant();
        return all == 1 ? name + (name[^1] is 'a' or 'e' ? "n" : "en") : $"en {name}";
    }

    /// <summary>"tre ur Räfsbrigaden", "en gås". Orden står under forbanden hos var och en av rösterna i data/radgivare.json, i en och i flera.</summary>
    public static string Company(IReadOnlyList<CompanyWords> companies, UnitDef unit, int count)
    {
        foreach (var c in companies)
            if (c.Unit == unit.Id) return (count == 1 ? c.One : c.Many).Replace("{antal}", Word(count));
        return "";
    }

    /// <summary>"a, b och c". Är de fler än most står de första där, och sedan hur många som är kvar.</summary>
    public static string Join(IReadOnlyList<(string Text, int Count)> named, int most)
    {
        var parts = new List<string>();
        int rest = 0;
        for (int i = 0; i < named.Count; i++)
            if (named.Count <= most || i < most - 1) parts.Add(named[i].Text);
            else rest += named[i].Count;
        if (rest > 0) parts.Add($"{Word(rest)} till");
        if (parts.Count < 2) return parts.Count == 0 ? "" : parts[0];
        return string.Join(", ", parts.GetRange(0, parts.Count - 1)) + " och " + parts[^1];
    }

    /// <summary>"tre minuter", "en minut": så länge ligger den som har gett upp till sängs, eller ett annat antal tick uppåt i hela minuter.</summary>
    public static string Minutes(int ticks)
    {
        const int minute = 60 * GameState.TicksPerSecond;
        int whole = IntMath.Max(1, (ticks + minute - 1) / minute);
        return whole == 1 ? "en minut" : $"{Word(whole)} minuter";
    }

    private static string Word(int n) => Advisor.Word(n);
}

/// <summary>Så säger man vilka det är ur ett förband: "en ur Räfsbrigaden" och "{antal} ur Räfsbrigaden". Unit är enhetens id.</summary>
public sealed record CompanyWords(string Unit, string One, string Many);
