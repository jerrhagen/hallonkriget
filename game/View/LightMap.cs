using System;
using Godot;
using Hallonkriget.Game.Ui;

namespace Hallonkriget.Game.View;

/// <summary>
/// Ljuskartan: en liten bild av marken uppifrån, omritad i varje bildruta, som säger vad som faller på den. Rött är
/// slagskuggor (Shadows), grönt lampornas sken (HouseLight), blått molnens skuggor och alfa morgonens dis (ljuskarta.gdshader).
///
/// Den är platt, i rutor på marken, fast marken har kullar: mark.gdshader frågar den efter läget på marken, och så faller
/// skuggorna över backarna av sig själva. Marken målar dem sedan som allt annat i målningen, med kant och brus. Två
/// skuggor på varandra blir en, och inte dubbelt så mörk.
///
/// Bilden täcker det som syns och lite till. Dess hörn ligger alltid på en hel ruta och en bildpunkt är alltid samma
/// del av en ruta tills någon zoomar långt, så att skuggornas kanter ligger stilla när kameran åker.
/// </summary>
public sealed partial class LightMap : SubViewport
{
    /// <summary>Bildpunkter per ruta. Hela tal, så att en ruta alltid hamnar lika i bilden. De två första är för en hel karta (Overview).</summary>
    private static readonly int[] Densities = { 3, 4, 6, 8, 11, 16, 23, 32, 45, 64, 90, 128, 181 };

    private readonly MeshInstance2D _sky = new() { Name = "Himmel", Mesh = new ArrayMesh() };
    private readonly Func<Rect2> _seen;
    private readonly ShaderMaterial _clouds;
    private Rect2 _shown;

    /// <summary>Det som kastar skugga och lyser, i världens mått på den platta marken.</summary>
    public Node2D Ground { get; } = new() { Name = "Mark" };

    /// <summary>Strax innan bilden ritas, när alla har flyttat sig färdigt. area är det som ryms, på marken.</summary>
    public event Action<Rect2>? Drawing;

    /// <summary>seen svarar vad som syns av marken, i världens mått (Lay.Reach).</summary>
    public LightMap(Func<Rect2> seen)
    {
        _seen = seen;
        Name = "Ljuskarta";
        (TransparentBg, Disable3D, HandleInputLocally, GuiDisableInput) = (true, true, false, true);
        RenderTargetUpdateMode = UpdateMode.Always;
        RenderTargetClearMode = ClearMode.Always;
        CanvasItemDefaultTextureFilter = DefaultCanvasItemTextureFilter.Linear;
        Size = new Vector2I(896, 576);
        var material = new ShaderMaterial { Shader = Pictures.Shader("ljuskarta") };
        material.SetShaderParameter("brus", Daylight.FixedCloud is { } cloud ? Flat(cloud) : Pictures.Get("res://art/terrain/mark_brus.png"));
        _sky.Material = _clouds = material;
        AddChild(_sky);
        AddChild(Ground);
    }

    /// <summary>Kartan står still och inget faller på marken: ett prov på en platta (WeightTrials).</summary>
    private void Rest(bool rest)
    {
        if (rest == _resting) return;
        _resting = rest;
        RenderTargetUpdateMode = rest ? UpdateMode.Disabled : UpdateMode.Always;
        if (rest) Clear();
        else RenderingServer.GlobalShaderParameterSet("kast", GetTexture());
    }
    private bool _resting;

    /// <summary>Den som finns just nu, för mätaren. Tom i menyn.</summary>
    public static Rid Open { get; private set; }

    public override void _EnterTree()
    {
        RenderingServer.FramePreDraw += Prepare;
        RenderingServer.GlobalShaderParameterSet("kast", GetTexture());
        Open = GetViewportRid();
        WeightTrials.Follow(this, () => Rest(WeightTrials.Is(WeightTrials.Trial.NoLight)));
    }

    public override void _ExitTree()
    {
        if (Open == GetViewportRid()) Open = default;
        RenderingServer.FramePreDraw -= Prepare;
        Clear();
    }

    /// <summary>Ett brus som är lika överallt, så att molnen täcker allt eller inget.</summary>
    private static ImageTexture Flat(float level)
    {
        var image = Image.CreateEmpty(1, 1, false, Image.Format.Rgba8);
        image.Fill(new Color(level, level, level));
        return ImageTexture.CreateFromImage(image);
    }

    private static ImageTexture? _nothing;

    /// <summary>Ingen ljuskarta: ingenting faller på marken. Så är det i menyns bild.</summary>
    public static void Clear()
    {
        _nothing ??= ImageTexture.CreateFromImage(Image.CreateEmpty(1, 1, false, Image.Format.Rgba8));
        RenderingServer.GlobalShaderParameterSet("kast", _nothing);
    }

    public override void _Process(double delta)
    {
        // Molnen går med vinden. Skuggaren varvar bilden efter 64 och 23 rutor.
        _clouds.SetShaderParameter("drev", Wind.Drifted);
        // Knappt halva upplösningen marken ritas i räcker: marken gör själv kanten skarp.
        var window = GetParent().GetViewport().GetVisibleRect().Size * GetParent().GetViewport().GetFinalTransform().X.X * WorldSurface.Share;
        var size = new Vector2I(Mathf.Clamp(Mathf.RoundToInt(window.X * 0.7f / 64) * 64, 640, 1408), Mathf.Clamp(Mathf.RoundToInt(window.Y * 0.8f / 64) * 64, 448, 1088));
        if (Size != size) Size = size;
    }

