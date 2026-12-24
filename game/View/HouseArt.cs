using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// Ett hus bilder och mått. Bilden är 2× (256 px per ruta), dess underkant är fotavtryckets underkant.
/// Måtten kommer ur art/husmatt.py och är i världspixlar från fotavtryckets nedre vänstra hörn, med y
/// uppåt som minus, så att de går att använda rakt av som lägen i BuildingView.
/// </summary>
public sealed class HouseArt
{
    private readonly string _name;

    /// <summary>Grundutförandets namn: stommen och kvarnens vingar är desamma i alla varianter.</summary>
    private readonly string _base;
    private readonly bool _hasFrame, _isMill;
    private readonly Vector2 _hub;

    private HouseArt(string name, string plain, bool hasFrame, Vector2? hub)
    {
        (_name, _base, _hasFrame, _isMill, _hub) = (name, plain, hasFrame, hub is not null && Exists(plain + "_vingar"), hub ?? default);
    }

    private string FileOf(string part) => PathOf((part is "_stomme" or "_vingar" ? _base : _name) + part);

    public float Foot { get; private init; }
    public Vector2[] Smoke { get; private init; } = Array.Empty<Vector2>();
    public Rect2? Pen { get; private init; }
    public Vector2? Work { get; private init; }

    /// <summary>Delarna som rör sig: dörren, flaggan, sågklingan ... De ingår inte i Done.</summary>
    public PartSpec[] Parts { get; private init; } = Array.Empty<PartSpec>();

    /// <summary>Där det sprutar spån, stiger ånga eller surrar flugor, och när: "alltid", "arbete", "eld" eller "bord".</summary>
    public (string Kind, Vector2 At, string When)[] Sources { get; private init; } = Array.Empty<(string, Vector2, string)>();

    /// <summary>Husets väggar och tak i bilden, det största huset först. Tomt för det som inte är ett hus, som brunnen.</summary>
    public HouseShape[] Shapes { get; private init; } = Array.Empty<HouseShape>();

    /// <summary>Är väggarna av sten? Då syns stenens färg och inte virkets bakom det som ställs dit sist.</summary>
    public bool StoneWalls { get; private init; }

    /// <summary>Arket med delarna.</summary>
    public Texture2D PartSheet => Picture("_delar");

    /// <summary>Tidkartan: när varje bildpunkt blir klar under bygget (art/kit/liv.py).</summary>
    public Texture2D? Timemap => _hasFrame ? Picture("_tid") : null;

    /// <summary>Det färdiga huset, utan de delar som rör sig.</summary>
    public Texture2D Done => Picture("");

    /// <summary>Stommen, medan huset byggs.</summary>
    public Texture2D? Frame => _hasFrame ? Picture("_stomme") : null;

    /// <summary>Kvarnen utan vingar, vingarna och axeln de snurrar kring. Done har vingarna på, för bygget och menyn.</summary>
    public (Texture2D House, Texture2D Vanes, Vector2 Hub)? Mill => _isMill ? (Picture("_hus"), Picture("_vingar"), _hub) : null;

    private IEnumerable<string> Pictures()
    {
        yield return "";
        if (_hasFrame) yield return "_stomme";
        if (_hasFrame) yield return "_tid";
        if (Parts.Length > 0) yield return "_delar";
        if (_isMill) yield return "_hus";
        if (_isMill) yield return "_vingar";
    }

    // ---- Hur länge bilderna ligger i minnet ----

    private static readonly string[] BuildingOnly = { "_stomme", "_tid" };

    /// <summary>Har huset en stomme, så att det syns hur det byggs och rivs?</summary>
    public bool HasFrame => _hasFrame;

    /// <summary>
    /// Ett hus byggs, rivs eller håller på att brytas sönder: stommen och tidkartan läses i bakgrunden och ligger kvar tills alla
    /// som har lånat dem har svarat med Return. Annars tar varje hus dubbelt så mycket minne så länge spelet är igång.
    /// </summary>
    public void Borrow()
    {
        foreach (string p in BuildingOnly) if (_hasFrame) HousePictures.Borrow(FileOf(p));
        Prepare();
    }

    public void Return()
    {
        foreach (string p in BuildingOnly) if (_hasFrame) HousePictures.Return(FileOf(p));
    }

    /// <summary>
    /// Matchen är slut. Det som menyn eller nästa match visar läses igen, så det här ska göras innan den nya byggs upp: det den
    /// ber om stannar.
    /// </summary>
    public static void ForgetAll()
    {
        HousePictures.ForgetAll();
        Wholes.Clear();
    }

    /// <summary>Börjar läsa bilderna i bakgrunden. Ett hus är några megabyte, och det märks om de läses mitt i en bildruta.</summary>
    public void Prepare()
    {
        foreach (var p in Pictures()) HousePictures.Ask(FileOf(p));
    }

