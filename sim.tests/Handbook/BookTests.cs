using System.Text.Json;
using System.Text.RegularExpressions;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Handbook;

namespace Hallonkriget.Sim.Tests.Handbook;

/// <summary>Texterna i data/handboken.json: att allt som finns i spelet har en, och att inget tal i dem är skrivet för hand.</summary>
public class BookTests
{
    internal static readonly Book Book = Book.Read(TestData.Game, TestData.Read);

    [Fact]
    public void EverythingInTheGameHasAText()
    {
        var missing = new List<string>();
        foreach (var b in TestData.Game.Buildings) if (Book.For(b) is not { Text.Length: > 0, Advice.Length: > 0 }) missing.Add(b.Id);
        foreach (var u in TestData.Game.Units) if (Book.For(u) is not { Text.Length: > 0, Strong.Length: > 0, Weak.Length: > 0 }) missing.Add(u.Id);
        foreach (var g in TestData.Game.Goods) if (Book.For(g).Length == 0) missing.Add(g.Id);
        foreach (var p in TestData.Game.Professions) if (Book.For(p).Length == 0) missing.Add(p.Id);
        Assert.True(missing.Count == 0, "Saknar text i data/handboken.json: " + string.Join(", ", missing));
    }

    [Fact]
    public void TheSpeedOfAUnitIsTheOneInTheData()
    {
        using var doc = JsonDocument.Parse(TestData.Read("units.json"));
        var speeds = doc.RootElement.GetProperty("units").EnumerateArray().Where(u => u.TryGetProperty("speed", out _))
            .ToDictionary(u => u.GetProperty("id").GetString()!, u => u.GetProperty("speed").GetInt32());
        foreach (var u in TestData.Game.Units.Where(u => u.Fixed is null)) Assert.Equal(speeds[u.Id], Book.Speed(u));
    }

    [Fact]
    public void AUnitHasTheNameItHasOnEachFarm()
    {
        string Names(string id) => string.Join(", ", Links.Names(TestData.Game.Units.Single(u => u.Id == id)).Select(n => $"{n.Camp}:{n.Name}"));
        Assert.Equal("Torpet:Krattkompaniet, Storgarden:Räfsbrigaden", Names("rafsbrigaden"));
        Assert.Equal("Torpet:Vedkatapulten", Names("vedkatapulten"));
        Assert.Equal(":Vedtraven", Names("vedtraven"));
    }

    /// <summary>Armén står efter gård: det som båda har en gång, och sedan det som bara den ena har. Den egna gården kommer först.</summary>
    [Fact]
    public void TheArmyIsSortedByFarm()
    {
        string Titles(Faction? own) => string.Join(", ", Links.Army(TestData.Game, own).Select(g => g.Title));
        Assert.Equal("Båda gårdarna, Bara på Torpet, Bara på Storgården, Vaktar gården", Titles(null));
        Assert.Equal(Titles(null), Titles(Faction.Torpet));
        Assert.Equal("Båda gårdarna, Bara på Storgården, Bara på Torpet, Vaktar gården", Titles(Faction.Storgarden));

        var groups = Links.Army(TestData.Game, null);
        Assert.Equal(TestData.Game.Units.Select(u => u.Index), groups.SelectMany(g => g.Units).Select(u => u.Index).Order());
        foreach (var g in groups) Assert.All(g.Units, u => Assert.Equal(g.Camp, Links.Camps(u.Faction, null) is { Count: 1 } only ? only[0] : null));
        Assert.All(groups[^1].Units, u => Assert.NotNull(u.Fixed));
    }

    /// <summary>Det båda gårdarna har visas med bådas utseende och berättelse, så båda måste finnas. Algot och Holger är ett par som de andra.</summary>
    [Fact]
    public void AUnitOnBothFarmsHasALookAndAStoryOnEach()
    {
        var both = Links.Army(TestData.Game, null)[0].Units;
        Assert.Contains(both, u => u.NameIn(Faction.Torpet) == "Algot" && u.NameIn(Faction.Storgarden) == "Holger");
        foreach (var u in both)
        {
            Assert.Equal(2, Links.Names(u).Count);
            Assert.NotEqual(u.LookOf(Faction.Torpet).Figure, u.LookOf(Faction.Storgarden).Figure);
            Assert.All(Enum.GetValues<Faction>(), f => Assert.NotEqual("", u.LookOf(f).Story));
        }
    }

    [Fact]
    public void TheOwnFarmComesFirst()
    {
        Assert.Equal(new[] { Faction.Torpet, Faction.Storgarden }, Links.Camps(FactionRule.Both, null));
        Assert.Equal(new[] { Faction.Storgarden, Faction.Torpet }, Links.Camps(FactionRule.Both, Faction.Storgarden));
        Assert.Equal(new[] { Faction.Torpet }, Links.Camps(FactionRule.Torpet, Faction.Storgarden));
    }

