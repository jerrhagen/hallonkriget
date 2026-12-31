using System;
using Godot;
using Hallonkriget.Game.Ui;

namespace Hallonkriget.Game.View;

/// <summary>
/// Skuggan över det som ingen av de egna ser just nu (Eyesight). Den ligger över allt på kartan utom markeringarna, och finns bara i
/// en match där var och en bara ser det den ser.
///
/// Hur mycket som är i skugga står i en liten bild med en punkt per ruta. En ruta som kommer i sikte ljusnar på en halv sekund, och
/// skuggaren (osett.gdshader) rundar kanten och drar ett smalt streck längs den, som där en lavering har torkat. Ytan följer kullarna precis som marken (Relief).
/// </summary>
public sealed partial class Unseen : MeshInstance2D, Lay.IDrawsWholeMap
{
    /// <summary>Så många gånger i sekunden hinner en ruta ljusna eller mörkna.</summary>
    private const float Rate = 2.2f;

    private readonly Eyesight _eyes;
    private readonly byte[] _pixels;
    private readonly float[] _dark;
    private readonly Image _image;
    private readonly ImageTexture _texture;
    private readonly ShaderMaterial _material;
    private float _points;
    private bool _moving = true;

    public Unseen(Eyesight eyes, Relief relief)
    {
        _eyes = eyes;
        Name = "Osett";
        var (width, height) = (eyes.Map.Width, eyes.Map.Height);
        (_pixels, _dark) = (new byte[width * height], new float[width * height]);
        for (int i = 0; i < _dark.Length; i++) _dark[i] = eyes.Lit[i] ? 0 : 1;
        Paint();
        _image = Image.CreateFromData(width, height, false, Image.Format.R8, _pixels);
        _texture = ImageTexture.CreateFromImage(_image);
        var material = _material = new ShaderMaterial { Shader = Pictures.Shader("osett") };
        material.SetShaderParameter("osett", _texture);
        material.SetShaderParameter("brus", Pictures.Get("res://art/terrain/mark_brus.png"));
        material.SetShaderParameter("karta", new Vector2(width, height));
        material.SetShaderParameter("malat", ForestWall.Painted);
        material.SetShaderParameter("styrka", eyes.Shade);
        Material = material;
        Mesh = relief.Surface(Mathf.CeilToInt(ForestWall.Painted + 1));
        WeightTrials.Follow(this, () => Visible = !WeightTrials.Is(WeightTrials.Trial.NoLight));
    }

    /// <summary>Efter varje tick: något kan ha kommit i sikte eller gått ur det.</summary>
    public void Tick() => _moving = true;

    public void Advance(float seconds)
    {
        // Strecket är lika brett i gränssnittets mått på varje skärm, annars blir det tunt på en telefon.
        float points = GetViewport().GetFinalTransform().X.X * WorldSurface.Share;
        if (points != _points) _material.SetShaderParameter("punkter", _points = points);
        if (!_moving) return;
        _moving = false;
        bool changed = false;
        var lit = _eyes.Lit;
        for (int i = 0; i < _dark.Length; i++)
        {
            float goal = lit[i] ? 0 : 1;
            if (_dark[i] == goal) continue;
            _dark[i] = Mathf.MoveToward(_dark[i], goal, seconds * Rate);
            (changed, _moving) = (true, _moving || _dark[i] != goal);
        }
        if (!changed) return;
        Paint();
        _image.SetData(_image.GetWidth(), _image.GetHeight(), false, Image.Format.R8, _pixels);
        _texture.Update(_image);
    }

    private void Paint()
    {
        for (int i = 0; i < _dark.Length; i++) _pixels[i] = (byte)(_dark[i] * 255);
    }
}
