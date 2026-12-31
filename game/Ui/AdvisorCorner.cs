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
///
/// På en telefon tar det för mycket av kartan. Porträttet är drygt hälften så stort, och bubblan går undan efter en stund också när rådet
/// inte är följt. Då har han en liten bubbla vid örat, och ett tryck på honom tar fram rådet igen. Ett tryck på bubblan viker undan den.
/// Nästa råd kommer först när det inte har legat någon text över kartan på en stund. Varningarna väntar aldrig.
///
/// När han får säga något avgör ordningen (Attention), tillsammans med berättaren: ett råd eller en varning väntar tills larmet är över och
/// berättarens rad är läst, och pratet tills det är lugnt. Det berättaren eller ett larm säger att det har hänt säger han vad man kan göra åt,
/// en stund senare och bara om ingen order har getts. Det som larmen visar förklarar han en gång per match, och sedan räcker larmet.
/// Samma råd kommer högst var tredje minut (AdviceBook).
/// Det som blir för gammalt medan det väntar står i loggen.
///
/// Med en mus väljer klicket på porträttet också honom på kartan. Med fingrarna är det två saker, på en platta och en telefon: porträttet
/// visar rådet eller lägger undan det, och tassen ovanför, med ordet Skicka, väljer honom och flyttar kameran dit. Den ligger på samma ställe
/// vare sig han säger något eller inte. Annars kom raden om vart han ska gå (HandBar) varje gång någon bara ville läsa.
/// </summary>
public partial class AdvisorCorner : CanvasLayer
{
    /// <summary>Hur länge bubblan syns, i sekunder. På en telefon bara så länge som det tar att läsa.</summary>
    private double BubbleSeconds => Phone.IsOn && _last is not null ? Advisor.ReadingTicks(_last.Text) / (double)GameState.TicksPerSecond : 14;

    /// <summary>Så länge ska kartan ha varit fri på en telefon innan han säger något nytt, i sekunder.</summary>
    private const double Breath = Advisor.PhoneBreath / (double)GameState.TicksPerSecond;

    /// <summary>Hur länge ingen text har legat över kartan. Det första rådet har ingenting att vänta på.</summary>
    private double _free = Breath;

    /// <summary>Ligger det någon text över kartan, från honom eller från berättaren?</summary>
    public System.Func<bool>? Crowded { get; set; }

    internal static readonly float PortraitSize = Phone.IsOn ? 70 : 120;

    private static readonly float BubbleWidth = Phone.IsOn ? 262 : 280;

    private static readonly int LetterSize = Phone.IsOn ? Style.TextSize : Style.TextSize + 1;

    private IMatch? _match;
    private Advisor? _advisor;
    private Remark? _last;
    private double _shown;
    private bool _hushed;

    /// <summary>Hur många strider han har sagt något om. Raderna om dem går i tur och ordning.</summary>
    private int _battles;
    private bool _asked; // spelaren har klickat för att höra rådet igen
    private bool _report; // det senaste han sade var hur en strid gick
    private string? _hushedText;
    private Control _root = null!;
    private PanelContainer _bubble = null!;
    private TextureRect _tail = null!;
    private Label _text = null!;
    private IconView _warning = null!;
    private Portrait _portrait = null!;
    private IconButton? _paw;

    /// <summary>Så stor är tassen, och så långt från porträttet och skärmens kant ligger den.</summary>
    private const float PawSize = 58, PawAir = 4;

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

    /// <summary>
    /// Ger spelaren order till en grupp på en telefon? Då ligger orderna vid tummen där bubblan annars är, och råden väntar tills gruppen är
    /// släppt. Varningarna och hur striden gick kommer ändå.
    /// </summary>
    public System.Func<bool>? Commands { get; set; }

    private bool IsCommanding => Commands?.Invoke() == true;

    /// <summary>Husen på skärmen som det han säger handlar om. Bubblan lägger sig inte över dem.</summary>
    public System.Func<IEnumerable<Rect2>>? Pointed { get; set; }

