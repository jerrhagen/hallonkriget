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
///                                     --riktningar=8 --visa=riktningar_kolonn     tio räfsor marscherar runt i en åttkant, i den riktiga simuleringen
///                                     --riktningar=4 --visa=riktningar_kolonn     samma marsch med dagens vyer
/// </summary>
public partial class Stridsprov
{
    private sealed class Stroller
    {
        public required Klippdocka Doll { get; init; }
        public required Vector2 Middle { get; init; }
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
        if (scene == "riktningar_kolonn")
        {
            var ring = new[] { At(-1, -2), At(1, -2), At(3, 0), At(3, 1), At(1, 3), At(-1, 3), At(-3, 1), At(-3, 0) };
            _laps.Add(new Lap(Squad(1, "rafsbrigaden", 10, At(-3, 0), North, 2), ring) { Next = 0 });
            return true;
        }
        return scene == "riktningar_slinga";
    }

    private void SetOut(WorldView world)
    {
        var ground = world.GetNode("Objekt");
        for (int half = 0; half < 2; half++)
            for (int i = 0; i < 2; i++)
            {
                string figure = (i == 0 ? "t_barare" : "s_rafsbrigaden") + (half == 0 ? "" : "_8");
                var doll = new Klippdocka(figure) { Scale = Vector2.One * PersonView.ScaleOf(figure), Shouldered = true };
                if (i == 0) doll.SetGood("mjol");
                var s = new Stroller { Doll = doll, Middle = WorldView.TileCenter(Middle) + new Vector2(half == 0 ? -1 : 1, 0) * StrollApart, Along = i * StrollLength / 2 };
                doll.Position = s.Middle + AlongStroll(s.Along, out var way);
                doll.Face(way);
                ground.AddChild(doll);
                _strollers.Add(s);
            }
    }

    /// <summary>Halva avståndet mellan slingorna: en fjärdedel av fönstret i --zoom=2.</summary>
    private const float StrollApart = 160;

    private static readonly float StrollLength = Enumerable.Range(1, Stroll.Length - 1).Sum(i => Stroll[i].DistanceTo(Stroll[i - 1]));

    private static Vector2 AlongStroll(float along, out Vector2 way)
    {
        along = Mathf.PosMod(along, StrollLength);
        for (int i = 1; i < Stroll.Length; i++)
        {
            float leg = Stroll[i].DistanceTo(Stroll[i - 1]);
            way = Stroll[i] - Stroll[i - 1];
            if (along <= leg) return Stroll[i - 1].Lerp(Stroll[i], along / leg);
            along -= leg;
        }
        way = Vector2.Down;
        return Stroll[0];
    }

    private void WalkOn(float seconds)
    {
        foreach (var s in _strollers)
        {
            float size = s.Doll.Scale.X, step = StrollSpeed * seconds;
            s.Along += step;
            s.Doll.Position = s.Middle + AlongStroll(s.Along, out var way);
            s.Doll.Face(way);
            s.Doll.Walk(StrollSpeed / size);
            s.Doll.Advance(seconds, step / size);
        }
    }
}
