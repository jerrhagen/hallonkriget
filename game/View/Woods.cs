using Godot;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.View;

/// <summary>Träden i skogen. Reglerna vet bara att det står fyra träd på en ruta; vilka de är bestäms här.</summary>
public enum TreeKind { Spruce, Birch, Aspen, Rowan, Pine }

/// <summary>
/// Vad för slags träd som står på en plats i skogen. Granen är vanligast. Björkar och aspar står i bestånd och i brynet, där
/// det är ljust, rönnen ensam i kanten och tallen i egna bestånd på torr mark. Svaret följer av kartan som den var från början, så
/// att en björk är en björk också när skogen runt omkring är fälld, och den som planteras där blir en björk igen.
/// Bilderna ligger i samma ark som granarna och har samma material, så att en blandskog ritas i lika få svep som en granskog.
/// </summary>
public sealed class Woods
{
    private readonly FirstMap _first;
    private readonly MarkField _field;

    public Woods(FirstMap first, MarkField field) => (_first, _field) = (first, field);

    public TreeKind KindOf(TilePoint p, int slot, Vector2 foot)
    {
        var r = new TileRandom(p.X, p.Y, 60 + slot + TerrainProps.Salt);
        return KindAt(foot / WorldView.Tile, r.Next(), r.Next(), _first.Rims(p, Terrain.Forest));
    }

    /// <summary>Samma fråga för en punkt var som helst (i rutor). pick och kind är två slumptal, 0–1, och edge om det är i brynet.</summary>
    public TreeKind KindAt(Vector2 at, float pick, float kind, bool edge)
    {
        // Två lugna brus säger var löven och tallarna har sina bestånd
        var stand = _field.Noise(at + new Vector2(41.3f, 17.9f), 15);
        float leafy = Mathf.SmoothStep(0.58f, 0.69f, stand.X) * 0.62f + (edge ? 0.28f : 0.04f);
        if (pick < leafy) return kind < 0.68f ? TreeKind.Birch : kind < 0.84f || !edge ? TreeKind.Aspen : TreeKind.Rowan;
        float dry = Mathf.SmoothStep(0.60f, 0.70f, stand.Y) * 0.6f + 0.015f;
        return pick > 1 - dry ? TreeKind.Pine : TreeKind.Spruce;
    }

    /// <summary>Bilden för ett träd i ett visst steg. pick (0–1) väljer variant.</summary>
    public static TerrainSprite Picture(TreeKind kind, TreeStage stage, float pick)
    {
        string name = kind switch { TreeKind.Birch => "bjork", TreeKind.Aspen => "asp", TreeKind.Rowan => "ronn", TreeKind.Pine => "tall", _ => "gran" };
        return TerrainArt.Pick(stage switch
        {
            TreeStage.Grown => name + "_full",
            TreeStage.Young => name + "_ung",
            // En liten planta är en kvist med löv eller en kvist med barr
            TreeStage.Seedling => kind is TreeKind.Spruce or TreeKind.Pine ? "gran_planta" : "bjork_planta",
            _ => kind == TreeKind.Birch ? "bjork_stubbe" : "gran_stubbe",
        }, pick);
    }

    /// <summary>
    /// Trädets ton. Granarna står i bestånd i olika ton, några ljusa och gulgröna, några mörka och blå. De andra skiljer sig redan
    /// åt i sorten och varierar bara lite.
    /// </summary>
    public static Color Tone(TreeKind kind, float warmth) => kind == TreeKind.Spruce
        ? new Color(0.78f, 0.86f, 0.92f).Lerp(new Color(1.28f, 1.17f, 0.92f), warmth)
        : new Color(0.88f, 0.94f, 0.95f).Lerp(new Color(1.10f, 1.06f, 0.94f), warmth);
}

/// <summary>
/// Kartan som den var när matchen började. Det som är gammalt i naturen följer den och inte dagens: murarna längs skogen som
/// var, björkarna i brynet och eken. Utan karta (menyns gård) är det kartan som den ser ut nu.
/// </summary>
public sealed class FirstMap
{
    private readonly Terrain[] _terrain;

    public int Width { get; }
    public int Height { get; }
    public MapDef? Def { get; }

    public FirstMap(GameMap map, MapDef? def)
    {
        (Width, Height, Def) = (map.Width, map.Height, def);
        _terrain = new Terrain[Width * Height];
        if (def is null)
        {
            foreach (var p in map.AllTiles()) _terrain[map.Index(p)] = map.TerrainAt(p);
            return;
        }
        foreach (var a in def.Areas)
        for (int y = a.Y0; y <= a.Y1; y++)
        for (int x = a.X0; x <= a.X1; x++) _terrain[y * Width + x] = a.Terrain;
    }

    /// <summary>Terrängen från början. Utanför kartan fortsätter kanten.</summary>
    public Terrain At(int x, int y) => _terrain[Mathf.Clamp(y, 0, Height - 1) * Width + Mathf.Clamp(x, 0, Width - 1)];
    public Terrain At(TilePoint p) => At(p.X, p.Y);

    /// <summary>Var rutan av det slaget med något annat på en av de fyra sidorna? Kartans kant räknas inte.</summary>
    public bool Rims(TilePoint p, Terrain kind) =>
        At(p) == kind && (At(p.X - 1, p.Y) != kind || At(p.X + 1, p.Y) != kind || At(p.X, p.Y - 1) != kind || At(p.X, p.Y + 1) != kind);

    /// <summary>Finns terrängen inom så många rutor?</summary>
    public bool Near(TilePoint p, int d, Terrain kind)
    {
        for (int y = p.Y - d; y <= p.Y + d; y++)
        for (int x = p.X - d; x <= p.X + d; x++)
            if (x >= 0 && y >= 0 && x < Width && y < Height && At(x, y) == kind) return true;
        return false;
    }
}
