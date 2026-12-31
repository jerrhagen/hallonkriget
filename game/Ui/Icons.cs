using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Data;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Ikonerna: varor, symboler och husen själva förminskade. Varje bild räknas om till exakt det antal
/// skärmpunkter den visas i och läggs på hela punkter, så att den är skarp i alla fönsterstorlekar.
/// </summary>
public static class Icons
{
    private static readonly Dictionary<string, Image?> Sources = new();
    private static readonly Dictionary<(string Path, int Pixels), Texture2D?> Scaled = new();

    public static string Good(GameData data, int good) => $"res://art/goods/{data.Goods[good].Id}.png";

    public static string Symbol(string name) => $"res://art/ui/{name}.png";

    /// <summary>Husets egen bild i lägrets färger, eller null så länge den inte är ritad.</summary>
    public static string? House(BuildingDef def, Faction faction)
    {
        string path = $"res://art/buildings/{def.Id}_{(faction == Faction.Torpet ? "torpet" : "storgarden")}.png";
        return ResourceLoader.Exists(path) ? path : null;
    }

    /// <summary>
    /// Bilden i full storlek. Varornas och symbolernas sparas, men husens är flera megabyte var och läses igen den gång
    /// de ska visas i en ny storlek.
    /// </summary>
    private static Image? Source(string path)
    {
        if (Sources.TryGetValue(path, out var known)) return known;
        if (!ResourceLoader.Exists(path)) return Sources[path] = null;
        var source = Read(path) is { } read ? Full(read) : null;
        return IsHouse(path) ? source : Sources[path] = source;
    }

    private static bool IsHouse(string path) => path.Contains("/buildings/");

    /// <summary>Det som måste hämtas på huvudtråden: bilden, eller bilderna som ett hus sätts ihop av. Null: se HousePictures.Look.</summary>
    private static (string Path, Image? Image, HouseArt.Pieces? House)? Read(string path)
    {
        if (IsHouse(path) && HouseArt.Collect(path) is { } pieces) return (path, null, pieces);
        var image = IsHouse(path) ? HousePictures.Look(path) : Pictures.Get(path).GetImage();
        return image is null ? null : (path, image, null);
    }

    private static Image Full((string Path, Image? Image, HouseArt.Pieces? House) from)
    {
        if (from.House is { } house)
        {
            // Husen har luft ovanför taket. Varorna och symbolerna behåller sin ruta, så att de är lika stora.
            using (house)
            using (var whole = HouseArt.Compose(house))
                return whole.GetRegion(whole.GetUsedRect() is { Size: { X: > 0, Y: > 0 } } used ? used : new Rect2I(Vector2I.Zero, whole.GetSize()));
        }
        var image = from.Image!;
        if (image.IsCompressed()) image.Decompress();
        image.ClearMipmaps();
        image.Convert(Image.Format.Rgba8);
        return image;
    }

    /// <summary>Börjar läsa husens bilder i bakgrunden, för Prepare.</summary>
    public static void Begin(IEnumerable<string> houses)
    {
        foreach (string path in houses)
            if (!Prepared.Contains(path)) HouseArt.AskToLook(path);
    }

    private static readonly HashSet<string> Prepared = new();

    /// <summary>
    /// Räknar om många ikoner på en gång, på alla kärnor. Byggfliken har trettio hus, och ett i taget tog de över en halv
    /// sekund av den första bildrutan.
    /// </summary>
    public static void Prepare(CanvasItem on, IReadOnlyCollection<string> houses, float size)
    {
        int pixels = Mathf.RoundToInt(size * PixelScale(on));
        var read = new List<(string Path, Image? Image, HouseArt.Pieces? House)>();
        foreach (string path in houses)
            if (!Scaled.ContainsKey((path, pixels)) && ResourceLoader.Exists(path) && Read(path) is { } picture) read.Add(picture);
        var done = new Image[read.Count];
        Parallel.For(0, done.Length, i => done[i] = Resized(Full(read[i]), pixels));
        for (int i = 0; i < done.Length; i++)
        {
            Scaled[(read[i].Path, pixels)] = ImageTexture.CreateFromImage(done[i]);
            done[i].Dispose();
            Prepared.Add(read[i].Path);
        }
    }

    private static Image Resized(Image image, int pixels)
    {
        float scale = pixels / (float)Mathf.Max(image.GetWidth(), image.GetHeight());
        image.Resize(Mathf.Max(1, Mathf.RoundToInt(image.GetWidth() * scale)), Mathf.Max(1, Mathf.RoundToInt(image.GetHeight() * scale)),
            Image.Interpolation.Lanczos);
        return image;
    }

