using System.Collections.Generic;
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
/// </summary>
public sealed class StakedOut
{
    /// <summary>Det som avgör bilden. Turn räknas upp när rutorna på kartan har ändrats, och det som väntar är en ny mängd varje gång (Waiting).</summary>
    public readonly record struct Roads(int PathTurn, float PathAlpha, IReadOnlyCollection<TilePoint> Paths, int GravelTurn, float GravelAlpha, IReadOnlyCollection<TilePoint> Gravel, IReadOnlyCollection<TilePoint> Removed,
        IReadOnlyCollection<(BuildingDef Def, TilePoint Origin)> Walls, IReadOnlyCollection<Building> Razed);

    private readonly Rid _item = RenderingServer.CanvasItemCreate();
    private readonly InkBatch _ink = new();
    private Roads _shown;

    public StakedOut(CanvasItem under)
    {
        RenderingServer.CanvasItemSetParent(_item, under.GetCanvasItem());
        RenderingServer.CanvasItemSetDrawBehindParent(_item, true);
        RenderingServer.CanvasItemSetUseParentMaterial(_item, true);
        // Efter noderna som ligger där
        RenderingServer.CanvasItemSetDrawIndex(_item, 1000);
        RenderingServer.CanvasItemSetDefaultTextureFilter(_item, RenderingServer.CanvasItemTextureFilter.LinearWithMipmaps);
        RenderingServer.CanvasItemSetDefaultTextureRepeat(_item, RenderingServer.CanvasItemTextureRepeat.Enabled);
    }

    public void Free() => RenderingServer.FreeRid(_item);

    /// <summary>planned och gravel är rutorna som simuleringen vet om. Det som väntar i paus är det i roads.</summary>
    public void Show(Roads roads, IReadOnlyCollection<TilePoint> planned, IReadOnlyCollection<TilePoint> gravel)
    {
        if (roads == _shown) return;
        _shown = roads;
        RenderingServer.CanvasItemClear(_item);
        foreach (var (def, origin) in roads.Walls) Wall(def, origin);
        Strings(planned, roads.PathAlpha, pegs: false);
        Strings(roads.Paths, 1, pegs: true);
        Kerbs(gravel, roads.GravelAlpha);
        Kerbs(roads.Gravel, 1);
        // Rutorna som ska bort. Ett kryss är hundra streck, och en lång väg har ett på varje ruta
        foreach (var p in roads.Removed) Chalk.Cross(_ink, Lay.Point(WorldView.TileCenter(p)), Chalk.Red);
        foreach (var b in roads.Razed)
            if (b.Stage != BuildingStage.Demolishing) Chalk.Around(_ink, MapOverlay.Footprint(b.Def, b.Origin), Chalk.Red, 8);
        _ink.Leave(_item);
    }

    /// <summary>En ruta gärdsgård eller staket som väntar: utstakad som ett hus, och genomskinlig.</summary>
    private void Wall(BuildingDef def, TilePoint origin)
    {
        MapOverlay.Stake(_ink, def, origin);
        _ink.Leave(_item);
        var s = WallLook(def);
        RenderingServer.CanvasItemAddTextureRectRegion(_item, WallPlace(s, origin), s.Texture.GetRid(), s.Region, new Color(1, 1, 1, 0.75f));
    }

    public static TerrainSprite WallLook(BuildingDef def) => TerrainArt.Get(def.Id == "staket" ? "staket_bygge" : "mur_bygge");

    public static Rect2 WallPlace(TerrainSprite s, TilePoint tile) => new(Lay.Point(WorldView.TileCenter(tile)) - s.Foot, s.Size);

    private void Kerbs(IReadOnlyCollection<TilePoint> tiles, float alpha)
    {
        if (tiles.Count > 0) Chalk.Around(_ink, tiles, KerbColor(alpha), 4, dashed: true);
    }

    /// <summary>Kritan längs vägens båda kanter.</summary>
    public static Color KerbColor(float alpha) => new(Chalk.White, 0.85f * alpha);

    /// <summary>
    /// Var stigen ska gå: ett snöre från ruta till ruta, i toppen av pinnarna. Marken har redan sina pinnar där
    /// simuleringen vet om stigen; pegs sätter dit dem för det som väntar i paus.
    /// </summary>
    private void Strings(IReadOnlyCollection<TilePoint> tiles, float alpha, bool pegs)
    {
        if (tiles.Count == 0) return;
        var all = tiles as HashSet<TilePoint> ?? new HashSet<TilePoint>(tiles);
        foreach (var p in all)
        {
            var at = Peg(p);
            foreach (var (dx, dy) in Ahead)
                if (new TilePoint(p.X + dx, p.Y + dy) is var q && all.Contains(q) && !(dx != 0 && dy != 0 && (all.Contains(new TilePoint(p.X + dx, p.Y)) || all.Contains(new TilePoint(p.X, p.Y + dy)))))
                    Chalk.String(_ink, at, Peg(q), alpha);
            if (!pegs) continue;
            // Pinnen är en bild och ligger ovanpå de snören som redan är dragna
            _ink.Leave(_item);
            var s = Chalk.PegLook(p.X + p.Y);
            RenderingServer.CanvasItemAddTextureRectRegion(_item, new Rect2(at + new Vector2(0, PegTall) - s.Foot, s.Size), s.Texture.GetRid(), s.Region, new Color(1, 1, 1, alpha));
        }
    }

    private const float PegTall = 26;
    private static readonly (int, int)[] Ahead = { (1, 0), (0, 1), (1, 1), (-1, 1) };

    /// <summary>Toppen av den ena pinnen på en planerad stigruta (TerrainProps.Pegs).</summary>
    public static Vector2 Peg(TilePoint p) => Lay.Point(TerrainProps.PegFoot(p), PegTall);
}
