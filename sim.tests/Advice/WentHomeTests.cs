using Hallonkriget.Sim.Advice;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Advice;

/// <summary>
/// Arons första prov på telefonen: "När folk går hem och drar täcket över sig, är de då helt borta och måste utbildas på nytt?" Rådet
/// säger därför vilka som gick, och vad det betyder: den som arbetar är tillbaka efter vilan, soldaten är rekryt och djuret borta.
/// </summary>
public class WentHomeTests
{
    private static readonly GameData Data = TestData.Game;

    private static Advisor New(Faction faction = Faction.Torpet) => new(AdvisorLines.Parse(TestData.Read("radgivare.json"), faction), 0) { Chatter = false };

    /// <summary>En gård där ingen är hungrig utom de som testet säger.</summary>
    private static Farm Fed(out GameState s)
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        s = farm.State;
        foreach (var p in s.People) p.Mood = s.MaxMood(p);
        return farm;
    }

    private static void Tire(params Person[] people)
    {
        foreach (var p in people) p.Mood = p.MoodTimer = 1;
    }

    private static Person Worker(Farm farm, string profession) => farm.State.SpawnPerson(0, PersonRole.Worker, new TilePoint(12, 12), profession);

    private static Person[] Carriers(GameState s, int n) => s.People.Where(p => p.Owner == 0 && p.Role == PersonRole.Carrier).Take(n).ToArray();

    private static Person[] Soldiers(GameState s, string unit, int n) => Enumerable.Range(0, n).Select(i => s.SpawnSoldier(0, Data.Unit(unit), new TilePoint(14 + i, 14))).ToArray();

    private static List<Remark> Listen(Farm farm, Advisor advisor, int ticks)
    {
        var said = new List<Remark>();
        for (int i = 0; i < ticks; i++)
        {
            farm.Run(1);
            if (advisor.Update(farm.State) is { Warning: WarningKind.GaveUp } r) said.Add(r);
        }
        return said;
    }

    [Fact]
    public void TheAdvisorSaysWhoWentHomeAndThatTheyComeBack()
    {
        var farm = Fed(out var s);
        var advisor = New();
        Tire(Carriers(s, 2).Append(Worker(farm, "bagare")).ToArray());
        string text = Assert.Single(Listen(farm, advisor, 20)).Text;
        Assert.StartsWith("Bagaren och två bärare gick hem", text);
        Assert.Contains("tre minuter", text);
        Assert.Contains("läras upp på nytt", text);
        Assert.DoesNotContain("Logen", text);

        // Nästa gång är det den andra raden, och bagaren är en av två.
        Worker(farm, "bagare");
        Listen(farm, advisor, Advisor.GaveUpPause);
        Tire(Worker(farm, "bagare"));
        text = Assert.Single(Listen(farm, advisor, 20)).Text;
        Assert.StartsWith("En bagare", text);
        Assert.Contains("tre minuter", text);
    }

    [Fact]
    public void ASoldierWhoGoesHomeIsARecruitAndNeedsNewGear()
    {
        foreach (var (faction, name) in new[] { (Faction.Torpet, "Krattkompaniet"), (Faction.Storgarden, "Räfsbrigaden") })
        {
            var farm = Fed(out var s);
            var advisor = New(faction);
            Tire(Soldiers(s, "rafsbrigaden", 3));
            string text = Assert.Single(Listen(farm, advisor, 20)).Text;
            Assert.StartsWith($"Tre ur {name}", text);
            Assert.Contains("tre rekryter", text);
            Assert.Contains("Logen", text);
            Assert.Contains("tre minuter", text);
        }
    }

    /// <summary>Gick både folk och soldater hem sägs båda delarna.</summary>
    [Fact]
    public void WorkersAndSoldiersTogether()
    {
        var farm = Fed(out var s);
        Tire(Soldiers(s, "rafsbrigaden", 1).Concat(Carriers(s, 1)).Append(Worker(farm, "smed")).ToArray());
        string text = Assert.Single(Listen(farm, New(), 20)).Text;
        Assert.StartsWith("Smeden, en bärare och en ur Krattkompaniet gick hem", text);
        Assert.Contains("den som var soldat", text);
        Assert.Contains("rustas på nytt", text);
    }

    /// <summary>Ett djur kommer aldrig ut igen, vad de andra än gör.</summary>
    [Fact]
    public void AnAnimalDoesNotComeBack()
    {
        var farm = Fed(out var s);
        var advisor = New();
        Tire(Soldiers(s, "gasskvadronen", 2));
        string text = Assert.Single(Listen(farm, advisor, 20)).Text;
        Assert.StartsWith("Två gäss gick hem", text);
        Assert.Contains("nya", text);
        Assert.DoesNotContain("rekryt", text);
        Assert.DoesNotContain("minuter", text);
    }

    /// <summary>Går hela gården hem på en gång räcker det med de första, och hur många de andra är.</summary>
    [Fact]
    public void ManyTradesAtOnceCanStillBeRead()
    {
        var farm = Fed(out var s);
        Tire(new[] { "bagare", "smed", "mjolnare", "kokerska", "bonde", "snickare" }.Select(j => Worker(farm, j)).Concat(Carriers(s, 3)).ToArray());
        string text = Assert.Single(Listen(farm, New(), 20)).Text;
        Assert.StartsWith("Bagaren, smeden, mjölnaren och sex till gick hem", text);
    }

    /// <summary>Den första sägs genast. De som går den närmaste minuten kommer i en rad, och ingen glöms bort.</summary>
    [Fact]
    public void ThoseWhoGoRightAfterAreToldTogether()
    {
        var farm = Fed(out var s);
        var advisor = New();
        var carriers = Carriers(s, 4);
        Tire(carriers[0]);
        var said = Listen(farm, advisor, 30);
        Tire(carriers[1]);
        said.AddRange(Listen(farm, advisor, 40));
        Tire(carriers[2], carriers[3]);
        said.AddRange(Listen(farm, advisor, Advisor.GaveUpPause));
        Assert.Equal(2, said.Count);
        Assert.Contains("en bärare", said[0].Text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("tre bärare", said[1].Text, StringComparison.OrdinalIgnoreCase);
        Assert.InRange(said[1].Tick - said[0].Tick, Advisor.GaveUpPause, Advisor.GaveUpPause + 20);
    }

    /// <summary>Den som blir utkastad ur sitt hus går också hem, men det är inte hungern, och ingen har sagt åt spelaren att skaffa mat.</summary>
    [Fact]
    public void TheOneWhoLosesTheHouseIsNotHungry()
    {
        var farm = Fed(out var s);
        var bakery = farm.PlaceDone("bagarstugan", 20, 20);
        var baker = Worker(farm, "bagare");
        farm.RunUntil(() => bakery.HasWorker, 600, "bagaren på plats");
        // Ingen annan är i närheten, så det blir inget slagsmål som förklarar saken.
        foreach (var p in s.People) if (p.Owner == 0 && p != baker) (p.Job, p.Timer) = (PersonJob.Resting, 99999);
        s.SpawnGroupForTest(1, Data.Unit("rafsbrigaden"), 3, bakery.Entrance);
        var said = Listen(farm, New(), 1000);
        Assert.True(bakery.IsTaken, "Huset togs aldrig");
        Assert.True(baker.Job is PersonJob.ToHome or PersonJob.Resting);
        Assert.Empty(said);
    }

    /// <summary>På telefonen är det en liten ruta: två meningar, vilka och vad som händer sedan. Varannan gång sägs det att det behövs mat.</summary>
    [Theory]
    [InlineData(Faction.Torpet)]
    [InlineData(Faction.Storgarden)]
    public void ItIsToldInTwoShortSentences(Faction faction)
    {
        var lines = AdvisorLines.Parse(TestData.Read("radgivare.json"), faction).GaveUp;
        for (int then = 1; then < lines.Count; then++)
            for (int i = 0; i < lines[then].Length; i++)
            {
                string text = $"{lines[0][i]} {lines[then][i]}";
                Assert.Equal(2, text.Count(c => c == '.'));
                string read = text.Replace("{vilka}", "stenröjaren, vedhuggaren och sågaren").Replace("{Vilka}", "Stenröjaren, vedhuggaren och sågaren")
                    .Replace("{vila}", "tre minuter").Replace("{rekryter}", "tre rekryter");
                Assert.True(read.Length <= 140, $"{read.Length}: {read}");
                if (then < 4) Assert.Equal(i == 1, text.Contains("mer mat"));
                if (then < 4) Assert.Contains("{vila}", text);
            }
    }

    /// <summary>Vartenda yrke och förband har sina ord, i en och i flera.</summary>
    [Fact]
    public void EveryTradeAndCompanyHasItsWords()
    {
        foreach (var faction in new[] { Faction.Torpet, Faction.Storgarden })
        {
            var lines = AdvisorLines.Parse(TestData.Read("radgivare.json"), faction);
            foreach (var u in Data.Units.Where(u => u.AllowedFor(faction) && !u.Hero && u.Fixed is null))
                foreach (int n in new[] { 1, 3 })
                {
                    string text = WentHome.Company(lines.Companies, u, n);
                    Assert.DoesNotMatch(@"^$|[{}]", text);
                    if (n > 1) Assert.Contains("tre", text);
                }
        }
        string Many(string id) => Data.Professions[Data.ProfessionIndex(id)].Many;
        Assert.Equal(new[] { "Bagare", "Kokerskor", "Bönder", "Smeder", "Rekryter", "Fåraherdar", "Slåtterkarlar", "Maskinister", "Ladugårdspigor" },
            new[] { "bagare", "kokerska", "bonde", "smed", "rekryt", "faraherde", "slatterkarl", "maskinist", "ladugardspiga" }.Select(Many));
        // Det som inte slutar på -are böjs, så det måste stå i filen.
        Assert.All(Data.Professions, p => Assert.True(p.Many != p.Name || p.Name.EndsWith("are"), p.Name));
    }
}
