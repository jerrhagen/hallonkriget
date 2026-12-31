using System;
using System.Linq;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Advice;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Det som sägs när en strid är över: berättaren säger hur det gick (slag_slut i data/berattaren.json) och rådgivaren vad det
/// betyder (slaget i data/radgivare.json), och efter en förlust vid hallonsnåret vad som avgjorde (snaret_forlorat).
///
/// Utan Godot, så att den provas av sim.tests (Diary).
/// </summary>
public static class BattleReport
{
    /// <summary>Var det en strid att tala om? Att bärare blir bortjagade är ett överfall, och två som puttas är ingen nyhet.</summary>
    public static bool IsWorthTelling(Battle b) => b.Ours > 0 && b.Theirs > 0 && (b.OursHome + b.TheirsHome > 0 || b.Ours + b.Theirs >= 4);

    /// <summary>"14.10, vid rosteriet. Striden är över. Av våra gick nitton hem, av deras tolv. Grannen står kvar."</summary>
    public static string Tell(NarratorLines lines, Battle b, string clock)
    {
        string home = lines.Say(b.OursHome + b.TheirsHome == 0 ? "slag_hem.ingen" : "slag_hem.nagra", 0, ("vi", Few(b.OursHome)), ("de", Few(b.TheirsHome)));
        return lines.Say("slag_slut." + Holder(b), b.Tick / GameState.TicksPerSecond, ("tid", clock), ("plats", b.Place), ("hem", home));
    }

    /// <summary>
    /// Vad det betyder, i rådgivarens röst. voice är hans del av data/radgivare.json, och told hur många strider han har talat om förut: raderna
    /// går i tur och ordning. I sjätte speltestet valdes de av klockan, och samma rad kom tre strider i rad.
    /// </summary>
    public static string Explain(NarratorLines voice, GameState s, Battle b, byte me, int told) =>
        voice.Say("slaget." + Meaning(s, b, me), told, ("vilka", WhoWentHome(voice, s, b)), ("rekryter", b.MenHome.Count == 1 ? "en rekryt" : $"{NarratorLines.Word(b.MenHome.Count)} rekryter"),
            ("vila", WentHome.Minutes(s.Data.Mood.RestTicks)));

    /// <summary>"tolv ur Räfsbrigaden och tre ur Högaffelgardet", de flesta först. Är det fler förband än så blir de andra ett tal.</summary>
    private static string WhoWentHome(NarratorLines voice, GameState s, Battle b) => WentHome.Join(b.MenHome.GroupBy(u => u).OrderByDescending(g => g.Count()).ThenBy(g => g.Key)
        .Select(g => (voice.Say("forbanden." + s.Data.Units[g.Key].Id, g.Count() == 1 ? 0 : 1, ("antal", NarratorLines.Word(g.Count()))), g.Count())).ToList(), MostCompanies);

    /// <summary>Så många led får det bli om vilka som gick hem.</summary>
    private const int MostCompanies = 2;

    /// <summary>
    /// vunnet (vunnet_utan_gard när grannen inte har något hus att gå till), dyrt (vi höll platsen men förlorade fler), hemma, borta och emellan (vi förlorade, på vår mark, deras eller ingens), djuren (bara djur
    /// sprang hem, och de kommer inte tillbaka), gubben (bara han gick hem, och han är ute igen efter vilan), ganget (bara folk ur hans gäng, som också är ute igen efter vilan), ganget_stannar (likadant, men så sent att någon av dem inte hinner vila innan de slutar gå ut igen) eller jamnt. Vid hallonsnåret är det viktigaste vems klocka
    /// som går: snaret_vi, snaret_de och snaret_tomt när ingen står där, och ..._utan_sylt när den som står där inte har kokat sin första burk. Den som vann slaget kan ha jagat ut ur snåret eller gått hem och ätit.
    /// snaret_delat är när både vi och de är där, och snaret_de_bakat när de står där utan sylt: deras klocka står, men den vi har gått upp går bakåt.
    /// </summary>
    public static string Meaning(GameState s, Battle b, byte me)
    {
        if (IsAtThicket(s, b))
        {
            if (s.ThicketHolder == Sim.Map.GameMap.NoOwner) return StandsThere(s, o => !s.AreEnemies(o, me)) && StandsThere(s, o => s.AreEnemies(o, me)) ? "snaret_delat" : "snaret_tomt";
            bool theirs = s.AreEnemies(s.ThicketHolder, me);
            if (s.HasStartedJam(s.ThicketHolder)) return theirs ? "snaret_de" : "snaret_vi";
            return !theirs ? "snaret_vi_utan_sylt" : s.ThicketTicksLeft(me) < s.Data.Thicket!.HoldTicks ? "snaret_de_bakat" : "snaret_de_utan_sylt";
        }
        if (b.End == BattleEnd.Ours && b.OursHome <= b.TheirsHome)
            return s.Buildings.Any(h => s.AreEnemies(h.Owner, me) && !h.Def.IsWall && !h.IsTaken && h.Stage != BuildingStage.Ruined) ? "vunnet" : "vunnet_utan_gard";
        // Den som blir av med platsen har förlorat, också när lika många gick hem på båda sidor.
        bool lost = b.OursHome > 0 && (b.End == BattleEnd.Theirs || b.End == BattleEnd.Neither && b.OursHome > b.TheirsHome);
        if (!lost && b.End != BattleEnd.Ours) return "jamnt";
        if (b.MenHome.Count == 0) return b.HeroesHome > 0 && b.HeroesHome == b.OursHome ? "gubben" : b.GangHome > 0 && b.GangHome + b.HeroesHome == b.OursHome ? GangComesBack(s, me) ? "ganget" : "ganget_stannar" : "djuren";
        if (b.End == BattleEnd.Ours) return "dyrt";
        return IsNear(s, b, o => o == me) ? "hemma" : IsNear(s, b, o => s.AreEnemies(o, me)) ? "borta" : "emellan";
    }

