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
    /// Det som hörs av någon utom rösten: djurens läte, cykelns klocka, en armé med skaften i marken och gårdens folk med träskorna.
    /// Rösterna är läten utan ord (GameAudio.Roster.cs). Orden står i panelen.
    /// </summary>
    private static string BodyOf(Sim.Data.GameData data, Sim.People.Person p) => p.Unit < 0 ? "trasko" : data.Units[p.Unit].Id switch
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
    private static readonly HashSet<string> Blows = new() { "traff", "parad", "lock", "tung", "piska", "agg", "vedtra", "slangbella", "mangel_slag" };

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

    private static readonly string[] EngineNames = { "traktor", "angmaskin", "skrinda", "bil", "buss" };

    private readonly Dictionary<string, Engine> _engines = new();
    private Action<string, Vector2>? _addEngine;

    /// <summary>Var mejeribilen är, eller null när den inte är ute.</summary>
    public Vector2? DairyTruck { get; set; }

    /// <summary>Var bussen till hållplatsen är, eller null.</summary>
    public Vector2? Bus { get; set; }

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
        (Aeroplane, DairyTruck, Bus) = (null, null, null);
    }

    private void UpdateEngines(bool running, double delta)
    {
        foreach (var e in _engines.Values) e.At.Clear();
        if (running)
        {
            _listener!.CollectEngines(_addEngine ??= (name, at) =>
            {
                if (IsInSight(at)) _engines[name].At.Add(at);
            });
            if (DairyTruck is { } truck) _engines["bil"].At.Add(truck);
            if (Bus is { } bus && IsInSight(bus)) _engines["buss"].At.Add(bus);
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

    // ---- Öppningen ----

    private double? _musicIn;

    /// <summary>Öppningen har börjat: gånglåten kommer in om så många sekunder, när kameran börjar glida hem.</summary>
    public void MusicIn(double seconds) => _musicIn = seconds;
}
