using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// Marken målad i en mindre bild än skärmen, som sedan förstoras: för en surfplatta vars grafikkrets inte hinner med mark.gdshader i
/// varje punkt. Husen, folket och gränssnittet är lika skarpa som annars. Det är samma nät, samma skuggare och samma ljus, så allt
/// som händer på marken syns i den. Finns bara på en platta, aldrig på en dator.
///
/// Bilden ställs in efter kameran strax före ritningen, som ljuskartan (LightMap), så att den aldrig släpar.
/// </summary>
public sealed partial class GroundCopy : SubViewport
{
    private readonly MeshInstance2D _shown;
    private readonly float _share;

    /// <summary>Det som visar bilden på skärmen.</summary>
    public ShaderMaterial Shown { get; } = new() { Shader = Pictures.Shader("mark_kopia") };

    /// <summary>shown är marken som den ligger i världen, painted det den målas med, och share hur stor del av skärmens punkter åt varje håll, av dem kartan har.</summary>
    public GroundCopy(MeshInstance2D shown, Material painted, float share)
    {
        (_shown, _share) = (shown, share);
        Name = "Markbild";
        (TransparentBg, Disable3D, HandleInputLocally, GuiDisableInput) = (true, true, false, true);
        RenderTargetUpdateMode = UpdateMode.Always;
        AddChild(new MeshInstance2D { Name = "Malning", Mesh = shown.Mesh, Material = painted });
    }

    public override void _EnterTree()
    {
        Fit();
        Shown.SetShaderParameter("bild", GetTexture());
        RenderingServer.FramePreDraw += Prepare;
    }

    public override void _ExitTree()
    {
        RenderingServer.FramePreDraw -= Prepare;
        if (LightMap.Open.IsValid) RenderingServer.ViewportSetParentViewport(LightMap.Open, Above);
    }

    /// <summary>Den som visar marken: kartans egen yta, eller skärmen.</summary>
    private Rid Above => WorldSurface.Open.IsValid ? WorldSurface.Open : ((SceneTree)Engine.GetMainLoop()).Root.GetViewportRid();

    public override void _Process(double delta) => Fit();

    private void Fit()
    {
        var size = (Vector2I)((Vector2)_shown.GetWindow().Size * _share * WorldSurface.Share).Ceil();
        if (Size != size) Size = size;
    }

    private void Prepare()
    {
        if (!IsInsideTree() || !_shown.IsInsideTree()) return;
        // Motorn ritar en yta före sin förälder: först ljuskartan, sedan den här bilden, sedan den som visar den.
        RenderingServer.ViewportSetParentViewport(GetViewportRid(), Above);
        if (LightMap.Open.IsValid) RenderingServer.ViewportSetParentViewport(LightMap.Open, GetViewportRid());
        // Från marken i världen till bildens punkter. Kartan vrids aldrig, så en skala och ett hörn räcker.
        float points = _shown.GetViewport().GetFinalTransform().X.X * _share * WorldSurface.Share;
        var place = _shown.GetGlobalTransformWithCanvas();
        var (scale, corner) = (new Vector2(place.X.X, place.Y.Y) * points, place.Origin * points);
        RenderingServer.ViewportSetCanvasTransform(GetViewportRid(), FindWorld2D().Canvas, new Transform2D(new Vector2(scale.X, 0), new Vector2(0, scale.Y), corner));
        Vector2 size = Size;
        Shown.SetShaderParameter("lage", new Vector4(scale.X / size.X, scale.Y / size.Y, corner.X / size.X, corner.Y / size.Y));
    }
}
