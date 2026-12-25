using System.Collections.Generic;
using Godot;
using Hallonkriget.Game.View;

namespace Hallonkriget.Game.Audio;

/// <summary>
/// Vädrets egna ljud: mullret efter en blixt (Storm), regnet över skogen innan det når gården och när det drar bort, och dropparna från
/// takfoten efteråt.
/// </summary>
public partial class GameAudio
{
    /// <summary>Sekunder från blixt till muller: för den närmaste, och så mycket mer för den som är längst bort. Kortare än på riktigt, men i samma ordning.</summary>
    private const float SoonestThunder = 0.7f, LatestThunder = 6.5f;

    /// <summary>dB: så mycket svagare är åskan långt borta.</summary>
    private const float FarThunder = -11;

    /// <summary>Mullren i filerna, från det närmaste till det längst bort (aska_1 till aska_3): de är olika ljud och inte bara olika starka.</summary>
    private const int Thunders = 3;

    private readonly List<(double In, float Far, float Side)> _thunder = new();
    private readonly AudioStreamPlayer2D?[] _rumbles = new AudioStreamPlayer2D?[2];
    private AudioStreamPlayer _farRain = null!, _drips = null!;

    /// <summary>Det blixtrade så långt bort, 0 till 1, och från den sidan, -1 till 1. Mullret kommer när det har hunnit fram.</summary>
    public void Thunder(float far, float side) => _thunder.Add((Mathf.Lerp(SoonestThunder, LatestThunder, far), far, side));

    private void AddWeather()
    {
        _farRain = AddLoop("regn_bort");
        _drips = AddLoop("takdropp");
        for (int i = 0; i < _rumbles.Length; i++)
            AddChild(_rumbles[i] = new AudioStreamPlayer2D { Bus = BackgroundBus, Attenuation = 0.0001f, MaxDistance = 100000, AreaMask = 0 });
    }

    /// <summary>Regnet på andra sidan skogen. Det drunknar i det som faller här.</summary>
    private static float FarRainAt(Weather.Sky sky) => sky.Far <= 0.02f ? Quiet : 10 * Mathf.Log(sky.Far) / Mathf.Log(10) - 14 * sky.Rain;

    /// <summary>Det droppar från taken så länge marken är riktigt blöt.</summary>
    private static float DripsAt(Weather.Sky sky) => Mathf.SmoothStep(0.45f, 0.95f, sky.Wet) * (1 - sky.Rain) is > 0.02f and var wet ? 10 * Mathf.Log(wet) / Mathf.Log(10) : Quiet;

    private void SetWeather(Weather.Sky sky, float step)
    {
        Towards(_farRain, "regn_bort", FarRainAt(sky), step);
        Towards(_drips, "takdropp", DripsAt(sky), step);
    }

    /// <summary>Står matchen still väntar mullret, som allt annat ljud på gården.</summary>
    private void UpdateThunder(bool running, double delta)
    {
        if (!running) return;
        for (int i = _thunder.Count - 1; i >= 0; i--)
        {
            var (left, far, side) = _thunder[i];
            if ((left -= delta) > 0)
            {
                _thunder[i] = (left, far, side);
                continue;
            }
            _thunder.RemoveAt(i);
            Rumble(far, side);
        }
    }

    private void Rumble(float far, float side)
    {
        if (_bank.Variant("aska", Mathf.Min((int)(far * Thunders), Thunders - 1)) is not { } stream) return;
        // Det nya får ta det äldstas plats: två muller i varandra är hur det låter.
        var player = _rumbles[0]!;
        foreach (var p in _rumbles)
        {
            if (!p!.Playing)
            {
                player = p;
                break;
            }
            if (p.GetPlaybackPosition() > player.GetPlaybackPosition()) player = p;
        }
        player.Stream = stream;
        player.VolumeDb = FarThunder * far;
        player.PitchScale = 1 + (float)(_random.NextDouble() - 0.5) * 0.10f;
        var (center, _, _) = Visible();
        // Den är för stor för att bara höras i ena högtalaren.
        player.GlobalPosition = center + new Vector2(side * 0.55f * GetViewport().GetVisibleRect().Size.X / 2, 0);
        player.Play();
        Count("aska");
    }

    private void StopThunder()
    {
        _thunder.Clear();
        foreach (var p in _rumbles) p!.Stop();
    }
}