    /// <summary>Det han tar upp av skärmen just nu: porträttet, och bubblan när den syns.</summary>
    public IEnumerable<Rect2> Taken
    {
        get
        {
            yield return _portrait.GetRect();
            if (_bubble is { Visible: true }) yield return _bubble.GetRect();
            if (_paw is { Visible: true }) yield return _paw.GetRect();
        }
    }

    /// <summary>Bubblan, medan han säger något. Hörnet kan bli tillfrågat innan det har ställts upp: då finns ingen bubbla.</summary>
    public Rect2? Bubble => _bubble is { Visible: true } ? _bubble.GetGlobalRect() : null;

    /// <summary>Vem som får säga vad och när. Sätts av gården.</summary>
    public System.Func<Attention>? Order { get; set; }
    private readonly Attention _alone = new();
    private Attention Turn => Order?.Invoke() ?? _alone;

    /// <summary>En rad som blev för gammal medan den väntade: när, och vad.</summary>
    public System.Action<int, string>? Missed { get; set; }

    /// <summary>Det som väntar på sin tur: tidigast när på hans egen klocka, och vad det handlar om. Report är hur en strid gick, och Theirs att de står i snåret.</summary>
    private sealed record Waiting(Remark Remark, bool Report, double From, string? Topic, bool Theirs);

    private readonly List<Waiting> _waiting = new();
    private double _clock;

    /// <summary>När samma råd får komma tillbaka.</summary>
    private readonly AdviceBook _book = new();

    /// <summary>Larmen han har förklarat.</summary>
    private readonly HashSet<WarningKind> _explained = new();

    /// <summary>Så många får vänta på en gång.</summary>
    private const int MostWaiting = 2;

    /// <summary>Det som står i bubblan nu, för den som mäter (TextPressure).</summary>
    public string Text => _text.Text;

    /// <summary>Slaget av det som står i bubblan: varningen eller pratet han sade sist, annars rådet som väntar.</summary>
    public Weight Shown => _last is null || _text.Text != Tablet.Words(_last.Text) ? Weight.News : WeightOf(_last);

    private Weight WeightOf(Remark r) => r.Warning is { } kind ? Attention.Of(kind) : _advisor!.IsChatter(r.Text) ? Weight.SmallTalk : Weight.News;

    /// <summary>Rådet som väntar på att bli följt, eller null. Det som redan är beställt sägs bara till den som frågar.</summary>
    public Lesson? Advice => _advisor is { Chatter: true } a ? _asked ? a.Current : a.Pointed : null;

    /// <summary>Varningen som nyss sades och fortfarande gäller, eller null.</summary>
    public WarningKind? Warning => _last?.Warning is { } kind && _match!.State.TickCount - _last.Tick < 60 * GameState.TicksPerSecond && _advisor!.Active.Contains(kind) ? kind : null;

    /// <summary>Huset som varningen gäller, eller -1.</summary>
    public int WarnedHouse => Warning is { } kind ? _advisor!.SubjectOf(kind) : -1;

    /// <summary>Väljer honom på kartan. Det gör ett klick på porträttet, eller tassen när man spelar med fingrarna.</summary>
    public System.Action? Picked { get; set; }

    /// <summary>Släpper honom igen.</summary>
    public System.Action? Dropped { get; set; }

    /// <summary>Flyttar kameran till honom.</summary>
    public System.Action? Sought { get; set; }

    /// <summary>Har spelaren någon att skicka? Tassen syns inte annars, och inte medan ett hus ska ställas ut: då ligger bocken och krysset där.</summary>
    public System.Func<bool>? HasPet { get; set; }

    /// <summary>Går det att skicka honom just nu? Annars är tassen blek.</summary>
    public System.Func<bool>? CanPick { get; set; }

