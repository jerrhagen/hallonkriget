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
/// Gården har fem låtar som turas om, med gånglåten först i varje match. Marschen och stridslåten är
/// gånglåtens melodi igen. Utanför strid spelas en låt ett varv och sedan är det tyst en stund, så att man
/// hör gården. Vid byte tonar den gamla ut medan den nya tonar in.
/// </summary>
public partial class MusicPlayer : Node
{
    private const double FirstPause = 12, ShortestPause = 100, LongestPause = 190, PauseAfterBattle = 45;
    private const float Silent = -60;

    private static readonly string[] FarmTunes = { "garden", "polska", "vals", "schottis", "visa" };

    private readonly List<AudioStream> _farm = new();

    /// <summary>De av gårdens låtar som är kvar innan alla har spelats och de blandas om, som nummer i _farm.</summary>
    private readonly List<int> _left = new();
    private AudioStream? _march, _battle;
    private int _lastFarm = -1;
    private readonly AudioStreamPlayer[] _decks = new AudioStreamPlayer[2];
    private readonly float[] _gain = { Silent, Silent };
    private readonly float[] _target = { Silent, Silent };
    private readonly float[] _fadeSpeed = { 20, 20 };
    private Random _random = null!;
    private int _deck;
    private double _pause = FirstPause;
    private double _playedFor;

    public MusicMode Mode { get; private set; } = MusicMode.Farm;

    /// <summary>Låten som hörs, eller null i pausen mellan två varv.</summary>
    public MusicMode? Playing { get; private set; }

    public void Setup(SoundBank bank, Random random, string bus)
    {
        _random = random;
        foreach (var name in FarmTunes)
            if (bank.Track($"music/{name}", loop: false) is { } tune) _farm.Add(tune);
        _march = bank.Track("music/mobilisering", loop: true);
        _battle = bank.Track("music/strid", loop: true);
        for (int i = 0; i < 2; i++)
        {
            _decks[i] = new AudioStreamPlayer { Bus = bus, VolumeDb = Silent };
            AddChild(_decks[i]);
        }
    }

    /// <summary>Läget i matchen. Att gå upp ett steg (samling, strid) byter låt genast.</summary>
    public void SetMode(MusicMode mode)
    {
        if (mode == Mode) return;
        bool up = mode > Mode;
        bool wasBattle = Mode == MusicMode.Battle;
        Mode = mode;
        if (up) Start();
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
        _left.Clear();
        _lastFarm = -1;
        _pause = FirstPause;
    }

    /// <summary>Första låten kommer så här snart. Räknas från tystnaden efter Reset.</summary>
    public void StartsIn(double seconds) => _pause = seconds;

    /// <summary>Gånglåten först, sedan alla i slumpad ordning, och aldrig samma två gånger i rad.</summary>
    private AudioStream? NextFarmTune()
    {
        if (_farm.Count == 0) return null;
        if (_lastFarm < 0)
        {
            for (int i = 1; i < _farm.Count; i++) _left.Add(i);
            _lastFarm = 0;
            return _farm[0];
        }
        if (_left.Count == 0)
            for (int i = 0; i < _farm.Count; i++)
                if (i != _lastFarm || _farm.Count == 1) _left.Add(i);
        int pick = _random.Next(_left.Count);
        _lastFarm = _left[pick];
        _left.RemoveAt(pick);
        return _farm[_lastFarm];
    }

    private void Start()
    {
        var next = Mode switch
        {
            MusicMode.Battle => _battle,
            MusicMode.Mobilising => _march,
            _ => NextFarmTune(),
        };
        if (next is not { } track) return;
        bool crossfade = Playing is not null;
        if (crossfade) Stop(2.5);
        _deck = 1 - _deck;
        _decks[_deck].Stream = track;
        _gain[_deck] = crossfade ? -24 : 0;
        _target[_deck] = 0;
        _fadeSpeed[_deck] = 12;
        _decks[_deck].VolumeDb = _gain[_deck];
        _decks[_deck].Play();
        _playedFor = 0;
        Playing = Mode;
    }

    private void Stop(double seconds)
    {
        _target[_deck] = Silent;
        _fadeSpeed[_deck] = (float)(-Silent / seconds);
        Playing = null;
    }

    public override void _Process(double delta)
    {
        for (int i = 0; i < 2; i++)
        {
            if (!_decks[i].Playing) continue;
            _gain[i] = Mathf.MoveToward(_gain[i], _target[i], _fadeSpeed[i] * (float)delta);
            _decks[i].VolumeDb = _gain[i];
            if (_gain[i] <= Silent) _decks[i].Stop();
        }

        if (Playing is { } playing)
        {
            if (playing == MusicMode.Battle) return;
            // Marschen är en slinga: den tonar ut när varvet är slut. Gårdens låtar slutar själva.
            var deck = _decks[_deck];
            _playedFor += delta;
            bool done = !deck.Playing || _playedFor >= deck.Stream.GetLength() - 0.1;
            if (!done) return;
            if (deck.Playing) Stop(2.5);
            Playing = null;
            _pause = ShortestPause + _random.NextDouble() * (LongestPause - ShortestPause);
            return;
        }

        _pause -= delta;
        if (_pause <= 0) Start();
    }
}
