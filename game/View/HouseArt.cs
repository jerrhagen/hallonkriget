using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// Ett hus bilder och mått. Bilden är ett ark i 2× (256 px per ruta) med huset och sakerna på tomten i bitar (HouseLook), så att
/// var och en kan stå på marken för sig i en backe (HouseStand). Marken på tomten är en egen bild.
/// Måtten kommer ur art/husmatt.py och är i världspixlar från fotavtryckets nedre vänstra hörn, med y
/// uppåt som minus. Var de hamnar i en backe säger HouseStand.
/// </summary>
public sealed class HouseArt
{
    private const string Houses = "buildings", PlacesFolder = "platser";

    /// <summary>Mappen under art/ där bilderna och måtten ligger: husens, eller platsernas.</summary>
    private readonly string _folder;
    private readonly string _name;

    /// <summary>Grundutförandets namn: stommen och kvarnens vingar är desamma i alla varianter.</summary>
    private readonly string _base;
    private readonly bool _hasFrame, _isMill;
    private readonly OnBit _hub;

    /// <summary>En punkt i bilden, och biten den sitter på (HouseStand.Up). -1 är marken.</summary>
    public readonly record struct OnBit(Vector2 At, int Bit);

    private HouseArt(string folder, string name, string plain, bool hasFrame, OnBit? hub, HouseLook look)
    {
        (_folder, _name, _base, _hasFrame, _isMill, _hub, Look) = (folder, name, plain, hasFrame, hub is not null && Exists(plain + "_vingar"), hub ?? default, look);
    }

    /// <summary>Husets namn med läger och utseende, som filen och raden i husmatt.json heter.</summary>
    public string Name => _name;

    private string FileOf(string part) => PathOf((part is "_stomme" or "_vingar" or "_mark" ? _base : _name) + part, _folder);

    /// <summary>Bitarna i det färdiga huset, och i stommen.</summary>
    public HouseLook Look { get; }
    public HouseLook? FrameLook { get; private init; }

    /// <summary>Är det ett av Storgårdens hus? De står på huggen sten, och Torpets på gråsten ur backen.</summary>
    public bool IsBigFarm => _base.EndsWith("storgarden");

    public float Foot { get; private init; }
    public OnBit[] Smoke { get; private init; } = Array.Empty<OnBit>();
    public Rect2? Pen { get; private init; }
    public Vector2? Work { get; private init; }

    /// <summary>Där stallyktan hänger om natten, när den inte får plats på sin vanliga plats vid dörren.</summary>
    public Vector2? Hook { get; private init; }

    /// <summary>Fönstren i ett hus utan husmått (Shapes), som maskinhallen med sitt välvda tak, och biten de sitter på.</summary>
    public (Rect2 At, int Bit)[] Panes { get; private init; } = Array.Empty<(Rect2, int)>();

    /// <summary>Kroken i ett hus utan husmått. Den har en egen bit, för där finns ingen dörr att fråga.</summary>
    public OnBit? OwnHook { get; private init; }

    /// <summary>Delarna som rör sig: dörren, flaggan, sågklingan ... De ingår inte i Done.</summary>
    public PartSpec[] Parts { get; private init; } = Array.Empty<PartSpec>();

    /// <summary>Varorna som är målade i bilden, var och en av dem en gång.</summary>
    public Ware[] Wares { get; private init; } = Array.Empty<Ware>();

    /// <summary>Så många av varan får plats i husets bild. Resten ligger i en hög vid dörren (BuildingView).</summary>
    public int Room(string good, string side)
    {
        // Frågas för varje hög i varje hus, så den får inte lämna något skräp efter sig
        int room = 0;
        foreach (var w in Wares)
            if (w.Count > room && w.Side == side && w.Good == good) room = w.Count;
        return room;
    }

    /// <summary>Hör varan till huset som det visas på en bild, i menyn och boken: alla gör det, men bara en maskin i taget är halvfärdig.</summary>
    public bool OnPicture(Ware ware) => ware.Side != "arbete" || ware.Good == Array.Find(Wares, w => w.Side == "arbete")!.Good;