    /// <summary>En vara hör till den gård som både kan få tag i den och har nytta av den.</summary>
    [Fact]
    public void AGoodBelongsToTheFarmThatUsesIt()
    {
        FactionRule Owner(string id) => Links.Owner(TestData.Game, TestData.Game.GoodIndex(id));
        Assert.Equal(FactionRule.Both, Owner("rafsa"));
        Assert.Equal(FactionRule.Torpet, Owner("surrogatkaffe"));
        Assert.Equal(FactionRule.Storgarden, Owner("tralans"));
    }

    [Fact]
    public void NoTextIsAboutSomethingThatIsGone()
    {
        using var doc = JsonDocument.Parse(TestData.Read("handboken.json"));
        var known = new Dictionary<string, HashSet<string>>
        {
            ["hus"] = TestData.Game.Buildings.Select(b => b.Id).ToHashSet(),
            ["enheter"] = TestData.Game.Units.Select(u => u.Id).ToHashSet(),
            ["varor"] = TestData.Game.Goods.Select(g => g.Id).ToHashSet(),
            ["folk"] = TestData.Game.Professions.Select(p => p.Id).ToHashSet(),
        };
        var gone = new List<string>();
        foreach (var (part, ids) in known)
            foreach (var e in doc.RootElement.GetProperty(part).EnumerateObject()) if (!ids.Contains(e.Name)) gone.Add($"{part}.{e.Name}");
        Assert.True(gone.Count == 0, "Finns inte i spelet längre: " + string.Join(", ", gone));
    }

    /// <summary>Ett tal i en text ska hämtas ur datan, så att det följer med när datan ändras. Det som inte finns där skrivs {=1889}.</summary>
    [Fact]
    public void NoNumberIsWrittenByHand()
    {
        using var doc = JsonDocument.Parse(TestData.Read("handboken.json"));
        var words = new Regex(@"\d|\b(två|tre|fyra|fem|sex|sju|åtta|nio|tio|elva|tolv|tretton|fjorton|femton|sexton|sjutton|arton|nitton|tjugo|trettio|fyrtio|femtio|sextio|hundra)\b",
            RegexOptions.IgnoreCase);
        var found = new List<string>();
        void Look(JsonElement e, string path)
        {
            if (e.ValueKind == JsonValueKind.Object) foreach (var p in e.EnumerateObject()) Look(p.Value, path + "." + p.Name);
            if (e.ValueKind == JsonValueKind.Array) for (int i = 0; i < e.GetArrayLength(); i++) Look(e[i], $"{path}.{i}");
            if (e.ValueKind != JsonValueKind.String) return;
            string text = Regex.Replace(e.GetString()!, @"\{[^}]*\}|\bF\d\b", "");
            if (words.Match(text) is { Success: true } m) found.Add($"{path}: \"{m.Value}\" i \"{e.GetString()}\"");
        }
        foreach (var p in doc.RootElement.EnumerateObject())
            if (p.Name is not ("_kommentar" or "tangenter" or "grepp")) Look(p.Value, p.Name);
        Assert.True(found.Count == 0, "Tal som är skrivna för hand:\n" + string.Join("\n", found));
    }

    [Fact]
    public void NothingIsLeftUnfilled()
    {
        var texts = Book.Chapters.SelectMany(c => c.Lines.Append(c.Lead).Append(c.Title))
            .Concat(new[] { Book.People, Book.Screen, Book.Steps, Book.Advice }.SelectMany(l => l).SelectMany(e => new[] { e.Title, e.Text }))
            .Concat(Book.Colophon).Concat(Book.Chains.SelectMany(c => new[] { c.Title, c.Text }))
            .Concat(TestData.Game.Buildings.SelectMany(b => new[] { Book.For(b).Text, Book.For(b).Advice }));
        Assert.All(texts, t => { Assert.False(string.IsNullOrWhiteSpace(t)); Assert.DoesNotContain("{", t); Assert.DoesNotContain("  ", t); });
        Assert.Equal(10, Book.Advice.Count);
        Assert.Equal(4, Book.People.Count);
    }

    /// <summary>En rad om något som är avstängt i datan är borta ur boken, och kommer tillbaka när "off" tas bort.</summary>
    [Fact]
    public void ALineAboutSomethingThatIsOffIsLeftOut()
    {
        string File(string name) => name == "gubbarna.json" ? """{"abilities":[{"id":"klocka","off":true},{"id":"termos"},{"id":"pipa","off":false}]}""" : "{}";
        var n = new Numbers(TestData.Game, File, maps: 5);
        Assert.Null(n.InPlay("{finns:gubbarna.klocka}- Klockan"));
        Assert.Equal("- Termosen", n.InPlay("{finns:gubbarna.termos}- Termosen"));
        Assert.Equal("Pipan", n.InPlay("{finns:gubbarna.pipa}Pipan"));
        Assert.Equal("# Båda", n.InPlay("{finns:gubbarna.klocka,gubbarna.termos}# Båda"));
        Assert.Equal("Alltid {humor.tre}", n.InPlay("Alltid {humor.tre}"));
        foreach (string wrong in new[] { "{finns:gubbarna.inte}Nej", "{finns:gubbarna.klocka" }) Assert.Throws<GameDataException>(() => n.InPlay(wrong));
    }

