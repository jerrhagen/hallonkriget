using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.View;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Det som dras ut ruta för ruta och väntar: vägarnas snören mellan pinnarna, krita längs gruset, gärdsgårdarna och staketen som är givna i paus,
/// kryssen där en väg ska bort och kritan runt det som ska rivas. Det ligger på en egen yta under resten av
/// MapOverlay och ritas om bara när något ändras. En väg på åttio rutor är flera tusen streck, och ritades de i varje bildruta kostade
/// den planerade vägen lika mycket som hela gården tills den var lagd. Grus var dessutom nära det flest ting en bildruta får ha
/// (item_buffer_size i project.godot). I ett svep är varje slag av väg ett enda, och
/// en ruta mur två: kritan och bilden.
///
/// Varje slag har sin egen yta, så att en ny ruta mur inte ritar om vägarna. Murarna, kryssen och det som ska rivas läggs dessutom till
/// ett och ett: när man drar är allt som redan ligger där oförändrat, och ritades det om för varje ny ruta blev just de bildrutorna tunga.
/// </summary>
public sealed class StakedOut
{
    /// <summary>Det som avgör bilden. Turn räknas upp när rutorna på kartan har ändrats, och det som väntar är en ny mängd varje gång (Waiting).</summary>
    public readonly record struct Roads(int PathTurn, float PathAlpha, IReadOnlyCollection<TilePoint> Paths, int GravelTurn, float GravelAlpha, IReadOnlyCollection<TilePoint> Gravel, IReadOnlyCollection<TilePoint> Removed,
        IReadOnlyCollection<(BuildingDef Def, TilePoint Origin)> Walls, IReadOnlyCollection<Building> Razed);

    /// <summary>Ytorna ligger på varandra i den här ordningen.</summary>
    private readonly KeptInk _walls, _planned, _paths, _gravel, _removed, _razed;
    private readonly List<(BuildingDef Def, TilePoint Origin)> _wallsShown = new();
    private readonly List<TilePoint> _removedShown = new();
    private readonly List<Building> _razedShown = new();
    private Roads _shown;

    /// <summary>Efter noderna som ligger där.</summary>
    public StakedOut(CanvasItem under)
    {
        int order = 1000;
        KeptInk Next() => new(under, order++);
        (_walls, _planned, _paths, _gravel, _removed, _razed) = (Next(), Next(), Next(), Next(), Next(), Next());
    }

    public void Free()
    {
        foreach (var kept in new[] { _walls, _planned, _paths, _gravel, _removed, _razed }) kept.Free();
    }

    /// <summary>planned och gravel är rutorna som simuleringen vet om. Det som väntar i paus är det i roads.</summary>
    public void Show(Roads roads, IReadOnlyCollection<TilePoint> planned, IReadOnlyCollection<TilePoint> gravel)
    {
        var was = _shown;
        if (roads == was) return;
        _shown = roads;
        if (roads.Walls != was.Walls) Add(_walls, _wallsShown, roads.Walls, w => Wall(w.Def, w.Origin));
        if ((roads.PathTurn, roads.PathAlpha) != (was.PathTurn, was.PathAlpha))
        {
            _planned.Clear();
            Strings(_planned, planned, roads.PathAlpha, pegs: false);
            _planned.Leave();
        }
        if (roads.Paths != was.Paths)
        {
            _paths.Clear();
            Strings(_paths, roads.Paths, 1, pegs: true);
            _paths.Leave();
        }
        if ((roads.GravelTurn, roads.GravelAlpha, roads.Gravel) != (was.GravelTurn, was.GravelAlpha, was.Gravel))
        {
            _gravel.Clear();
            Kerbs(gravel, roads.GravelAlpha);
            Kerbs(roads.Gravel, 1);
            _gravel.Leave();
        }
        // Rutorna som ska bort. Ett kryss är hundra streck, och en lång väg har ett på varje ruta
        if (roads.Removed != was.Removed) Add(_removed, _removedShown, roads.Removed, p => Chalk.Cross(_removed.Ink, Lay.Point(WorldView.TileCenter(p)), Chalk.Red));
        if (roads.Razed != was.Razed)
            Add(_razed, _razedShown, roads.Razed, b =>
            {
                if (b.Stage != BuildingStage.Demolishing) Chalk.Around(_razed.Ink, MapOverlay.Footprint(b.Def, b.Origin), Chalk.Red, 8);
            });
    }