    /// <summary>Där det sprutar spån, stiger ånga eller surrar flugor, och när: "alltid", "arbete", "eld" eller "bord". Ångan ur en kanna hör till varan.</summary>
    public (string Kind, Vector2 At, string When, int Bit, Ware? Ware)[] Sources { get; private init; } = Array.Empty<(string, Vector2, string, int, Ware?)>();

    /// <summary>Husets väggar och tak i bilden, det största huset först. Tomt för det som inte är ett hus, som brunnen.</summary>
    public HouseShape[] Shapes { get; private init; } = Array.Empty<HouseShape>();

    /// <summary>Det på tomten som kastar skugga utöver husens väggar och tak: sakerna på gården, och det som sticker upp ur husen.</summary>
    public ShadowBody[] Bodies { get; private init; } = Array.Empty<ShadowBody>();

    /// <summary>Det som hänger i luften och kastar skugga: dansbanans snören och lyktor.</summary>
    public ShadowString[] Hanging { get; private init; } = Array.Empty<ShadowString>();

    /// <summary>Är väggarna av sten? Då syns stenens färg och inte virkets bakom det som ställs dit sist.</summary>
    public bool StoneWalls { get; private init; }

    /// <summary>Arket med delarna.</summary>
    public Texture2D PartSheet => Picture("_delar");

    /// <summary>Tidkartan: när varje bildpunkt blir klar under bygget (art/kit/liv.py).</summary>
    public Texture2D? Timemap => _hasFrame ? Picture("_tid") : null;

    /// <summary>Det färdiga huset och sakerna på tomten i ett ark (Look), utan de delar som rör sig.</summary>
    public Texture2D Done => Picture("");

    /// <summary>Marken på tomten: nött jord, gyttja och gräs. Halva upplösningen, för den är mjuk.</summary>
    public Texture2D? Ground => Look.Ground.Size == Vector2.Zero ? null : Picture("_mark");

    /// <summary>Arket med stommen (FrameLook), medan huset byggs.</summary>
    public Texture2D? Frame => _hasFrame ? Picture("_stomme") : null;

    /// <summary>Kvarnens vingar och axeln de snurrar kring.</summary>
    public (Texture2D Vanes, OnBit Hub)? Mill => _isMill ? (Picture("_vingar"), _hub) : null;

    private IEnumerable<string> Pictures()
    {
        yield return "";
        if (Look.Ground.Size != Vector2.Zero) yield return "_mark";
        if (_hasFrame) yield return "_stomme";
        if (_hasFrame) yield return "_tid";
        if (Parts.Length > 0) yield return "_delar";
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
            if (p is not "_stomme" and not "_tid") HousePictures.Ask(FileOf(p));
    }

    /// <summary>Är allt som Prepare bad om läst?</summary>
    public bool Ready => !Pictures().Any(p => HousePictures.IsReading(FileOf(p)));

    private Texture2D Picture(string part) => HousePictures.Get(FileOf(part));

    // ---- Hela huset i en bild ----

    /// <summary>Bilderna som ett helt hus sätts ihop av, hämtade på huvudtråden.</summary>
    public sealed record Pieces(HouseArt Art, Image Sheet, Image? Ground, Image? Parts, Image? Vanes) : IDisposable
    {
        /// <summary>
        /// Bilderna är stora avdrag av filerna och släpps på en gång, inte när skräpsamlaren hinner. Utan fönster är de inga
        /// avdrag: låtsasritaren lämnar ut sin egen bild, och den får vara kvar.
        /// </summary>
        public void Dispose()
        {
            foreach (var image in new[] { Sheet, Ground, Parts, Vanes })
                if (image?.GetReferenceCount() == 1) image.Dispose();
        }
    }

    /// <summary>Huset som filen hör till, eller null när det inte är ett hus.</summary>
    private static HouseArt? Of(string path)
    {
        string name = path.GetFile().GetBaseName();
        int split = name.LastIndexOf('_');
        return split < 0 || !path.StartsWith("res://art/buildings/") ? null : Find(name[..split], name[(split + 1)..], 0);
    }

    private IEnumerable<string> Shown() => Pictures().Where(p => p is not "_stomme" and not "_tid").Select(FileOf);

