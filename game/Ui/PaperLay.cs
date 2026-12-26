using Godot;
using Hallonkriget.Game.Audio;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Ett papper som läggs på bordet: det kommer in lite snett ovanifrån och lägger sig till rätta på en femtedels sekund, med skuggan under
/// sig. Bara bilden rör sig. Pappret självt har sin riktiga plats från början, så ett snabbt klick träffar det som ligger där när det
/// har landat.
/// </summary>
public partial class PaperLay : Node
{
    private const double Seconds = 0.20;

    /// <summary>Så mycket större är det högst upp, och så långt bort faller skuggan då.</summary>
    private const float Near = 0.045f;
    private static readonly Vector2 Falls = new(16, 26);

    private readonly Vector2 _from;
    private readonly float _turned;
    private double _time;
    private bool _sounded;
    private Rid _shadow;

    private PaperLay(Vector2 from, float turned, double wait) => (_from, _turned, _time, Name) = (from, turned, -wait, "Laggs");

    /// <summary>from är varifrån det kommer, från platsen där det ska ligga, turned hur snett det är från början, och wait sekunder innan det syns.</summary>
    public static void On(Control paper, Vector2 from, float turned, double wait = 0)
    {
        if (PageTurn.Wanted && DisplayServer.GetName() != "headless") paper.AddChild(new PaperLay(from, turned, wait), false, InternalMode.Back);
    }

    public override void _EnterTree()
    {
        _shadow = RenderingServer.CanvasItemCreate();
        RenderingServer.CanvasItemSetParent(_shadow, GetParent<Control>().GetCanvasItem());
        RenderingServer.CanvasItemSetDrawBehindParent(_shadow, true);
        // Motorn ställer tillbaka bilden varje gång pappret får en ny storlek. Därför flyttas den sist av allt, strax innan bildrutan ritas.
        RenderingServer.FramePreDraw += Show;
    }

    public override void _ExitTree()
    {
        RenderingServer.FramePreDraw -= Show;
        RenderingServer.FreeRid(_shadow);
    }

    public override void _Process(double delta)
    {
        _time += Mathf.Min(delta, 0.04);
        if (_time > 0 && !_sounded)
        {
            _sounded = true;
            GameAudio.Instance?.Play("papper");
        }
        if (_time < Seconds) return;
        Place(GetParent<Control>(), 0);
        QueueFree();
        SetProcess(false);
    }

    private void Show()
    {
        if (_time >= Seconds) return;
        float left = 1 - Mathf.Clamp((float)(_time / Seconds), 0, 1);
        Place(GetParent<Control>(), left * left * left);
    }

    /// <summary>high är hur högt över bordet det är, 1 till 0. Vid 0 är allt som om inget hade hänt.</summary>
    private void Place(Control paper, float high)
    {
        var item = paper.GetCanvasItem();
        var rest = paper.GetTransform();
        if (paper.GetViewport().GuiSnapControlsToPixels) rest.Origin = (rest.Origin + new Vector2(0.5f, 0.5f)).Floor();
        var middle = rest * (paper.Size / 2);
        var lifted = new Transform2D(_turned * high, Vector2.One * (1 + Near * high), 0, middle + _from * high) * new Transform2D(0, -middle) * rest;
        RenderingServer.CanvasItemSetTransform(item, high > 0 ? lifted : rest);
        RenderingServer.CanvasItemSetModulate(item, paper.Modulate with { A = paper.Modulate.A * (_time < 0 ? 0 : Mathf.Clamp((float)(_time / Seconds) * 4, 0, 1)) });
        RenderingServer.CanvasItemClear(_shadow);
        for (int i = 0; i < 4 && high > 0.01f; i++)
            RenderingServer.CanvasItemAddRect(_shadow, new Rect2(Falls * high, paper.Size).Grow(3 - 5 * i), new Color(0, 0, 0, 0.055f));
    }
}
