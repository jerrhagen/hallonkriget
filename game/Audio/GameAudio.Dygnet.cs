using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.View;

namespace Hallonkriget.Game.Audio;

/// <summary>
/// Bakgrunden: vinden, fåglarna, flugorna och syrsorna efter klockan och vädret. Varje stund på dygnet har sin egen slinga
/// (art/ljud/background.py), och de tonas över i varandra under en timme eller två på spelets klocka, en halv minut på riktigt.
///
/// Timmen och vädret är de som syns. Därför hör man också regnet innan det kommer: fåglarna tystnar och vinden tar i.
/// </summary>
public partial class GameAudio
{
    /// <summary>Så svagt är det som inte har sin tid på dygnet. Där stannar slingan också.</summary>
    private const float Quiet = -50;

    /// <summary>
    /// En slinga som har sin tid på dygnet. Share är hur stor del av den som hörs, 0 till 1, rakt emellan punkterna. Den räknas i
    /// effekt och inte i dB, så att två som tonas över i varandra tillsammans är lika starka hela vägen.
    /// </summary>
    private sealed record Hours(string Name, (float Hour, float Share)[] Day);

    private const string Blackbird = "skymning";

    private static readonly Hours[] Loops =
    {
        // Alla på en gång strax efter fyra, och tystare när solen har kommit upp.
        new("gryning", new (float, float)[] { (0, 0), (2.7f, 0), (3.6f, 0.35f), (4.3f, 1.2f), (6, 1), (7.8f, 0), (24, 0) }),
        // Förmiddagen: en i taget. På eftermiddagen hörs de knappt.
        new("faglar", new (float, float)[] { (0, 0), (5.8f, 0), (7.8f, 1), (11, 0.9f), (13.5f, 0.2f), (17, 0.2f), (18.5f, 0.4f), (20, 0), (24, 0) }),
        // Värmen: flugorna, gräshopporna och löven.
        new("eftermiddag", new (float, float)[] { (0, 0), (10, 0), (13, 1), (17, 1), (19, 0), (24, 0) }),
        // Koltrasten i kvällningen.
        new(Blackbird, new (float, float)[] { (0, 0), (17.8f, 0), (19.3f, 1), (21.2f, 1), (22.4f, 0), (24, 0) }),
        // Syrsorna. Mot morgonen är nästan också de tysta.
        new("kvall", new (float, float)[] { (0, 0.65f), (2.4f, 0.35f), (3.8f, 0), (20.2f, 0), (22, 1.1f), (24, 0.65f) }),
    };

    /// <summary>
    /// Vinden i dB när det är alldeles stilla, och så mycket mer i full vind. Styrkan är den som syns (View.Wind): mest på
    /// eftermiddagen, nästan inget på natten, och den tar i innan de första dropparna. En by som går genom bildens mitt hörs också.
    /// </summary>
    private const float AirAtRest = -6.2f, AirInFullWind = 12.2f, AirInGust = 5;

    /// <summary>Så många dB tystare blir djuren när det drar ihop sig.</summary>
    private const float RainHushes = 24;

    /// <summary>När det har slutat regna är det koltrasten som börjar, medan det ännu droppar. Så stor del av slingan hörs mitt på dagen.</summary>
    private const float AfterRain = 0.8f, BlackbirdFrom = 5, BlackbirdUntil = 20;

    /// <summary>Den som har valt dagsljus jämt hör dagen gå från förmiddag till eftermiddag, men aldrig natten: den syns inte.</summary>
    private const float EarliestInDaylight = 8, LatestInDaylight = 17;

    /// <summary>I menyn är det en vacker förmiddag.</summary>
    private const float MenuHour = 10.5f;

    /// <summary>Göken ropar på morgonen och framåt kvällen, ugglan mitt i natten.</summary>
    private const float OwlFrom = 22.5f, OwlUntil = 2.7f;

    private readonly Dictionary<string, AudioStreamPlayer> _byHour = new();
    private AudioStreamPlayer _wind = null!, _rain = null!;
    private double _untilOwl = 25;

    /// <summary>Slingorna har olika längd, så att blandningen inte upprepar sig.</summary>
    private void AddBackground()
    {
        _wind = AddLoop("luft");
        foreach (var loop in Loops) _byHour[loop.Name] = AddLoop(loop.Name);
        _rain = AddLoop("regn");
        AddWeather();
        ClearSky();
    }