    /// <summary>Börjar läsa det som Collect behöver. path är husets ark.</summary>
    public static void AskToLook(string path)
    {
        foreach (string file in Of(path)?.Shown() ?? new[] { path }) HousePictures.AskToLook(file);
    }

    /// <summary>Bilderna till ett helt hus, för ikoner och annat som visar det stilla. Null när det inte är ett hus, eller när det inte går att läsa (HousePictures.Look).</summary>
    public static Pieces? Collect(string path)
    {
        if (Of(path) is not { } art || HousePictures.Look(path) is not { } sheet) return null;
        Image? Part(string part) => art.Pictures().Contains(part) ? HousePictures.Look(art.FileOf(part)) : null;
        return new Pieces(art, sheet, Part("_mark"), Part("_delar"), Part("_vingar"));
    }

    /// <summary>Sätter ihop huset som det ser ut på plan mark. Rör bara sina egna bilder, så det går att göra på vilken tråd som helst.</summary>
    public static Image Compose(Pieces from)
    {
        var look = from.Art.Look;
        var whole = Image.CreateEmpty((int)look.Size.X * 2, (int)look.Size.Y * 2, false, Image.Format.Rgba8);
        Vector2I Spot(Vector2 at) => (Vector2I)((at + new Vector2(0, look.Size.Y)) * 2).Round();
        if (from.Ground is { } ground)
        {
            Plain(ground);
            ground.Resize((int)look.Ground.Size.X * 2, (int)look.Ground.Size.Y * 2, Image.Interpolation.Bilinear);
            whole.BlendRect(ground, new Rect2I(Vector2I.Zero, ground.GetSize()), Spot(look.Ground.Position));
        }
        Plain(from.Sheet);
        if (from.Parts is not null) Plain(from.Parts);
        // Bit för bit, och på varje bit det som rör sig där och sedan det som ligger framför det (art/kit/framfor.py)
        for (int i = 0; i < look.Bits.Length; i++)
        {
            if (look.Bits[i].Ware is not { } own || from.Art.OnPicture(own)) Put(from.Sheet, look.Bits[i]);
            foreach (var piece in look.Bits[i].Goods)
                if (from.Art.OnPicture(piece.Ware!)) Put(from.Sheet, piece);
            if (from.Parts is null) continue;
            foreach (var p in from.Art.Parts)
            {
                if (p.Bit != i || p.Ware is { } part && !from.Art.OnPicture(part)) continue;
                whole.BlendRect(from.Parts, new Rect2I((Vector2I)p.Region.Position, (Vector2I)p.Region.Size), Spot(p.Place.Position));
                if (p.Cover is { } cover) Put(from.Parts, cover);
            }
        }
        if (from.Vanes is { } vanes && from.Art._isMill)
        {
            Plain(vanes);
            whole.BlendRect(vanes, new Rect2I(Vector2I.Zero, vanes.GetSize()), Spot(from.Art._hub.At) - vanes.GetSize() / 2);
        }
        return whole;

        void Put(Image sheet, HouseBit b)
        {
            if (!b.IsGround) whole.BlendRect(sheet, new Rect2I((Vector2I)(b.Sheet.Position * 2), (Vector2I)(b.Sheet.Size * 2)), Spot(b.At));
        }

        static void Plain(Image image)
        {
            if (image.IsCompressed()) image.Decompress();
            image.ClearMipmaps();
            image.Convert(Image.Format.Rgba8);
        }
    }

