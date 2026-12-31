using System;
using System.Collections.Generic;
using System.Linq;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Advice;

namespace Hallonkriget.Game.Ui;

/// <summary>Hur en strid gick, med rådgivarens ord. AtThicket: vid hallonsnåret. Meaning är vad det betyder (BattleReport.Meaning).</summary>
public sealed record BattleWords(string Text, bool AtThicket, string Meaning);

/// <summary>
/// Vad Sixten eller Major får säga och när: det som väntar på sin tur, det som redan är sagt och det som inte behövs längre. Hörnet
/// (AdvisorCorner) visar det. Allt som inte blir sagt står i loggen, utom det som larmet redan säger och ett råd som är följt eller som
/// kommer igen. Ett råd som bara sägs en gång väntar tills det har gått att läsa.
///
/// Utan Godot, så att det provas av sim.tests (Advice).
/// </summary>
public sealed class AdvisorTurns
{
    /// <summary>Det som väntar: tidigast när på hans egen klocka, och vad det handlar om. Report är hur en strid gick, och Theirs att de står i snåret.</summary>
    private sealed record Waiting(Remark Remark, bool Report, double From, string? Topic, bool Theirs);

    /// <summary>Så många får vänta på en gång, utom råden som bara sägs en gång.</summary>
    private const int MostWaiting = 2;

    private readonly Func<Attention> _order;
    private readonly List<Waiting> _waiting = new();
    private readonly HashSet<WarningKind> _explained = new();
    private readonly AdviceBook _book = new();
    private Advisor? _advisor;
    private GameState? _state;
    private byte _player;
    private double _clock;

    public AdvisorTurns(Func<Attention> order) => _order = order;

    private Attention Order => _order();

    /// <summary>Säger det. Svarar false när spelaren har vikt undan just det rådet. Den andra uppgiften är om det är hur en strid gick.</summary>
    public required Func<Remark, bool, bool> Say { get; init; }

    /// <summary>En rad som inte blev sagd: när, och vad. Den ska stå i loggen.</summary>
    public required Action<int, string> Missed { get; init; }

    /// <summary>Rådet som väntar på att bli följt, eller null.</summary>
    public required Func<Lesson?> Advice { get; init; }

    /// <summary>Syns en strid på skärmen? Då väntar råden och pratet, så att det går att se vem som slår vem.</summary>
    public Func<bool> Busy { get; init; } = () => false;

    /// <summary>Slåss någon av våra, i bild eller inte? Då väntar allt som inte handlar om striden, också varningarna om gården.</summary>
    public Func<bool> Fights { get; init; } = () => false;

    /// <summary>Är en grupp vald på en telefon? Då ligger orderna där bubblan hör hemma.</summary>
    public Func<bool> IsCommanding { get; init; } = () => false;

    /// <summary>Ser någon hörnet? När en match spolas fram gör ingen det (--spola), och ingen tid går där.</summary>
    public Func<bool> IsWatched { get; init; } = () => true;

    public bool IsAnyWaiting => _waiting.Count > 0;

    public void Attach(GameState state, byte player, Advisor advisor)
    {
        (_state, _player, _advisor) = (state, player, advisor);
        _waiting.Clear();
        _explained.Clear();
        _book.Clear();
    }

    public Weight WeightOf(Remark r) => r.Warning is { } kind ? Attention.Of(kind) : _advisor!.IsChatter(r.Text) ? Weight.SmallTalk : Weight.News;