    /// <summary>Varje plats, och allt som Algot och Holger kan göra, har en rad i boken. Den om något avstängt finns men syns inte.</summary>
    [Fact]
    public void EveryPlaceAndEveryTrickIsInTheBook()
    {
        using var places = JsonDocument.Parse(TestData.Read("platser.json"));
        using var heroes = JsonDocument.Parse(TestData.Read("gubbarna.json"));
        string about = string.Join("\n", Book.Chapter("platserna")!.Lines), men = string.Join("\n", Book.Chapter("gubbarna")!.Lines), all = TestData.Read("handboken.json");
        foreach (var p in places.RootElement.GetProperty("places").EnumerateArray()) Assert.Contains(p.GetProperty("name").GetString()!, about);
        foreach (var t in heroes.RootElement.GetProperty("abilities").EnumerateArray().Concat(heroes.RootElement.GetProperty("pocket").EnumerateArray()))
        {
            string id = t.GetProperty("id").GetString()!, name = t.GetProperty("name").GetString()!;
            Assert.Contains($"{{finns:gubbarna.{id}}}- {name}", all);
            bool off = t.TryGetProperty("off", out var o) && o.GetBoolean();
            Assert.True(men.Contains($"- {name}") != off, $"{name} är {(off ? "avstängd men står" : "med i spelet men står inte")} i boken");
        }
        // Algots apparat heter Vedmangeln där spelaren läser, fast id:t är vedslungan. Skolklockan säger vad den gör för spelaren.
        Assert.Contains("- Vedmangeln", men);
        Assert.DoesNotContain("slunga", men, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("slår inte tillbaka", men.Split('\n').Single(l => l.StartsWith("- Skolklockan")));
    }

    /// <summary>Gubbens kamrater finns bara i en match med platser. I en annan står det ingenting om dem i stegen eller kapitlen, utom i det om platserna.</summary>
    [Fact]
    public void TheGangIsOnlyInTheBookWhenItIsInTheMatch()
    {
        var book = Book;
        bool Named(string text) => text.Contains(" kamrater") || text.Contains("Kortgänget") || text.Contains("Jaktlaget");
        Assert.Contains(book.Steps, e => Named(e.Read(withPlaces: true)));
        Assert.DoesNotContain(book.Steps.Concat(book.Advice).Concat(book.Screen).Concat(book.People), e => Named(e.Read(withPlaces: false)));
        Assert.All(book.Chapters.Where(c => c.Id != "platserna"), c => Assert.DoesNotContain(c.Lines, Named));
    }

    /// <summary>
    /// Aron har frågat tre gånger hur det går till vid snåret. Allt om att vinna står på ett ställe, och de ord som inte hämtas ur datan
    /// ska stämma med den: halv fart, och att klockan börjar gå före den sista burken.
    /// </summary>
    [Fact]
    public void HowToWinIsOneChapter()
    {
        var rules = TestData.Game.Thicket!;
        Assert.Equal(50, rules.UnwindPercent);
        Assert.True(rules.JarsToStart < rules.Jars);
        string how = string.Join("\n", Book.Chapter("vinna")!.Lines);
        foreach (string said in new[] { "Tio minuter ensam vid snåret", "Tio burkar sylt", "vid den första burken, inte vid den tionde", "din bakåt i halv fart", "står klockorna still", "Algot och Holger räknas inte", "60 sekunder", "Uppdragen i kampanjen har egna mål" })
            Assert.Contains(said, how);
        Assert.All(Book.Chapters.Where(c => c.Id != "vinna"), c => Assert.DoesNotContain(c.Lines, l => l.Contains("burkar sylt") && l.Contains("minuter")));
        // Sikten är ett val för matchen, som platserna, och har ett eget avsnitt.
        Assert.Contains("sex rutor", string.Join("\n", Book.Chapter("sikten")!.Lines));
        Assert.DoesNotContain(Book.Chapter("regler")!.Lines, l => l.Contains("Bara det man ser") || l.Contains("vinna"));
    }

    /// <summary>Varje karta som går att välja i menyn (den har ett namn) står i handboken, och inga andra.</summary>
    [Fact]
    public void EveryMapIsInTheBook()
    {
        var files = Directory.GetFiles(Path.Combine(ArchitectureTests.RepoRoot(), "data", "maps"), "*.json").Select(Path.GetFileNameWithoutExtension);
        Assert.Equal(files.Where(id => TestData.Map(id!).Name.Length > 0).Order(), Book.Maps.Order());
    }

    [Theory]
    [InlineData("{units.rafsbrigaden.attack}", "units.json", "units", "rafsbrigaden", "attack")]
    [InlineData("{buildings.boden.storage}", "buildings.json", "buildings", "boden", "storage")]
    public void NumbersComeFromTheFile(string text, string file, string list, string id, string key)
    {
        using var doc = JsonDocument.Parse(TestData.Read(file));
        int expected = doc.RootElement.GetProperty(list).EnumerateArray().Single(e => e.GetProperty("id").GetString() == id).GetProperty(key).GetInt32();
        Assert.Equal(expected.ToString(), Read().Fill(text));
    }

    [Fact]
    public void NumbersCanBeWrittenInMoreThanOneWay()
    {
        // Egen data, så att provet inte bryr sig om vad spelets siffror är.
        string File(string name) => name == "humor.json" ? """{"en":1,"tre":3,"tid":180,"halv":150,"lista":[{"id":"a","n":[7,40]}]}""" : "{}";
        var n = new Numbers(TestData.Game, File, maps: 5);
        Assert.Equal("Tre och tre", n.Fill("{Ord:humor.tre} och {ord:humor.tre}"));
        Assert.Equal("var tredje, 3 minuter, tre minuter", n.Fill("var {ordning:humor.tre}, {minuter:humor.tid} minuter, {ord:minuter:humor.tid} minuter"));
        Assert.Equal("tre, två och en halv", n.Fill("{halvminuter:humor.tid}, {halvminuter:humor.halv}"));
        Assert.Equal("ett en", n.Fill("{ord:humor.en} {en:humor.en}"));
        Assert.Equal("7 fyrtio 1889", n.Fill("{humor.a.n.0} {ord:humor.lista.a.n.1} {=1889}"));
        Assert.Equal("5 fem", n.Fill("{antal.kartor} {ord:antal.kartor}"));
        Assert.Equal("[humor.tre=3] 4", n.Fill("{humor.tre} {=4}", (path, value) => $"[{path}={value}]"));
        foreach (string wrong in new[] { "{humor.inte}", "{humor.a}", "{inte.alls}", "{konstigt:humor.tre}", "{regel.inte}", "{humor.tre", "{minuter:humor.tre}", "{halvminuter:humor.tre}" })
            Assert.Throws<GameDataException>(() => n.Fill(wrong));
    }

    /// <summary>"Tre gånger så mycket humör" går bara att skriva när det är hela gånger. Annars ska det märkas, inte avrundas.</summary>
    [Fact]
    public void HowMuchMoreTheyLastOnABattlefieldIsNeverRounded()
    {
        static GameData With(int percent) => GameData.FromFiles(name => name == "slagfalt.json" ? $$"""{"mood_percent":{{percent}},"easy_mood_percent":60}""" : TestData.Read(name));
        Assert.Equal("fyra", new Numbers(With(400), TestData.Read, maps: 5).Fill("{ord:regel.slagfalt_ork}"));
        Assert.Throws<GameDataException>(() => new Numbers(With(250), TestData.Read, maps: 5).Fill("{ord:regel.slagfalt_ork}"));
    }

    /// <summary>Det som sägs om när folk blir hungriga stämmer med en riktig match: den första lämnar sitt arbete den minuten.</summary>
    [Fact]
    public void TheFirstHungryLeavesWhenTheBookSays()
    {
        int minute = Read().Lookup("regel.forsta_hungriga");
        var map = TestData.Map("grannarna");
        var state = GameState.NewMatch(MatchSetup.OnMap(1, map, TestData.Game, (Faction.Torpet, false), (Faction.Storgarden, false)));
        int eatAt = TestData.Game.Mood.EatAt;
        while (state.People.All(p => p.Mood > eatAt) && state.TickCount < 30 * 600) state.Tick(Array.Empty<Hallonkriget.Sim.Commands.Command>());
        Assert.InRange(state.TickCount / 600.0, minute - 0.75, minute + 0.75);
    }

    internal static Numbers Read() => new(TestData.Game, TestData.Read, Book.Maps.Count);

    [Fact]
    public void EveryHouseAndGoodIsInOneGroup()
    {
        Assert.Equal(Enumerable.Range(0, TestData.Game.Buildings.Count), Book.HouseGroups.SelectMany(g => g.Items).Order());
        Assert.Equal(Enumerable.Range(0, TestData.Game.Goods.Count), Book.GoodGroups.SelectMany(g => g.Items).Order());
    }
}
