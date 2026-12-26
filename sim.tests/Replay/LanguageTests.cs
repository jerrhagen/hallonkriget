using System.Globalization;
using System.Text.RegularExpressions;
using Hallonkriget.Game.Net;
using Hallonkriget.Game.Ui;
using Hallonkriget.Sim.Advice;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;

namespace Hallonkriget.Sim.Tests.Replay;

/// <summary>
/// Samma match vilket språk datorn än står på: kontrollsummorna, reprisen, sparfilen och det rådgivaren säger. Då går det att spela mot
/// en engelsk dator från en svensk, och att läsa varandras filer. Inbjudan provas i net.tests.
/// </summary>
public class LanguageTests
{
    /// <summary>
    /// Olika på var sitt sätt: svenskan har ett annat minustecken och ett komma, turkiskan ett i utan prick, thailändskan en annan
    /// tideräkning och persiskan båda delarna. Det tomma är inget språk alls.
    /// </summary>
    public static readonly string[] Languages = { "", "sv-SE", "en-US", "tr-TR", "th-TH", "fa-IR" };

    private static T Speaking<T>(string language, Func<T> what)
    {
        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(language);
            return what();
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    /// <summary>Utan det här provar resten ingenting: med InvariantGlobalization är alla språk likadana, och det var så felet slank igenom.</summary>
    [Fact]
    public void TheTestsReallySpeakSwedish()
    {
        Assert.Equal("sv-SE", CultureInfo.CurrentCulture.Name);
        Assert.Equal("bil_\u221236", $"bil_{-36}");
        Assert.Equal("1,5", $"{1.5}");
        Assert.Equal(2569, Speaking("th-TH", () => int.Parse(new DateTime(2026, 12, 26).ToString("yyyy"), CultureInfo.InvariantCulture)));
    }

    [Fact]
    public void AMatchIsTheSameInEveryLanguage()
    {
        var all = Languages.Select(language => Speaking(language, Play)).ToArray();
        for (int i = 1; i < all.Length; i++)
        {
            Assert.Equal(all[0].Fingerprint, all[i].Fingerprint);
            Assert.Equal(all[0].Hash, all[i].Hash);
            Assert.Equal(all[0].Said, all[i].Said);
            Assert.True(all[0].Replay.AsSpan().SequenceEqual(all[i].Replay), $"reprisen blir en annan på {Languages[i]}");
            Assert.True(all[0].Save.AsSpan().SequenceEqual(all[i].Save), $"sparfilen blir en annan på {Languages[i]}");
        }
        Assert.NotEmpty(all[0].Said);

        // Filerna är desamma. Går de att läsa överallt?
        foreach (string language in Languages) Speaking(language, () =>
        {
            var (replay, moment) = SaveFile.Read(all[0].Save, TestData.Game);
            Assert.Equal(all[0].Hash, moment!.State.Hash());
            Assert.Equal(all[0].Hash, replay.Play(TestData.Game).Hash());
            Assert.Equal(all[0].Hash, Sim.Replay.Replay.FromBytes(all[0].Replay).Play(TestData.Game).Hash());
            return true;
        });
    }

    /// <summary>
    /// Spelets siffror skrivs utan språk, och då blir ett decimaltal 1.5 och inte 1,5. Ingenstans i gränssnittet visas ett i dag: talen är
    /// hela, och minustecknet på knapparna är skrivet för hand (Card.Count). Behövs ett ska det få ett ställe i Style som skriver det på
    /// svenska, och det här är till för att den som lägger dit det ska märka det. Mätarens rad i loggen läses av verktyg och är undantagen.
    /// </summary>
    [Fact]
    public void NoDecimalsReachThePlayerWithoutSomeoneDecidingHowTheyLook()
    {
        var decimals = new Regex(@"\{[^{}""]*:(F[1-9]|[NnCcEe]\d*|[Pp]\d*|[0#,]*\.[0#]+)[^{}""]*\}|\.ToString\(""(F[1-9]|N|P|[0#,]*\.[0#])");
        Assert.Matches(decimals, "$\"{part * 100:F1} %\"");
        Assert.Matches(decimals, "weight.ToString(\"0.0\")");
        Assert.DoesNotMatch(decimals, "$\"{part * 100:F0} % {(wide ? \"a\" : \"b\")}\"");
        string ui = Path.Combine(ArchitectureTests.RepoRoot(), "game", "Ui");
        var found = Directory.GetFiles(ui, "*.cs", SearchOption.AllDirectories)
            .SelectMany(f => File.ReadLines(f).Select((line, i) => (Where: $"{Path.GetFileName(f)}:{i + 1}", Line: line)))
            .Where(l => decimals.IsMatch(l.Line) && !l.Line.Contains("GD.Print")).Select(l => $"{l.Where} {l.Line.Trim()}");
        Assert.Empty(found);
    }

    private sealed record Played(ulong Fingerprint, ulong Hash, byte[] Replay, byte[] Save, List<string> Said);

    /// <summary>Tio minuter med speldatan och kartan lästa på det språket, och slumpade kommandon för spelaren mot en dator.</summary>
    private static Played Play()
    {
        var data = GameData.FromFiles(TestData.Read);
        string lines = TestData.Read("radgivare.json");
        var setup = MatchSetup.OnMap(1958, TestData.Map("grannarna"), data, (Faction.Torpet, false), (Faction.Storgarden, true)) with { Start = MatchStart.Quick };
        var state = GameState.NewMatch(setup);
        var moment = new SaveFile.Moment(state, new MatchMemory(state, 0), new Advisor(AdvisorLines.Parse(lines, Faction.Torpet), 0)
        {
            Lessons = Lesson.ParseMatch(lines, Faction.Torpet, data, state.Start), Firsts = new FirstTimes(lines, Faction.Torpet, 0),
        });
        var replay = Sim.Replay.Replay.For(setup);
        var random = new Stability.RandomCommands(7, percent: 6);
        var said = new List<string>();
        for (int t = 0; t < 10 * 600; t++)
        {
            IReadOnlyList<Command> commands = random.Next(state, p => p == 0);
            replay.Record(state.TickCount, commands);
            state.Tick(commands);
            moment.Memory.Update(state);
            if (moment.Advisor.Update(state) is { } remark) said.Add($"{remark.Tick} {remark.Text}");
            replay.AfterTick(state);
        }
        return new Played(data.Fingerprint, state.Hash(), replay.ToBytes(), SaveFile.Write(replay, moment), said);
    }
}