    private void Prepare()
    {
        if (!IsInsideTree() || _resting) return;
        const float tile = WorldView.Tile;
        var seen = _seen();
        var from = (seen.Position / tile).Floor() - Vector2.One;
        var need = (seen.End / tile).Ceil() + Vector2.One - from;
        int density = Densities[0];
        foreach (int d in Densities)
            if (need.X * d <= Size.X && need.Y * d <= Size.Y) density = d;
        var area = new Rect2(from, (Vector2)Size / density);
        if (area != _shown)
        {
            _shown = area;
            var canvas = new Transform2D(new Vector2(density / tile, 0), new Vector2(0, density / tile), -area.Position * density);
            RenderingServer.ViewportSetCanvasTransform(GetViewportRid(), GetWorld2DCanvas(), canvas);
            RenderingServer.GlobalShaderParameterSet("kastkarta", new Vector4(area.Position.X, area.Position.Y, 1 / area.Size.X, 1 / area.Size.Y));
            Cover((ArrayMesh)_sky.Mesh, area);
        }
        Drawing?.Invoke(new Rect2(area.Position * tile, area.Size * tile));
    }

    private Rid GetWorld2DCanvas() => World2D is { } own ? own.Canvas : FindWorld2D().Canvas;

    private static void Cover(ArrayMesh mesh, Rect2 tiles)
    {
        var uvs = new[] { tiles.Position, new Vector2(tiles.End.X, tiles.Position.Y), tiles.End, new Vector2(tiles.Position.X, tiles.End.Y) };
        Reshape(mesh, Array.ConvertAll(uvs, p => p * WorldView.Tile), uvs, new[] { 0, 1, 2, 0, 2, 3 });
    }

    /// <summary>
    /// Ger nätet ett nytt innehåll. Kartan ställs i ordning strax före ritningen, när noderna redan är ritade: får noden ett
    /// nytt nät här pekar den på det gamla en bildruta till, och då kan skräpsamlaren redan ha tagit det.
    /// </summary>
    internal static void Reshape(ArrayMesh mesh, Vector2[] corners, Vector2[] uvs, int[] indices)
    {
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = corners;
        arrays[(int)Mesh.ArrayType.TexUV] = uvs;
        arrays[(int)Mesh.ArrayType.Index] = indices;
        mesh.ClearSurfaces();
        if (corners.Length > 0) mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
    }
}

/// <summary>
/// Många likadana fyrkanter på ljuskartan i ett enda ritanrop: läge, färg och ett eget tal för var och en. Vad talen betyder
/// säger skuggaren.
/// </summary>
public sealed partial class Stamps : Node2D
{
    private const int Floats = 16;

    private readonly MultiMesh _many;
    private float[] _data = new float[64 * Floats];
    private int _count;
    private static readonly Rect2 Everywhere = new(-1e6f, -1e6f, 2e6f, 2e6f);

    /// <summary>Fyrkantens hörn är foot plus size gånger 0 till 1. Skuggaren kan lägga ut den hur den vill.</summary>
    public Stamps(ShaderMaterial material, Texture2D? texture = null)
    {
        var uvs = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
        var mesh = new ArrayMesh();
        LightMap.Reshape(mesh, Array.ConvertAll(uvs, p => p - Vector2.One * 0.5f), uvs, new[] { 0, 1, 2, 0, 2, 3 });
        _many = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform2D, UseColors = true, UseCustomData = true, Mesh = mesh, InstanceCount = 64, VisibleInstanceCount = 0 };
        _many.CustomAabb = new Aabb(new Vector3(-1e6f, -1e6f, -1), new Vector3(2e6f, 2e6f, 2));
        var node = new MultiMeshInstance2D { Multimesh = _many, Material = material, Texture = texture };
        // Skuggaren flyttar hörnen, så motorn vet inte vad fyrkanterna täcker.
        RenderingServer.CanvasItemSetCustomRect(node.GetCanvasItem(), true, Everywhere);
        AddChild(node);
    }

    public int Count => _count;

    public void Begin() => _count = 0;

    public void Add(Vector2 at, Vector2 scale, Color color, Color own = default)
    {
        int i = Reserve(1);
        Write(_data, i, at, scale, color, own);
    }

    /// <summary>En fyrkant som vrids och dras ut dit at säger, efter att skuggaren har lagt ut den.</summary>
    public void Add(Transform2D at, Color color, Color own = default)
    {
        int i = Reserve(1);
        Write(_data, i, at.Origin, Vector2.One, color, own);
        (_data[i], _data[i + 1], _data[i + 4], _data[i + 5]) = (at.X.X, at.Y.X, at.X.Y, at.Y.Y);
    }

    /// <summary>Lägger till färdiga tal, som de skrivs av Write.</summary>
    public void Add(float[] ready, int count)
    {
        int i = Reserve(count);
        Array.Copy(ready, 0, _data, i, count * Floats);
    }

    public static int SizeOf(int count) => count * Floats;

    public static void Write(float[] to, int i, Vector2 at, Vector2 scale, Color color, Color own)
    {
        (to[i], to[i + 1], to[i + 2], to[i + 3]) = (scale.X, 0, 0, at.X);
        (to[i + 4], to[i + 5], to[i + 6], to[i + 7]) = (0, scale.Y, 0, at.Y);
        (to[i + 8], to[i + 9], to[i + 10], to[i + 11]) = (color.R, color.G, color.B, color.A);
        (to[i + 12], to[i + 13], to[i + 14], to[i + 15]) = (own.R, own.G, own.B, own.A);
    }

    private int Reserve(int more)
    {
        int at = _count * Floats;
        _count += more;
        if (_count * Floats > _data.Length) Array.Resize(ref _data, Math.Max(_data.Length * 2, _count * Floats));
        return at;
    }

    public void End()
    {
        if (_many.InstanceCount * Floats != _data.Length) _many.InstanceCount = _data.Length / Floats;
        _many.VisibleInstanceCount = _count;
        if (_count > 0) _many.Buffer = _data;
    }
}