    /// <summary>Börjar läsa det ett färdigt hus visar, utan stommen och tidkartan som bara bygget behöver.</summary>
    public void PrepareDone()
    {
        foreach (var p in Pictures())
            if (p is not "_stomme" and not "_tid" && !(p == "" && _isMill)) HousePictures.Ask(FileOf(p));
    }

    /// <summary>Är allt som Prepare bad om läst?</summary>
    public bool Ready => !Pictures().Any(p => HousePictures.IsReading(FileOf(p)));

    private Texture2D Picture(string part) => HousePictures.Get(FileOf(part));

    /// <summary>
    /// Lägger in de rörliga delarna i en bild av huset, för ikoner och annat som visar huset stilla. path är husets bild,
    /// image samma bild i full storlek (Rgba8).
    /// </summary>
    public static void AddParts(string path, Image image)
    {
        if (PartsOn(path, image.GetWidth()) is { } parts) AddParts(image, parts.Sheet, parts.Parts);
    }

    /// <summary>De rörliga delarna till bilden av ett hus och arket de ligger i, eller null om huset inga har.</summary>
    public static (Image Sheet, PartSpec[] Parts)? PartsOn(string path, int width)
    {
        string name = path.GetFile().GetBaseName();
        int split = name.LastIndexOf('_');
        if (split < 0 || !path.StartsWith("res://art/buildings/") || Find(name[..split], name[(split + 1)..], width / 256) is not { Parts.Length: > 0 } art) return null;
        return art.PartSheet.GetImage() is { } sheet ? (sheet, art.Parts) : null; // null: se HousePictures.Look
    }

    /// <summary>Rör bara de två bilderna, så det går att göra på vilken tråd som helst.</summary>
    public static void AddParts(Image image, Image sheet, PartSpec[] parts)
    {
        if (sheet.IsCompressed()) sheet.Decompress();
        sheet.ClearMipmaps();
        sheet.Convert(Image.Format.Rgba8);
        foreach (var p in parts)
            image.BlendRect(sheet, new Rect2I((Vector2I)p.Region.Position, (Vector2I)p.Region.Size), (Vector2I)(p.Place.Position * 2 + new Vector2(0, image.GetHeight())));
    }

    private static readonly Dictionary<string, Texture2D> Wholes = new();

    /// <summary>Hela huset i en bild, med delarna på plats, för det som ska placeras. De senaste ligger kvar.</summary>
    public static Texture2D Whole(string path)
    {
        if (Wholes.TryGetValue(path, out var known)) return known;
        if (Wholes.Count >= 8) Wholes.Clear();
        if (HousePictures.Look(path) is not { } image) return HousePictures.Get(path);
        if (image.IsCompressed()) image.Decompress();
        image.ClearMipmaps();
        image.Convert(Image.Format.Rgba8);
        AddParts(path, image);
        image.GenerateMipmaps();
        return Wholes[path] = ImageTexture.CreateFromImage(image);
    }

    private static readonly Dictionary<string, HouseArt?> Cache = new();
    private static JsonDocument? _measures;

    /// <summary>Var framväggens fot brukar stå, när huset saknar mått: se art/STIL.md.</summary>
    public static float UsualFoot(int tiles) => tiles switch { 1 => 42, 2 => 60, _ => 90 };

    /// <summary>Husets bild i lägrets färger, eller null när den inte är ritad än.</summary>
    public static HouseArt? Find(string id, string faction, int tiles) => InLook($"{id}_{faction}", "", tiles);

    /// <summary>
    /// Huset i ett av sina utseenden (looks i art/kit/building.py): andra fläckar, lappar och dörrar och annat krafs runt
    /// knuten, men samma mått. number räknar gårdens hus av samma slag, så att två likadana inte står bredvid varandra.
    /// </summary>
    public static HouseArt? Find(string id, string faction, int tiles, int number)
    {
        string name = $"{id}_{faction}";
        int looks = !Exists(name + "_b") ? 1 : !Exists(name + "_c") ? 2 : 3;
        return InLook(name, Looks[Mathf.PosMod(number, looks)], tiles);
    }

    private static readonly string[] Looks = { "", "_b", "_c" };

    private static HouseArt? InLook(string plain, string look, int tiles)
    {
        if (Cache.TryGetValue(plain + look, out var known)) return known;
        return Cache[plain + look] = Load(plain + look, plain, tiles);
    }

    /// <summary>De utstakade tomterna visas i samma ögonblick som någon ställer ut ett hus, så de läses när matchen börjar.</summary>
    public static void PrepareSites()
    {
        for (int tiles = 1; tiles <= 3; tiles++) Sites[tiles - 1] = Site(tiles);
    }

    private static readonly Texture2D?[] Sites = new Texture2D?[3];

    public static Texture2D? Site(int tiles) => Exists($"byggplats_{tiles}x{tiles}") ? View.Pictures.Get(PathOf($"byggplats_{tiles}x{tiles}")) : null;

