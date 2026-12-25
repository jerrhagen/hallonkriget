using Godot;
using Hallonkriget.Game.Audio;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Sidan som vänds: mellan menyn, kartbordet och gården, och i bilderboken. Det som syntes nyss är en bild som viks undan, åt
/// vänster framåt och åt höger tillbaka, och det nya ligger under. Det nya är på plats och tar emot klick och tangenter från första
/// bildrutan, så den som har bråttom behöver aldrig vänta: ett nytt blad ersätter det som är på väg.
/// </summary>
public partial class PageTurn : CanvasLayer
{
    private const double Seconds = 0.40;
    private const int Strips = 24;

    private static PageTurn? _running;

    private readonly ImageTexture _page;
    private readonly Control _sheet = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
    private readonly bool _back;
    private double _time;
    private int _frames;

    private PageTurn(Image page, bool back)
    {
        (_page, _back) = (ImageTexture.CreateFromImage(page), back);
        (Layer, Name) = (60, "Blad");
    }

    /// <summary>Ska det röra sig? Inte på en skärmbild eller i ett prov: där ska det nya synas direkt. --overgangar visar dem ändå, för en film.</summary>
    public static bool Wanted => !Regi.Active || Regi.Turns;

    /// <summary>Vänder bort det som syns nu. Anropas innan det nya läggs dit. Gör ingenting utan fönster.</summary>
    public static void Away(Node from, bool back = false)
    {
        if (!Wanted || DisplayServer.GetName() == "headless" || from.GetViewport().GetTexture()?.GetImage() is not { } image || image.IsEmpty()) return;
        if (_running is not null && IsInstanceValid(_running)) _running.QueueFree();
        (from.GetTree().CurrentScene ?? from).AddChild(_running = new PageTurn(image, back));
        GameAudio.Instance?.Play("blad");
    }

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

    public override void _ExitTree()
    {
        if (_running == this) _running = null;
    }

    private void Draw()
    {
        var size = _sheet.Size;
        float t = (float)Mathf.SmoothStep(0, 1, _time / Seconds), angle = t * Mathf.Pi / 2;
        float lift = Mathf.Sin(angle) * size.Y * 0.09f;
        // Bakåt är samma rörelse i spegeln, med ryggen till höger.
        if (_back) _sheet.DrawSetTransform(new Vector2(size.X, 0), 0, new Vector2(-1, 1));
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
            float a = i / (float)Strips, b = (i + 1) / (float)Strips, from = _back ? 1 - a : a, to = _back ? 1 - b : b;
            float light = 1 - Mathf.Sin(angle) * (0.18f + 0.3f * a);
            var color = new Color(light, light, light);
            _sheet.DrawPolygon(new[] { new Vector2(X(a), -lift * a), new Vector2(X(b), -lift * b), new Vector2(X(b), size.Y + lift * b), new Vector2(X(a), size.Y + lift * a) },
                new[] { color, color, color, color }, new[] { new Vector2(from, 0), new Vector2(to, 0), new Vector2(to, 1), new Vector2(from, 1) }, _page);
        }
    }
}
