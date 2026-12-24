using Godot;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Sidan som vänds mellan menyn, kartbordet och gården. Det som syntes nyss är en bild som viks undan åt vänster, och det
/// nya ligger under. Tar en halv sekund, och musen gäller hela tiden det nya.
/// </summary>
public partial class PageTurn : CanvasLayer
{
    private const double Seconds = 0.5;
    private const int Strips = 24;

    private readonly ImageTexture _page;
    private readonly Control _sheet = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
    private double _time;
    private int _frames;

    private PageTurn(Image page)
    {
        _page = ImageTexture.CreateFromImage(page);
        (Layer, Name) = (60, "Blad");
    }

    /// <summary>Tar bilden av det som syns nu. Null utan fönster.</summary>
    public static PageTurn? Of(Viewport viewport) =>
        DisplayServer.GetName() != "headless" && viewport.GetTexture()?.GetImage() is { } image && !image.IsEmpty() ? new PageTurn(image) : null;

    public override void _Ready()
    {
        _sheet.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _sheet.Draw += Draw;
        AddChild(_sheet);
    }

    public override void _Process(double delta)
    {
        // Det nya ska hinna ritas en gång innan sidan lyfter, annars hackar det i början.
        if (++_frames < 3) return;
        _time += Mathf.Min(delta, 0.04);
        if (_time >= Seconds) QueueFree();
        _sheet.QueueRedraw();
    }

    private void Draw()
    {
        var size = _sheet.Size;
        float t = (float)Mathf.SmoothStep(0, 1, _time / Seconds), angle = t * Mathf.Pi / 2;
        float lift = Mathf.Sin(angle) * size.Y * 0.09f;
        // Bladet är lite böjt: ytterkanten kommer efter.
        float X(float u) => size.X * u * Mathf.Cos(angle * (1.15f - 0.15f * u));
        float edge = X(1);
        for (int i = 0; i < 6 && t > 0; i++)
        {
            float wide = size.X * 0.012f * (i + 1);
            _sheet.DrawRect(new Rect2(edge, 0, wide * (1 - t * 0.6f), size.Y), new Color(0, 0, 0, 0.05f));
        }
        for (int i = 0; i < Strips; i++)
        {
            float a = i / (float)Strips, b = (i + 1) / (float)Strips;
            float light = 1 - Mathf.Sin(angle) * (0.18f + 0.3f * a);
            var color = new Color(light, light, light);
            _sheet.DrawPolygon(new[] { new Vector2(X(a), -lift * a), new Vector2(X(b), -lift * b), new Vector2(X(b), size.Y + lift * b), new Vector2(X(a), size.Y + lift * a) },
                new[] { color, color, color, color }, new[] { new Vector2(a, 0), new Vector2(b, 0), new Vector2(b, 1), new Vector2(a, 1) }, _page);
        }
    }
}
