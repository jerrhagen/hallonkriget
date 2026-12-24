using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using Hallonkriget.Game.Net;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Advice;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Sixten (eller Major) i nedre högra hörnet, med pratbubblan. Rådgivaren i sim/Advice bestämmer
/// vad som sägs och när; här ritas det. Ett råd står kvar tills det är följt eller har sagts för andra gången, annat
/// försvinner efter en stund. Det som rådet gäller är inringat ändå. Ett klick på porträttet viker undan bubblan eller tar
/// fram den igen. Pratet slås av i inställningarna.
/// </summary>
public partial class AdvisorCorner : CanvasLayer
{
    /// <summary>Hur länge bubblan syns, i sekunder.</summary>
    private const double BubbleSeconds = 14;

    private const float PortraitSize = 120, BubbleWidth = 280;

    private IMatch? _match;
    private Advisor? _advisor;
    private Remark? _last;
    private double _shown;
    private bool _hushed;
    private bool _asked; // spelaren har klickat för att höra rådet igen
    private string? _hushedText;
    private Control _root = null!;
    private PanelContainer _bubble = null!;
    private TextureRect _tail = null!;
    private Label _text = null!;
    private IconView _warning = null!;
    private Portrait _portrait = null!;

    /// <summary>Varje replik, för den som spelar genom Regi.cs.</summary>
    public event System.Action<string>? Spoken;

    /// <summary>Gränssnittets ruta med förklaringar. Sätts innan noden hamnar i trädet.</summary>
    public Card? Card { get; set; }

    /// <summary>Ligger menyn över spelet? Då tiger bubblan, som annars hamnar ovanpå menyns sidor.</summary>
    public System.Func<bool>? Covered { get; set; }

    /// <summary>Ligger Gårdsboken uppe? Den tar hela kartans plats, så då går porträttet undan också.</summary>
    public System.Func<bool>? Away { get; set; }

    /// <summary>Syns en strid på skärmen? Då viker råden och pratet undan, så att det går att se vem som slår vem.</summary>
    public System.Func<bool>? Busy { get; set; }

    /// <summary>Husen på skärmen som det han säger handlar om. Bubblan lägger sig inte över dem.</summary>
    public System.Func<IEnumerable<Rect2>>? Pointed { get; set; }

    /// <summary>Det han tar upp av skärmen just nu: porträttet, och bubblan när den syns.</summary>
    public IEnumerable<Rect2> Taken => _bubble.Visible ? new[] { _portrait.GetRect(), _bubble.GetRect() } : new[] { _portrait.GetRect() };

    /// <summary>Rådet som väntar på att bli följt, eller null.</summary>
    public Lesson? Advice => _advisor is { Chatter: true } a ? a.Current : null;

    /// <summary>Varningen som nyss sades och fortfarande gäller, eller null.</summary>
    public WarningKind? Warning => _last?.Warning is { } kind && _match!.State.TickCount - _last.Tick < 60 * GameState.TicksPerSecond && _advisor!.Active.Contains(kind) ? kind : null;

    /// <summary>Ett klick på porträttet väljer också honom på kartan.</summary>
    public System.Action? Picked { get; set; }

    /// <summary>Är han vald? Då har porträttet samma kritring som han har på kartan.</summary>
    public System.Func<bool>? IsPicked { get; set; }

    /// <summary>Kopplar rådgivaren till matchen. Kan göras innan noden är i trädet.</summary>
    public void Attach(IMatch match)
    {
        if (_match is not null) _match.Ticked -= OnTick;
        _match = match;
        _voice = null;
        _advisor = (match as LocalMatch)?.Advisor ?? AdvisorFor(match.State, match.LocalPlayer);
        if (match is LocalMatch local) local.Advisor = _advisor;
        // Rådet som väntade när spelet sparades står kvar i bubblan.
        _last = Advice is { } waiting ? new Remark(match.State.TickCount, waiting.Text, null) : null;
        _hushed = false;
        match.Ticked += OnTick;
        if (IsInsideTree()) Refresh();
    }

    private NarratorLines? _voice;

    private static NarratorLines VoiceOf(IMatch match) => NarratorLines.Parse(GameFiles.ReadText("radgivare.json"), match.State.Players[match.LocalPlayer].Faction == Faction.Torpet ? "sixten" : "major");

    /// <summary>Sixten eller Major, med råden för uppdraget eller för en vanlig match.</summary>
    public static Advisor AdvisorFor(GameState state, byte player)
    {
        var faction = state.Players[player].Faction;
        string file = File.ReadAllText(Path.Combine(GameFiles.DataDir, "radgivare.json"));
        var lessons = state.Mission is { } mission ? Lesson.Parse(file, mission.Mission.Id, state.Data) : Lesson.ParseMatch(file, faction, state.Data, state.Start, state.HasThicketVictory);
        return new Advisor(AdvisorLines.Parse(file, faction), player) { Chatter = Settings.Chatter, Lessons = lessons, Firsts = new FirstTimes(file, faction, player) };
    }

