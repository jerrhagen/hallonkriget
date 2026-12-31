using Godot;

namespace Hallonkriget.Game.Audio;

/// <summary>Ljuden till det gömda (View/Gomt/): vilket ljud som helst från en plats, planets motor, och radion i fönstret.</summary>
public partial class GameAudio
{
    private const string RadioBus = "Radio";

    private AudioStreamPlayer2D? _radio;
    private float _radioGain = -60;

    /// <summary>Var flygplanet är, eller null. Det låter som traktorn, vilket det också är.</summary>
    public Vector2? Aeroplane { get; set; }

    /// <summary>Spelas det musik just nu? Då är radion tyst: två låtar på en gång är ingen.</summary>
    public bool HasMusic => _music.Playing is not null || _dance is { Playing: true };

    /// <summary>Ett ljud från en plats på kartan. quieter är i dB, och pitch höjer eller sänker tonen.</summary>
    public void PlayFrom(string name, Vector2 at, float quieter = 0, float pitch = 1)
    {
        float gain = GainAt(at) - quieter;
        if (gain > Inaudible) PlayAt(new SoundSource(name, at, SoundKind.Event), gain, pitch);
    }

    /// <summary>Högtalaren stor som ett tefat.</summary>
    private static void AddRadioBus()
    {
        AddBus(RadioBus, SoundBus);
        int bus = AudioServer.GetBusIndex(RadioBus);
        AudioServer.AddBusEffect(bus, new AudioEffectHighPassFilter { CutoffHz = 520 });
        AudioServer.AddBusEffect(bus, new AudioEffectLowPassFilter { CutoffHz = 2300 });
    }

    /// <summary>
    /// Radion i köksfönstret: gårdens vals genom en högtalare stor som ett tefat. at är fönstret, eller null när den är av.
    /// Anropas varje bildruta.
    /// </summary>
    public void Radio(Vector2? at, float seconds)
    {
        bool on = at is not null && !HasMusic;
        if (!on && _radio is not { Playing: true }) return;
        if (_radio is null) AddChild(_radio = new AudioStreamPlayer2D { Bus = RadioBus, Attenuation = 0.0001f, MaxDistance = 100000, AreaMask = 0, VolumeDb = -60, Stream = _bank.Track("music/vals", loop: false) });
        if (on && !_radio.Playing)
        {
            // Mitt i låten: den var på innan någon lyssnade.
            _radio.Play((float)(_random.NextDouble() * 0.6 * _radio.Stream!.GetLength()));
            Count("radio");
        }
        if (at is { } window) _radio.GlobalPosition = PanPosition(window);
        _radioGain = Mathf.MoveToward(_radioGain, on ? GainAt(at!.Value) - 4 : -60, seconds * (on ? 24 : 40));
        _radio.VolumeDb = _radioGain;
        if (!on && _radioGain <= -59) _radio.Stop();
    }
}
