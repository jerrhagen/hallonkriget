using System;
using System.Collections.Generic;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>Någon står bakom en växt: var (på kartan), hur bred hen är åt varje håll, var knäna är och åt vilket håll hen går.</summary>
public readonly record struct Opening(float X, float Half, float Knee, float Heading);

/// <summary>
/// En växt som viker undan (Undergrowth). Ligger som barn till växtens egen bild, med samma material och samma origo, så
/// att vinden och skakningarna är desamma, och ritar växten som ett nät i stället för bilden.
/// Allt mäts i bildens egna punkter: två per punkt på kartan, med foten i noll och uppåt minus.
/// </summary>
public abstract partial class YieldingPlant : Node2D
{
    protected const int Steps = 3;

    protected readonly Sprite2D Plant;

    /// <summary>Arket växtens egen bild ligger i.</summary>
    public readonly Texture2D Sheet;

    private Vector2[] _points = Array.Empty<Vector2>(), _uvs = Array.Empty<Vector2>();
    private Color[] _colors = Array.Empty<Color>();
    private int[] _indices = Array.Empty<int>();
    private int _strip;
    private float _unseen = Visibly, _since = Pace;

    /// <summary>Så långt, i punkter på kartan, ska något ha rört sig innan nätet ritas om. Mindre än så syns inte.</summary>
    private const float Visibly = 0.35f;

    /// <summary>Och högst så här ofta, i sekunder. Att skicka ett nät till motorn kostar, och vinden går i samma takt (Wind).</summary>
    private const float Pace = 1 / 31f;

    /// <summary>Bildens skala och var foten står på kartan. Växten står still, så det läses en gång.</summary>
    protected readonly Vector2 Size;
    private readonly float _foot;

    protected YieldingPlant(Sprite2D plant)
    {
        Plant = plant;
        (Size, _foot) = (plant.Scale, plant.Position.X);
        UseParentMaterial = true;
        plant.AddChild(this);
        // Utan ark ritar bilden inget själv, men allt annat på den gäller fortfarande
        Sheet = plant.Texture;
        plant.Texture = null;
    }

    /// <summary>En plats på kartan i bildens punkter, åt sidan från foten.</summary>
    protected float Local(float x) => (x - _foot) / Size.X;

    /// <summary>Flyttar växten en bit mot det läge öppningarna vill ha. Falskt när den har rest sig helt.</summary>
    public abstract bool Move(float seconds, List<Opening> openings);

    /// <summary>
    /// Rutan ritas om när något på den växer eller skördas bredvid. Den nya bilden ska ligga precis som den gamla, annars
    /// reser den sig med ett hopp. Växte det något annat där blir det inget av.
    /// </summary>
    public abstract void Inherit(YieldingPlant before);

    /// <summary>Bilden står som förut igen.</summary>
    public virtual void Close()
    {
        if (IsInstanceValid(Plant)) Plant.Texture = Sheet;
        QueueFree();
    }

    /// <summary>Så långt som ett strå har kommit mot sitt mål: utan studs, fort i början och mjukt på slutet.</summary>
    protected static void Ease(ref float at, ref float speed, float to, float pace, float seconds)
    {
        // Kritiskt dämpad fjäder: den når fram utan att gå förbi
        float away = at - to, push = (speed + pace * away) * seconds, fade = Mathf.Exp(-pace * seconds);
        at = to + (away + push) * fade;
        speed = (speed - pace * push) * fade;
    }

    /// <summary>Det som rörde sig mest flyttade sig så här långt. Sant när det är dags att rita om.</summary>
    protected bool Stirred(float points, float seconds)
    {
        _unseen += points;
        _since += seconds;
        if (_unseen < Visibly || _since < Pace) return false;
        (_unseen, _since) = (0, 0);
        QueueRedraw();
        return true;
    }

    // ---- Nätet: remsor av bilden, var och en Steps bitar hög ----

    protected void Strips(int count)
    {
        _points = new Vector2[count * (Steps + 1) * 2];
        _uvs = new Vector2[_points.Length];
        _colors = new Color[_points.Length];
        _indices = new int[count * Steps * 6];
        Array.Fill(_colors, Colors.White);
        for (int s = 0, i = 0; s < count; s++)
        for (int k = 0; k < Steps; k++)
        {
            int a = (s * (Steps + 1) + k) * 2;
            foreach (int v in new[] { 0, 1, 2, 1, 3, 2 }) _indices[i++] = a + v;
        }
    }

    protected void Begin() => _strip = 0;

    /// <summary>Hörnen på nivå level (0 nederst) i den remsa som ritas nu.</summary>
    protected void Level(int level, Vector2 left, Vector2 right, Vector2 uvLeft, Vector2 uvRight)
    {
        int at = (_strip * (Steps + 1) + level) * 2;
        (_points[at], _points[at + 1], _uvs[at], _uvs[at + 1]) = (left, right, uvLeft, uvRight);
        if (level == Steps) _strip++;
    }

    protected void Fade(int strip, float alpha) => Array.Fill(_colors, new Color(1, 1, 1, alpha), strip * (Steps + 1) * 2, (Steps + 1) * 2);

    protected void Put(Texture2D texture) =>
        RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(), _indices, _points, _colors, _uvs, null, null, texture.GetRid());
}