    private static string PathOf(string name) => $"res://art/buildings/{name}.png";
    private static bool Exists(string name) => ResourceLoader.Exists(PathOf(name));

    private static HouseArt? Load(string name, string plain, int tiles)
    {
        if (!Exists(name)) return null;
        float foot = UsualFoot(tiles);
        var smoke = Array.Empty<Vector2>();
        Rect2? pen = null;
        Vector2? work = null, hub = null;
        var parts = Array.Empty<PartSpec>();
        var sources = Array.Empty<(string, Vector2, string)>();
        var shapes = Array.Empty<HouseShape>();
        bool stone = false;
        _measures ??= JsonDocument.Parse(FileAccess.FileExists("res://art/buildings/husmatt.json")
            ? FileAccess.GetFileAsString("res://art/buildings/husmatt.json") : "{}");
        if (_measures.RootElement.TryGetProperty(name, out var m))
        {
            if (m.TryGetProperty("fot", out var f)) foot = f.GetSingle();
            if (m.TryGetProperty("rok", out var r)) smoke = r.EnumerateArray().Select(Spot).ToArray();
            if (m.TryGetProperty("hage", out var p)) pen = Area(p);
            if (m.TryGetProperty("arbete", out var w)) work = Spot(w);
            if (m.TryGetProperty("nav", out var n)) hub = Spot(n);
            if (m.TryGetProperty("delar", out var d) && Exists(name + "_delar")) parts = d.EnumerateArray().Select(PartSpec.Read).ToArray();
            if (m.TryGetProperty("kallor", out var k)) sources = k.EnumerateArray().Select(e => (e[0].GetString()!, new Vector2(e[1].GetSingle(), -e[2].GetSingle()), e[3].GetString()!)).ToArray();
            if (m.TryGetProperty("bygge", out var b)) shapes = b.EnumerateArray().Select(HouseShape.Read).OrderByDescending(s => s.Right.X - s.Left.X).ToArray();
            stone = m.TryGetProperty("vagg", out var v) && v.GetString() == "sten";
        }
        return new HouseArt(name, plain, Exists(plain + "_stomme") && Exists(name + "_tid"), hub)
        {
            Foot = foot, Smoke = smoke, Pen = pen, Work = work, Parts = parts, Sources = sources, Shapes = shapes, StoneWalls = stone,
        };
    }

    internal static Vector2 Spot(JsonElement e) => new(e[0].GetSingle(), -e[1].GetSingle());

    /// <summary>[x0, y0, x1, y1] med y uppåt blir en rektangel med y nedåt.</summary>
    private static Rect2 Area(JsonElement e) =>
        new(e[0].GetSingle(), -e[3].GetSingle(), e[2].GetSingle() - e[0].GetSingle(), e[3].GetSingle() - e[1].GetSingle());
}

/// <summary>
/// Ett hus i bilden, mätt av art/kit/liv.py: framväggens fot och takfot (vänster och höger), takfallet som syns
/// (takfoten från vänster till höger och sedan nocken från höger till vänster), mitten av nocken, som hänger lite, skorstenen och fönstren. Back är vägen från framväggen
/// till bakväggen, på marken.
/// </summary>
public sealed record HouseShape(Vector2 Left, Vector2 Right, Vector2 EaveLeft, Vector2 EaveRight, Vector2[] Roof, Vector2 Ridge, Vector2? Chimney, Rect2[] Windows, string Form, Vector2 Back)
{
    /// <summary>När i takskedet det synliga fallet börjar läggas: baksidan kommer först (_tid_tak i art/kit/house.py).</summary>
    public float RoofFrom => Form switch { "langsida" => 0.35f, "gavel" => 0.45f, _ => 0 };

    /// <summary>En punkt på takfallet: u längs takfoten och v uppåt mot nocken, båda 0 till 1.</summary>
    public Vector2 OnRoof(float u, float v) => Roof[0].Lerp(Roof[1], u).Lerp(Roof[3].Lerp(Roof[2], u), v);

    internal static HouseShape Read(JsonElement e)
    {
        Vector2 At(string name, int i) => HouseArt.Spot(e.GetProperty(name)[i]);
        var windows = e.TryGetProperty("fonster", out var f)
            ? f.EnumerateArray().Select(w => (A: HouseArt.Spot(w[0]), B: HouseArt.Spot(w[1]))).Select(w => new Rect2(w.A.X, w.B.Y, w.B.X - w.A.X, w.A.Y - w.B.Y)).ToArray()
            : Array.Empty<Rect2>();
        return new HouseShape(At("fot", 0), At("fot", 1), At("takfot", 0), At("takfot", 1), Enumerable.Range(0, 4).Select(i => At("tak", i)).ToArray(), HouseArt.Spot(e.GetProperty("nock")),
            e.TryGetProperty("skorsten", out var c) ? HouseArt.Spot(c) : null, windows, e.GetProperty("form").GetString()!, HouseArt.Spot(e.GetProperty("bak")) - At("fot", 1));
    }
}
