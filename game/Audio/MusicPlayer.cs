using System;
using System.Collections.Generic;
using Godot;

namespace Hallonkriget.Game.Audio;

public enum MusicMode
{
    /// <summary>Ingen armé: en av gårdens låtar då och då.</summary>
    Farm,

    /// <summary>Armén finns: marschen när den samlas, sedan då och då.</summary>
    Mobilising,

    /// <summary>Spelaren är i strid: stridslåten så länge den varar.</summary>
    Battle,
}

/// <summary>
/// Gården har fem låtar i flera kläder som turas om (TuneOrder), med gånglåten först i varje match. Marschen och stridslåten är
/// gånglåtens melodi igen. Marschen hörs när armén samlas, och sedan var fjärde gång. Utanför strid spelas en låt ett varv och sedan
/// är det tyst en stund, så att man hör gården. På natten är låtarna långsamma, svagare, och det är längre mellan dem. Vid byte
/// tonar den gamla ut medan den nya tonar in.
/// </summary>
public partial class MusicPlayer : Node
{
    private const double FirstPause = 12, ShortestPause = 100, LongestPause = 190, PauseAfterBattle = 45;
    private const float Silent = -60;

    /// <summary>Så många dB svagare är den lugna musiken mitt i natten, och så fort går pausen då. Kvällen och gryningen tonar emellan.</summary>
    private const float NightHush = 4;
    private const double NightPace = 0.6;
    private const float Dusk = 19.5f, Dark = 21.5f, Dawn = 3.5f, Light = 5;

    private readonly Dictionary<string, AudioStream> _tracks = new();
    private readonly AudioStreamPlayer[] _decks = new AudioStreamPlayer[2];
    private readonly float[] _gain = { Silent, Silent };
    private readonly float[] _target = { Silent, Silent };
    private readonly float[] _fadeSpeed = { 20, 20 };

    /// <summary>Stridslåten blir inte svagare på natten.</summary>
    private readonly bool[] _calm = { true, true };
    private Random _random = null!;
    private TuneOrder _order = null!;
    private int _deck;
    private double _pause = FirstPause;
    private double _playedFor;

    public MusicMode Mode { get; private set; } = MusicMode.Farm;

    /// <summary>Låten som hörs, eller null i pausen mellan två varv.</summary>
    public MusicMode? Playing { get; private set; }

    /// <summary>Timmen på dygnet som syns, 0 till 24.</summary>
    public float Hour { get; set; } = 10;

    /// <summary>--musikprov=14: bara början av varje låt, så många sekunder, och nästan ingen paus. Null i spelet.</summary>
    public double? Excerpt { get; set; }

    /// <summary>En låt började, med namnet i art/ljud/catalog.py.</summary>
    public event Action<string>? Started;

    /// <summary>Någon spelar dragspel på gården: då tystnar musiken så länge, och ingen ny låt börjar. Stridslåten går före.</summary>
    public bool Yields { get; set; }

    private float _yielded;

    public void Setup(SoundBank bank, Random random, string bus)
    {
        _random = random;
        _order = new TuneOrder(random);
        foreach (var tune in TuneOrder.Tunes)
        {
            foreach (var name in tune.Day) Add(name, loop: false);
            if (tune.Night is { } night) Add(night, loop: false);
        }
        Add(TuneOrder.March, loop: true);
        Add(Battle, loop: true);
        for (int i = 0; i < 2; i++)
        {
            _decks[i] = new AudioStreamPlayer { Bus = bus, VolumeDb = Silent };
            AddChild(_decks[i]);
        }

        void Add(string name, bool loop)
        {
            if (bank.Track($"music/{name}", loop) is { } track) _tracks[name] = track;
        }
    }

    private const string Battle = "strid";

    /// <summary>Hur långt in i natten det är: 0 på dagen, 1 när det är mörkt.</summary>
    private float Darkness => Hour >= 12 ? Mathf.Clamp((Hour - Dusk) / (Dark - Dusk), 0, 1) : Mathf.Clamp((Light - Hour) / (Light - Dawn), 0, 1);

    /// <summary>Läget i matchen. Att gå upp ett steg (samling, strid) byter låt genast.</summary>
    public void SetMode(MusicMode mode)
    {
        if (mode == Mode) return;
        bool up = mode > Mode;
        bool wasBattle = Mode == MusicMode.Battle;
        Mode = mode;
        if (up) Start(mode == MusicMode.Battle ? Battle : _order.Gather());
        else if (wasBattle)
        {
            Stop(5);
            _pause = PauseAfterBattle;
        }
    }

    /// <summary>En ny match: börja om från tystnad.</summary>
    public void Reset()
    {
        Stop(1);
        Mode = MusicMode.Farm;
        _order.Reset();
        _pause = FirstPause;
    }

    /// <summary>Första låten kommer så här snart. Räknas från tystnaden efter Reset.</summary>
    public void StartsIn(double seconds) => _pause = seconds;

    private void Start(string name)
    {
        if (!_tracks.TryGetValue(name, out var track)) return;
        bool crossfade = Playing is not null;
        if (crossfade) Stop(2.5);
        _deck = 1 - _deck;
        _calm[_deck] = name != Battle;
        _decks[_deck].Stream = track;
        _gain[_deck] = crossfade ? -24 : 0;
        _target[_deck] = 0;
        _fadeSpeed[_deck] = 12;
        _decks[_deck].VolumeDb = Heard(_deck);
        _decks[_deck].Play();
        _playedFor = 0;
        Playing = Mode;
        Started?.Invoke(name);
    }

    private float Heard(int deck) => _gain[deck] + _yielded - (_calm[deck] ? NightHush * Darkness : 0);

    private void Stop(double seconds)
    {
        _target[_deck] = Silent;
        _fadeSpeed[_deck] = (float)(-Silent / seconds);
        Playing = null;
    }

    public override void _Process(double delta)
    {
        _yielded = Mathf.MoveToward(_yielded, Yields && Mode != MusicMode.Battle ? Silent : 0, 45 * (float)delta);
        for (int i = 0; i < 2; i++)
        {
            if (!_decks[i].Playing) continue;
            _gain[i] = Mathf.MoveToward(_gain[i], _target[i], _fadeSpeed[i] * (float)delta);
            _decks[i].VolumeDb = Heard(i);
            if (_gain[i] <= Silent) _decks[i].Stop();
        }

        if (Playing is { } playing)
        {
            if (playing == MusicMode.Battle) return;
            // Marschen är en slinga: den tonar ut när varvet är slut. Gårdens låtar slutar själva.
            var deck = _decks[_deck];
            _playedFor += delta;
            bool done = !deck.Playing || _playedFor >= Math.Min(Excerpt ?? double.MaxValue, deck.Stream.GetLength() - 0.1);
            if (!done) return;
            if (deck.Playing) Stop(2.5);
            Playing = null;
            _pause = Excerpt is null ? ShortestPause + _random.NextDouble() * (LongestPause - ShortestPause) : 2;
            return;
        }

        if (Yields && Mode != MusicMode.Battle) return;
        _pause -= delta * Mathf.Lerp(1, NightPace, Darkness);
        if (_pause <= 0) Start(Mode == MusicMode.Battle ? Battle : _order.Next(Mode == MusicMode.Mobilising, TuneOrder.IsNight(Hour)));
    }
}
