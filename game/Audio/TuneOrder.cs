using System;
using System.Collections.Generic;
using System.Linq;

namespace Hallonkriget.Game.Audio;

/// <summary>
/// Vilken låt som kommer härnäst när det är lugnt. Gården har fem låtar, och varje låt har flera kläder: samma melodi på andra
/// instrument och med repriserna i annan ordning (art/ljud/variations.py). Alla låtar spelas innan någon kommer igen, och då kommer
/// den i nästa klädsel. På natten finns en egen, långsam uppsättning.
/// </summary>
public sealed class TuneOrder
{
    public sealed record Tune(string Name, string[] Day, string? Night);

    public static readonly Tune[] Tunes =
    {
        new("garden", new[] { "garden", "garden_2", "garden_3" }, "garden_natt"),
        new("polska", new[] { "polska", "polska_2", "polska_3" }, "polska_natt"),
        new("vals", new[] { "vals", "vals_2", "vals_3" }, "vals_natt"),
        new("schottis", new[] { "schottis", "schottis_2", "schottis_3" }, null),
        new("visa", new[] { "visa", "visa_2", "visa_3" }, "visa_natt"),
    };

    public const string March = "mobilisering";

    /// <summary>Med en armé på gården kommer marschen tillbaka efter så många av gårdens låtar.</summary>
    public const int BetweenMarches = 3;

    /// <summary>Nattens låtar börjar från och med skymningen, och inte så sent att de räcker långt in på morgonen: en låt varar tre till fyra timmar på spelets klocka.</summary>
    public const float NightFrom = 20.25f, NightUntil = 2.5f;

    private readonly Random _random;
    private readonly List<int> _day = new(), _night = new();
    private readonly List<int>[] _clothes = Tunes.Select(_ => new List<int>()).ToArray();
    private readonly int[] _worn = new int[Tunes.Length];
    private int _last, _sinceMarch;

    public TuneOrder(Random random)
    {
        _random = random;
        Reset();
    }

    public static bool IsNight(float hour) => hour is >= NightFrom or < NightUntil;

    /// <summary>En ny match: gånglåten först, som den alltid har låtit.</summary>
    public void Reset()
    {
        (_last, _sinceMarch) = (-1, 0);
        _day.Clear();
        _night.Clear();
        Array.Fill(_worn, -1);
        foreach (var c in _clothes) c.Clear();
    }

    /// <summary>Marschen spelas nu, för att armén samlas.</summary>
    public string Gather()
    {
        _sinceMarch = 0;
        return March;
    }

    public string Next(bool army, bool night)
    {
        if (army && !night && _sinceMarch >= BetweenMarches) return Gather();
        _sinceMarch++;
        if (night)
        {
            _last = Draw(_night, Tunes.Length, i => Tunes[i].Night is not null, _last);
            return Tunes[_last].Night!;
        }
        _last = First(_day, Tunes.Length, _last);
        _worn[_last] = First(_clothes[_last], Tunes[_last].Day.Length, _worn[_last]);
        return Tunes[_last].Day[_worn[_last]];
    }

    /// <summary>Den första i listan börjar: gånglåten i matchen, och varje låt som den alltid har låtit. Sedan drar slumpen.</summary>
    private int First(List<int> left, int count, int last)
    {
        if (last >= 0) return Draw(left, count, _ => true, last);
        left.AddRange(Enumerable.Range(1, count - 1));
        return 0;
    }

    /// <summary>En ur högen, slumpad, men aldrig samma som sist. När ingen är kvar läggs alla tillbaka.</summary>
    private int Draw(List<int> left, int count, Func<int, bool> member, int last)
    {
        if (!left.Any(i => i != last))
        {
            left.Clear();
            left.AddRange(Enumerable.Range(0, count).Where(member));
        }
        var open = left.Where(i => i != last).ToList();
        int pick = open[_random.Next(open.Count)];
        left.Remove(pick);
        return pick;
    }
}
