using System;
using System.Collections.Generic;
using Godot;
using Hallonkriget.Game.Ui;

namespace Hallonkriget.Game.View;

/// <summary>
/// Världen i färre punkter än skärmen har (inställningen Kartans upplösning), för den vars grafikkrets inte hinner fylla alla. Marken, husen,
/// folket och vädret ritas på en mindre yta som förstoras, och gränssnittet ritas skarpt ovanpå. Med Full gör klassen ingenting: ingen yta
/// skapas, och ingen nod får veta att den finns.
///
/// Trädet, kameran och musen är desamma i alla steg. Ingen nod flyttas: ytan är ett extra öga som ritar samma duk (CanvasItem.GetCanvas) i en
/// annan storlek. Därför stämmer GetCanvasTransform, GetViewportRect och allt som räknar mellan skärmen och marken utan att veta något.
///
/// Vad som ritas var avgör synlighetslagren. Världens barn ligger i OnSurface, som skärmen inte tittar på. Det som ska vara skarpt
/// (MapOverlay, MapMarks: siffror, skyltar, ringar och ramar) ligger i OnScreen, som ytan inte tittar på. Barnen till dem har kvar Godots
/// vanliga lager, och dem ser båda, men den som inte ritar föräldern kommer aldrig dit.
/// </summary>
public sealed partial class WorldSurface : SubViewport
{
    /// <summary>Synlighetslagren. Ett är det alla ligger i från början.</summary>
    private const uint OnSurface = 2, OnScreen = 4;

    private readonly CanvasItem _world;
    private readonly List<CanvasLayer> _layers = new();
    private readonly LightMap? _light;
    private Viewport _screen = null!;

    /// <summary>Den färdiga bilden, förstorad under allt annat på skärmen.</summary>
    private readonly CanvasLayer _picture = new() { Name = "Ytans bild", Layer = -1 };
    private readonly TextureRect _enlarged;

    /// <summary>
    /// Pappret som ligger över kartan. Förstoringen lägger på det i samma drag, så att skärmen inte fylls en gång till: lagret ligger kvar och
    /// säger om pappret är på (F12), men dess bild är gömd så länge ytan finns.
    /// </summary>
    private CanvasLayer? _paper;
    private bool? _papered;

    /// <summary>Så stor del av skärmens punkter, åt vart håll, som världen ritas i just nu. 1 är alla.</summary>
    public static float Share => Settings.WorldPoints == 67 ? 2 / 3f : Settings.WorldPoints / 100f;

    /// <summary>Ytan som finns just nu och dess punkter, för mätaren. Tomma med Full.</summary>
    public static Rid Open { get; private set; }
    public static Vector2I Points { get; private set; }