    private static readonly Dictionary<string, HouseArt?> Cache = new();
    private static JsonDocument? _measures, _placeMeasures;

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
        return InLook(name, Looks[Mathf.PosMod(number, LooksOf(name))], tiles);
    }

    /// <summary>Så många utseenden har huset: ett, två eller tre. plain är huset och lägret.</summary>
    internal static int LooksOf(string plain) => !Exists(plain + "_b") ? 1 : !Exists(plain + "_c") ? 2 : 3;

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

    /// <summary>En av platserna som Algot och Holger slåss om (art/platser, id:t i data/platser.json). Den är byggd av samma bitar som ett hus.</summary>
    public static HouseArt? OfPlace(string id)
    {
        if (Cache.TryGetValue("plats " + id, out var known)) return known;
        _placeMeasures ??= Measures($"res://art/{PlacesFolder}/platser.json");
        return Cache["plats " + id] = Load(id, id, 3, PlacesFolder, _placeMeasures);
    }

    private static JsonDocument Measures(string file) => JsonDocument.Parse(FileAccess.FileExists(file) ? FileAccess.GetFileAsString(file) : "{}");

    private static string PathOf(string name, string folder = Houses) => $"res://art/{folder}/{name}.png";
    private static bool Exists(string name, string folder = Houses) => ResourceLoader.Exists(PathOf(name, folder));

    private static HouseArt? Load(string name, string plain, int tiles) => Load(name, plain, tiles, Houses, _measures ??= Measures("res://art/buildings/husmatt.json"));

    private static HouseArt? Load(string name, string plain, int tiles, string folder, JsonDocument measures)
    {
        if (!Exists(name, folder)) return null;
        float foot = UsualFoot(tiles);
        var smoke = Array.Empty<OnBit>();
        Rect2? pen = null;
        Vector2? work = null, hook = null;
        OnBit? hub = null, ownHook = null;
        var panes = Array.Empty<(Rect2, int)>();
        var parts = Array.Empty<PartSpec>();
        var sources = Array.Empty<(string, Vector2, string, int, Ware?)>();
        var shapes = Array.Empty<HouseShape>();
        var bodies = Array.Empty<ShadowBody>();
        var hanging = Array.Empty<ShadowString>();
        bool stone = false;
        HouseLook? look = null, frame = null;
        if (measures.RootElement.TryGetProperty(plain + "_stomme", out var s)) frame = HouseLook.Read(s);
        if (measures.RootElement.TryGetProperty(name, out var m))
        {
            look = HouseLook.Read(m);
            foot = m.TryGetProperty("fot", out var f) ? f.GetSingle() : UsualFoot(look is null ? tiles : Mathf.RoundToInt(look.Size.X / WorldView.Tile));
            if (m.TryGetProperty("rok", out var r)) smoke = r.EnumerateArray().Select(Bit).ToArray();
            if (m.TryGetProperty("hage", out var p)) pen = Area(p);
            if (m.TryGetProperty("arbete", out var w)) work = Spot(w);
            if (m.TryGetProperty("krok", out var h)) (hook, ownHook) = (Spot(h), h.GetArrayLength() > 2 ? Bit(h) : null);
            if (m.TryGetProperty("rutor", out var u)) panes = u.EnumerateArray().Select(e => (Area(e), e[4].GetInt32())).ToArray();
            if (m.TryGetProperty("nav", out var n)) hub = Bit(n);
            if (m.TryGetProperty("delar", out var d) && Exists(name + "_delar", folder)) parts = d.EnumerateArray().Select(p => PartSpec.Read(p, look)).ToArray();
            if (m.TryGetProperty("kallor", out var k)) sources = k.EnumerateArray().Select(e => (e[0].GetString()!, new Vector2(e[1].GetSingle(), -e[2].GetSingle()), e[3].GetString()!, e[4].GetInt32(), e.GetArrayLength() > 5 ? Ware.Of(e[5]) : null)).ToArray();
            if (m.TryGetProperty("bygge", out var b)) shapes = b.EnumerateArray().Select(HouseShape.Read).OrderByDescending(s => s.Right.X - s.Left.X).ToArray();
            if (m.TryGetProperty("kast", out var c)) (bodies, hanging) = (c.EnumerateArray().Where(b => b.GetArrayLength() != 8).Select(ShadowBody.Read).ToArray(), c.EnumerateArray().Where(b => b.GetArrayLength() == 8).Select(ShadowString.Read).ToArray());
            stone = m.TryGetProperty("vagg", out var v) && v.GetString() == "sten";
        }
        if (look is null) return null;
        return new HouseArt(folder, name, plain, frame is not null && Exists(plain + "_stomme") && Exists(name + "_tid"), hub, look)
        {
            FrameLook = frame, Foot = foot, Wares = look.Bits.SelectMany(b => b.Goods.Prepend(b)).Select(b => b.Ware).Concat(parts.Select(p => p.Ware)).OfType<Ware>().Distinct().ToArray(), Smoke = smoke, Pen = pen, Work = work, Hook = hook, OwnHook = ownHook, Panes = panes, Parts = parts, Sources = sources, Shapes = shapes, Bodies = bodies, Hanging = hanging, StoneWalls = stone,
        };
    }

    private static OnBit Bit(JsonElement e) => new(Spot(e), e[2].GetInt32());

    internal static Vector2 Spot(JsonElement e) => new(e[0].GetSingle(), -e[1].GetSingle());

    /// <summary>[x0, y0, x1, y1] med y uppåt blir en rektangel med y nedåt.</summary>
    private static Rect2 Area(JsonElement e) =>
        new(e[0].GetSingle(), -e[3].GetSingle(), e[2].GetSingle() - e[0].GetSingle(), e[3].GetSingle() - e[1].GetSingle());
}

