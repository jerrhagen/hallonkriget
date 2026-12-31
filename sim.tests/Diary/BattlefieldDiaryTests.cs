using System.Text.RegularExpressions;
using Hallonkriget.Game.Ui;
using Hallonkriget.Sim.Advice;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Diary;

/// <summary>Efter ett slagfält: dagboken och berättaren talar om arméerna, och aldrig om hus som ingen hade.</summary>
public class BattlefieldDiaryTests
{
    private static readonly Command[] None = Array.Empty<Command>();
    private static readonly string Voices = TestData.Read("dagboken.json");
    private static readonly NarratorLines Narrator = NarratorLines.Parse(TestData.Read("berattaren.json"));

    private static GameState Start(string map, ulong seed, bool computers = true) => GameState.NewMatch(MatchSetup.OnMap(seed, TestData.Map(map), TestData.Game,
        TestData.Map(map).Starts.Select((_, i) => new PlayerSetup((Faction)(i % 2), computers)).ToArray()));

    /// <summary>Ett helt slag, sett från båda sidorna: sidan blir full, inget är halvskrivet, och ingen saknar något hus.</summary>
    [Theory]
    [InlineData("slagfaltet", 11)]
    [InlineData("slagfaltet", 12)]
    [InlineData("stora_slaget", 13)]
    public void ABattleFillsThePageWithoutHouses(string map, int seed)
    {
        var s = Start(map, (ulong)seed);
        int before = s.People.Count;
        var memories = s.Players.Select(p => new MatchMemory(s, p.Id)).ToArray();
        while (s.Winner < 0 && s.TickCount < 12_000)
        {
            s.Tick(None);
            foreach (var m in memories) m.Update(s);
        }
        Assert.True(s.Winner >= 0);
        for (int i = 0; i < memories.Length; i++)
        {
            var diary = new DiaryWriter(s, memories[i], Voices, Narrator, s.Winner, human: false);
            var lines = diary.Choose(t => 1 + t.Length / 54, 12);
            string page = string.Join("\n", lines), all = string.Join("\n", diary.Everything().Select(l => l.Text));
            Console.WriteLine($"--- {map}, frö {seed}, {diary.Title}\n{page}\n{diary.Verdict}\n{diary.Length()} {diary.Moral()}");
            Assert.InRange(lines.Count, 2, DiaryWriter.MostLines);
            Assert.All(diary.Everything(), l => Assert.DoesNotMatch(@"[{}]|  |\.\.|^\p{Ll}", l.Text));
            Assert.DoesNotMatch(@"[{}]", diary.Verdict + diary.Length() + diary.Moral());
            Assert.DoesNotMatch("byggde|[Bb]ygg|loge|förråd|gården|stugan|kök", all);
            // Så många som stod där från början, räknat ur dem som är kvar och dem som gick hem.
            Assert.Equal(before, s.Players.Sum(p => p.SoldiersLost + s.FightersLeft(p.Id)));
            if (i != s.Winner) Assert.NotNull(memories[i].BlowTo(i));
        }
    }

    /// <summary>Grannens armé bryter upp: det sägs en gång, med rätt väderstreck. Att ordna sina led är inget anfall.</summary>
    [Fact]
    public void TheArmyThatSetsOffIsAnnounced()
    {
        var s = Start("slagfaltet", 3, computers: false);
        var rakes = s.Groups.First(g => g.Owner == 1 && s.Data.Units[g.Unit].Id == "rafsbrigaden");
        var target = s.Groups.First(g => g.Owner == 0 && s.Data.Units[g.Unit].Id == "rafsbrigaden");
        Assert.Empty(Lookout.Approaching(s, 0));
        s.Tick(new[] { new Command(s.TickCount, 1, CommandType.MoveGroup, rakes.Id, rakes.Anchor.X - 5, rakes.Anchor.Y + 3) });
        Assert.Empty(Lookout.Approaching(s, 0));
        s.Tick(new[] { new Command(s.TickCount, 1, CommandType.AttackGroup, rakes.Id, target.Id) });
        var army = Assert.Single(Lookout.Approaching(s, 0));
        Assert.Equal((1, 18, -1), (army.Enemy, army.Men, army.House));
        Assert.InRange(army.Seconds, 20, 200);
        Assert.Empty(Lookout.Approaching(s, 1));
        Assert.True(new Lookout(0).Update(s, Lookout.Approaching(s, 0)) is { IsNew: true });
        Assert.Equal("öster", NarratorLines.QuarterOf(s, new TilePoint(70, 28), 0));
        Assert.Equal("väster", NarratorLines.QuarterOf(s, new TilePoint(15, 28), 1));
        // Flytta över mitten är också att komma.
        s.Tick(new[] { new Command(s.TickCount, 1, CommandType.MoveGroup, rakes.Id, 30, 28) });
        Assert.Single(Lookout.Approaching(s, 0));
    }

    /// <summary>Raderna som bara sägs på ett slagfält finns, och de nämner varken förråd eller gårdar.</summary>
    [Theory]
    [InlineData("anfall_pa_vag_falt")]
    [InlineData("spelare_ute_falt")]
    [InlineData("lagkamrat_ute_falt")]
    [InlineData("granne_ute_falt")]
    [InlineData("avgorandet_vinst_man")]
    [InlineData("avgorandet_forlust_man")]
    [InlineData("avgorandet_andra_man")]
    [InlineData("slut_falt_vinst")]
    [InlineData("slut_falt_forlust")]
    [InlineData("slut_falt_ute")]
    public void TheNarratorHasWordsForTheField(string key)
    {
        for (int i = 0; i < 4; i++)
        {
            string line = Narrator.Say(key, i, ("riktning", "norr"), ("namn", "Kalle"), ("Namn", "Kalle"), ("tid", "Måndag morgon"), ("tid_slut", "åtta minuter"), ("plats", "På sluttningen"), ("fiende", "grannen"));
            Assert.NotEqual("", line);
            Assert.DoesNotMatch(@"[{}]|förråd|gård", line);
        }
    }
}