    /// <summary>Bilden så stor att den får plats i en ruta med sidan pixels, i skärmpunkter.</summary>
    public static Texture2D? At(string path, int pixels)
    {
        if (Scaled.TryGetValue((path, pixels), out var known)) return known;
        Texture2D? texture = null;
        if (Source(path) is { } source)
            texture = ImageTexture.CreateFromImage(Resized(IsHouse(path) ? source : (Image)source.Duplicate(), pixels));
        return Scaled[(path, pixels)] = texture;
    }

    /// <summary>Hur många skärmpunkter en enhet i gränssnittet är: 1 i 1280×720, 1,5 i 1920×1080.</summary>
    public static float PixelScale(CanvasItem item) => Mathf.Max(0.1f, item.GetViewport().GetFinalTransform().X.X);

    /// <summary>Glöm de omräknade bilderna, när fönstret har bytt storlek.</summary>
    public static void Forget()
    {
        Scaled.Clear();
        Prepared.Clear();
    }

    /// <summary>Ritar bilden mitt i rutan. Anropas från kontrollens _Draw.</summary>
    public static void Draw(Control on, string path, Rect2 box, float alpha = 1)
    {
        float scale = PixelScale(on);
        if (At(path, Mathf.RoundToInt(Mathf.Min(box.Size.X, box.Size.Y) * scale)) is not { } texture) return;
        var size = texture.GetSize() / scale;
        var origin = on.GetGlobalTransformWithCanvas().Origin;
        var corner = (((origin + box.Position + (box.Size - size) / 2) * scale).Round()) / scale - origin;
        on.DrawTextureRect(texture, new Rect2(corner, size), false, new Color(1, 1, 1, alpha));
    }

    /// <summary>En lapp lite på sned: skylten vid en grupps flagga, och ikonen i listan när det är bråttom.</summary>
    public static void Note(CanvasItem on, Rect2 box, Color edge, float thick)
    {
        float side = box.Size.X;
        var paper = new[] { box.Position + new Vector2(0, side * 0.05f), new Vector2(box.End.X, box.Position.Y), box.End - new Vector2(side * 0.04f, 0), new Vector2(box.Position.X + side * 0.03f, box.End.Y - side * 0.03f), Vector2.Zero };
        paper[4] = paper[0];
        on.DrawColoredPolygon(paper[..4], Style.PaperLight);
        on.DrawPolyline(paper, edge, thick, true);
    }

    // ---- Figurer ----

    /// <summary>Klippdockan för ett yrke i lägret. Alla yrken har inte en figur i båda lägren.</summary>
    public static string Figure(ProfessionDef profession, Faction faction) => Existing(Prefix(faction) + profession.Id, faction);

    /// <summary>
    /// En enhet som ikon: figuren, eller varans bild för katapulten och traktorn, som är breda och låga.
    /// </summary>
    public static Control Unit(GameData data, UnitDef unit, Faction faction, float size)
    {
        foreach (var a in unit.Gear)
            if (unit.GroupMax == 1 && unit.Id.StartsWith(data.Goods[a.Good].Id)) return new IconView(Good(data, a.Good), size);
        return new DollIcon(Figure(unit, faction), size, front: UnitArt.ShowsFront(unit, faction));
    }

    /// <summary>En symbol med folk på, som finns i båda lägren: "folk" och "utbilda".</summary>
    public static string Symbol(string name, Faction faction) => Symbol(name + (faction == Faction.Torpet ? "_torpet" : "_storgarden"));

    public static string Figure(UnitDef unit, Faction faction) =>
        UnitArt.FigureOf(unit, faction);

    private static string Prefix(Faction faction) => faction == Faction.Torpet ? "t_" : "s_";

    private static string Existing(string figure, Faction faction) => DollLibrary.Has(figure) ? figure : Prefix(faction) + "barare";
}

/// <summary>En ikon för sig, utan knapp.</summary>
public partial class IconView : Control
{
    private string _path;
    private float _alpha = 1;

    public IconView(string path, float size)
    {
        _path = path;
        CustomMinimumSize = new Vector2(size, size);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public string Path
    {
        get => _path;
        set
        {
            if (_path == value) return;
            _path = value;
            QueueRedraw();
        }
    }

    public float Alpha
    {
        get => _alpha;
        set
        {
            if (Mathf.IsEqualApprox(_alpha, value)) return;
            _alpha = value;
            QueueRedraw();
        }
    }

    /// <summary>Ligger ikonen på en lapp med röd kant, som skylten på kartan när det är bråttom?</summary>
    public bool Urgent
    {
        get => _urgent;
        set
        {
            if (_urgent == value) return;
            _urgent = value;
            QueueRedraw();
        }
    }

    private bool _urgent;

    public override void _Draw()
    {
        var box = new Rect2(Vector2.Zero, Size);
        if (_urgent) Icons.Note(this, box.Grow(2), Style.Red, 1.8f);
        Icons.Draw(this, _path, _urgent ? box.Grow(-1.5f) : box, _alpha);
    }
}

/// <summary>
/// En klippdocka som ikon: yrken och enheter. Står still. Folk visas från midjan och upp, för det är
/// hatten och verktyget som skiljer dem åt; djur och maskiner visas hela.
/// </summary>
public partial class DollIcon : Control
{
    private readonly string _figure;
    private readonly float _size;
    private Klippdocka? _doll;
    private readonly bool _whole, _front;
    private bool _bust, _broad;