    /// <summary>Hinner alla i gubbens gäng som gick hem vila och komma ut igen?</summary>
    private static bool GangComesBack(GameState s, byte me)
    {
        var home = s.People.Where(p => p.Owner == me && p.Unit >= 0 && s.Data.Units[p.Unit].Gang && p.Job is Sim.People.PersonJob.ToHome or Sim.People.PersonJob.Resting).ToList();
        return home.Count == 0 ? s.ComesBack() : home.TrueForAll(p => s.ComesBack(p));
    }

    /// <summary>
    /// Efter en förlust vid hallonsnåret: vad som avgjorde och vad man kan göra nästa gång, i rådgivarens röst. Det står på slutets bild.
    /// </summary>
    public static string LastWord(NarratorLines voice, GameState s, MatchMemory m)
    {
        var fight = Biggest(s, m);
        return voice.Say("snaret_forlorat." + WhyLost(s, m), 0, ("vi", NarratorLines.Word(m.TheyTookThicket?.Ours ?? 0)), ("de", NarratorLines.Word(m.TheyTookThicket?.Theirs ?? 0)),
            ("vi_slaget", NarratorLines.Word(fight?.Ours ?? 0)), ("de_slaget", NarratorLines.Word(fight?.Theirs ?? 0)));
    }

    /// <summary>
    /// Det tydligaste först: sylten (tiden var vår men inte burkarna) och gick (vi vann det sista slaget där och gick sedan därifrån). Kom de dit
    /// innan vi hade slagits där var vi sena: inga_man (vi hade ingen soldat då) eller fa_man (färre på hela gården än de var där). Sedan
    /// aldrig_dar, farre (vi förlorade det största slaget där, och var färre) och annars langst: de stod där längre än vi.
    /// </summary>
    public static string WhyLost(GameState s, MatchMemory m)
    {
        if (m.HadTheTime) return "sylten";
        var fights = m.Battles.Where(b => b.Ours > 0 && b.Theirs > 0 && IsAtThicket(s, b)).ToList();
        if (fights.Count > 0 && fights[^1] is { EndedAt: >= 0, End: BattleEnd.Ours }) return "gick";
        if (m.TheyTookThicket is { } first && (fights.Count == 0 || first.Tick < fights[0].Tick) && first.Ours < first.Theirs) return first.Ours == 0 ? "inga_man" : "fa_man";
        if (!m.HeldThicket && fights.Count == 0) return "aldrig_dar";
        return Biggest(s, m) is { End: not BattleEnd.Ours } big && big.Ours < big.Theirs ? "farre" : "langst";
    }

    private static Battle? Biggest(GameState s, MatchMemory m) =>
        m.Battles.Where(b => b.Ours > 0 && b.Theirs > 0 && IsAtThicket(s, b)).OrderByDescending(b => b.Ours + b.Theirs).ThenBy(b => b.Tick).FirstOrDefault();

    public static bool IsAtThicket(GameState s, Battle b) => s.HasThicketVictory && s.Thicket is { } t
        && b.At.X >= t.X0 - Near && b.At.X <= t.X1 + Near && b.At.Y >= t.Y0 - Near && b.At.Y <= t.Y1 + Near;

    /// <summary>Står det soldater från ett sådant läger i ringen? Den som bär kaffet håller ingen klocka, och inte Algot eller Holger.</summary>
    private static bool StandsThere(GameState s, Func<byte, bool> whose) => s.People.Any(p => p.Role == PersonRole.Soldier && p.Job == PersonJob.Soldiering
        && p.Unit >= 0 && s.Data.Units[p.Unit] is { Server: false, Household: false } && s.IsAtThicket(p.Tile) && whose(p.Owner));

    /// <summary>Så många rutor utanför snåret gäller striden fortfarande det.</summary>
    private const int Near = 5;

    /// <summary>Föll striden på ett sådant lägers mark, eller intill ett av dess hus?</summary>
    private static bool IsNear(GameState s, Battle b, Func<byte, bool> whose) => s.Map.OwnerAt(b.At) is var owner && owner != Sim.Map.GameMap.NoOwner && whose(owner) || s.Buildings.Any(h => whose(h.Owner) && !h.Def.IsWall
        && h.Stage != BuildingStage.Ruined && Math.Max(Math.Abs(h.Entrance.X - b.At.X), Math.Abs(h.Entrance.Y - b.At.Y)) <= 10);

    /// <summary>Den som håller platsen, som raderna i filerna heter.</summary>
    public static string Holder(Battle b) => b.End switch { BattleEnd.Ours => "vi", BattleEnd.Theirs => "de", BattleEnd.Both => "bada", _ => "ingen" };

    public static string Few(int n) => n == 0 ? "ingen" : NarratorLines.Word(n);
}