/// <summary>
/// En skiva med ett djup bakåt som kastar skugga, mätt av art/kit/kast.py: fyra hörn på marken, framifrån från vänster till höger,
/// vart och ett under skivans underkant (Low) och under dess överkant (High), och hur högt över dem kanterna är.
/// </summary>
public readonly record struct ShadowBody(int Bit, Vector2 LowLeft, Vector2 LowRight, Vector2 HighLeft, Vector2 HighRight, Vector2 Back, float Low, float High)
{
    internal static ShadowBody Read(JsonElement e)
    {
        float V(int i) => e[i].GetSingle();
        if (e.GetArrayLength() == 6)
        {
            // Ett staket som går bakåt: så tjockt att det syns också när solen lyser längs det
            Vector2 a = new(V(1) - 2, -V(2)), b = new(V(3) - 2, -V(4));
            return new ShadowBody(e[0].GetInt32(), a, b, a, b, new Vector2(4, 0), 0, V(5));
        }
        float y = -V(3);
        return new ShadowBody(e[0].GetInt32(), new Vector2(V(1), y), new Vector2(V(2), y), new Vector2(V(5), y), new Vector2(V(6), y), new Vector2(0, -V(8)), V(4), V(7));
    }
}

/// <summary>
/// Det som hänger i luften och kastar skugga (Sheet.kast_lina i art/kit/sheet.py): en lina mellan två punkter på marken och hur högt
/// över dem den är, eller en rund lykta när de är samma punkt. Width är hur tjockt det är.
/// </summary>
public readonly record struct ShadowString(int Bit, Vector2 From, float FromUp, Vector2 To, float ToUp, float Width)
{
    internal static ShadowString Read(JsonElement e)
    {
        float V(int i) => e[i].GetSingle();
        return new ShadowString(e[0].GetInt32(), new Vector2(V(1), -V(2)), V(3), new Vector2(V(4), -V(5)), V(6), V(7));
    }
}

/// <summary>
/// Ett hus i bilden, mätt av art/kit/liv.py: framväggens fot och takfot (vänster och höger), takfallet som syns
/// (takfoten från vänster till höger och sedan nocken från höger till vänster), mitten av nocken, som hänger lite, skorstenen och fönstren. Back är vägen från framväggen
/// till bakväggen, på marken. Lift är hur högt över marken framväggens fot är: boden på sina stenar, kvarnen på sin bock.
/// </summary>
public sealed record HouseShape(Vector2 Left, Vector2 Right, Vector2 EaveLeft, Vector2 EaveRight, Vector2[] Roof, Vector2 Ridge, Vector2? Chimney, Rect2[] Windows, string Form, Vector2 Back, int Bit, float Lift)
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
            e.TryGetProperty("skorsten", out var c) ? HouseArt.Spot(c) : null, windows, e.GetProperty("form").GetString()!, HouseArt.Spot(e.GetProperty("bak")) - At("fot", 1), e.GetProperty("bit").GetInt32(), e.TryGetProperty("upp", out var up) ? up.GetSingle() : 0);
    }
}
