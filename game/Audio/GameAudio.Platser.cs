using Godot;

namespace Hallonkriget.Game.Audio;

/// <summary>
/// Dragspelet: spelmannen på dansbanan när den betalar, och Algot eller Holger när de spelar för folket. Det är en låt som kommer från en
/// plats på kartan, i samma takt som figuren drar i bälgen. Gårdens musik tystnar så länge, för två låtar på en gång är ingen.
/// </summary>
public partial class GameAudio
{
    /// <summary>Så många sekunder efter att någon sist sade till tonar den ut.</summary>
    private const double PlaysOn = 0.35;

    private AudioStreamPlayer2D? _dance;
    private Vector2 _danceAt;
    private double _danceUntil = -1;
    private float _danceGain = -60, _nearest = -60;

    /// <summary>Någon spelar dragspel här. Sägs till i varje tick så länge det pågår; spelar två hörs den som är närmast.</summary>
    public static void Accordion(Vector2 at) => Instance?.OnAccordion(at);

    private void OnAccordion(Vector2 at)
    {
        if (!IsInSight(at)) return;
        float gain = GainAt(at);
        if (_clock < _danceUntil && at != _danceAt && gain < _nearest) return;
        (_danceAt, _nearest, _danceUntil) = (at, gain, _clock + PlaysOn);
    }

    private void UpdateDance(bool running, float seconds)
    {
        bool on = running && _clock < _danceUntil && _music.Mode != MusicMode.Battle && GainAt(_danceAt) > Inaudible;
        _music.Yields = on;
        if (!on && _dance is not { Playing: true }) return;
        if (_dance is null) AddChild(_dance = new AudioStreamPlayer2D { Bus = SoundBus, Attenuation = 0.0001f, MaxDistance = 100000, AreaMask = 0, VolumeDb = -60, Stream = _bank.Track("music/dansbanan", loop: true) });
        if (_dance.Stream is null) return;
        if (on && !_dance.Playing)
        {
            _dance.Play();
            Count("dansbanan");
            _danceGain = -24;
        }
        if (on) _dance.GlobalPosition = PanPosition(_danceAt);
        _danceGain = Mathf.MoveToward(_danceGain, on ? GainAt(_danceAt) : -60, seconds * (on ? 60 : 80));
        _dance.VolumeDb = _danceGain;
        if (!on && _danceGain <= -59) _dance.Stop();
    }

    private void StopDance()
    {
        _dance?.Stop();
        (_danceUntil, _danceGain, _music.Yields) = (-1, -60, false);
    }
}
