using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.View;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game;

/// <summary>
/// Provet med åtta riktningar (docs/beslut.md): en bärare och en räfsa med vyerna de har, och samma två med vyerna snett framifrån
/// och snett bakifrån till. Kräver --riktningar=8, som läser deras egen lilla atlas (art/people/attariktningar.py).
///
///     res://Scenes/Stridsprov.tscn -- --riktningar=8 --visa=riktningar_slinga     dagens till vänster och provets till höger, samma slinga i takt: snett åt alla håll och sedan i en ring (--zoom=2)
///                                     --riktningar=8 --visa=riktningar_kolonn     tio räfsor två och två i en kolonn som svänger, åt båda hållen (--zoom=1.4)
///                                     --riktningar=8 --visa=riktningar_marsch     tio räfsor går runt i en åttkant på order, i den riktiga simuleringen
/// Med --riktningar=4 går samma kolonn och samma marsch med dagens vyer.
/// </summary>
public partial class Stridsprov
{
    private sealed class Stroller
    {
        public required Klippdocka Doll { get; init; }
        public required Vector2 Middle { get; init; }
        public required Vector2[] Path { get; init; }

        /// <summary>Hur långt åt höger om vägen, för den som går i bredd med någon.</summary>
        public float Beside { get; init; }
        public float Along { get; set; }
    }

    private readonly List<Stroller> _strollers = new();
    private static readonly Vector2[] Stroll = Loop(0.86f * WorldView.Tile);

    /// <summary>Världspixlar per sekund: som en bärare går på en stig.</summary>
    private const float StrollSpeed = 80;

    /// <summary>En ruter åt ena hållet och åt andra, så att alla fyra sneda håll syns två gånger, och sedan en ring.</summary>
    private static Vector2[] Loop(float r)
    {
        var way = new List<Vector2> { new(0, -r), new(r, 0), new(0, r), new(-r, 0), new(0, -r), new(-r, 0), new(0, r), new(r, 0), new(0, -r) };
        for (int i = 1; i <= 60; i++) way.Add(Vector2.FromAngle(i / 60f * Mathf.Tau - Mathf.Pi / 2) * r);
        return way.ToArray();
    }

    private bool Directions(string scene)
    {
        if (scene == "riktningar_marsch")
        {
            var ring = new[] { At(-1, -2), At(1, -2), At(3, 0), At(3, 1), At(1, 3), At(-1, 3), At(-3, 1), At(-3, 0) };
            _laps.Add(new Lap(Squad(1, "rafsbrigaden", 10, At(-3, 0), North, 2), ring) { Next = 0 });
            return true;
        }
        return scene is "riktningar_slinga" or "riktningar_kolonn";
    }

    /// <summary>En åtta på sidan: en sväng åt vardera hållet, och snett rakt igenom mitten.</summary>
    private static Vector2[] Eight()
    {
        var way = new List<Vector2>();
        for (int i = 0; i <= 120; i++)
        {
            float t = i / 120f * Mathf.Tau;
            way.Add(new Vector2(Mathf.Sin(t) * 2.5f, Mathf.Sin(2 * t) * 1.05f) * WorldView.Tile);
        }
        return way.ToArray();
    }

    /// <summary>Den plattaste ängen, så att slingorna ligger lika högt i bild.</summary>
    private TilePoint Flattest()
    {
        var best = Middle;
        int least = int.MaxValue;
        for (int y = 14; y < State.Map.Height - 14; y++)
            for (int x = 16; x < State.Map.Width - 16; x++)
            {
                int low = int.MaxValue, high = 0;
                for (int dy = -3; dy <= 3; dy++)
                    for (int dx = -5; dx <= 5; dx++)
                    {
                        int h = State.Map.NaturalHeightAt(x + dx, y + dy);
                        (low, high) = (Math.Min(low, h), Math.Max(high, h));
                    }
                if (high - low < least) (best, least) = (new TilePoint(x, y), high - low);
            }
        GD.Print($"Plattast vid {best.X},{best.Y}: {least} i skillnad.");
        return best;
    }

    private void SetOut(string scene, WorldView world)
    {
        var ground = world.GetNode("Objekt");
        var middle = WorldView.TileCenter(Middle);
        if (scene == "riktningar_kolonn")
        {
            var eight = Eight();
            for (int i = 0; i < 10; i++)
                Send("s_rafsbrigaden" + (DollLibrary.Directions == 8 ? "_8" : ""), middle, eight, -(i / 2) * 58, i % 2 * 46 - 23, i * 0.13f);
        }
        if (scene == "riktningar_slinga")
            for (int half = 0; half < 2; half++)
                for (int i = 0; i < 2; i++)
                    Send((i == 0 ? "t_barare" : "s_rafsbrigaden") + (half == 0 ? "" : "_8"), middle + new Vector2(half == 0 ? -1 : 1, 0) * StrollApart, Stroll, i * LengthOf(Stroll) / 2, 0, 0);

        void Send(string figure, Vector2 at, Vector2[] path, float along, float beside, float phase)
        {
            var doll = new Klippdocka(figure) { Scale = Vector2.One * PersonView.ScaleOf(figure), Shouldered = true };
            if (figure.StartsWith("t_")) doll.SetGood("mjol");
            doll.SetPhase(phase);
            var s = new Stroller { Doll = doll, Middle = at, Path = path, Along = along, Beside = beside };
            doll.Position = Place(s, out var way);
            doll.Face(way);
            ground.AddChild(doll);
            _strollers.Add(s);
        }
    }

    /// <summary>Halva avståndet mellan slingorna: en fjärdedel av fönstret i --zoom=2.</summary>
    private const float StrollApart = 160;

    private static float LengthOf(Vector2[] path) => Enumerable.Range(1, path.Length - 1).Sum(i => path[i].DistanceTo(path[i - 1]));

    /// <summary>Var hen är, i världspixlar på marken, och åt vilket håll vägen går där.</summary>
    private static Vector2 Place(Stroller s, out Vector2 way)
    {
        var path = s.Path;
        float along = Mathf.PosMod(s.Along, LengthOf(path));
        way = path[1] - path[0];
        var at = path[0];
        for (int i = 1; i < path.Length; i++)
        {
            float leg = path[i].DistanceTo(path[i - 1]);
            way = path[i] - path[i - 1];
            at = path[i - 1].Lerp(path[i], Mathf.Min(1, along / leg));
            if (along <= leg) break;
            along -= leg;
        }
        return s.Middle + at + way.Normalized().Orthogonal() * -s.Beside;
    }

    private void WalkOn(float seconds)
    {
        foreach (var s in _strollers)
        {
            float size = s.Doll.Scale.X, step = StrollSpeed * seconds;
            s.Along += step;
            var from = s.Doll.Position;
            s.Doll.Position = Place(s, out var way);
            s.Doll.Face(way);
            s.Doll.Walk(StrollSpeed / size);
            s.Doll.Advance(seconds, from.DistanceTo(s.Doll.Position) / size);
        }
    }
}
