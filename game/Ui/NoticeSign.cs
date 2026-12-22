using Godot;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Beskedet om förbindelsen i en match mot andra, som "Väntar på Kalle, 22 s". Det syns så länge det gäller,
/// mitt på kartan, eftersom spelet för det mesta står still under tiden.
/// </summary>
public partial class NoticeSign : PanelContainer
{
    private const float TextWidth = 380;

    private readonly Hud _hud;
    private readonly Label _text = Style.Heading("");

    public NoticeSign(Hud hud)
    {
        _hud = hud;
        Visible = false;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Ready()
    {
        AddThemeStyleboxOverride("panel", Style.Nine("pratbubbla"));
        _text.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _text.CustomMinimumSize = new Vector2(TextWidth, 0);
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 10);
        AddChild(row.With(new IconView(Icons.Symbol("varning"), 32), _text));
        AnchorLeft = AnchorRight = 0.5f;
        AnchorTop = AnchorBottom = 0.3f;
        GrowHorizontal = GrowDirection.Both;
        GrowVertical = GrowDirection.Both;
        OffsetLeft = OffsetRight = Hud.PanelWidth / 2;
    }

    public void Refresh()
    {
        string? notice = _hud.Match.Notice;
        Visible = notice is not null;
        if (notice is null || _text.Text == notice) return;
        _text.Text = notice;
        Size = Vector2.Zero;
        OffsetLeft = OffsetRight = Hud.PanelWidth / 2;
        OffsetTop = OffsetBottom = 0;
    }
}
