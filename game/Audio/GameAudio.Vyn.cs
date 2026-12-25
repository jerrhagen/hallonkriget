using System;
using System.Collections.Generic;
using Godot;
using Hallonkriget.Game.View;

namespace Hallonkriget.Game.Audio;

/// <summary>
/// Det som hörs när det syns. Simuleringen räknar ett slag eller ett steg i en fälla en stund innan det har hänt i bild, och
/// vet inte att en planka har landat eller att en kråka har lyft. Därför säger vyn själv till, på platsen och i den bildruta där det sker.
/// </summary>
public partial class GameAudio
{
    /// <summary>Gården i bild. Därifrån vet ljudet vad folk har för sig: vem som sågar, vem som gräver och vem som dricker kaffe.</summary>
    public static WorldView? World { get; set; }

    /// <summary>
    /// Något lät på en plats på kartan. own: det gäller spelaren själv, och ett ljud av slaget Event hörs då svagt också utanför bilden.
    /// from: så många sekunder in i ljudet det börjar.
    /// </summary>
    public static void Hear(string name, Vector2 at, SoundKind kind = SoundKind.Event, bool own = false, float quieter = 0, float from = 0) =>
        Instance?.OnHappened(new SoundSource(name, at, kind), own, quieter, from);

    /// <summary>
    /// Hur någon svarar när man klickar på hen eller ger en order: djuren med sitt läte, cyklarna med klockan, en armé med skaften i
    /// marken och gårdens folk med träskorna. Ingen talar: orden står i panelen, och tjugo gånger om dagen blir en röst ett skämt för mycket.
    /// </summary>
    public static string VoiceOf(Sim.Data.GameData data, Sim.People.Person p) => p.Unit < 0 ? "trasko" : data.Units[p.Unit].Id switch
    {
        "honschocktruppen" => "hona",
        "gasskvadronen" => "gas",
        "flaskkavalleriet" => "gris",
        "rosa" => "ko",
        "hoskrindan" => "frusta",
        "cykelkaren" => "cykelklocka",
        _ => "skaft",
    };

    // ---- Striden ----

    /// <summary>
    /// Slagen delar på ett utrymme. Trettio man slår ungefär femton slag i sekunden: då hörs vart tredje, och vart och ett svagare,
    /// så att en stor strid låter tät och inte hög.
    /// </summary>
    private static readonly HashSet<string> Blows = new() { "traff", "parad", "lock", "tung", "piska", "agg", "vedtra", "slangbella" };

    private const double CrowdFades = 1.6, FewestApart = 0.07, ApartPerBlow = 0.02;
    private const float CrowdFrom = 3, CrowdQuiets = 0.9f, QuietestCrowd = 7;

    /// <summary>Hur många slag som har hörts nyss. Varje slag lägger till ett, och de klingar av på ett par sekunder.</summary>
    private double _crowd, _lastBlow = -10;

    private bool MayStrike(string name, out float quieter)
    {
        quieter = 0;
        if (!Blows.Contains(name)) return true;
        if (_clock - _lastBlow < FewestApart + ApartPerBlow * _crowd) return false;
        quieter = Mathf.Clamp(((float)_crowd - CrowdFrom) * CrowdQuiets, 0, QuietestCrowd);
        return true;
    }

    private void CountBlow(string name)
    {
        if (!Blows.Contains(name)) return;
        _crowd++;
        _lastBlow = _clock;
    }

    // ---- Motorer och hjul: det som låter hela tiden så länge det går ----

    /// <summary>En slinga som följer den som är starkast i bild. Name är ljudet, och At är alla som kör just nu.</summary>
    private sealed class Engine
    {
        public required string Name;
        public required AudioStreamPlayer2D Player;
        public readonly List<Vector2> At = new();
    }

    private static readonly string[] EngineNames = { "traktor", "angmaskin", "skrinda", "bil" };

    private readonly Dictionary<string, Engine> _engines = new();
    private Action<string, Vector2>? _addEngine;

    /// <summary>Var mejeribilen är, eller null när den inte är ute.</summary>
    public Vector2? DairyTruck { get; set; }

    private void AddEngines()
    {
        foreach (var name in EngineNames)
        {
            var player = new AudioStreamPlayer2D { Bus = SoundBus, Attenuation = 0.0001f, MaxDistance = 100000, AreaMask = 0, VolumeDb = -60, Stream = _bank.Pick(name) };
            AddChild(player);
            _engines[name] = new Engine { Name = name, Player = player };
        }
    }

    private void StopEngines()
    {
        foreach (var e in _engines.Values)
        {
            e.Player.Stop();
            e.Player.VolumeDb = -60;
        }
        (Aeroplane, DairyTruck) = (null, null);
    }

