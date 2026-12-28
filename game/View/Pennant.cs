using System;
using System.Text.Json;
using Godot;
using Hallonkriget.Sim;

namespace Hallonkriget.Game.View;

/// <summary>
/// Vimpeln vid en plats: en hög stång med gårdens duk i dess färg, som går i vågor i vinden. Den är större än gruppernas flagga och
/// växer när kartan ses på långt håll, så att det syns vems platsen är. En stång utan duk är en plats som ingen har tagit.
/// Bilderna kommer ur art/platser/vimpel.py.
/// </summary>
public sealed partial class Pennant : Node2D
{
    private const int Strips = 14;

    private static Texture2D? _texture;
    private static (Rect2 Region, Vector2 Hold) _pole, _top, _torpet, _storgarden;

    private readonly bool _onRoof;
    private readonly float _phase;
    private readonly Vector2[] _points = new Vector2[2 * (Strips + 1)], _uvs = new Vector2[2 * (Strips + 1)];
    private readonly Color[] _tones = new Color[2 * (Strips + 1)];
    private readonly int[] _indices = new int[6 * Strips];
    private float _waited, _turn = 1;

    /// <summary>onRoof: den korta stången på tornets tak.</summary>
    public Pennant(bool onRoof, float phase)
    {
        Load();
        (_onRoof, _phase) = (onRoof, phase);
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        Material = Daylight.PeopleMaterial;
        for (int i = 0; i < Strips; i++)
        {
            int k = 6 * i, n = Strips + 1;
            (_indices[k], _indices[k + 1], _indices[k + 2], _indices[k + 3], _indices[k + 4], _indices[k + 5]) = (i, i + 1, n + i + 1, i, n + i + 1, n + i);
        }
    }

    /// <summary>Gården vars duk sitter på linan, och färgen. Null när linan är tom.</summary>
    public (Faction Faction, Color Color)? Cloth { get; set; }

    /// <summary>Hur högt duken är hissad, 0–1.</summary>
    public float Raised { get; set; }

    /// <summary>Var linan löper upp i toppen, i nodens mått.</summary>
    public Vector2 Pulley => new(3, -Tall + 5);

    /// <summary>Var dukens nedre hörn sitter på linan, i nodens mått.</summary>
    public Vector2 Hem => new(3, Top + ClothOf(Cloth?.Faction ?? Faction.Torpet).Region.Size.Y - 8);

    /// <summary>Händerna som håller i linan, i nodens mått, den översta först. Null när ingen hissar.</summary>
    public (Vector2 Upper, Vector2 Lower)? Held { get; set; }

    private float Tall => _onRoof ? 58 : 150;

    /// <summary>Dukens överkant: som lägst går den fri från marken, på taket från taket.</summary>
    private float Top => Mathf.Lerp(_onRoof ? -44 : -60, -Tall + 5, Raised);

    public void Advance(float seconds, float zoom)
    {
        // På långt håll är den större i världen, så att färgen syns
        float scale = Mathf.Clamp(0.55f / zoom, 1, _onRoof ? 1.9f : 1.6f);
        if (!Mathf.IsEqualApprox(scale, Scale.X)) Scale = new Vector2(scale, scale);
        // Den svänger runt stången när vinden vänder, men hänger aldrig så att den blir smal
        _turn = Mathf.MoveToward(_turn, Wind.Heading.X < 0 ? -1 : 1, seconds * 1.6f);
        _waited += seconds;
        if (_waited < 1 / 20f) return;
        _waited = 0;
        QueueRedraw();
    }

