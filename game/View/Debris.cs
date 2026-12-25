using System.Collections.Generic;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// Det som lossnar och faller när ett hus rivs eller en mur slås sönder: brädor, pannor och stenar som studsar och
/// blir liggande en stund. Ett enda lager ovanför gården, ur samma ark som resten av livet (LifeArt).
/// </summary>
public partial class Debris : Node2D
{
    private const int Most = 160;

    private struct Piece
    {
        public EffectSprite Sprite;
        public Vector2 At, Velocity;
        public float Height, Rise, Turn, Spin, Rest;
        public bool Heavy;
    }

    private readonly List<Piece> _pieces = new();
    private readonly RandomNumberGenerator _random = new() { Seed = 1958 };
    private readonly Effects _effects;
    private bool _drew;

    public Debris(Effects effects)
    {
        _effects = effects;
        Name = "Ras";
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
    }

    /// <summary>name är "brada", "panna" eller "sten" i LifeArt. ground är punkten på marken under biten och height hur högt den satt.</summary>
    public void Drop(string name, Vector2 ground, float height, Vector2 velocity)
    {
        if (_pieces.Count >= Most) _pieces.RemoveAt(0);
        _pieces.Add(new Piece
        {
            Sprite = LifeArt.Pick(name, (int)_random.Randi() & 7), At = ground, Height = height, Velocity = velocity, Rise = _random.RandfRange(10, 70),
            Turn = _random.RandfRange(-0.6f, 0.6f), Spin = _random.RandfRange(-5, 5), Rest = _random.RandfRange(4, 9), Heavy = name == "sten",
        });
    }

    public void Advance(float seconds)
    {
        for (int i = _pieces.Count - 1; i >= 0; i--)
        {
            var p = _pieces[i];
            if (p.Height > 0 || p.Rise > 0)
            {
                p.Rise -= 420 * seconds;
                p.Height += p.Rise * seconds;
                p.At += p.Velocity * seconds;
                p.Turn += p.Spin * seconds;
                if (p.Height <= 0)
                {
                    // Studsar en gång och lägger sig
                    if (p.Rise < -110)
                    {
                        _effects.Puff(p.At, 3, p.Heavy ? 0.5f : 0.65f, exhaust: false);
                        Audio.GameAudio.Hear(p.Heavy ? "sten" : "vedtra", p.At, Audio.SoundKind.Work, quieter: 6);
                    }
                    bool bounces = p.Rise < -90;
                    p.Height = bounces ? 0.01f : 0;
                    p.Rise = bounces ? -p.Rise * 0.24f : 0;
                    p.Velocity *= 0.45f;
                    p.Spin *= 0.4f;
                }
            }
            else if ((p.Rest -= seconds) <= 0)
            {
                _pieces.RemoveAt(i);
                continue;
            }
            _pieces[i] = p;
        }
        if (_pieces.Count > 0 || _drew) QueueRedraw();
        _drew = _pieces.Count > 0;
    }

    public override void _Draw()
    {
        foreach (var p in _pieces)
        {
            // Liggande bitar trycks ihop: marken ses snett uppifrån
            float flat = p.Height > 0 ? 1 : 0.72f;
            DrawSetTransformMatrix(new Transform2D(0, new Vector2(1, flat), 0, Lay.Point(p.At, p.Height)) * new Transform2D(p.Turn, Vector2.Zero));
            LifeArt.Draw(this, p.Sprite, new Color(1, 1, 1, Mathf.Min(1, p.Rest / 1.5f)));
        }
    }
}