    /// <summary>Det han kom på i det här ticket, och hur en strid gick. Striden går före prat och råd men inte före en varning.</summary>
    public void Tick(Remark? said, BattleWords? battle)
    {
        bool report = said?.Warning is null && battle is not null;
        if (report)
        {
            // Rådet som kom i samma tick är redan räknat som sagt.
            if (said is { } lesson && IsOnce(lesson.Text) && IsWatched()) Wait(new Waiting(lesson, false, _clock, null, false));
            said = new Remark(_state!.TickCount, battle!.Text, null);
        }
        if (said is not { } remark) return;
        // Medan matchen spolas väntar inget på sin tur: det skulle komma fram långt senare, när spelet syns. Det senaste står kvar.
        if (!IsWatched())
        {
            if (report) _advisor!.Interrupt(remark.Tick);
            if (remark.Warning is not (WarningKind.ArmyTakes or WarningKind.ArmyToThicket)) Say(remark, report);
            return;
        }
        // Han håller redan på att säga det, eller så väntar det på sin tur.
        if (IsAdvice(remark.Text) && (_book.IsStanding(remark.Text) || _waiting.Any(w => w.Remark.Text == remark.Text))) return;
        var weight = report ? Weight.News : WeightOf(remark);
        // Vart armén går står på larmet, och tiden också. Där har han inget eget att säga.
        if (remark.Warning is WarningKind.ArmyTakes or WarningKind.ArmyToThicket) return;
        // Larmet säger att det är bråttom, och han vad man gör åt det. Det räcker att höra en gång.
        if (weight == Weight.Alarm && (_explained.Contains(remark.Warning!.Value) || _waiting.Any(w => w.Remark.Warning == remark.Warning))) return;
        // Samma slag om samma plats blåser upp gång på gång, men vad det betyder är detsamma så länge samma gård står där. Om logen är det likadant.
        bool theirs = report && battle!.Meaning.StartsWith(Attention.TheirThicket, StringComparison.Ordinal);
        string about = theirs ? Attention.TheirThicket : report && battle!.Meaning.StartsWith("snaret_vi", StringComparison.Ordinal) ? "snaret_vi" : Attention.Battle;
        if (theirs && Order.Since(Voice.Advisor, Attention.TheirThicket) < AdviceBook.Apart || report && !Order.IsNew(about, after: AdviceBook.Apart)
            || IsAboutLoge(remark) && !Order.IsNew(remark.Warning!.Value.ToString(), after: AdviceBook.Apart))
        {
            Missed(remark.Tick, remark.Text);
            return;
        }
        string? topic = report ? battle!.AtThicket ? Attention.Thicket : Attention.Battle : TopicOf(remark);
        // Det berättaren just har sagt behöver inte sägas en gång till.
        if (IsFirstTime(topic) && Order.Since(Voice.Narrator, topic!) < Attention.Again)
        {
            Missed(remark.Tick, remark.Text);
            return;
        }
        // Först här är det säkert att raden får en plats. Tar den inte plats på riktigt ska tystnaden inte börja om (Drop).
        if (report) _advisor!.Interrupt(remark.Tick);
        var next = new Waiting(remark, report, weight == Weight.Alarm || report ? _clock + Attention.Patience : _clock, topic, theirs);
        if (_waiting.Count == 0 && May(next))
        {
            Tell(next);
            return;
        }
        // Av pratet väntar bara det senaste.
        if (weight == Weight.SmallTalk) Drop(_waiting.FindIndex(w => WeightOf(w.Remark) == Weight.SmallTalk));
        Wait(next);
    }

    private void Wait(Waiting w)
    {
        _waiting.Add(w);
        if (_waiting.Count(o => !IsOnce(o.Remark.Text)) > MostWaiting) Drop(_waiting.FindIndex(o => !IsOnce(o.Remark.Text)));
    }

    /// <summary>
    /// En bildruta. running är falskt i paus: då blir inget för gammalt. standing är det som står i bubblan. Det som väntar kommer fram när
    /// det är dess tur. Pratet blir inte gammalt, men det gör en varning som inte gäller längre och ett råd som är följt. Det som säger vad
    /// man kan göra behövs inte när spelaren har gett en order sedan det hände.
    /// </summary>
    public void Update(double seconds, bool running)
    {
        if (running) _clock += seconds;
        for (int i = _waiting.Count - 1; i >= 0; i--)
        {
            var w = _waiting[i];
            if (IsOnce(w.Remark.Text)) continue;
            bool advice = IsAdvice(w.Remark.Text);
            if (advice ? w.Remark.Text != Advice()?.Text || _book.IsStanding(w.Remark.Text) : w.Remark.Warning is { } kind && !_advisor!.Active.Contains(kind)) Drop(i);
            else if ((w.Report || WeightOf(w.Remark) == Weight.Alarm) && HasActed(w.Remark.Tick)) Drop(i);
            else if (!advice && (w.Report || WeightOf(w.Remark) != Weight.SmallTalk) && _clock - w.From > Attention.Stale) Drop(i);
        }
        int next = _waiting.FindIndex(May);
        if (next < 0 || Order.IsSpeaking(Voice.Advisor)) return;
        var say = _waiting[next];
        _waiting.RemoveAt(next);
        Tell(say);
    }

    /// <summary>Det som står i bubblan, medan matchen går, eller null.</summary>
    public void Stands(double seconds, string? text)
    {
        string? advice = text is not null && IsAdvice(text) ? text : null;
        _book.Update(seconds, advice);
        if (advice is not null && _book.IsRead(advice) && IsAboutTheirThicket(advice)) Order.Tells(Voice.Advisor, Attention.TheirThicket);
    }

    /// <summary>Något annat tar platsen från det han sade, som hade synts så många sekunder. Ett råd som bara sägs en gång och inte gick att läsa får komma tillbaka.</summary>
    public void Replaced(Remark old, double shown)
    {
        if (IsWatched() && IsOnce(old.Text) && shown < 0.75 * Advisor.ReadingTicks(old.Text) / GameState.TicksPerSecond) _waiting.Insert(0, new Waiting(old, false, _clock, null, false));
    }

    /// <summary>Får rådet som väntar ställa sig i bubblan av sig självt?</summary>
    public bool MayStand(Lesson advice) => MayAdvise(advice.Text) && !IsJustTold(advice.NeighbourInThicket == true ? Attention.Thicket : null);