    public override void _Draw()
    {
        var (pole, hold) = _onRoof ? _top : _pole;
        DrawTextureRectRegion(_texture!, new Rect2(-hold, pole.Size), new Rect2(pole.Position * 2, pole.Size * 2));
        DrawHeld();
        if (Cloth is not { } cloth) return;
        var (region, corner) = ClothOf(cloth.Faction);
        float wind = Wind.At(GlobalPosition), time = Wind.Time * 5.2f + _phase * 6, sag = Mathf.Lerp(15, 1, Mathf.Clamp(wind * 1.8f, 0, 1)), wave = 2.2f + 4.2f * wind;
        float way = Mathf.Abs(_turn) < 0.25f ? 0.25f * Mathf.Sign(_turn + 0.001f) : _turn;
        var sheet = _texture!.GetSize();
        int n = Strips + 1;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Strips, phase = time - t * 7.2f, lift = Mathf.Sin(phase) * wave * t + sag * t * t;
            float light = 0.91f + 0.09f * Mathf.Cos(phase);
            var tone = cloth.Color.Lightened(0.06f) * new Color(light, light, light);
            for (int y = 0; y < 2; y++)
            {
                var on = new Vector2(t * region.Size.X, y * region.Size.Y);
                _points[y * n + i] = new Vector2((on.X - corner.X) * way * (1 - 0.05f * t * wave / 6) + 2, Top + on.Y - corner.Y + lift);
                _uvs[y * n + i] = (region.Position + on) * 2 / sheet;
                _tones[y * n + i] = tone;
            }
        }
        RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(), _indices, _points, _tones, _uvs, null, null, _texture.GetRid());
        // Linan från duken upp till toppen
        DrawLine(new Vector2(3, Top), Pulley, new Color(0.17f, 0.13f, 0.10f, 0.75f), 0.9f, true);
    }

    private static readonly int[] PoleFaces = { 0, 1, 2, 1, 3, 2, 4, 5, 6, 5, 7, 6 };
    private static readonly Color[] White = { Colors.White };
    private readonly Vector2[] _staff = new Vector2[8], _staffUp = new Vector2[8];
    private readonly Vector2[] _shade = new Vector2[2 * (Strips + 1)], _shadeUp = new Vector2[2 * (Strips + 1)];

    /// <summary>
    /// Stången och duken som skugga på ljuskartan (skuggkast): var varje hörn är på marken, och hur högt över den. foot är marken under
    /// stången och up hur högt över den stången börjar.
    /// </summary>
    public void AddShadow(Rid on, Vector2 foot, float up)
    {
        float size = Scale.X, top = up + Tall * size;
        // Två band i kors, så att stången är lika smal var solen än står
        for (int i = 0; i < 4; i++)
        {
            float side = i % 2 == 0 ? -2.5f : 2.5f, height = i < 2 ? up : top;
            (_staff[i], _staff[i + 4]) = (foot + new Vector2(side * size, 0), foot + new Vector2(0, side * size));
            _staffUp[i] = _staffUp[i + 4] = new Vector2(height, 0);
        }
        RenderingServer.CanvasItemAddTriangleArray(on, PoleFaces, _staff, White, _staffUp);
        if (Cloth is null) return;
        for (int i = 0; i < _points.Length; i++)
        {
            _shade[i] = foot + new Vector2(_points[i].X * size, 0);
            _shadeUp[i] = new Vector2(Mathf.Max(0, up - _points[i].Y * size), 0);
        }
        RenderingServer.CanvasItemAddTriangleArray(on, _indices, _shade, White, _shadeUp);
    }

    /// <summary>Linan från toppen genom händerna, och resten i en slak båge till foten av stången.</summary>
    private void DrawHeld()
    {
        if (Held is not { } hands) return;
        var ink = new Color(0.17f, 0.13f, 0.10f, 0.9f);
        var foot = new Vector2(0, _onRoof ? hands.Lower.Y + 26 : -3);
        DrawLine(Pulley, hands.Upper, ink, 1.2f, true);
        DrawLine(hands.Upper, hands.Lower, ink, 1.2f, true);
        var last = hands.Lower;
        for (int i = 1; i <= 8; i++)
        {
            float t = i / 8f;
            var next = hands.Lower.Lerp(_onRoof ? new Vector2(hands.Lower.X, foot.Y) : foot, t) + new Vector2(0, Mathf.Sin(t * Mathf.Pi) * 9);
            DrawLine(last, next, ink, 1.2f, true);
            last = next;
        }
    }

    private static (Rect2 Region, Vector2 Hold) ClothOf(Faction f) => f == Faction.Storgarden ? _storgarden : _torpet;

    private static void Load()
    {
        if (_texture is not null) return;
        _texture = Pictures.Get("res://art/platser/vimpel.png");
        using var doc = JsonDocument.Parse(FileAccess.GetFileAsString("res://art/platser/vimpel.json"));
        (Rect2, Vector2) Of(string name)
        {
            var e = doc.RootElement.GetProperty(name);
            float N(int i) => e[i].GetSingle();
            return (new Rect2(N(0), N(1), N(2), N(3)), new Vector2(N(4), N(5)));
        }
        (_pole, _top, _torpet, _storgarden) = (Of("stang"), Of("topp"), Of("torpet"), Of("storgarden"));
    }
}
