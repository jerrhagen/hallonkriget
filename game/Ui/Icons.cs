using System.Collections.Generic;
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

    private static Image? Source(string path)
    {
        if (Sources.TryGetValue(path, out var known)) return known;
        var image = ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path).GetImage() : null;
        if (image is not null)
        {
            if (image.IsCompressed()) image.Decompress();
            image.ClearMipmaps();
            image.Convert(Image.Format.Rgba8);
            HouseArt.AddParts(path, image);
            // Husen har luft ovanför taket. Varorna och symbolerna behåller sin ruta, så att de är lika stora.
            if (path.Contains("/buildings/") && image.GetUsedRect() is { Size: { X: > 0, Y: > 0 } } used) image = image.GetRegion(used);
        }
        return Sources[path] = image;
    }

    /// <summary>Bilden så stor att den får plats i en ruta med sidan pixels, i skärmpunkter.</summary>
    private static Texture2D? At(string path, int pixels)
    {
        if (Scaled.TryGetValue((path, pixels), out var known)) return known;
        Texture2D? texture = null;
        if (Source(path) is { } source)
        {
            float scale = pixels / (float)Mathf.Max(source.GetWidth(), source.GetHeight());
            var copy = (Image)source.Duplicate();
            copy.Resize(Mathf.Max(1, Mathf.RoundToInt(source.GetWidth() * scale)), Mathf.Max(1, Mathf.RoundToInt(source.GetHeight() * scale)),
                Image.Interpolation.Lanczos);
            texture = ImageTexture.CreateFromImage(copy);
        }
        return Scaled[(path, pixels)] = texture;
    }

    /// <summary>Hur många skärmpunkter en enhet i gränssnittet är: 1 i 1280×720, 1,5 i 1920×1080.</summary>
    public static float PixelScale(CanvasItem item) => Mathf.Max(0.1f, item.GetViewport().GetFinalTransform().X.X);

    /// <summary>Glöm de omräknade bilderna, när fönstret har bytt storlek.</summary>
    public static void Forget() => Scaled.Clear();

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

    /// <summary>Folket i allmänhet: pysslingarna på Torpet, en dräng på Storgården.</summary>
    public static Control Folk(Faction faction, float size) => faction == Faction.Torpet ? new IconView(Symbol("folk"), size) : new DollIcon("s_barare", size);

    private static string Figure(UnitDef unit, Faction faction) =>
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

    public override void _Draw() => Icons.Draw(this, _path, new Rect2(Vector2.Zero, Size), _alpha);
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
