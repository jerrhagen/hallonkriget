using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// Regnet framför gården: ett lager glesa streck över kartan, under pappret och gränssnittet. Ringarna i vattnet och den
/// blöta marken målar markens skuggare själv. När det är uppehåll ritas ingenting.
/// </summary>
public partial class Rain : CanvasLayer
{
    private readonly ColorRect _drops = new() { Name = "Droppar", MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
    private readonly ShaderMaterial _material = new() { Shader = Pictures.Shader("regn") };
    private double _time;
    private Vector2 _middle, _shift;

    public Rain()
    {
        (Name, Layer) = ("Regn", 3);
        _drops.Material = _material;
        _drops.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_drops);
    }

    /// <summary>seconds är spelets tid: regnet stannar när spelet är pausat, som allt annat.</summary>
    public void Advance(float seconds, Vector2 screen, Vector2 middle, float zoom)
    {
        float rain = Daylight.Rain;
        _drops.Visible = rain > 0.01f;
        if (!_drops.Visible) return;
        _time = (_time + seconds) % 600;
        _material.SetShaderParameter("regn", rain);
        _material.SetShaderParameter("tid", (float)_time);
        _material.SetShaderParameter("matt", screen);
        // Så mycket vinden för med sig dropparna åt sidan. Byarna räknas inte: hela skuren vrider sig med vinden, långsamt.
        float lean = 0.05f + 0.24f * Wind.Strength;
        lean *= Wind.Heading.X;
        // Dropparna följer kartan när den flyttas, men rusar inte när man zoomar eller hoppar till en annan gård.
        var moved = (middle - _middle) * zoom;
        _middle = middle;
        if (moved.Length() < 300) _shift = (_shift + moved + new Vector2(-lean * moved.Y, 0)).PosMod(20000);
        _material.SetShaderParameter("plats", _shift);
        _material.SetShaderParameter("lutar", lean);
    }
}
