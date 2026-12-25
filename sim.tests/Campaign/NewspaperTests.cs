using System.Text.Json;
using Hallonkriget.Game.Ui;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Campaign;

/// <summary>Tre Socknars Allehanda: ett nummer efter varje uppdrag, och annonser som bara säger det som hände (game/Ui/NewspaperWriter.cs).</summary>
public class NewspaperTests
{
    private static readonly string Json = TestData.Read("tidningen.json");
    private static readonly NewspaperWriter Paper = new(Json);

    private static readonly MissionResult Ordinary = new(20, 0, 0, Array.Empty<string>(), Array.Empty<string>());

    public static readonly TheoryData<string> All = new(TestData.Game.Campaign.Missions.Select(m => m.Id));

    private static string Ads(FrontPage page) => string.Join("\n", page.Adverts.Select(a => $"{a.Title}. {a.Text}"));

    private static int Words(string text) => text.Split(new[] { ' ', '\n' }, StringSplitOptions.RemoveEmptyEntries).Length;

    [Theory, MemberData(nameof(All))]
    public void EveryMissionHasItsOwnIssueShortEnoughToRead(string id)
    {
        var page = Paper.Write(id, null, war: false);
        foreach (var text in new[] { page.Name, page.Motto, page.Price, page.Date, page.Headline, page.Caption, page.Letter, page.Signed, page.Weather }.Concat(page.Story).Concat(page.Adverts.Select(a => a.Text)))
            Assert.False(string.IsNullOrWhiteSpace(text));
        Assert.InRange(page.Headline.Length, 10, 34);
        Assert.InRange(Words(string.Join(" ", page.Story)), 25, 60);
        Assert.All(page.Adverts, a => Assert.InRange(a.Text.Length, 10, 125));
        Assert.Equal(NewspaperWriter.Adverts, page.Adverts.Length);
    }

    [Fact]
    public void TheIssuesComeInOrderAndOnTheDaysThePaperIsPrinted()
    {
        var pages = TestData.Game.Campaign.Missions.Select(m => Paper.Write(m.Id, null, false)).ToList();
        Assert.Equal(pages.Select(p => p.Number).Order().Distinct(), pages.Select(p => p.Number));
        // Den 23 juni 1958 var en måndag, och tidningen kommer måndag, onsdag och fredag.
        string[] months = { "juni", "juli", "augusti", "september" };
        var first = new DateTime(1958, 6, 23);
        foreach (var p in pages)
        {
            var w = p.Date.Split(' ');
            var day = new DateTime(1958, 6 + Array.IndexOf(months, w[3]), int.Parse(w[2]));
            Assert.Equal(day.DayOfWeek switch { DayOfWeek.Monday => "Måndagen", DayOfWeek.Wednesday => "Onsdagen", DayOfWeek.Friday => "Fredagen", _ => "ingen tidning" }, w[0]);
            int days = (day - first).Days;
            Assert.Equal(73 + days / 7 * 3 + (days % 7) / 2, p.Number);
        }
    }

    [Theory, MemberData(nameof(All))]
    public void WithoutAResultThePaperClaimsNothingAboutIt(string id)
    {
        using var doc = JsonDocument.Parse(Json);
        var own = doc.RootElement.GetProperty("nummer").GetProperty(id).GetProperty("annonser").EnumerateArray().Select(a => a[1].GetString()).ToArray();
        Assert.Equal(own, Paper.Write(id, null, war: true).Adverts.Select(a => a.Text));
    }

    [Fact]
    public void TheAdvertsFollowHowItWent()
    {
        var lost = Paper.Write("flaskkavalleriet", Ordinary with { Home = 3, Lost = new[] { "hönshuset" } }, war: true);
        Assert.Contains("önshuset", lost.Adverts[^2].Text);
        Assert.Contains("tre", lost.Adverts[^1].Text.ToLower().Split(' ', ','));
        Assert.Contains("jölkpallen", Ads(Paper.Write("kaffebrist", Ordinary with { Minutes = 35, Took = new[] { "mjölkpallen" } }, war: true)));
        Assert.Contains("Fjorton", Ads(Paper.Write("mobilisering", Ordinary with { Minutes = 60, TheirHome = 14 }, war: true)));
        Assert.Contains("sju minuter", Ads(Paper.Write("midsommar", Ordinary with { Minutes = 7 }, war: false)));
        Assert.Contains("40 minuter", Ads(Paper.Write("midsommar", Ordinary with { Minutes = 40 }, war: false)));
    }