    /// <summary>Ritar det som är nytt sist i raden. Har något före det försvunnit eller bytt plats ritas allt om.</summary>
    private static void Add<T>(KeptInk on, List<T> shown, IReadOnlyCollection<T> now, Action<T> draw)
    {
        if (now.Count < shown.Count || !now.Take(shown.Count).SequenceEqual(shown))
        {
            on.Clear();
            shown.Clear();
        }
        foreach (var one in now.Skip(shown.Count).ToList())
        {
            draw(one);
            shown.Add(one);
        }
        on.Leave();
    }

    /// <summary>En ruta gärdsgård eller staket som väntar: utstakad som ett hus, och genomskinlig.</summary>
    private void Wall(BuildingDef def, TilePoint origin)
    {
        MapOverlay.Stake(_walls.Ink, def, origin);
        _walls.Leave();
        var s = WallLook(def);
        RenderingServer.CanvasItemAddTextureRectRegion(_walls.Item, WallPlace(s, origin), s.Texture.GetRid(), s.Region, new Color(1, 1, 1, 0.75f));
    }

    public static TerrainSprite WallLook(BuildingDef def) => TerrainArt.Get(def.Id == "staket" ? "staket_bygge" : "mur_bygge");

    public static Rect2 WallPlace(TerrainSprite s, TilePoint tile) => new(Lay.Point(WorldView.TileCenter(tile)) - s.Foot, s.Size);

    private void Kerbs(IReadOnlyCollection<TilePoint> tiles, float alpha)
    {
        if (tiles.Count > 0) Chalk.Around(_gravel.Ink, tiles, KerbColor(alpha), 4, dashed: true);
    }

    /// <summary>Kritan längs vägens båda kanter.</summary>
    public static Color KerbColor(float alpha) => new(Chalk.White, 0.85f * alpha);

    /// <summary>
    /// Var stigen ska gå: ett snöre från ruta till ruta, i toppen av pinnarna. Marken har redan sina pinnar där
    /// simuleringen vet om stigen; pegs sätter dit dem för det som väntar i paus.
    /// </summary>
    private static void Strings(KeptInk on, IReadOnlyCollection<TilePoint> tiles, float alpha, bool pegs)
    {
        if (tiles.Count == 0) return;
        var all = tiles as HashSet<TilePoint> ?? new HashSet<TilePoint>(tiles);
        foreach (var p in all)
        {
            var at = Peg(p);
            foreach (var (dx, dy) in Ahead)
                if (new TilePoint(p.X + dx, p.Y + dy) is var q && all.Contains(q) && !(dx != 0 && dy != 0 && (all.Contains(new TilePoint(p.X + dx, p.Y)) || all.Contains(new TilePoint(p.X, p.Y + dy)))))
                    Chalk.String(on.Ink, at, Peg(q), alpha);
            if (!pegs) continue;
            // Pinnen är en bild och ligger ovanpå de snören som redan är dragna
            on.Leave();
            var s = Chalk.PegLook(p.X + p.Y);
            RenderingServer.CanvasItemAddTextureRectRegion(on.Item, new Rect2(at + new Vector2(0, PegTall) - s.Foot, s.Size), s.Texture.GetRid(), s.Region, new Color(1, 1, 1, alpha));
        }
    }

    private const float PegTall = 26;
    private static readonly (int, int)[] Ahead = { (1, 0), (0, 1), (1, 1), (-1, 1) };

    /// <summary>Toppen av den ena pinnen på en planerad stigruta (TerrainProps.Pegs).</summary>
    public static Vector2 Peg(TilePoint p) => Lay.Point(TerrainProps.PegFoot(p), PegTall);
}