    private void OnTick()
    {
        // Den som är ute och tittar på har inget att göra åt saken.
        if (_match!.State.Players[_match.LocalPlayer].Defeated) return;
        var said = _advisor!.Update(_match!.State);
        // En varning går före, men hur striden gick går före prat och råd.
        if (said?.Warning is null && _advisor.Chatter && _match.Memory.JustEnded.LastOrDefault(BattleReport.IsWorthTelling) is { } battle)
        {
            said = new Remark(_match.State.TickCount, BattleReport.Explain(_voice ??= VoiceOf(_match), _match.State, battle, _match.LocalPlayer), null);
            _advisor.Interrupt(_match.State.TickCount);
        }
        if (said is not { } remark) return;
        // Ett råd som spelaren har vikt undan kommer inte tillbaka av sig självt. Ett nytt gör det, och varningarna.
        if (_hushed && remark.Warning is null && remark.Text == _hushedText) return;
        _last = remark;
        _shown = 0;
        _hushed = _asked = false;
        Spoken?.Invoke($"{Catalog.ShortClock(_match.State.ClockAt(remark.Tick))} {_advisor.Name}{(remark.Warning is { } kind ? $" ({kind})" : "")}: {remark.Text}");
        if (IsInsideTree()) Refresh();
    }

    public override void _Ready()
    {
        Layer = 5;
        _root = new Control { Theme = Style.Build(), MouseFilter = Control.MouseFilterEnum.Ignore };
        _root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_root);

        _portrait = new Portrait
        {
            FocusMode = Control.FocusModeEnum.None, AnchorLeft = 1, AnchorTop = 1, AnchorRight = 1, AnchorBottom = 1, OffsetLeft = -PortraitSize, OffsetTop = -PortraitSize,
        };
        _portrait.OnPress(() =>
        {
            Press();
            Picked?.Invoke();
        });
        Card?.Explain(_portrait, c => c.Title(_advisor?.Name ?? "")
            .Line(_bubble.Visible ? "Klicka för att vika undan det han säger." : _last is not null ? "Klicka för att höra det igen." : "")
            .Line(_match?.State.ScoutOf(_match.LocalPlayer) is not null ? "Han är vald så länge. Högerklicka på kartan för att skicka honom." : "")
            .Line(_advisor?.Chatter == false ? "Säger bara till när något är fel. Pratet är avslaget i inställningarna." : ""));
        _root.AddChild(_portrait);

        _bubble = new PanelContainer
        {
            AnchorLeft = 1, AnchorTop = 1, AnchorRight = 1, AnchorBottom = 1, GrowVertical = Control.GrowDirection.Begin,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        _bubble.AddThemeStyleboxOverride("panel", Style.Nine("pratbubbla"));
        var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 8);
        _warning = new IconView(Icons.Symbol("varning"), 28) { SizeFlagsVertical = Control.SizeFlags.ShrinkBegin };
        _text = Style.Tale("", Style.TextSize + 1).Fill();
        _text.AddThemeConstantOverride("line_spacing", -4);
        _text.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _bubble.AddChild(row.With(_warning, _text));
        _root.AddChild(_bubble);