    /// <summary>Femte speltestet: samma skämt om kyrkklockan stod i två tidningar i rad.</summary>
    [Fact]
    public void TheSameJokeIsNotInTwoPapersInARow()
    {
        using var doc = JsonDocument.Parse(Json);
        var titles = doc.RootElement.GetProperty("nummer").EnumerateObject().ToDictionary(n => n.Name, n => n.Value.GetProperty("annonser").EnumerateArray().Select(a => a[0].GetString() + a[1].GetString()).ToHashSet());
        // Rubriken och slutet av raden säger vilken annons det är, vilka tal som än står i den.
        List<string> About(string id, MissionResult r) => Paper.Write(id, r, war: true).Adverts.Where(a => !titles[id].Contains(a.Title + a.Text)).Select(a => a.Title + a.Text[^12..]).ToList();
        var missions = TestData.Game.Campaign.Missions;
        for (int i = 1; i < missions.Count; i++)
            foreach (int minutes in new[] { 5, 6, 7, 95, 96, 97 })
            foreach (int next in new[] { 5, 6, 7, 95, 96, 97 })
            foreach (int home in new[] { 0, 1, 4, 14 })
                Assert.Empty(About(missions[i - 1].Id, Ordinary with { Minutes = minutes, Home = home }).Intersect(About(missions[i].Id, Ordinary with { Minutes = next, Home = home })));
    }

    [Fact]
    public void InPeaceNobodyHasStayedOutOfTheWar()
    {
        var calm = Paper.Write("prasten", Ordinary, war: false);
        Assert.Equal(Paper.Write("prasten", null, war: false).Adverts, calm.Adverts);
        Assert.NotEqual(calm.Adverts, Paper.Write("prasten", Ordinary, war: true).Adverts);
    }

    [Fact]
    public void NoAdvertIsEverLeftWithAGapOrLetIn()
    {
        foreach (var mission in TestData.Game.Campaign.Missions)
            for (int minutes = 1; minutes < 130; minutes += 3)
                foreach (int home in new[] { 0, 1, 2, 9, 10, 31 })
                {
                    var houses = home % 2 == 0 ? new[] { "boden" } : Array.Empty<string>();
                    var page = Paper.Write(mission.Id, new MissionResult(minutes, home, home * 2, houses, home > 9 ? houses : Array.Empty<string>()), mission.Neighbour is not null);
                    Assert.Equal(NewspaperWriter.Adverts, page.Adverts.Length);
                    Assert.Equal(page.Adverts.Length, page.Adverts.Select(a => a.Text).Distinct().Count());
                    Assert.DoesNotContain("{", Ads(page));
                }
    }

    [Fact]
    public void AHouseThatWasTakenBackIsNoNews()
    {
        var farm = new Farm();
        var memory = new MatchMemory(farm.State, 0);
        var shed = farm.State.PlaceForTest(1, farm.Data.Building("vedboden"), new TilePoint(20, 14));
        shed.CompleteAtOnce(Array.Empty<Hallonkriget.Sim.Data.GoodAmount>());
        var men = new List<Person>();
        for (int i = 0; i < 6; i++)
        {
            var p = farm.State.SpawnSoldier(0, farm.Data.Unit("rafsbrigaden"), new TilePoint(18 + i % 3, 18 + i / 3));
            p.MoodTimer = 100_000;
            men.Add(p);
        }
        farm.Run(2);
        foreach (int group in men.Select(p => p.Group).Distinct()) farm.Command(CommandType.AttackBuilding, group, shed.Id);
        for (int i = 0; i < 1500 && !shed.IsTaken; i++) { farm.Run(1); memory.Update(farm.State); }
        Assert.True(shed.IsTaken);

        var result = MissionResult.Of(farm.State, memory);
        Assert.Equal(new[] { NarratorLines.Small(shed.Def.Name) }, result.Took);
        Assert.Empty(result.Lost);
        Assert.Equal(0, result.Home);
        Assert.True(result.Minutes >= 1);
    }
}