    private AudioStreamPlayer AddLoop(string name)
    {
        var player = new AudioStreamPlayer { Bus = BackgroundBus, Stream = _bank.Track($"background/{name}", loop: true), VolumeDb = Quiet };
        AddChild(player);
        return player;
    }

    /// <summary>Värdet vid ett klockslag, rakt emellan punkterna.</summary>
    private static float ByHour((float Hour, float Value)[] curve, float hour)
    {
        for (int i = 1; i < curve.Length; i++)
            if (hour <= curve[i].Hour)
                return Mathf.Lerp(curve[i - 1].Value, curve[i].Value, (hour - curve[i - 1].Hour) / (curve[i].Hour - curve[i - 1].Hour));
        return curve[^1].Value;
    }

    /// <summary>Hur starkt en slinga ska höras, i dB.</summary>
    private static float GainOf(Hours loop, float hour, Weather.Sky sky)
    {
        float share = ByHour(loop.Day, hour);
        if (loop.Name == Blackbird && hour is > BlackbirdFrom and < BlackbirdUntil) share = Mathf.Max(share, AfterRain * sky.Wet * (1 - sky.Near));
        return share <= 0.0001f ? Quiet : 10 * Mathf.Log(share) / Mathf.Log(10) - RainHushes * sky.Near;
    }

    private float WindGain()
    {
        // En by är drygt en gång vindens styrka och lä en tredjedel (Wind.At), och är det stilla finns det inga byar att höra.
        float gust = _listener is null ? 0 : Wind.At(Visible().Center) / Mathf.Max(Wind.Strength, 0.01f) - 0.7f;
        return AirAtRest + AirInFullWind * Wind.Strength + AirInGust * gust * Mathf.Min(1, 2 * Wind.Strength);
    }

    /// <summary>Från några droppar till ösregn är det femton dB.</summary>
    private static float RainAt(Weather.Sky sky) => sky.Rain <= 0.02f ? Quiet : -15 * (1 - Mathf.Sqrt(sky.Rain));

    /// <summary>Bakgrunden vid klockslaget och i vädret som syns. Ingenting ändras fortare än sex dB i sekunden.</summary>
    private void SetBackground(float hour, Weather.Sky sky, float step)
    {
        foreach (var loop in Loops) Towards(_byHour[loop.Name], loop.Name, GainOf(loop, hour, sky), step);
        Towards(_wind, "luft", WindGain(), step);
        Towards(_rain, "regn", RainAt(sky), step);
        SetWeather(sky, step);
    }

    private void Towards(AudioStreamPlayer player, string name, float gain, float step)
    {
        player.VolumeDb = Mathf.MoveToward(player.VolumeDb, Mathf.Max(gain, Quiet), player.VolumeDb < -30 ? step * 3 : step);
        if (player.VolumeDb <= Quiet) player.Stop();
        else if (!player.Playing && player.Stream is { } stream)
        {
            // Från ett nytt ställe varje gång, så att den ena morgonen inte är den andra lik.
            player.Play((float)(_random.NextDouble() * stream.GetLength()));
            Count(name);
        }
    }

    private void UpdateTimeOfDay(bool running, double delta)
    {
        float hour = Daylight.Still
            ? Mathf.Clamp((float)(Weather.HoursOf(_listener!.Match.State.Clock, 0) % 24), EarliestInDaylight, LatestInDaylight)
            : Mathf.PosMod(Daylight.Hour, 24);
        _music.Hour = hour;
        var sky = Daylight.Sky;
        SetBackground(hour, sky, 6 * (float)delta);
        UpdateThunder(running, delta);

        if (!running || sky.Near > 0.3f || _listener!.Mode == MusicMode.Battle) return;
        if ((hour is > 4 and < 11.5f or > 18 and < 20.5f) && (_untilCuckoo -= delta) <= 0)
        {
            _untilCuckoo = ShortestCuckoo + _random.NextDouble() * (LongestCuckoo - ShortestCuckoo);
            Play("gok");
        }
        else if ((hour is > OwlFrom or < OwlUntil) && (_untilOwl -= delta) <= 0)
        {
            _untilOwl = ShortestCuckoo + _random.NextDouble() * (LongestCuckoo - ShortestCuckoo);
            Play("uggla");
        }
    }

    /// <summary>Matchen är slut och menyn tar vid, eller spelet har just startat: förmiddag och uppehåll, genast.</summary>
    private void ClearSky()
    {
        if (_music is not null) _music.Hour = MenuHour;
        SetBackground(MenuHour, Weather.Fair, 1000);
    }
}