    /// <summary>whole visar folk från topp till tå, för stora bilder. front visar dem framifrån.</summary>
    public DollIcon(string figure, float size, bool whole = false, bool front = false)
    {
        _whole = whole;
        _front = front;
        _figure = figure;
        _size = size;
        CustomMinimumSize = new Vector2(size, size);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        MouseFilter = MouseFilterEnum.Ignore;
        ClipContents = true;
    }

    public override void _Ready()
    {
        _doll = new Klippdocka(_figure) { Plain = true };
        // Folk har axlar att bära på och skelettets skugga är smal; allt annat är ett djur eller en maskin.
        _bust = !_whole && (_figure.StartsWith("t_") || _figure.StartsWith("s_"));
        float height = _doll.Figure.Height, wide = _doll.Figure.ShadowWidth * 1.3f;
        // Räfsan och pannan är bredare än den som bär dem.
        _broad = _bust && (_front || _doll.Figure.Hold == "bar");
        float scale = _bust ? _size / (height * (_broad ? 0.9f : 0.8f)) : _size / Mathf.Max(height * 1.22f, wide);
        _doll.Scale = new Vector2(scale, scale);
        if (_front) _doll.Face(new Vector2(0, 1));
        AddChild(_doll);
        Place();
        Resized += Place;
    }

    private void Place()
    {
        if (_doll is null) return;
        float feet = _bust ? _doll.Figure.Height * 1.12f * _doll.Scale.Y - _size / 2 : _size * 0.46f;
        // De står lite till höger, så att det de bär får plats till vänster.
        float aside = _broad ? _size * (_front ? 0.1f : 0.2f) : 0;
        _doll.Position = new Vector2(Size.X / 2 + aside, Size.Y / 2 + feet);
    }
}

/// <summary>Ansiktet på en figur, framifrån och beskuret vid axlarna: gubben på långt håll (GroupTokens).</summary>
public sealed partial class FaceIcon : Control
{
    private readonly string _figure;
    private readonly float _size;

    public FaceIcon(string figure, float size)
    {
        (_figure, _size) = (figure, size);
        CustomMinimumSize = Vector2.One * size;
        MouseFilter = MouseFilterEnum.Ignore;
        ClipContents = true;
    }

    public override void _Ready()
    {
        var doll = new Klippdocka(_figure) { Plain = true };
        // Huvudet är den översta tredjedelen av figuren, och mössan sticker upp lite till.
        doll.Scale = Vector2.One * (_size / (doll.Figure.Height * 0.44f));
        doll.Face(new Vector2(0, 1));
        doll.Position = new Vector2(_size / 2, _size + doll.Figure.Height * doll.Scale.Y * 0.62f);
        AddChild(doll);
    }
}

/// <summary>Sixtens eller Majors porträtt utan sin träram, runt som tecknet det ligger på. En fiendes har åtta hörn.</summary>
public sealed partial class PetIcon : Control
{
    /// <summary>Så stor del av bildens bredd är huvudet, och så långt ovanför bildens mitt sitter det.</summary>
    private const float Head = 0.66f, Above = 0.055f;

    private readonly string _path;
    private readonly int _corners;

    public PetIcon(string path, float size, bool foe)
    {
        (_path, _corners) = (path, foe ? 8 : 28);
        CustomMinimumSize = Vector2.One * size;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Draw()
    {
        float radius = Size.X / 2;
        if (Icons.At(_path, Mathf.RoundToInt(Size.X / Head * Icons.PixelScale(this))) is not { } picture) return;
        var points = new Vector2[_corners];
        var on = new Vector2[_corners];
        for (int i = 0; i < _corners; i++)
        {
            var way = Vector2.FromAngle((i + 0.5f) * Mathf.Tau / _corners) / (_corners == 8 ? Mathf.Cos(Mathf.Pi / 8) : 1);
            points[i] = Size / 2 + way * radius;
            on[i] = new Vector2(0.5f, 0.5f - Above) + way * Head / 2;
        }
        DrawColoredPolygon(points, Colors.White, on, picture);
    }
}
