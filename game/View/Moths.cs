using System.Collections.Generic;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// Nattfjärilarna: några få kring varje lykta, och en och annan mot en upplyst ruta. De har ingen egen historia, utan var och en är en
/// bana som räknas ur vindens klocka, så de står stilla när spelet är pausat. De kommer när lyktan har hängts ut, och i regn sitter
/// de någon annanstans.
/// </summary>
public sealed partial class Moths : Node2D
{
    /// <summary>På längre håll än så är de bara skräp.</summary>
    private const float SeenFrom = 0.62f;

    /// <summary>Högst så många kring en lykta, och ett fönster av så här många har en egen.</summary>
    private const int Most = 4, WindowsEach = 3;

    /// <summary>Så långt ut når de, i världspixlar, och så långt ut är de ur ljuset.</summary>
    private const float Reach = 40, Lit = 46;

    private static readonly Color InLight = new(1.0f, 0.93f, 0.74f), InDark = new(0.42f, 0.47f, 0.60f);

    private readonly WorldView _world;
    private readonly List<(Vector2 At, float Turn, int Look, Color Tone)> _here = new();
    private float _dry = 1;
    private bool _drew;

    public Moths(WorldView world)
    {
        _world = world;
        (Name, Material, TextureFilter) = ("Nattfjarilar", Daylight.Untouched, TextureFilterEnum.LinearWithMipmaps);
        // Framför husen men bakom pratbubblorna och skenet, som lägger sig på dem när de är nära lågan
        ZIndex = 2;
    }

    public void Advance(float seconds, Rect2 view, float zoom)
    {
        _dry = Mathf.MoveToward(_dry, Daylight.Rain > 0.08f ? 0 : 1, seconds * 0.5f);
        _here.Clear();
        if (zoom >= SeenFrom && _dry > 0 && Daylight.Darkness > 0)
            foreach (var house in _world.Houses)
            {
                if (house.Light is not { } light || !view.Grow(400).HasPoint(house.Position)) continue;
                int seed = house.Building.Id;
                if (light.Lamp is { Lit: > 0 } lamp) Around(lamp.At, lamp.Lit, seed, 1 + (int)(Of(seed, 1) * Most), 1);
                for (int i = 0; i < light.Panes; i++)
                    if ((seed + i) % WindowsEach == 0 && light.Pane(i) is { Lit: > 0 } pane) Around(pane.At, pane.Lit, seed * 16 + i + 7, 1, 0.55f);
            }
        if (_here.Count > 0 || _drew) QueueRedraw();
        _drew = _here.Count > 0;
    }

    /// <summary>Ett tal mellan 0 och 1 som är detsamma varje gång.</summary>
    private static float Of(int seed, int salt) => Mathf.PosMod(Mathf.Sin(seed * 12.9898f + salt * 78.233f) * 43758.547f, 1);

    private void Around(Vector2 flame, float lit, int seed, int count, float size)
    {
        for (int i = 0; i < count; i++)
        {
            float a = Of(seed, 3 * i + 2) * 60, speed = Mathf.Lerp(0.8f, 1.3f, Of(seed, 3 * i + 3)), t = Wind.Time * speed + a;
            // Ett slarvigt varv kring lågan som aldrig blir likadant. Då och då dimper den in mot glaset och studsar ut igen.
            float bump = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * 1.9f + a), 6);
            float wide = Reach * size * (0.45f + 0.35f * Mathf.Sin(t * 0.83f + a) + 0.20f * Mathf.Sin(t * 2.31f)) * (1 - 0.75f * bump);
            float turn = t * 3.1f + 1.7f * Mathf.Sin(t * 1.27f), dart = 5 * size * Mathf.Sin(t * 9.7f);
            var off = new Vector2(Mathf.Cos(turn) * wide + dart, Mathf.Sin(turn) * wide * 0.62f - 5 * size + 4 * Mathf.Sin(t * 7.1f + a));
            float near = 1 - Mathf.Clamp(off.Length() / (Lit * size), 0, 1);
            var tone = InDark.Lerp(InLight, Mathf.Min(1, 0.15f + 1.5f * near)) with { A = lit * _dry * Mathf.Min(1, Daylight.Darkness * 2) };
            int flap = (int)(Wind.Time * 13 + a) & 1;
            _here.Add((flame + off, 0.7f * Mathf.Sin(turn + 1.2f), (seed + i) % 2 * 2 + flap, tone));
        }
    }

    public override void _Draw()
    {
        foreach (var (at, turn, look, tone) in _here)
        {
            DrawSetTransform(at, turn, Vector2.One * 0.8f);
            MomentArt.Draw(this, "nattfjaril", look, tone);
        }
    }
}