    /// <summary>
    /// Får han säga det nu? Syns en strid på skärmen väntar råden och pratet också, och med en grupp vald på en telefon är det likadant. Ett
    /// råd som bara sägs en gång väntar tills kriget är över: det ska gå att läsa. Slåss någon av våra kommer bara det som handlar om striden.
    /// </summary>
    private bool May(Waiting w)
    {
        var weight = w.Report ? Weight.News : WeightOf(w.Remark);
        if (Fights() && !w.Report && !(w.Remark.Warning is { } kind && Attention.IsAboutFight(kind))) return false;
        return _clock >= w.From && !IsJustTold(w.Topic) && Order.May(Voice.Advisor, weight) && (w.Remark.Warning is not null || !Busy() && (w.Report || !IsCommanding()))
            && (!IsAdvice(w.Remark.Text) || MayAdvise(w.Remark.Text)) && !(IsOnce(w.Remark.Text) && _advisor!.IsWar);
    }

    private void Tell(Waiting w)
    {
        var (remark, report, _, topic, theirs) = w;
        if (WeightOf(remark) == Weight.Alarm && !report) _explained.Add(remark.Warning!.Value);
        if (remark.Warning == WarningKind.ArmyComes && Lookout.Approaching(_state!, _player) is { Count: > 0 } armies)
            remark = remark with { Text = Advisor.Retimed(remark.Text, armies.Min(a => a.Seconds)) };
        Order.Tells(Voice.Advisor, topic);
        if (theirs) Order.Tells(Voice.Advisor, Attention.TheirThicket);
        if (Say(remark, report)) Order.Speaks(Voice.Advisor, report ? Weight.News : WeightOf(remark), Advisor.ReadingTicks(remark.Text) / (double)GameState.TicksPerSecond);
    }

    private void Drop(int at)
    {
        if (at < 0) return;
        var (remark, report, _, _, _) = _waiting[at];
        _waiting.RemoveAt(at);
        if (report) _advisor!.Withdraw(remark.Tick);
        // Det om ett larm står redan på larmet. Ett råd som är läst, följt eller på väg behöver ingen leta efter.
        if (WeightOf(remark) == Weight.Alarm) return;
        if (_advisor!.Lessons.FirstOrDefault(l => l.Text == remark.Text) is { } lesson && (_book.IsRead(lesson.Text) || _book.IsStanding(lesson.Text) || lesson.IsFollowed(_state!, _player) || lesson.IsOnItsWay(_state!, _player))) return;
        Missed(remark.Tick, remark.Text);
    }

    private static bool IsAboutLoge(Remark r) => r.Warning is WarningKind.RecruitsReady or WarningKind.RecruitsWithoutGear or WarningKind.GearWithoutRecruits;

    private static bool IsFirstTime(string? topic) => topic is not (null or Attention.Thicket or Attention.Battle);

    /// <summary>Händelsen som raden handlar om, eller null. Berättaren talar om samma händelser (Attention.TopicOf).</summary>
    private string? TopicOf(Remark r) => r.Warning is { } kind ? kind == WarningKind.ThicketJam ? Attention.Thicket : null
        : IsAboutTheirThicket(r.Text) ? Attention.Thicket : _advisor!.Firsts?.KeyOf(r.Text);

    /// <summary>Har berättaren just sagt vad som hände? Då får det gå en stund, så att spelaren hinner göra något åt det först.</summary>
    private bool IsJustTold(string? topic) => topic is Attention.Thicket or Attention.Battle && Order.Since(Voice.Narrator, topic) < Attention.Patience;

    /// <summary>Får rådet komma nu? Inte när det är för nära sist, och inte när han just har sagt samma sak om striden i snåret.</summary>
    private bool MayAdvise(string text) => _book.May(text) && (!IsAboutTheirThicket(text) || _book.IsStanding(text) || Order.Since(Voice.Advisor, Attention.TheirThicket) >= AdviceBook.Apart);

    private bool IsAboutTheirThicket(string text) => _advisor!.Lessons.Any(l => l.NeighbourInThicket == true && l.Text == text);

    /// <summary>Är raden ett av råden, som får komma igen men inte för ofta?</summary>
    private bool IsAdvice(string text) => _advisor!.Lessons.Any(l => l.Text == text);

    /// <summary>Är raden ett råd som bara sägs en gång? Rådgivaren har då redan glömt det (Advisor.Teach), så ingen annan minns det.</summary>
    private bool IsOnce(string text) => _advisor!.Lessons.Any(l => l.Once && l.Text == text);

    /// <summary>Har spelaren gett en grupp en order sedan dess? En reträtt är ingen marsch och har sin egen klocka.</summary>
    private bool HasActed(int tick) => _state!.Groups.Any(g => g.Owner == _player && !g.IsEmpty
        && (g.OrderedAt >= tick || g.RetreatReadyAt - _state.Data.Combat.Retreat.RestTicks >= tick));
}
