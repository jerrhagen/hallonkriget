using System.Linq;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>Rök ur en skorsten: några målade puffar som stiger, växer och bleknar.</summary>
public partial class Smoke : Node2D
{
    private const int Puffs = 5;
    private const float Life = 4.2f, Rise = 74, Drift = 26;

    private static Texture2D[]? _textures;

    private readonly float[] _age = new float[Puffs];
    private readonly bool[] _alive = new bool[Puffs];
    private readonly Vector2 _mouth;
    private float _clock, _next, _wind = 0.4f;

    public bool Burning { get; private set; }

    /// <summary>front är husväggens fot: röken sorteras med huset, inte där den stiger.</summary>
    public Smoke(Vector2 mouth, float front, float phase)
    {
        _textures ??= new[] { 0, 1, 2, 3 }.Select(i => GD.Load<Texture2D>($"res://art/effects/rok_{i}.png")).ToArray();
        Position = new Vector2(mouth.X, front + 1);
        _mouth = new Vector2(0, mouth.Y - Position.Y);
        _next = phase * Life / Puffs;
    }

    /// <summary>Tänder eller släcker. already: elden har brunnit ett tag, så att röken redan står i luften.</summary>
    public void Set(bool burning, bool already)
    {
        if (burning && already && !Burning)
            for (int i = 0; i < Puffs; i++) (_alive[i], _age[i]) = (true, (i + 0.5f) * Life / Puffs);
        Burning = burning;
        QueueRedraw();
    }

    public void Advance(float seconds)
    {
        bool any = false;
        _next -= seconds;
        for (int i = 0; i < Puffs; i++)
        {
            if (_alive[i] && (_age[i] += seconds) >= Life) _alive[i] = false;
            if (!_alive[i] && Burning && _next <= 0)
            {
                (_alive[i], _age[i]) = (true, 0);
                _next = Life / Puffs;
            }
            any |= _alive[i];
        }
        // Tecknad film, som figurerna: tolv bilder i sekunden räcker.
        _clock += seconds;
        if (_clock < 1 / Klippdocka.Fps) return;
        if (any)
        {
            _wind = Mathf.Lerp(_wind, Wind.At(GlobalPosition), Mathf.Min(1, _clock * 1.5f));
            QueueRedraw();
        }
        _clock = 0;
    }

    public override void _Draw()
    {
        for (int i = 0; i < Puffs; i++)
            if (_alive[i]) DrawPuff(i, _age[i] / Life);
    }

    private void DrawPuff(int i, float t)
    {
        float size = 13 + 25 * Mathf.Sqrt(t);
        // I lä går röken rakt upp. En by lägger ner den.
        var at = _mouth + new Vector2(Drift * (0.3f + 2.6f * _wind) * t * t + Mathf.Sin(t * 5 + i) * 3, -4 - Rise * t * (1.12f - 0.42f * _wind));
        float alpha = Mathf.Min(t * 8, 1) * (1 - Mathf.SmoothStep(0.45f, 1, t)) * 0.9f;
        DrawTextureRect(_textures![i % _textures.Length], new Rect2(at - new Vector2(size, size) / 2, size, size), false, new Color(1, 1, 1, alpha));
    }
}