        _tail = new TextureRect
        {
            Texture = Style.Picture("pratbubbla_pil_ner"), MouseFilter = Control.MouseFilterEnum.Ignore,
            AnchorLeft = 1, AnchorTop = 1, AnchorRight = 1, AnchorBottom = 1, PivotOffset = new Vector2(14, 14),
        };
        Place();
        _root.AddChild(_tail);
        Settings.Changed += OnSettings;
        Refresh();
    }

    /// <summary>Ett klick på porträttet: viker undan bubblan eller tar fram den igen.</summary>
    public void Press()
    {
        // Den som inte hann läsa får höra det igen.
        _hushed = _bubble.Visible;
        _hushedText = Advice?.Text;
        _asked = !_hushed;
        // Det senaste han sade kan vara prat. Den som klickar vill höra rådet som väntar.
        if (_asked && Advice is { } advice && _last?.Warning is null) _last = new Remark(_match!.State.TickCount, advice.Text, null);
        if (_asked) _shown = 0;
        Refresh();
    }

    public override void _ExitTree()
    {
        Settings.Changed -= OnSettings;
        if (_match is not null) _match.Ticked -= OnTick;
    }

    private void OnSettings()
    {
        if (_advisor is null) return;
        _advisor.Chatter = Settings.Chatter;
        Refresh();
    }

    public override void _Process(double delta)
    {
        _root.Visible = Away?.Invoke() != true;
        _portrait.Chosen = IsPicked?.Invoke() == true;
        if (_last is null || _match is null) return;
        if (_match.Speed > 0) _shown += delta;
        if (_asked && _shown > BubbleSeconds) _asked = false;
        // Varningen har fått sin tid: då står rådet där igen, om det inte är följt.
        if (Said() != _text.Text || _bubble.Visible != (Said() is not null)) Refresh();
        _look -= delta;
        if (!_bubble.Visible || _look > 0) return;
        _look = 0.2;
        StepAside();
    }

    private double _look;
    private bool _beside;

    /// <summary>
    /// Bubblan står ovanför porträttet. Ligger huset den handlar om under den flyttar den sig till vänster om porträttet
    /// i stället, och går tillbaka när det är gott om plats igen. Täcks något på båda ställena tar den det som täcker minst.
    /// </summary>
    private void StepAside()
    {
        if (Pointed is null) return;
        var screen = _root.Size;
        var size = _bubble.Size;
        var above = new Rect2(screen + new Vector2(-8 - BubbleWidth, -PortraitSize - 22 - size.Y), size);
        var beside = new Rect2(screen + new Vector2(-PortraitSize - 22 - BubbleWidth, -10 - size.Y), size);
        // Lite marginal när den redan har flyttat sig, så att den inte hoppar fram och tillbaka medan kartan rullar.
        float over = 0, left = 0;
        foreach (var house in Pointed())
        {
            over += above.Grow(_beside ? 24 : 0).Intersection(house).Area;
            left += beside.Intersection(house).Area;
        }
        bool wanted = over > left;
        if (wanted == _beside) return;
        _beside = wanted;
        Place();
    }

    /// <summary>Bubblan och dess pil, ovanför porträttet eller till vänster om det.</summary>
    private void Place()
    {
        float right = _beside ? -PortraitSize - 22 : -8, bottom = _beside ? -10 : -PortraitSize - 22;
        (_bubble.OffsetLeft, _bubble.OffsetRight, _bubble.OffsetBottom, _bubble.OffsetTop) = (right - BubbleWidth, right, bottom, bottom);
        var tail = _beside ? new Vector2(-PortraitSize - 26, -58) : new Vector2(-PortraitSize / 2 - 14, -PortraitSize - 26);
        (_tail.OffsetLeft, _tail.OffsetTop, _tail.OffsetRight, _tail.OffsetBottom) = (tail.X, tail.Y, tail.X + 28, tail.Y + 28);
        _tail.RotationDegrees = _beside ? -90 : 0;
    }

    /// <summary>Det som ska stå i bubblan just nu, eller null.</summary>
    private string? Said() => _hushed || Covered?.Invoke() == true ? null : _last is not null && _shown <= BubbleSeconds && (_last.Warning is not null || Busy?.Invoke() != true) ? _last.Text : Busy?.Invoke() == true ? null : _advisor is { IsWar: true } or { HasSaidEnough: true } && !_asked ? null : Advice?.Text;

    private void Refresh()
    {
        if (_advisor is null) return;
        _portrait.Show(_advisor.Name == "Sixten" ? "sixten@2x" : "major@2x", _advisor.Chatter);
        string? said = Said();
        _bubble.Visible = _tail.Visible = said is not null;
        if (said is null) return;
        _text.Text = said;
        _text.AddThemeFontSizeOverride("font_size", Style.Reading(Style.TextSize + 1));
        _warning.Visible = _last?.Warning is not null && said == _last.Text;
        // Krymp till den nya texten; bubblan växer uppåt från porträttet.
        _bubble.OffsetTop = _bubble.OffsetBottom;
    }

    /// <summary>Porträttet i sin ram. Ett kryss i hörnet när pratet är avslaget.</summary>
    private sealed partial class Portrait : BaseButton
    {
        // Hålls kvar: en ram som bara finns medan den ritas städas bort, och då blir rutan vit.
        private readonly StyleBox _frame = Style.Nine("ram_radgivare");
        private string _picture = "sixten@2x";
        private bool _chatter = true;

        public bool Chosen
        {
            get => _chosen;
            set
            {
                if (_chosen == value) return;
                _chosen = value;
                QueueRedraw();
            }
        }
        private bool _chosen;

        public void Show(string picture, bool chatter)
        {
            (_picture, _chatter) = (picture, chatter);
            QueueRedraw();
        }

        public override void _Draw()
        {
            DrawStyleBox(_frame, new Rect2(Vector2.Zero, Size));
            Icons.Draw(this, Icons.Symbol(_picture), new Rect2(Vector2.One * 14, Size - Vector2.One * 28));
            if (_chosen) DrawArc(Size / 2, Size.X / 2 - 19, 0, Mathf.Tau, 48, new Color("f7f1e2"), 4, true);
            if (!_chatter) Icons.Draw(this, Icons.Symbol("stang"), new Rect2(Size.X - 38, 14, 24, 24));
        }
    }
}