    private WorldSurface(CanvasItem world, LightMap? light, IEnumerable<CanvasLayer?> layers)
    {
        (_world, _light, Name) = (world, light, "Yta");
        foreach (var layer in layers) if (layer is not null) _layers.Add(layer);
        (Disable3D, HandleInputLocally, GuiDisableInput) = (true, false, true);
        RenderTargetUpdateMode = UpdateMode.Always;
        RenderTargetClearMode = ClearMode.Always;
        _enlarged = new TextureRect
        {
            Material = new ShaderMaterial { Shader = Pictures.Shader("yta") },
            Texture = GetTexture(), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale,
            TextureFilter = CanvasItem.TextureFilterEnum.Linear, MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        ((ShaderMaterial)_enlarged.Material).SetShaderParameter("paper_texture", Pictures.Get("res://art/ui/papper.png"));
        _enlarged.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _picture.AddChild(_enlarged);
    }

    /// <summary>
    /// Ger världen den yta inställningen säger, eller tar bort den hon har. world är noden vars barn är världen, light dess ljuskarta och
    /// layers det som ligger mot skärmen men hör till världen, som regnet, och paper pappret över den. Svarar ytan, eller null med Full.
    /// </summary>
    public static WorldSurface? Fit(WorldSurface? now, CanvasItem world, LightMap? light, CanvasLayer? paper, params CanvasLayer?[] layers)
    {
        if (Share < 1)
        {
            if (now is not null)
            {
                now.Lay(paper);
                return now;
            }
            now = new WorldSurface(world, light, layers);
            world.AddChild(now);
            world.AddChild(now._picture);
            now.Lay(paper);
            return now;
        }
        if (now is null) return null;
        // Skärmen ritar världen själv igen.
        now._screen.CanvasCullMask |= OnSurface;
        world.VisibilityLayer = 1;
        foreach (var child in world.GetChildren()) if (child is CanvasItem item) item.VisibilityLayer = 1;
        now.Lay(null);
        world.RemoveChild(now._picture);
        world.RemoveChild(now);
        now._picture.QueueFree();
        now.QueueFree();
        return null;
    }

    public override void _EnterTree()
    {
        _screen = _world.GetViewport();
        CanvasItemDefaultTextureFilter = _screen.CanvasItemDefaultTextureFilter;
        CanvasItemDefaultTextureRepeat = _screen.CanvasItemDefaultTextureRepeat;
        // Skärmen slutar titta på världen, och ytan tittar inte på det skarpa.
        _screen.CanvasCullMask &= ~OnSurface;
        See();
        Open = GetViewportRid();
        _world.VisibilityLayer = 1 | OnSurface | OnScreen;
        foreach (var child in _world.GetChildren()) Place(child);
        _world.ChildEnteredTree += Place;
        RenderingServer.ViewportAttachCanvas(GetViewportRid(), _world.GetCanvas());
        // Ljuskartan ska vara färdig när marken frågar den: motorn ritar en yta före den som är dess förälder.
        if (_light is not null) RenderingServer.ViewportSetParentViewport(_light.GetViewportRid(), GetViewportRid());
        foreach (var layer in _layers) layer.CustomViewport = this;
        RenderingServer.FramePreDraw += Follow;
        Measure();
    }

    public override void _ExitTree()
    {
        if (Open == GetViewportRid()) (Open, Points) = (default, default);
        RenderingServer.FramePreDraw -= Follow;
        _world.ChildEnteredTree -= Place;
        // Den som ligger kvar får inte peka på en yta som är borta.
        foreach (var layer in _layers) if (IsInstanceValid(layer)) layer.CustomViewport = _screen;
        if (_light is not null && IsInstanceValid(_light)) RenderingServer.ViewportSetParentViewport(_light.GetViewportRid(), _screen.GetViewportRid());
    }

    private void Lay(CanvasLayer? paper)
    {
        if (paper == _paper) return;
        Show(_paper, true);
        Show(_paper = paper, false);

        static void Show(CanvasLayer? paper, bool shown)
        {
            if (paper is not null && IsInstanceValid(paper)) foreach (var child in paper.GetChildren()) if (child is CanvasItem item) item.Visible = shown;
        }
    }

    private static void Place(Node child)
    {
        if (child is CanvasItem item) item.VisibilityLayer = item is IStaysSharp ? OnScreen : OnSurface;
    }

    public override void _Process(double delta)
    {
        Measure();
        See();
        bool papered = _paper is { Visible: true } && !WeightTrials.Is(WeightTrials.Trial.NoPaper);
        if (papered == _papered) return;
        _papered = papered;
        ((ShaderMaterial)_enlarged.Material).SetShaderParameter("strength", papered ? 0.9f : 0);
        ((ShaderMaterial)_enlarged.Material).SetShaderParameter("pigment_noise", papered ? 0.05f : 0);
        ((ShaderMaterial)_enlarged.Material).SetShaderParameter("vignette", papered ? 0.22f : 0);
    }

    /// <summary>Ytan ser det skärmen skulle ha sett, också när ett prov på en platta tar bort något ur bilden (WeightTrials).</summary>
    private void See() => CanvasCullMask = (_screen.CanvasCullMask | OnSurface) & ~OnScreen;

    /// <summary>Ytan följer fönstret och inställningen.</summary>
    private void Measure()
    {
        var points = _screen.GetVisibleRect().Size * _screen.GetFinalTransform().X.X * Share;
        var size = new Vector2I(Math.Max(2, Mathf.RoundToInt(points.X)), Math.Max(2, Mathf.RoundToInt(points.Y)));
        if (Size != size) Size = size;
        if (Open == GetViewportRid()) Points = size;
    }

    /// <summary>Strax innan bilden ritas, när kameran står där den ska: ytan ser precis det skärmen skulle ha sett.</summary>
    private void Follow()
    {
        if (!IsInsideTree()) return;
        var scale = (Vector2)Size / _screen.GetVisibleRect().Size;
        GlobalCanvasTransform = new Transform2D(0, scale, 0, Vector2.Zero);
        RenderingServer.ViewportSetCanvasTransform(GetViewportRid(), _world.GetCanvas(), _world.GetCanvasTransform());
    }
}

/// <summary>Ett barn till världen som ritas i skärmens alla punkter i varje steg: det spelaren läser.</summary>
public interface IStaysSharp;
