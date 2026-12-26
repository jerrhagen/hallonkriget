using System;

namespace Hallonkriget.Game.Audio;

/// <summary>
/// Hur mycket musiken viker undan medan någon svarar på ett klick eller en order. Rösterna ska höra till gården, så
/// det är hellre musiken som ger plats än rösterna som höjs. Ner på en tolftedels sekund, för de korta svaren är starkast i början,
/// och upp på en hel, så att ingen märker det. Klarar sig utan Godot och provas i sim.tests/Audio.
/// </summary>
public sealed class MusicAside
{
    /// <summary>Så många dB svagare blir musiken.</summary>
    public const float Depth = 5;

    private const double Down = 0.08, Up = 1;

    private double _left, _part;

    /// <summary>Vik undan så här många sekunder från nu, eller så länge som någon redan har bett om, om det är längre.</summary>
    public void Hold(double seconds) => _left = Math.Max(_left, seconds);

    /// <summary>Tiden går. Ger hur många dB svagare musiken ska vara nu.</summary>
    public float Step(double delta)
    {
        _part = Math.Clamp(_part + (_left > 0 ? delta / Down : -delta / Up), 0, 1);
        _left = Math.Max(0, _left - delta);
        // Mjukt i båda ändarna
        return (float)(Depth * _part * _part * (3 - 2 * _part));
    }
}
