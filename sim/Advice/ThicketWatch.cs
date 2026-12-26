using System.Collections.Generic;
using System.Linq;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Sim.Advice;

/// <summary>Det som är värt att säga om hallonsnåret. Ours: det är vi, annars en granne.</summary>
public enum ThicketNews : byte
{
    /// <summary>Gården har börjat hålla snåret.</summary>
    Taken,

    /// <summary>Halva tiden är gången.</summary>
    Half,

    /// <summary>Tre minuter kvar.</summary>
    Soon,

    /// <summary>En minut kvar.</summary>
    Last,

    /// <summary>Tiden är inne, men sylten räcker inte.</summary>
    JamMissing,

    /// <summary>Gården stod redan där, och nu är den första burken kokad: klockan börjar gå.</summary>
    Started,
}

/// <summary>Player håller snåret och har Left tick kvar. HasJam: sylten är kokad. Counts: klockan går, för det finns en första burk.</summary>
public sealed record ThicketReport(ThicketNews News, byte Player, bool Ours, int Left, bool HasJam, bool Counts);

/// <summary>
/// Håller ett öga på hallonsnåret åt en spelare: när det byter ägare, och när någon närmar sig segern där. Som utkiken läser
/// den bara, och samma tillstånd i samma ordning ger samma rapporter. Byter snåret ägare gång på gång sägs det inte varje gång.
/// </summary>
public sealed class ThicketWatch
{
    /// <summary>Så länge efter en rad om att en gård har tagit snåret kommer ingen ny om samma gård.</summary>
    public const int Quiet = 120 * GameState.TicksPerSecond;

    private const int Minute = 60 * GameState.TicksPerSecond;

    private readonly byte _player;
    private readonly int[] _taken = NewClock();
    private readonly int[] _told = new int[8]; // hur långt gården hade kommit när det sades senast, som ThicketNews
    private byte _holder = GameMap.NoOwner;
    private bool _waited; // den som håller snåret har stått där utan en enda burk

    public ThicketWatch(byte player) => _player = player;

    private static int[] NewClock()
    {
        var ticks = new int[8];
        System.Array.Fill(ticks, -Quiet);
        return ticks;
    }

    /// <summary>Börjar från hur det är nu, i ett laddat spel.</summary>
    public void StartFrom(GameState s)
    {
        if (!s.HasThicketVictory) return;
        _holder = Holder(s);
        if (_holder != GameMap.NoOwner) _taken[_holder] = s.TickCount;
        _waited = _holder != GameMap.NoOwner && !s.HasStartedJam(_holder);
        foreach (var p in s.Players) _told[p.Id] = (int)Stage(s, p.Id);
    }

    /// <summary>Den som håller snåret. Ett lag räknas som en: vi själva om det är vårt, annars den första i laget.</summary>
    private byte Holder(GameState s)
    {
        byte holder = s.ThicketHolder;
        if (holder == GameMap.NoOwner) return holder;
        // Vi själva eller en lagkamrat. Förut gällde det bara lagkamraten: den som själv höll snåret fick höra att den första i laget gjorde det.
        if (!s.AreEnemies(holder, _player)) return _player;
        foreach (var p in s.Players) if (!s.AreEnemies(p.Id, holder)) return p.Id;
        return holder;
    }

    /// <summary>Hur långt gården har kommit.</summary>
    private static ThicketNews Stage(GameState s, int player)
    {
        int left = s.ThicketTicksLeft(player), need = s.Data.Thicket!.HoldTicks;
        if (left == 0) return ThicketNews.JamMissing;
        if (left <= Minute) return ThicketNews.Last;
        if (left <= 3 * Minute) return ThicketNews.Soon;
        return left * 2 <= need ? ThicketNews.Half : ThicketNews.Taken;
    }

    /// <summary>Anropas ungefär en gång i sekunden.</summary>
    public ThicketReport? Update(GameState s)
    {
        if (!s.HasThicketVictory || s.Winner >= 0) return null;
        // Den som har fått tiden tillbakavriden en bra bit kan komma dit igen, och då är det nytt.
        foreach (var p in s.Players)
        {
            var stage = Stage(s, p.Id);
            if (_told[p.Id] > (int)stage && s.ThicketHolder != GameMap.NoOwner && s.AreEnemies(s.ThicketHolder, p.Id)) _told[p.Id] = (int)stage;
        }
        byte holder = Holder(s);
        if (holder == GameMap.NoOwner) return null;
        ThicketReport Report(ThicketNews news) => new(news, holder, holder == _player, s.ThicketTicksLeft(holder), s.JarsMade(holder) >= s.Data.Thicket!.Jars, s.HasStartedJam(holder));
        var now = Stage(s, holder);
        bool changed = _holder != holder, started = !changed && _waited && s.HasStartedJam(holder);
        (_holder, _waited) = (holder, !s.HasStartedJam(holder));
        if ((int)now > _told[holder])
        {
            _told[holder] = (int)now;
            _taken[holder] = s.TickCount;
            return Report(now);
        }
        // Det viktigaste som händer där efter att någon har ställt sig i hallonen. I sjätte speltestet började klockan gå utan att
        // någon sade det.
        if (started) return Report(ThicketNews.Started);
        if (!changed || s.TickCount - _taken[holder] < Quiet) return null;
        _taken[holder] = s.TickCount;
        return Report(ThicketNews.Taken);
    }

    /// <summary>
    /// Där de som vann vid snåret står tätast, åt kameran när matchen är slut. Den gick förut till den första i listan, som
    /// kunde vara den som just jagade någon i utkanten.
    /// </summary>
    public static TilePoint? Crowd(GameState s)
    {
        var there = s.People.Where(p => s.HasWon(p.Owner) && p.Unit >= 0 && !p.Inside && s.IsAtThicket(p.Tile)).Select(p => p.Tile).ToList();
        TilePoint? best = null;
        int most = 0;
        foreach (var t in there)
        {
            int near = there.Count(o => IntMath.Abs(o.X - t.X) <= 5 && IntMath.Abs(o.Y - t.Y) <= 3);
            if (near > most) (most, best) = (near, t);
        }
        return best;
    }
}
