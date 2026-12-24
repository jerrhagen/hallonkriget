using Godot;
using Hallonkriget.Sim.Data;

namespace Hallonkriget.Game.Ui;

/// <summary>Ett byte i Lanthandeln, som det står på en prislista: "2 ved → 1 kaffe".</summary>
public partial class TradeButton : Button
{
    public const float Height = 40;
    private const float IconSize = 28;

    private readonly GameData _data;
    private readonly Recipe _trade;
    private bool _circled;

    public TradeButton(GameData data, Recipe trade, float width)
    {
        (_data, _trade) = (data, trade);
        CustomMinimumSize = new Vector2(width, Height);
        ThemeTypeVariation = Style.BigButton;
        FocusMode = FocusModeEnum.None;
    }

    /// <summary>Inringad med rödpenna: det är det här rådgivaren talar om.</summary>
    public bool Circled
    {
        set
        {
            if (_circled != value) QueueRedraw();
            _circled = value;
        }
    }

    public void SetChosen(bool chosen)
    {
        ToggleMode = chosen;
        SetPressedNoSignal(chosen);
    }

    public override void _Draw()
    {
        var font = GetThemeDefaultFont();
        string pay = _trade.In[0].Count.ToString(), get = _trade.Out[0].Count.ToString();
        float Wide(string s) => font.GetStringSize(s, HorizontalAlignment.Left, -1, Style.TextSize).X;
        const float arrow = RecipeRow.Arrow.Length;
        // Knappen är lite högre upp än sin ruta: nederkanten är träets tjocklek.
        float x = (Size.X - Wide(pay) - Wide(get) - 2 * IconSize - arrow - 4) / 2, middle = Size.Y / 2 - 2;
        void Text(string s)
        {
            DrawString(font, new Vector2(x, middle + Style.TextSize * 0.32f), s, HorizontalAlignment.Left, -1, Style.TextSize, Style.Ink);
            x += Wide(s) + 2;
        }
        void Good(int good)
        {
            Icons.Draw(this, Icons.Good(_data, good), new Rect2(x, middle - IconSize / 2, IconSize, IconSize));
            x += IconSize;
        }
        Text(pay);
        Good(_trade.In[0].Good);
        RecipeRow.Arrow.Paint(this, new Vector2(x, middle));
        x += arrow;
        Text(get);
        Good(_trade.Out[0].Good);
        if (_circled) DrawPolyline(Style.PencilRing(Size / 2, Size / 2 - Vector2.One * 2, square: true), new Color(Style.Pencil, 0.9f), 2.6f, true);
    }
}
