using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.View;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game;

/// <summary>
/// Lägrens arméer mot varandra i provscenen för striden: Torpet i väster och Storgården i öster.
///
///     res://Scenes/Stridsprov.tscn -- --visa=armeer      uppställda mitt emot varandra
///                                     --visa=moter       marscherar mot varandra och drabbar samman
///                                     --visa=tjugo       tjugo mot tjugo, bara räfsor
///                                     --visa=nya         enheterna som är avstängda i units.json, i strid
///                                     --visa=nya-stilla  samma, uppställda
///
/// --akning låter kameran gå längs Torpets led, längs Storgårdens och sedan ut över slaget. --sekunder=18 avslutar.
/// </summary>
public partial class Stridsprov
{
    private readonly List<(float Second, Vector2 At, float Zoom)> _ride = new();
    private double _played, _playFor;

    /// <summary>Provar scenen de avstängda enheterna? De finns bara när speldatan läses med allt.</summary>
    private static bool ShowsPlanned(string scene) => scene.StartsWith("nya");

    private bool Armies(string scene)
    {
        switch (scene)
        {
            case "armeer":
                Torpet(-2);
                Storgarden(2);
                return true;
            case "moter":
                Meet(Torpet(-5), Storgarden(5));
                return true;
            case "tjugo":
                Meet(new() { Squad(0, "rafsbrigaden", 20, At(-3, 0), East, 7) }, new() { Squad(1, "rafsbrigaden", 20, At(3, 0), West, 7) });
                return true;
            case "nya" or "nya-stilla":
                int gap = scene == "nya" ? 5 : 2;
                var ours = new List<Group>
                {
                    Squad(0, "rosa", 1, At(-gap, -3), East, 1), Squad(0, "angpiskan", 1, At(-gap, 1), East, 1), Squad(0, "rafsbrigaden", 6, At(-gap - 1, 4), East, 3),
                };
                var theirs = new List<Group>
                {
                    Squad(1, "cykelkaren", 6, At(gap - 1, -3), West, 3), Squad(1, "hoskrindan", 1, At(gap + 1, 1), West, 1), Squad(1, "rafsbrigaden", 6, At(gap + 1, 4), West, 3),
                };
                foreach (var p in State.People.Where(p => p.Unit >= 0 && Data.Units[p.Unit].Fuel is not null)) Set(p, nameof(Person.Fuel), 6000);
                if (scene == "nya") Meet(ours, theirs);
                return true;
        }
        return false;
    }

    /// <summary>Hela Torpets armé, med de tunga längst fram. x är främsta ledet.</summary>
    private List<Group> Torpet(int x) => new()
    {
        Squad(0, "rafsbrigaden", 8, At(x, -2), East, 4),
        Squad(0, "hogaffelgardet", 6, At(x, 1), East, 3),
        Squad(0, "gasskvadronen", 5, At(x, 4), East, 3),
        Squad(0, "slangbellepojkarna", 6, At(x - 2, -1), East, 6),
        Squad(0, "honschocktruppen", 10, At(x - 2, 4), East, 4),
        Squad(0, "vedkatapulten", 1, At(x - 4, -3), East, 1),
        Squad(0, "kaffedrangen", 1, At(x - 3, 1), East, 1),
        Squad(0, "gubben", 1, At(x - 4, 0), East, 1),
    };

    private List<Group> Storgarden(int x) => new()
    {
        Squad(1, "rafsbrigaden", 8, At(x, -2), West, 4),
        Squad(1, "hogaffelgardet", 6, At(x, 1), West, 3),
        Squad(1, "gasskvadronen", 5, At(x, 4), West, 3),
        Squad(1, "slangbellepojkarna", 6, At(x + 2, -1), West, 6),
        Squad(1, "flaskkavalleriet", 4, At(x + 3, 4), West, 3),
        Squad(1, "traktorn", 1, At(x + 4, -3), West, 1),
        Squad(1, "kaffedrangen", 1, At(x + 3, 1), West, 1),
        Squad(1, "gubben", 1, At(x + 4, 0), West, 1),
    };

    /// <summary>Var och en går på den som står mitt emot. Den som bär kaffet följer efter.</summary>
    private void Meet(List<Group> ours, List<Group> theirs)
    {
        foreach (var (g, o) in ours.Zip(theirs).Concat(theirs.Zip(ours)))
            if (Data.Units[g.Unit].Server) Call(State, "MoveGroup", g.Owner, g.Id, new TilePoint((g.Anchor.X + Middle.X) / 2, g.Anchor.Y));
            else Attack(g, o);
    }

    private static Vector2 Spot(float dx, float dy) => WorldView.TileCenter(Middle) + new Vector2(dx, dy) * WorldView.Tile;

    /// <summary>Kameraåkningen i filmen: först den ena, sedan den andra, och sedan mötet.</summary>
    private void PlanRide()
    {
        _ride.AddRange(new[]
        {
            (0f, Spot(-9.5f, 1.8f), 1.7f), (3.4f, Spot(-7.2f, -1.2f), 1.7f), (4.6f, Spot(6.8f, -1.2f), 1.7f), (7.6f, Spot(4.8f, 1.8f), 1.7f),
            (9.6f, Spot(0, 0.4f), 1.1f), (13f, Spot(0, 0.2f), 1.35f), (18f, Spot(0, -0.6f), 1.6f),
        });
        Ride(0);
    }

    private void Ride(double at)
    {
        int i = _ride.FindLastIndex(k => k.Second <= at);
        var (from, next) = (_ride[Math.Max(i, 0)], _ride[Math.Min(i + 1, _ride.Count - 1)]);
        float t = next.Second > from.Second ? Mathf.SmoothStep(0, 1, (float)((at - from.Second) / (next.Second - from.Second))) : 0;
        float zoom = Mathf.Lerp(from.Zoom, next.Zoom, t);
        (_camera.Position, _camera.Zoom) = (from.At.Lerp(next.At, t), new Vector2(zoom, zoom));
    }

    private void Play(double delta)
    {
        _played += delta;
        if (_ride.Count > 0) Ride(_played);
        if (_playFor > 0 && _played >= _playFor) GetTree().Quit();
    }
}