    private void UpdateEngines(bool running, double delta)
    {
        foreach (var e in _engines.Values) e.At.Clear();
        if (running)
        {
            _listener!.CollectEngines(_addEngine ??= (name, at) => _engines[name].At.Add(at));
            if (DairyTruck is { } truck) _engines["bil"].At.Add(truck);
        }
        foreach (var e in _engines.Values)
        {
            float best = -60;
            foreach (var at in e.At)
                if (GainAt(at) is var gain && gain > best) (best, e.Player.GlobalPosition) = (gain, PanPosition(at));
            // Flygplanet är högt upp, och går bara att höra när ingen kör traktor närmare.
            if (running && e.Name == "traktor" && Aeroplane is { } plane && GainAt(plane) - 5 is var far && far > best) (best, e.Player.GlobalPosition) = (far, PanPosition(plane));
            float target = best <= Inaudible ? -60 : best;
            e.Player.VolumeDb = Mathf.MoveToward(e.Player.VolumeDb, target, 60 * (float)delta);
            if (e.Player.VolumeDb > -55 && !e.Player.Playing && e.Player.Stream is not null)
            {
                e.Player.Play();
                Count(e.Name);
            }
            else if (e.Player.VolumeDb <= -59 && e.Player.Playing) e.Player.Stop();
        }
    }

    // ---- Dygnet och vädret ----

    /// <summary>Hur starkt det hörs vid ett klockslag: timme och dB, rakt emellan punkterna.</summary>
    private static readonly (float Hour, float Gain)[] BirdsByHour = { (0, Quiet), (2.8f, Quiet), (3.8f, -8), (4.6f, 2), (6.5f, 2), (8.5f, 0), (18.5f, -1), (20.5f, -8), (22, Quiet), (24, Quiet) };
    private static readonly (float Hour, float Gain)[] CricketsByHour = { (0, -1), (2.8f, -4), (4.2f, Quiet), (19.5f, Quiet), (21, -6), (22, 0), (24, -1) };

    /// <summary>I ösregn: så mycket tystare är fåglarna och syrsorna, och så mycket mer blåser det.</summary>
    private const float RainQuiets = 16, RainBlows = 3;

    /// <summary>Ugglan ropar någon gång då och då mitt i natten.</summary>
    private const float OwlFrom = 22.5f, OwlUntil = 2.7f;

    private double _untilOwl = 25;

    private static float ByHour((float Hour, float Gain)[] curve, float hour)
    {
        for (int i = 1; i < curve.Length; i++)
            if (hour <= curve[i].Hour)
                return Mathf.Lerp(curve[i - 1].Gain, curve[i].Gain, (hour - curve[i - 1].Hour) / (curve[i].Hour - curve[i - 1].Hour));
        return curve[^1].Gain;
    }

    /// <summary>
    /// Fåglarna om dagen och starkast i gryningen, syrsorna om kvällen, regnet när det regnar, och göken eller ugglan ibland. Timmen och
    /// vädret är de som syns: den som har valt dagsljus jämt hör fåglarna jämt.
    /// </summary>
    private void UpdateTimeOfDay(bool running, double delta)
    {
        float hour = Mathf.PosMod(Daylight.Hour, 24), rain = Mathf.Clamp(Daylight.Rain, 0, 1), step = 6 * (float)delta;
        void Towards(AudioStreamPlayer player, float gain) => player.VolumeDb = Mathf.MoveToward(player.VolumeDb, Mathf.Max(gain, Quiet), player.VolumeDb < -30 ? step * 3 : step);
        Towards(_birds, ByHour(BirdsByHour, hour) - RainQuiets * rain);
        Towards(_crickets, ByHour(CricketsByHour, hour) - RainQuiets * rain);
        Towards(_wind, RainBlows * rain);
        // Från några droppar till ösregn är det femton dB.
        Towards(_rain, rain <= 0.02f ? Quiet : -15 * (1 - Mathf.Sqrt(rain)));
        if (_rain.VolumeDb <= Quiet) _rain.Stop();
        else if (!_rain.Playing)
        {
            _rain.Play();
            Count("regn");
        }

        if (!running || rain > 0.3f || _listener!.Mode == MusicMode.Battle) return;
        if (hour is > 4 and < 20.5f && (_untilCuckoo -= delta) <= 0)
        {
            _untilCuckoo = ShortestCuckoo + _random.NextDouble() * (LongestCuckoo - ShortestCuckoo);
            Play("gok");
        }
        else if (hour is > OwlFrom or < OwlUntil && (_untilOwl -= delta) <= 0)
        {
            _untilOwl = ShortestCuckoo + _random.NextDouble() * (LongestCuckoo - ShortestCuckoo);
            Play("uggla");
        }
    }

    /// <summary>Matchen är slut och menyn tar vid: dag och uppehåll igen, för där är det ingen som sänker regnet.</summary>
    private void ClearSky()
    {
        (_birds.VolumeDb, _crickets.VolumeDb, _wind.VolumeDb, _rain.VolumeDb) = (0, Quiet, 0, Quiet);
        _rain.Stop();
    }

    // ---- Öppningen ----

    private double? _musicIn;

    /// <summary>Öppningen har börjat: gånglåten kommer in om så många sekunder, när kameran börjar glida hem.</summary>
    public void MusicIn(double seconds) => _musicIn = seconds;
}
