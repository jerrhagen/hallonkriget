using Godot;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Data;

namespace Hallonkriget.Game.Ui;

/// <summary>Ett recept på en rad: det som går åt, en pil, det som blir och hur lång tid det tar.</summary>
public partial class RecipeRow : HBoxContainer
{
    private const float IconSize = 26;

    private readonly GameData _data;
    private readonly bool _timed;
    private Recipe? _shown;

    /// <summary>timed skriver tiden längst till höger.</summary>
    public RecipeRow(GameData data, bool timed = false)
    {
        (_data, _timed) = (data, timed);
        CustomMinimumSize = new Vector2(0, IconSize);
        AddThemeConstantOverride("separation", 6);
    }

    public RecipeRow Set(Recipe recipe)
    {
        if (_shown == recipe) return this;
        _shown = recipe;
        this.Clear();
        foreach (var a in recipe.In) AddChild(Amount(a));
        if (recipe.In.Length > 0) AddChild(new Arrow());
        foreach (var a in recipe.Out) AddChild(Amount(a));
        if (_timed) this.With(new Control { MouseFilter = MouseFilterEnum.Ignore }.Fill(), Style.Small(Time(recipe.Ticks)));
        return this;
    }

    /// <summary>Pilen mellan det som går åt och det som blir, ritad med pennan.</summary>
    public sealed partial class Arrow : Control
    {
        public const float Length = 22;

        public Arrow()
        {
            CustomMinimumSize = new Vector2(Length, 12);
            SizeFlagsVertical = SizeFlags.ShrinkCenter;
            MouseFilter = MouseFilterEnum.Ignore;
        }

        public override void _Draw() => Paint(this, new Vector2(0, Size.Y / 2));

        /// <summary>from är pilens vänstra ände, med luften på båda sidor inräknad i Length.</summary>
        public static void Paint(Control on, Vector2 from)
        {
            var tip = from + new Vector2(Length - 5, 0);
            on.DrawPolyline(new[] { from + new Vector2(4, 0), tip }, Style.Faded, 1.8f, true);
            on.DrawPolyline(new[] { tip + new Vector2(-5, -4), tip, tip + new Vector2(-5, 4) }, Style.Faded, 1.8f, true);
        }
    }

    private IconCount Amount(GoodAmount a) => new(Icons.Good(_data, a.Good), IconSize, a.Count > 1 ? a.Count.ToString() : "");

    /// <summary>"40 s", "2 min" eller "1 min 30 s".</summary>
    /// <summary>Hela minuter, uppåt, och sekunder den sista: "2 min", "40 s".</summary>
    public static string Short(int ticks) =>
        Time(ticks <= 60 * GameState.TicksPerSecond ? ticks : (ticks + 60 * GameState.TicksPerSecond - 1) / (60 * GameState.TicksPerSecond) * 60 * GameState.TicksPerSecond);

    public static string Time(int ticks)
    {
        int seconds = ticks / GameState.TicksPerSecond;
        return seconds < 60 ? $"{seconds} s" : seconds % 60 == 0 ? $"{seconds / 60} min" : $"{seconds / 60} min {seconds % 60} s";
    }
}