    /// <summary>Säger varför det inte går.</summary>
    public System.Action? Refused { get; set; }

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
        _waiting.Clear();
        _explained.Clear();
        _book.Clear();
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
        var lessons = state.Mission is { } mission ? Lesson.Parse(file, mission.Mission.Id, state.Data) : Lesson.ParseMatch(file, faction, state.Data, state.Start, state.HasThicketVictory, state.Sight, state.PlaceRule);
        return new Advisor(AdvisorLines.Parse(file, faction), player) { Chatter = Settings.Chatter, Lessons = lessons, Firsts = new FirstTimes(file, faction, player) };
    }

    private void OnTick()
    {
        // Den som är ute och tittar på har inget att göra åt saken.
        if (_match!.State.Players[_match.LocalPlayer].Defeated) return;
        var said = _advisor!.Update(_match!.State);
        bool report = false;
        string? topic = null, meaning = null;
        // En varning går före, men hur striden gick går före prat och råd.
        if (said?.Warning is null && _advisor.Chatter && _match.Memory.JustEnded.LastOrDefault(BattleReport.IsWorthTelling) is { } battle)
        {
            said = new Remark(_match.State.TickCount, BattleReport.Explain(_voice ??= VoiceOf(_match), _match.State, battle, _match.LocalPlayer, _battles++), null);
            _advisor.Interrupt(_match.State.TickCount);
            report = true;
            topic = BattleReport.IsAtThicket(_match.State, battle) ? Attention.Thicket : Attention.Battle;
            meaning = BattleReport.Meaning(_match.State, battle, _match.LocalPlayer);
        }
        if (said is not { } remark) return;
        // Han håller redan på att säga det, eller så väntar det på sin tur.
        if (IsAdvice(remark.Text) && (_book.IsStanding(remark.Text) || _waiting.Any(w => w.Remark.Text == remark.Text))) return;
        var weight = report ? Weight.News : WeightOf(remark);
        // Vart armén går står på larmet, och tiden också. Där har han inget eget att säga.
        if (remark.Warning is WarningKind.ArmyTakes or WarningKind.ArmyToThicket) return;
        // Larmet säger att det är bråttom, och han vad man gör åt det. Det räcker att höra en gång.
        if (weight == Weight.Alarm && (_explained.Contains(remark.Warning!.Value) || _waiting.Any(w => w.Remark.Warning == remark.Warning))) return;
        // Samma slag om samma plats blåser upp gång på gång, men vad det betyder är detsamma så länge samma gård står där. Om logen är det likadant.
        bool theirs = meaning?.StartsWith(Attention.TheirThicket) == true;
        if (theirs && Turn.Since(Voice.Advisor, Attention.TheirThicket) < AdviceBook.Apart
            || report && !Turn.IsNew(theirs ? Attention.TheirThicket : meaning?.StartsWith("snaret_vi") == true ? "snaret_vi" : Attention.Battle, after: AdviceBook.Apart) || IsAboutLoge(remark) && !Turn.IsNew(remark.Warning!.Value.ToString(), after: AdviceBook.Apart))
        {
            Missed?.Invoke(remark.Tick, remark.Text);
            return;
        }
        topic ??= TopicOf(remark);
        // Det berättaren just har sagt behöver inte sägas en gång till.
        if (IsFirstTime(topic) && Turn.Since(Voice.Narrator, topic!) < Attention.Again)
        {
            Missed?.Invoke(remark.Tick, remark.Text);
            return;
        }
        var next = new Waiting(remark, report, weight == Weight.Alarm || report ? _clock + Attention.Patience : _clock, topic, theirs);
        if (_waiting.Count == 0 && May(next))
        {
            Say(next);
            return;
        }
        // Av pratet väntar bara det senaste.
        if (weight == Weight.SmallTalk) Drop(_waiting.FindIndex(w => WeightOf(w.Remark) == Weight.SmallTalk));
        _waiting.Add(next);
        if (_waiting.Count > MostWaiting) Drop(0);
    }

    private static bool IsAboutLoge(Remark r) => r.Warning is WarningKind.RecruitsReady or WarningKind.RecruitsWithoutGear or WarningKind.GearWithoutRecruits;

    private static bool IsFirstTime(string? topic) => topic is not (null or Attention.Thicket or Attention.Battle);

    /// <summary>Händelsen som raden handlar om, eller null. Berättaren talar om samma händelser (Attention.TopicOf).</summary>
    private string? TopicOf(Remark r) => r.Warning is { } kind ? kind == WarningKind.ThicketJam ? Attention.Thicket : null
        : IsAboutTheirThicket(r.Text) ? Attention.Thicket : _advisor!.Firsts?.KeyOf(r.Text);

    /// <summary>Har berättaren just sagt vad som hände? Då får det gå en stund, så att spelaren hinner göra något åt det först.</summary>
    private bool IsJustTold(string? topic) => topic is Attention.Thicket or Attention.Battle && Turn.Since(Voice.Narrator, topic) < Attention.Patience;

    /// <summary>
    /// Får han säga det nu? Syns en strid på skärmen väntar råden och pratet också, så att det går att se vem som slår vem. Med en grupp vald
    /// på en telefon är det likadant: där bubblan hör hemma ligger orderna.
    /// </summary>
    private bool May(Waiting w)
    {
        var weight = w.Report ? Weight.News : WeightOf(w.Remark);
        return _clock >= w.From && !IsJustTold(w.Topic) && Turn.May(Voice.Advisor, weight) && (w.Remark.Warning is not null || Busy?.Invoke() != true && (w.Report || !IsCommanding))
            && (!IsAdvice(w.Remark.Text) || MayAdvise(w.Remark.Text));
    }

    /// <summary>Får rådet komma nu? Inte när det är för nära sist, och inte när han just har sagt samma sak om striden i snåret.</summary>
    private bool MayAdvise(string text) => _book.May(text) && (!IsAboutTheirThicket(text) || _book.IsStanding(text) || Turn.Since(Voice.Advisor, Attention.TheirThicket) >= AdviceBook.Apart);

    private bool IsAboutTheirThicket(string text) => _advisor!.Lessons.Any(l => l.NeighbourInThicket == true && l.Text == text);

    /// <summary>Är raden ett av råden, som får komma igen men inte för ofta?</summary>
    private bool IsAdvice(string text) => _advisor!.Lessons.Any(l => l.Text == text);

    private void Drop(int at)
    {
        if (at < 0) return;
        var remark = _waiting[at].Remark;
        _waiting.RemoveAt(at);
        // Ett råd kommer tillbaka av sig självt så länge det gäller, och det om ett larm står redan på larmet.
        if (!IsAdvice(remark.Text) && WeightOf(remark) != Weight.Alarm) Missed?.Invoke(remark.Tick, remark.Text);
    }

    /// <summary>
    /// Det som väntar kommer fram när det är dess tur. Pratet blir inte gammalt, men det gör en varning som inte gäller längre och ett råd som
    /// är följt. Det som säger vad man kan göra behövs inte när spelaren har gett en order sedan det hände.
    /// </summary>
    private void TakeTurns()
    {
        for (int i = _waiting.Count - 1; i >= 0; i--)
        {
            var w = _waiting[i];
            bool advice = IsAdvice(w.Remark.Text);
            if (advice ? w.Remark.Text != Advice?.Text || _book.IsStanding(w.Remark.Text) : w.Remark.Warning is { } kind && !_advisor!.Active.Contains(kind)) Drop(i);
            else if ((w.Report || WeightOf(w.Remark) == Weight.Alarm) && HasActed(w.Remark.Tick)) Drop(i);
            else if (!advice && (w.Report || WeightOf(w.Remark) != Weight.SmallTalk) && _clock - w.From > Attention.Stale) Drop(i);
        }
        int next = _waiting.FindIndex(May);
        if (next < 0 || Turn.IsSpeaking(Voice.Advisor)) return;
        var say = _waiting[next];
        _waiting.RemoveAt(next);
        Say(say);
    }

    /// <summary>Har spelaren gett en grupp en order sedan dess? En reträtt är ingen marsch och har sin egen klocka.</summary>
    private bool HasActed(int tick) => _match!.State.Groups.Any(g => g.Owner == _match.LocalPlayer && !g.IsEmpty
        && (g.OrderedAt >= tick || g.RetreatReadyAt - _match.State.Data.Combat.Retreat.RestTicks >= tick));

    private void Say(Waiting w)
    {
        var (remark, report, _, topic, theirs) = w;
        if (WeightOf(remark) == Weight.Alarm && !report) _explained.Add(remark.Warning!.Value);
        if (remark.Warning == WarningKind.ArmyComes && Lookout.Approaching(_match!.State, _match.LocalPlayer) is { Count: > 0 } armies)
            remark = remark with { Text = Advisor.Retimed(remark.Text, armies.Min(a => a.Seconds)) };
        Turn.Tells(Voice.Advisor, topic);
        if (theirs) Turn.Tells(Voice.Advisor, Attention.TheirThicket);
        // Ett råd som spelaren har vikt undan kommer inte tillbaka av sig självt. Ett nytt gör det, och varningarna.
        if (_hushed && remark.Warning is null && remark.Text == _hushedText) return;
        (_last, _report) = (remark, report);
        _shown = 0;
        _hushed = _asked = false;
        Turn.Speaks(Voice.Advisor, report ? Weight.News : WeightOf(remark), Advisor.ReadingTicks(remark.Text) / (double)GameState.TicksPerSecond);
        Spoken?.Invoke($"{Catalog.ShortClock(_match!.State.ClockAt(remark.Tick))} {_advisor!.Name}{(remark.Warning is { } kind ? $" ({kind})" : "")}: {remark.Text}");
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
            if (Tablet.IsOn)
            {
                Touch();
                return;
            }
            Press();
            Picked?.Invoke();
        });
        Card?.Explain(_portrait, c => c.Title(_advisor?.Name ?? "")
            .Line(_bubble.Visible ? "Klicka för att vika undan det han säger." : _last is not null ? "Klicka för att höra det igen." : "")
            .Line(_match?.State.ScoutOf(_match.LocalPlayer) is null ? "" : Tablet.Say("Han är vald så länge. Högerklicka på kartan för att skicka honom.", "Med Skicka ovanför väljer du vart han ska gå."))
            .Line(_advisor?.Chatter == false ? "Säger bara till när något är fel. Pratet är avslaget i inställningarna." : ""), onlyHeld: true, tabletToo: true);
        _root.AddChild(_portrait);

        if (Tablet.IsOn)
        {
            _paw = new IconButton(Icons.Symbol("tass"), PawSize, Style.BigButton)
            {
                IconSize = 34, Caption = "Skicka", Visible = false, AnchorLeft = 1, AnchorTop = 1, AnchorRight = 1, AnchorBottom = 1,
                OffsetRight = PawRight, OffsetLeft = PawRight - PawSize, OffsetBottom = -PortraitSize - PawAir, OffsetTop = -PortraitSize - PawAir - PawSize,
            };
            _paw.OnPress(Seek);
            Card?.Explain(_paw, c => c.Title($"Skicka {_advisor?.Name}").Line("Väljer honom och visar var han är. " + Tablet.Point("Högerklicka sedan dit han ska gå.", "Tryck sedan dit han ska gå."))
                .Line(CanPick?.Invoke() == false ? $"{_advisor?.Name} är borta en stund." : "", Style.Red), onlyHeld: true, tabletToo: true);
            _root.AddChild(_paw);
        }

        _bubble = new PanelContainer
        {
            AnchorLeft = 1, AnchorTop = 1, AnchorRight = 1, AnchorBottom = 1, GrowVertical = Control.GrowDirection.Begin,
            MouseFilter = Phone.IsOn ? Control.MouseFilterEnum.Stop : Control.MouseFilterEnum.Ignore,
        };
        if (Phone.IsOn) _bubble.GuiInput += e => { if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true }) Press(); };
        _bubble.AddThemeStyleboxOverride("panel", Style.Nine("pratbubbla"));
        var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 8);
        _warning = new IconView(Icons.Symbol("varning"), 28) { SizeFlagsVertical = Control.SizeFlags.ShrinkBegin };
        _text = Style.Tale("", LetterSize).Fill();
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
        if (_hushed) Turn.Stops(Voice.Advisor);
        _hushedText = Advice?.Text;
        _asked = !_hushed;
        // Det senaste han sade kan vara prat. Den som klickar vill höra rådet som väntar.
        if (_asked && Advice is { } advice && _last?.Warning is null) _last = new Remark(_match!.State.TickCount, advice.Text, null);
        // Med fingrarna är det allt ett tryck på porträttet gör, så då svarar han också när han ännu inte har sagt något.
        if (_asked && Tablet.IsOn) _last ??= new Remark(_match!.State.TickCount, _advisor!.Quiet, null);
        if (_asked) _shown = 0;
        Refresh();
    }

    /// <summary>Ett tryck på porträttet: visar rådet, eller lägger undan det som ligger framme. Är han vald släpps han, och raden om vart han ska gå försvinner.</summary>
    private void Touch()
    {
        // På en telefon får inte rutan om huset man håller på att ställa ut plats bredvid bubblan. Då är det rådet man vill se.
        if (Phone.IsOn) Card?.PutAway();
        bool picked = IsPicked?.Invoke() == true;
        if (picked) Dropped?.Invoke();
        if (!picked || _bubble.Visible) Press();
    }

    /// <summary>Ett tryck på tassen: rådet läggs undan, och raden om vart han ska gå tar dess plats. Ett tryck till släpper honom.</summary>
    private void Seek()
    {
        if (IsPicked?.Invoke() == true)
        {
            Dropped?.Invoke();
            return;
        }
        if (CanPick?.Invoke() == false)
        {
            Refused?.Invoke();
            return;
        }
        if (_bubble.Visible) Press();
        Picked?.Invoke();
        Sought?.Invoke();
    }

    private void ShowPaw()
    {
        if (_paw is null) return;
        _paw.Visible = HasPet?.Invoke() == true;
        _paw.Dim = CanPick?.Invoke() == false;
        _paw.SetChosen(IsPicked?.Invoke() == true);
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
        if (Phone.IsOn) _root.OffsetRight = -Phone.Right;
        _portrait.Chosen = IsPicked?.Invoke() == true;
        ShowPaw();
        _portrait.Waits = Phone.IsOn && !_bubble.Visible && Advice is not null;
        if (_match is not null && Phone.IsOn)
        {
            if (Crowded?.Invoke() == true || IsCommanding) _free = 0;
            else if (_match.Speed > 0) _free += delta;
        }
        // Medan ett larm syns sägs inga nya råd: de skulle bara vänta och bli gamla.
        if (_advisor is not null) _advisor.HoldsBack = Turn.AlarmShown || Phone.IsOn && _free < Breath;
        _clock += delta;
        if (_match is not null && _advisor is not null && _waiting.Count > 0) TakeTurns();
        if (_last is null || _match is null) return;
        // Det han säger medan rutan om ett hus ligger över bubblan står kvar tills det har gått att läsa.
        // Det gäller också det som ett larm har skjutit undan.
        if (_match.Speed > 0 && !(Phone.IsOn && Card?.IsKept == true) && !IsPushedAside) _shown += delta;
        string? standing = _bubble.Visible && Said() is { } said && IsAdvice(said) ? said : null;
        if (_match.Speed > 0) _book.Update(delta, standing);
        if (standing is not null && _book.IsRead(standing) && IsAboutTheirThicket(standing)) Turn.Tells(Voice.Advisor, Attention.TheirThicket);
        if (_asked && _shown > BubbleSeconds) _asked = false;
        // Varningen har fått sin tid: då står rådet där igen, om det inte är följt.
        if (Said() != _text.Text || _bubble.Visible != (Said() is not null)) Refresh();
        _look -= delta;
        if (!_bubble.Visible || _look > 0) return;
        _look = 0.2;
        StepAside();
    }

    private double _look;

    /// <summary>Var bubblan står: dess nedre högra hörn räknat från skärmens, och om den står till vänster om porträttet.</summary>
    private (Vector2 Corner, bool Beside) _place = Phone.IsOn ? (Beside, true) : (Above, false);

    /// <summary>Till höger om bubblan, när den står ovanför porträttet, ligger tassen.</summary>
    private static readonly float PawRight = Phone.IsOn ? (PawSize - PortraitSize) / 2 : -PawAir;

    private static readonly Vector2 Above = new(Tablet.IsOn ? PawRight - PawSize - PawAir : -8, -PortraitSize - 22), Beside = new(-PortraitSize - 22, -10);

    /// <summary>Så nära det inringade får bubblan stå, och så mycket längre bort ska det vara för att den ska gå tillbaka.</summary>
    private const float Air = 6;

    private static readonly float Slack = Phone.IsOn ? 9 : 24;

    /// <summary>Så högt upp når bubblan: där uppe ligger lappen med målen eller klockan i snåret.</summary>
    private static readonly float Ceiling = Phone.IsOn ? 60 : 104;

    /// <summary>
    /// Bubblan står ovanför porträttet, eller till vänster om det. Ligger det inringade under den på båda ställena går den
    /// högre upp, ovanför ringen, eller längre åt vänster. Den står kvar så länge inget är i vägen, så att den inte hoppar
    /// medan kartan rullar. Finns det ingen plats alls tar den den där minst täcks.
    /// </summary>
    private void StepAside()
    {
        if (Pointed is null) return;
        var screen = _root.Size;
        var size = _bubble.Size;
        var pointed = Pointed().Where(r => r.Intersects(new Rect2(Vector2.Zero, screen))).ToList();
        // På en telefon får ett hörn av det inringade försvinna en kort stund. Annars hamnade bubblan ofta långt ifrån honom.
        float spare = Phone.IsOn ? 0.2f : 0;
        float Hides(Rect2 paper, float air) => pointed.Sum(r => Mathf.Max(0, paper.Grow(air).Intersection(r).Area - r.Area * spare));
        float Covers((Vector2 Corner, bool Beside) at, float air)
        {
            return Hides(new Rect2(screen + at.Corner - size, size), air);
        }

        // På en telefon når bubblan över porträttet in mot mitten av kartan. Bredvid ligger den längs nederkanten, om den inte hamnar på lådan.
        var first = !Phone.IsOn ? new[] { (Above, false), (Beside, true) }
            : screen.X + Beside.X - size.X > Hud.MapLeft ? new[] { (Beside, true), (Above, false) } : new[] { (Above, false) };
        foreach (var at in first)
        {
            if (Covers(at, at == _place ? Air : Slack) > 0) continue;
            Move(at);
            return;
        }
        if (Covers(_place, Air) == 0) return;
        var places = first.ToList();
        foreach (var r in pointed)
        {
            var over = new Vector2(Above.X, r.Position.Y - screen.Y - Slack);
            if (over.Y < Above.Y && screen.Y + over.Y - size.Y > Ceiling) places.Add((over, false));
            var left = new Vector2(r.Position.X - screen.X - Slack, Beside.Y);
            if (left.X < Beside.X && screen.X + left.X - size.X > Hud.MapLeft + 8) places.Add((left, true));
        }
        // På en telefon är det långt över till vänster om ett hus, och då ser bubblan inte ut att vara hans. Den närmaste lediga går före.
        Move(Phone.IsOn ? places.OrderBy(at => Covers(at, Air)).ThenBy(at => at.Item1.Length()).First() : places.MinBy(at => Covers(at, Air)));
    }

    private void Move((Vector2 Corner, bool Beside) at)
    {
        if (at == _place) return;
        _place = at;
        Place();
    }

    /// <summary>Bubblan och dess pil. Pilen sitter under den eller på dess högra sida, åt porträttet till.</summary>
    private void Place()
    {
        var (corner, beside) = _place;
        (_bubble.OffsetLeft, _bubble.OffsetRight, _bubble.OffsetBottom, _bubble.OffsetTop) = (corner.X - BubbleWidth, corner.X, corner.Y, corner.Y);
        var tail = corner + (beside ? new Vector2(-4, -48) : new Vector2(Tablet.IsOn ? -34 : -PortraitSize / 2 - 6, -4));
        (_tail.OffsetLeft, _tail.OffsetTop, _tail.OffsetRight, _tail.OffsetBottom) = (tail.X, tail.Y, tail.X + 28, tail.Y + 28);
        _tail.RotationDegrees = beside ? -90 : 0;
    }

    /// <summary>Ett larm syns, och det han sade sist handlar inte om det. Den som frågar honom får ändå svar.</summary>
    private bool IsPushedAside => Turn.AlarmShown && !_asked && (_last is null || WeightOf(_last) != Weight.Alarm);

    /// <summary>Det som ska stå i bubblan just nu, eller null.</summary>
    private string? Said() => _hushed || IsPushedAside || Covered?.Invoke() == true ? null : _last is not null && _shown <= BubbleSeconds && (_last.Warning is not null || Busy?.Invoke() != true && (_report || !IsCommanding) || _asked && Tablet.IsOn) ? _last.Text : Busy?.Invoke() == true || Phone.IsOn ? null : _advisor is { IsWar: true } or { HasSaidEnough: true } && !_asked ? null : Advice is { } a && (_asked || MayStand(a)) ? a.Text : null;

    /// <summary>Får rådet som väntar ställa sig i bubblan av sig självt?</summary>
    private bool MayStand(Lesson advice) => MayAdvise(advice.Text) && !IsJustTold(advice.NeighbourInThicket == true ? Attention.Thicket : null);

    private void Refresh()
    {
        if (_advisor is null) return;
        _portrait.Show(_advisor.Name == "Sixten" ? "sixten@2x" : "major@2x", _advisor.Chatter);
        string? said = Said();
        _bubble.Visible = _tail.Visible = said is not null;
        ShowPaw();
        if (said is null) return;
        _text.Text = Tablet.Words(said);
        _text.AddThemeFontSizeOverride("font_size", Style.Reading(LetterSize));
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

        /// <summary>Han har ett råd som väntar men inte syns, på en telefon.</summary>
        public bool Waits
        {
            get => _waits;
            set
            {
                if (_waits == value) return;
                _waits = value;
                QueueRedraw();
            }
        }
        private bool _waits;

        public void Show(string picture, bool chatter)
        {
            (_picture, _chatter) = (picture, chatter);
            QueueRedraw();
        }

        public override void _Draw()
        {
            if (Phone.IsOn)
            {
                DrawSmall();
                return;
            }
            DrawStyleBox(_frame, new Rect2(Vector2.Zero, Size));
            Icons.Draw(this, Icons.Symbol(_picture), new Rect2(Vector2.One * 14, Size - Vector2.One * 28));
            if (_chosen) DrawArc(Size / 2, Size.X / 2 - 19, 0, Mathf.Tau, 48, new Color("f7f1e2"), 4, true);
            if (!_chatter) Icons.Draw(this, Icons.Symbol("stang"), new Rect2(Size.X - 38, 14, 24, 24));
        }

        /// <summary>På en telefon är ramen lika mycket tunnare som porträttet är mindre, så att det mesta blir ansikte.</summary>
        private void DrawSmall()
        {
            const float frame = 0.62f;
            DrawSetTransform(Vector2.Zero, 0, Vector2.One * frame);
            DrawStyleBox(_frame, new Rect2(Vector2.Zero, Size / frame));
            DrawSetTransform(Vector2.Zero);
            Icons.Draw(this, Icons.Symbol(_picture), new Rect2(Vector2.One * 8, Size - Vector2.One * 16));
            if (_chosen) DrawArc(Size / 2, Size.X / 2 - 11, 0, Mathf.Tau, 48, new Color("f7f1e2"), 3, true);
            if (!_chatter) Icons.Draw(this, Icons.Symbol("stang"), new Rect2(Size.X - 27, 8, 18, 18));
            if (!_waits) return;
            // Tre prickar i en bubbla vid örat.
            var middle = new Vector2(8, 10);
            foreach (var (grow, color) in new[] { (1.4f, Style.Ink), (0f, new Color("fffaf0")) })
            {
                DrawSetTransform(middle, 0, new Vector2(1.3f, 1));
                DrawCircle(Vector2.Zero, 11 + grow, color, true, -1, true);
                DrawSetTransform(Vector2.Zero);
                DrawColoredPolygon(new[] { middle + new Vector2(2 - grow, 8), middle + new Vector2(12 + grow, 6), middle + new Vector2(14 + grow, 17 + grow * 1.5f) }, color);
            }
            for (int i = -1; i <= 1; i++) DrawCircle(middle + new Vector2(i * 6.5f, 0), 1.9f, Style.Ink, true, -1, true);
        }
    }
}
