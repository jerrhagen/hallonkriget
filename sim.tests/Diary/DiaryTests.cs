using System.Text.Json;
using System.Text.RegularExpressions;
using Hallonkriget.Game.Ui;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;
using Hallonkriget.Sim.Replay;

namespace Hallonkriget.Sim.Tests.Diary;

/// <summary>Dagboken efter matchen: den säger bara det som hände, i rätt röst (game/Ui/MatchMemory.cs och DiaryWriter.cs).</summary>
public class DiaryTests
{
    private static readonly string Voices = TestData.Read("dagboken.json");
    private static readonly NarratorLines Narrator = NarratorLines.Parse(TestData.Read("berattaren.json"));

    private static DiaryWriter Write(GameState s, MatchMemory m, int winner, bool human = false) => new(s, m, Voices, Narrator, winner, human);

    private static string All(DiaryWriter d) => string.Join("\n", d.Everything().Select(l => l.Text));

    private static List<Person> Soldiers(Farm farm, byte owner, string unit, int count, int x, int y)
    {
        var list = new List<Person>();
        for (int i = 0; i < count; i++)
        {
            var p = farm.State.SpawnSoldier(owner, farm.Data.Unit(unit), new TilePoint(x + i % 5, y + i / 5));
            p.MoodTimer = 100_000;
            list.Add(p);
        }
        return list;
    }

    private static Building House(Farm farm, byte owner, string id, int x, int y)
    {
        var b = farm.State.PlaceForTest(owner, farm.Data.Building(id), new TilePoint(x, y));
        b.CompleteAtOnce(Array.Empty<Hallonkriget.Sim.Data.GoodAmount>());
        return b;
    }

    private static void Run(Farm farm, int ticks, params MatchMemory[] memories)
    {
        for (int i = 0; i < ticks; i++)
        {
            farm.Run(1);
            foreach (var m in memories) m.Update(farm.State);
        }
    }

    /// <summary>Soldaterna går till huset och tar det.</summary>
    private static void Take(Farm farm, List<Person> men, Building house, params MatchMemory[] memories)
    {
        Run(farm, 2, memories);
        foreach (int group in men.Select(p => p.Group).Distinct()) farm.Command(CommandType.AttackBuilding, group, house.Id, player: men[0].Owner);
        for (int i = 0; i < 1500 && !house.IsTaken; i++) Run(farm, 1, memories);
        Assert.True(house.IsTaken);
    }

    [Fact]
    public void TenRakesTakeTheShedAndGetTheCreditNotTheGeese()
    {
        var farm = new Farm();
        var shed = House(farm, 1, "boden", 20, 10);
        House(farm, 0, "boden", 2, 2);
        var men = Soldiers(farm, 0, "rafsbrigaden", 10, shed.Entrance.X - 2, shed.Entrance.Y + 1);
        Soldiers(farm, 0, "gasskvadronen", 15, shed.Entrance.X - 2, shed.Entrance.Y + 3);
        MatchMemory ours = new(farm.State, 0), theirs = new(farm.State, 1);
        Take(farm, men, shed, ours, theirs);

        Assert.Equal(0, farm.State.Winner);
        var taken = Assert.Single(ours.Taken);
        Assert.Equal((10, "rafsbrigaden", true), (taken.Count, farm.Data.Units[taken.Unit].Id, taken.IsStorage));
        Assert.Equal(shed.Id, ours.BlowTo(1)!.House!.Building);

        // Sixten vann och Major förlorade, samma händelse.
        string sixten = All(Write(farm.State, ours, 0)), major = All(Write(farm.State, theirs, 0));
        foreach (string diary in new[] { sixten, major })
        {
            Assert.Contains("tio pysslingar med kratta", diary, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("boden", diary, StringComparison.OrdinalIgnoreCase);
        }
        // Ingen slogs, men hus togs: det är inte samma sak som att ingenting hände.
        Assert.Contains("Ingen stod i vägen", sixten);
        Assert.DoesNotContain("Ingen slog någon", sixten);
    }

    [Fact]
    public void AfterTheEndNothingMoreIsRemembered()
    {
        var farm = new Farm();
        var shed = House(farm, 1, "boden", 20, 10);
        House(farm, 0, "boden", 2, 2);
        var men = Soldiers(farm, 0, "rafsbrigaden", 5, shed.Entrance.X - 2, shed.Entrance.Y + 1);
        var memory = new MatchMemory(farm.State, 0);
        Take(farm, men, shed, memory);
        Assert.True(memory.IsOver);
        Soldiers(farm, 1, "rafsbrigaden", 5, men[0].Tile.X, men[0].Tile.Y + 2);
        Run(farm, 100, memory);
        Assert.Contains(farm.State.People, p => p.CombatTicks > 0 || p.Owner == 1 && p.Unit < 0);
        Assert.Empty(memory.Battles);
    }

    [Fact]
    public void ABattleCountsBothSidesAndThoseWhoWentHome()
    {
        var farm = new Farm();
        House(farm, 0, "boden", 2, 2);
        House(farm, 1, "boden", 34, 2);
        Soldiers(farm, 0, "hogaffelgardet", 6, 10, 15);
        // Fåglarna försvinner från kartan i samma tick som de ger upp. De var med ändå.
        Soldiers(farm, 1, "gasskvadronen", 5, 10, 17);
        var memory = new MatchMemory(farm.State, 0);
        Run(farm, 900, memory);

        var battle = Assert.Single(memory.Battles);
        Assert.Equal((5, 5), (battle.Theirs, battle.TheirsHome));
        Assert.Equal("gasskvadronen", farm.Data.Units[battle.TheirUnit].Id);
        Assert.InRange(battle.Ours, 1, 6);
        Assert.Equal(farm.State.Players[1].SoldiersLost, battle.TheirsHome);
        Assert.Contains("de var fem", All(Write(farm.State, memory, -1)));
    }

    /// <summary>När det har varit tyst en stund sägs det en gång hur det gick, vem som höll platsen och vad det betyder.</summary>
    [Fact]
    public void WhenABattleIsOverEverybodyIsTold()
    {
        var farm = new Farm();
        House(farm, 0, "boden", 2, 2);
        House(farm, 1, "boden", 34, 2);
        Soldiers(farm, 0, "hogaffelgardet", 8, 10, 15);
        var losers = Soldiers(farm, 1, "rafsbrigaden", 4, 10, 17);
        foreach (var p in losers) p.Mood = 15;
        MatchMemory ours = new(farm.State, 0), theirs = new(farm.State, 1);
        var told = new List<Battle>();
        var toldThem = new List<Battle>();
        for (int i = 0; i < 1500; i++)
        {
            Run(farm, 1, ours, theirs);
            told.AddRange(ours.JustEnded);
            toldThem.AddRange(theirs.JustEnded);
        }
        var battle = Assert.Single(told);
        Assert.Equal((BattleEnd.Ours, 0, 4), (battle.End, battle.OursHome, battle.TheirsHome));
        Assert.True(BattleReport.IsWorthTelling(battle));
        Assert.InRange(battle.EndedAt - battle.LastTick, 60, 80);
        Assert.Contains("Av våra gick ingen hem, av deras fyra.", BattleReport.Tell(Narrator, battle, "14.10"));
        Assert.Equal("vunnet", BattleReport.Meaning(farm.State, battle, 0));

        // Grannen hör samma sak från sitt håll.
        var lost = Assert.Single(toldThem);
        Assert.Equal((BattleEnd.Theirs, 4, 4), (lost.End, lost.OursHome, lost.MenHome.Count));
        Assert.Contains("Av våra gick fyra hem, av deras ingen.", BattleReport.Tell(Narrator, lost, "14.10"));
        Assert.Equal("emellan", BattleReport.Meaning(farm.State, lost, 1));
        // Och rådgivaren säger vilka det var, som logen kallar dem.
        Assert.Contains("Fyra ur Räfsbrigaden gick hem", BattleReport.Explain(NarratorLines.Parse(TestData.Read("radgivare.json"), "major"), farm.State, lost, 1, 0));
        Assert.Contains("Platsen hölls av de andra", All(Write(farm.State, theirs, -1)));
        Assert.Contains("Vi stod kvar", All(Write(farm.State, ours, -1)));
    }

    /// <summary>Två strider bredvid varandra är ett besked, när båda har tystnat. Blossar det upp igen räknas bara de nya.</summary>
    [Fact]
    public void FightsSideBySideAreOneReport()
    {
        var farm = new Farm();
        House(farm, 0, "boden", 2, 2);
        House(farm, 1, "boden", 34, 2);
        void Clash(int x, int y)
        {
            Soldiers(farm, 0, "hogaffelgardet", 6, x, y);
            foreach (var p in Soldiers(farm, 1, "rafsbrigaden", 3, x, y + 2)) p.Mood = 12;
        }
        Clash(4, 8);
        Clash(20, 24);
        var memory = new MatchMemory(farm.State, 0);
        var told = new List<Battle>();
        void Play(int ticks)
        {
            for (int i = 0; i < ticks; i++)
            {
                Run(farm, 1, memory);
                told.AddRange(memory.JustEnded.Where(BattleReport.IsWorthTelling));
            }
        }
        Play(1200);
        Assert.Equal(2, memory.Battles.Count);
        Assert.Equal((6, 0), (Assert.Single(told).TheirsHome, told[0].OursHome));

        foreach (var p in Soldiers(farm, 1, "rafsbrigaden", 2, 4, 10)) p.Mood = 12;
        Play(1200);
        Assert.Equal(2, told.Count);
        Assert.Equal(2, told[1].TheirsHome);
    }

    /// <summary>
    /// Sjunde speltestet: efter slagen jagade grannen bärare över gården, och gång på gång hette det "det har tystnat vid hallonsnåret, ingen
    /// gick hem" medan hans folk gick från hus till hus. När inget nytt har hänt soldaterna är det sagt. Och blossar det upp på ett
    /// annat ställe är det därifrån berättaren hör av sig: slaget om logen hette "vid bärplockarstugan".
    /// </summary>
    [Fact]
    public void TheAftermathIsNotANewBattleAndANewBattleIsWhereItIs()
    {
        var farm = new Farm();
        House(farm, 0, "boden", 2, 2);
        House(farm, 1, "boden", 34, 2);
        House(farm, 0, "bagarstugan", 6, 14);
        House(farm, 0, "vedboden", 22, 14);
        Soldiers(farm, 1, "hogaffelgardet", 6, 9, 19);
        foreach (var p in Soldiers(farm, 0, "rafsbrigaden", 3, 9, 17)) p.Mood = 12;
        var memory = new MatchMemory(farm.State, 0);
        var told = new List<Battle>();
        bool Until(Func<bool> done)
        {
            for (int i = 0; i < 900 && !done(); i++)
            {
                Run(farm, 1, memory);
                told.AddRange(memory.JustEnded.Where(BattleReport.IsWorthTelling));
            }
            return done();
        }
        Assert.True(Until(() => told.Count == 1));
        Assert.Equal(("vid bagarstugan", 3), (told[0].Place, told[0].OursHome));

        // En bärare som blir skrämd när allt är över: samma strid, men inget nytt att säga om den.
        var battle = Assert.Single(memory.Battles);
        var foe = farm.State.People.First(p => p.Owner == 1 && p.Role == PersonRole.Soldier);
        farm.State.SpawnPerson(0, PersonRole.Carrier, new TilePoint(foe.Tile.X, foe.Tile.Y - 1));
        Assert.True(Until(() => battle.EndedAt < 0), "ingen skrämde bäraren");
        Assert.True(Until(() => battle.EndedAt >= 0));
        Assert.Single(told);

        // Och tre till som går hem, tio rutor bort. Det hör ihop med det förra, men det är där det hände.
        Soldiers(farm, 1, "hogaffelgardet", 6, 18, 19);
        foreach (var p in Soldiers(farm, 0, "rafsbrigaden", 3, 18, 17)) p.Mood = 12;
        Assert.True(Until(() => told.Count == 2));
        Assert.Equal(("vid vedboden", 3), (told[1].Place, told[1].OursHome));
        // Dagboken minns var den började.
        Assert.Equal("vid bagarstugan", Assert.Single(memory.Battles).Place);
    }

    /// <summary>De två största förbanden nämns vid namn. Fler blir en lista som ingen hinner läsa.</summary>
    [Fact]
    public void ALostBattleNamesTheTwoBiggestCompanies()
    {
        var data = TestData.Game;
        var voice = NarratorLines.Parse(TestData.Read("radgivare.json"), "sixten");
        var s = new Farm().State;
        int rake = data.Unit("rafsbrigaden").Index, fork = data.Unit("hogaffelgardet").Index, sling = data.Unit("slangbellepojkarna").Index;
        string Told(params int[] home)
        {
            var b = new Battle { Tick = 0, Place = "", Foe = 1, At = new TilePoint(20, 20), End = BattleEnd.Theirs, OursHome = home.Length };
            b.MenHome.AddRange(home);
            return BattleReport.Explain(voice, s, b, 0, 0);
        }
        Assert.Contains("en ur Krattkompaniet gick hem", Told(rake));
        Assert.Contains("tre ur Krattkompaniet och två ur Dörrvakten gick hem", Told(fork, rake, rake, fork, rake));
        Assert.Contains("tre ur Krattkompaniet och tre till gick hem", Told(sling, fork, rake, rake, fork, rake));
    }

    /// <summary>
    /// Androids provspelning: när bara Algot gick hem ur en förlorad strid sade Sixten att fåglarna inte kommer ut igen. Gubben är varken
    /// djur eller rekryt. Han sover så länge som raden säger, och sedan är han ute igen.
    /// </summary>
    [Theory]
    [InlineData(0, "sixten", "Algot")]
    [InlineData(1, "major", "Holger")]
    public void WhenOnlyTheHeroWentHomeTheAdvisorTalksAboutHim(byte me, string voice, string name)
    {
        var s = GameState.NewMatch(MatchSetup.OnMap(1, TestData.Map("grannarna"), TestData.Game, new PlayerSetup(Faction.Torpet, false), new PlayerSetup(Faction.Storgarden, false)));
        var hero = s.People.Single(p => p.Owner == me && p.Unit >= 0 && s.Data.Units[p.Unit].Hero);
        var at = new TilePoint(hero.Tile.X, hero.Tile.Y + 6);
        Field.Put(s, hero, at);
        s.SpawnGroupForTest((byte)(1 - me), s.Data.Unit("rafsbrigaden"), 4, new TilePoint(at.X + 1, at.Y));
        hero.Mood = 5;
        var memory = new MatchMemory(s, me);
        var told = new List<Battle>();
        int lay = -1, up = -1;
        for (int i = 0; i < 4000 && up < 0; i++)
        {
            s.Tick([]);
            memory.Update(s);
            told.AddRange(memory.JustEnded);
            if (hero.Job == PersonJob.Resting && lay < 0) lay = s.TickCount;
            if (lay >= 0 && hero.Job != PersonJob.Resting) up = s.TickCount;
        }
        var battle = told[0];
        Assert.Equal((1, 1, 0), (battle.OursHome, battle.HeroesHome, battle.MenHome.Count));
        Assert.Equal("gubben", BattleReport.Meaning(s, battle, me));
        var lines = NarratorLines.Parse(TestData.Read("radgivare.json"), voice);
        for (int pick = 0; pick < 2; pick++)
        {
            string said = BattleReport.Explain(lines, s, battle, me, pick);
            Assert.Contains(name, said);
            Assert.Contains("sover i tre minuter", said);
            Assert.DoesNotContain("rekryt", said);
        }
        Assert.InRange(up - lay, 1790, 1801);
    }

    /// <summary>Gick andra också hem är det dem raden handlar om: soldaterna ska rustas, och djuren kommer inte ut igen.</summary>
    [Fact]
    public void WhenOthersWentHomeWithTheHeroTheAdvisorTalksAboutThem()
    {
        var s = new Farm().State;
        string Means(int home, int heroes, params int[] men)
        {
            var b = new Battle { Tick = 0, Place = "", Foe = 1, At = new TilePoint(20, 20), End = BattleEnd.Theirs, OursHome = home, HeroesHome = heroes };
            b.MenHome.AddRange(men);
            return BattleReport.Meaning(s, b, 0);
        }
        Assert.Equal(("gubben", "djuren", "djuren", "emellan"), (Means(1, 1), Means(3, 1), Means(2, 0), Means(2, 1, 0)));
    }

    /// <summary>Vid snåret är frågan vem som står kvar där, inte vems mark det är.</summary>
    [Fact]
    public void AtTheThicketTheAdvisorTalksAboutTheThicket()
    {
        var s = GameState.NewMatch(MatchSetup.OnMap(1, TestData.Map("grannarna"), TestData.Game, new PlayerSetup(Faction.Torpet, false), new PlayerSetup(Faction.Storgarden, false)));
        Assert.True(s.HasThicketVictory);
        var t = s.Thicket!.Value;
        var there = new TilePoint((t.X0 + t.X1) / 2, (t.Y0 + t.Y1) / 2);
        string For(byte me, TilePoint at, BattleEnd end) => BattleReport.Meaning(s, new Battle { Tick = 0, Place = "", Foe = (byte)(1 - me), At = at, End = end, OursHome = 2, MenHome = { 0, 0 }, TheirsHome = 3 }, me);
        string At(TilePoint at, BattleEnd end) => For(0, at, end);
        // Femte speltestet: "vi står i hallonen", när de som vann hade jagat ut ur snåret eller gått hem och ätit och klockan stod.
        foreach (var end in new[] { BattleEnd.Ours, BattleEnd.Theirs, BattleEnd.Neither, BattleEnd.Both }) Assert.Equal("snaret_tomt", At(there, end));
        s.SpawnGroupForTest(0, TestData.Game.Unit("rafsbrigaden"), 2, there);
        for (int i = 0; i < 20; i++) s.Tick([]);
        // Klockan går först när den som står där har kokat en burk.
        Assert.Equal(("snaret_vi_utan_sylt", "snaret_de_utan_sylt"), (For(0, there, BattleEnd.Ours), For(1, there, BattleEnd.Theirs)));
        s.Players[0].Produced[TestData.Game.GoodIndex("sylt")]++;
        Assert.Equal(("snaret_vi", "snaret_de"), (For(0, there, BattleEnd.Ours), For(1, there, BattleEnd.Theirs)));
        // Sjunde speltestet: "klockan står" när grannen höll snåret utan sylt. Hans står, men den vi hade gått upp gick bakåt.
        s.Players[0].Produced[TestData.Game.GoodIndex("sylt")] = 0;
        s.Players[1].Produced[TestData.Game.GoodIndex("sylt")] = 1;
        s.Players[1].ThicketTicks = 3000;
        Assert.Equal(("snaret_vi_utan_sylt", "snaret_de_bakat"), (For(0, there, BattleEnd.Ours), For(1, there, BattleEnd.Theirs)));
        // Och "skicka in några och låt dem stanna" när åtta av våra stod där: en av grannens var kvar i andra änden.
        s.SpawnGroupForTest(1, TestData.Game.Unit("rafsbrigaden"), 1, new TilePoint(t.X0, t.Y0));
        for (int i = 0; i < 10; i++) s.Tick([]);
        Assert.Equal(GameMap.NoOwner, s.ThicketHolder);
        Assert.Equal(("snaret_delat", "snaret_delat"), (For(0, there, BattleEnd.Ours), For(1, there, BattleEnd.Theirs)));
        Assert.Equal("vunnet", At(s.Buildings[0].Entrance, BattleEnd.Ours));
        Assert.Equal("hemma", At(s.Buildings[0].Entrance, BattleEnd.Theirs));
        Assert.Equal("borta", At(s.Buildings.First(b => b.Owner == 1).Entrance, BattleEnd.Theirs));
    }

    /// <summary>Uppdrag 7: en förlorad strid vid snåret, långt från båda gårdarna, hette "det var deras gård och de var hemma".</summary>
    [Fact]
    public void ALostBattleBetweenTheFarmsIsNotAtTheirFarm()
    {
        var s = GameState.NewMatch(MatchSetup.ForMission(TestData.Game.Campaign.Find("hallonsnaret")!, TestData.Game));
        string At(TilePoint at) => BattleReport.Meaning(s, new Battle { Tick = 0, Place = "", Foe = 1, At = at, End = BattleEnd.Theirs, OursHome = 5, MenHome = { 0, 0, 0, 0, 0 }, TheirsHome = 2 }, 0);
        var hold = s.Mission!.Mission.Goals.Single(g => g.Kind == Sim.Campaign.GoalKind.Hold).At;
        Assert.Equal("emellan", At(hold));
        Assert.Equal("hemma", At(s.Buildings.First(b => b.Owner == 0).Entrance));
    }

    /// <summary>
    /// Uppdrag 5 och 7: "vill du ta något av grannen är det nu", fast hans drängar kommer utifrån och han inte har ett enda hus på
    /// kartan. Detsamma när det sista av dem är taget eller rivet.
    /// </summary>
    [Fact]
    public void NobodyIsSentToANeighbourWithoutHouses()
    {
        string Won(GameState s) => BattleReport.Meaning(s, new Battle { Tick = 0, Place = "", Foe = 1, At = s.Buildings[0].Entrance, End = BattleEnd.Ours, OursHome = 1, MenHome = { 0 }, TheirsHome = 4 }, 0);
        foreach (string id in new[] { "kalla_natter", "hallonsnaret" })
            Assert.Equal("vunnet_utan_gard", Won(GameState.NewMatch(MatchSetup.ForMission(TestData.Game.Campaign.Find(id)!, TestData.Game))));
        Assert.Equal("vunnet", Won(GameState.NewMatch(MatchSetup.ForMission(TestData.Game.Campaign.Find("mobilisering")!, TestData.Game))));

        var farm = new Farm();
        var shed = House(farm, 1, "boden", 20, 10);
        Assert.Equal("vunnet", Won(farm.State));
        farm.Command(CommandType.Demolish, shed.Id, player: 1);
        farm.Run(GameState.TicksPerSecond * 60);
        Assert.Equal("vunnet_utan_gard", Won(farm.State));
    }

    /// <summary>
    /// Femte speltestet: två matcher förlorades vid snåret, och på slutet stod bara "Spela igen". Rådgivaren säger en sak om vad som
    /// avgjorde, och bara det som har hänt.
    /// </summary>
    [Fact]
    public void AfterALossAtTheThicketTheAdvisorSaysWhatDecidedIt()
    {
        TilePoint here = new(48, 19), away = new(20, 30);
        string Lost(Action<GameState, Action<int>> play)
        {
            var s = GameState.NewMatch(MatchSetup.OnMap(3, TestData.Map("grannarna"), TestData.Game, (Faction.Torpet, false), (Faction.Storgarden, false)) with { Victory = VictoryRule.ThicketOrStores });
            var memory = new MatchMemory(s, 0);
            void Play(int ticks)
            {
                for (int i = 0; i < ticks && s.Winner < 0; i++)
                {
                    foreach (var p in s.People) if (p.Role == PersonRole.Soldier && p.Mood > 20) p.Mood = s.MaxMood(p);
                    s.Tick(Array.Empty<Command>());
                    memory.Update(s);
                }
            }
            play(s, Play);
            // Resten av matchen: grannen ensam i snåret med sylten kokad.
            s.Tick(s.Groups.Where(g => g.Owner == 0 && g.Members.Count > 0).Select(g => new Command(s.TickCount, 0, CommandType.MoveGroup, g.Id, away.X, away.Y)).ToArray());
            // Rasten börjar efter tio minuter, och då står alla still en minut.
            Play(1500);
            Men(s, 1, 9, here);
            s.Players[1].Produced[s.Data.GoodIndex("sylt")] = s.Data.Thicket!.Jars;
            Play(4 * s.Data.Thicket.HoldTicks);
            Assert.True(s.WonAtThicket && s.Winner == 1);
            string why = BattleReport.WhyLost(s, memory);
            foreach (string voice in new[] { "sixten", "major" })
                Assert.DoesNotMatch(@"^$|[{}]", BattleReport.LastWord(NarratorLines.Parse(TestData.Read("radgivare.json"), voice), s, memory));
            return why;
        }
        void Men(GameState s, byte owner, int count, TilePoint at) => s.SpawnGroupForTest(owner, s.Data.Unit("rafsbrigaden"), count, at);

        Assert.Equal("inga_man", Lost((s, play) => play(20)));
        Assert.Equal("fa_man", Lost((s, play) =>
        {
            Men(s, 0, 3, away);
            Men(s, 1, 6, here);
            play(20);
        }));
        Assert.Equal("aldrig_dar", Lost((s, play) =>
        {
            Men(s, 0, 12, away);
            play(20);
        }));
        Assert.Equal("sylten", Lost((s, play) =>
        {
            Men(s, 0, 12, here);
            play(s.Data.Thicket!.HoldTicks + 20);
        }));
        Assert.Equal("gick", Lost((s, play) =>
        {
            Men(s, 0, 12, here);
            play(20);
            Men(s, 1, 3, new(48, 21));
            foreach (var p in s.People) if (p.Owner == 1 && p.Role == PersonRole.Soldier) p.Mood = 15;
            play(600);
        }));
        Assert.Equal("farre", Lost((s, play) =>
        {
            Men(s, 0, 4, here);
            play(20);
            foreach (var p in s.People) if (p.Owner == 0 && p.Role == PersonRole.Soldier) p.Mood = 15;
            Men(s, 1, 10, new(48, 21));
            play(600);
        }));
    }

    /// <summary>Varje utgång har en hel rad hos berättaren och hos båda rådgivarna.</summary>
    [Fact]
    public void EveryOutcomeHasItsLines()
    {
        foreach (string holder in new[] { "vi", "de", "bada", "ingen" })
            for (int pick = 0; pick < 2; pick++)
                Assert.DoesNotMatch(@"^$|[{}]", Narrator.Say("slag_slut." + holder, pick, ("tid", "14.10"), ("plats", "vid kvarnen"), ("hem", "Ingen gick hem.")));
        foreach (string voice in new[] { "sixten", "major" })
        {
            var lines = NarratorLines.Parse(TestData.Read("radgivare.json"), voice);
            foreach (string meaning in new[] { "vunnet", "vunnet_utan_gard", "dyrt", "hemma", "borta", "emellan", "djuren", "gubben", "ganget", "ganget_stannar", "jamnt", "snaret_vi", "snaret_de", "snaret_tomt", "snaret_delat", "snaret_vi_utan_sylt", "snaret_de_utan_sylt", "snaret_de_bakat" })
                for (int pick = 0; pick < 2; pick++)
                    Assert.DoesNotMatch(@"^$|[{}]", lines.Say("slaget." + meaning, pick, ("vilka", "tre ur Räfsbrigaden"), ("rekryter", "tre rekryter"), ("vila", "tre minuter")));
        }
    }

    [Fact]
    public void WithoutPancakesThereIsNoMentionOfPancakes()
    {
        var farm = new Farm();
        var diary = Write(farm.State, new MatchMemory(farm.State, 0), 0);
        Assert.Equal("", diary.Moral());
        Assert.DoesNotContain("pannkak", All(diary));
        Assert.Contains("Ingen slog någon", All(diary));

        int cakes = farm.G("pannkakor");
        farm.State.Players[1].Eaten[cakes] = 3;
        Assert.StartsWith("De åt fler pannkakor", diary.Moral());
        farm.State.Players[0].Eaten[cakes] = 3;
        Assert.StartsWith("Lika många pannkakor", diary.Moral());
        farm.State.Players[0].Eaten[cakes] = 4;
        Assert.StartsWith("Vi åt flest", diary.Moral());
    }

    [Fact]
    public void AHouseThatWasUsedIsNotCalledUnused()
    {
        var farm = new Farm(start: new TilePoint(2, 2));
        var memory = new MatchMemory(farm.State, 0);
        var site = farm.Place("kvarnen", 10, 8);
        for (int i = 0; i < 9000 && site.Stage == BuildingStage.Construction; i++) Run(farm, 1, memory);
        Assert.Equal(BuildingStage.Done, site.Stage);
        Assert.Equal("Kvarnen", memory.FirstHouse?.Name);
        // Den som just har blivit klar har inte haft tid att användas.
        const string unused = "kvarnen också|till ingen nytta var kvarnen";
        Assert.DoesNotMatch(unused, All(Write(farm.State, memory, 0)));
        Run(farm, 4000, memory);
        Assert.Matches(unused, All(Write(farm.State, memory, 0)));
        farm.State.Players[0].Produced[farm.G("mjol")] = 1;
        Assert.DoesNotMatch(unused, All(Write(farm.State, memory, 0)));
    }

    /// <summary>Det udda spelaren har gjort får en egen rad (docs/gomt.md), men bara när det har hänt.</summary>
    [Fact]
    public void OddHabitsAreWrittenDown()
    {
        var farm = new Farm();
        var memory = new MatchMemory(farm.State, 0);
        const string odd = "älg|hönshus|klick|[Ll]oge";
        Assert.DoesNotMatch(odd, All(Write(farm.State, memory, 0)));

        for (int i = 0; i < 9; i++) House(farm, 0, "honshuset", 2 + i % 5 * 4, 2 + i / 5 * 5);
        House(farm, 1, "honshuset", 30, 2);
        memory.Pokes = 99;
        Assert.DoesNotMatch(odd, All(Write(farm.State, memory, 0)));

        House(farm, 0, "honshuset", 2, 14);
        memory.Pokes = 100;
        memory.ElkAt = 12000;
        string diary = All(Write(farm.State, memory, 0));
        Assert.Contains("Tio hönshus", diary, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("100 gånger", diary);
        Assert.Contains("älg", diary, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotMatch("[Ll]oge", diary);
    }

    /// <summary>Den som aldrig byggde någon loge får höra det, men först när kriget har varat så länge att det var ett val.</summary>
    [Fact]
    public void ALongWarWithoutBarracksIsNoticed()
    {
        var farm = new Farm();
        var memory = new MatchMemory(farm.State, 0);
        Run(farm, DiaryWriter.LongWar, memory);
        Assert.Matches("[Ll]oge", All(Write(farm.State, memory, 0)));
        var barracks = House(farm, 0, "logen", 10, 10);
        Assert.DoesNotMatch("[Ll]oge", All(Write(farm.State, memory, 0)));
        Assert.True(barracks.Def.Barracks);
    }

    /// <summary>
    /// Arons första hela match på telefonen: Algot stod ensam mot åtta, och det hette "Det stora slaget. Vi var en och de var åtta. Av våra
    /// gick en hem, och av deras en. De stod kvar, och vi gick hem." Den som står ensam nämns vid namn, och samma sak sägs en gång.
    /// </summary>
    [Fact]
    public void OneAgainstManyIsToldByNameAndIsNotTheBigBattle()
    {
        var farm = new Farm();
        House(farm, 0, "boden", 2, 2);
        House(farm, 1, "boden", 34, 2);
        Soldiers(farm, 0, "gubben", 1, 10, 15);
        Soldiers(farm, 1, "rafsbrigaden", 8, 10, 17);
        MatchMemory ours = new(farm.State, 0), theirs = new(farm.State, 1);
        for (int i = 0; i < 3000 && (ours.Battles.Count == 0 || ours.Battles[0].EndedAt < 0); i++) Run(farm, 1, ours, theirs);
        var battle = Assert.Single(ours.Battles);
        Assert.Equal((1, 1, BattleEnd.Theirs), (battle.Ours, battle.OursHome, battle.End));

        string sixten = Assert.Single(Write(farm.State, ours, -1).Everything(), l => l.Text.Contains("ensam mot")).Text;
        Assert.Contains("Algot", sixten);
        Assert.Contains($"ensam mot {NarratorLines.Word(battle.Theirs)} av dem", sixten);
        Assert.Contains("Sedan gick vi hem tillsammans", sixten);
        // Den som är ensam och har gått hem har inte kvar platsen, och det behöver inte sägas.
        Assert.DoesNotContain("De stod kvar", sixten);
        Assert.DoesNotMatch("stora slaget|Vi var en|av våra", All(Write(farm.State, ours, -1)));

        // Från andra sidan: en som kom ensam.
        string major = All(Write(farm.State, theirs, -1));
        Assert.Contains("Algot kom ensam mot", major);
        Assert.DoesNotMatch("[Ss]lagsmål|Deras: en", major);
    }

    /// <summary>Tre mot fyra är ett bråk. Det stora slaget är det när många är med på båda sidor.</summary>
    [Theory]
    [InlineData(3, 4, false)]
    [InlineData(9, 9, true)]
    public void ASmallFightIsNotTheBigBattle(int ours, int theirs, bool big)
    {
        var farm = new Farm();
        House(farm, 0, "boden", 2, 2);
        House(farm, 1, "boden", 34, 2);
        Soldiers(farm, 0, "rafsbrigaden", ours, 10, 15);
        Soldiers(farm, 1, "rafsbrigaden", theirs, 10, 17);
        MatchMemory mine = new(farm.State, 0), yours = new(farm.State, 1);
        for (int i = 0; i < 6000 && (mine.Battles.Count == 0 || mine.Battles[0].EndedAt < 0); i++) Run(farm, 1, mine, yours);
        Assert.Equal((ours, theirs), (mine.Battles[0].Ours, mine.Battles[0].Theirs));
        string sixten = All(Write(farm.State, mine, -1)), major = All(Write(farm.State, yours, -1));
        Assert.Equal((big, big), (sixten.Contains("stora slaget"), Regex.IsMatch(major, "Stort slagsmål|största slagsmålet")));
        Assert.Equal((!big, !big), (sixten.Contains("bråk"), major.Contains("Mindre slagsmål")));
    }

    /// <summary>Vad raden före har sagt behöver inte sägas igen: dagen (den står överst på sidan), vilka det var och var det hände.</summary>
    [Fact]
    public void WhatThePageHasSaidIsNotSaidAgain()
    {
        // Provet gäller orden när två hus tas strax efter varandra, så här tas de på tjugo sekunder.
        var quick = GameData.FromFiles(name => name == "units.json" ? Regex.Replace(TestData.Read(name), "\"(capture_seconds|capture_store_seconds)\": \\d+", "\"$1\": 20") : TestData.Read(name));
        var farm = new Farm(data: quick);
        var barn = House(farm, 0, "vedboden", 20, 10);
        var shed = House(farm, 0, "boden", 20, 18);
        House(farm, 1, "boden", 2, 2);
        var men = Soldiers(farm, 1, "rafsbrigaden", 5, barn.Entrance.X - 2, barn.Entrance.Y + 1);
        MatchMemory ours = new(farm.State, 0), theirs = new(farm.State, 1);
        Take(farm, men, barn, ours, theirs);
        Take(farm, men, shed, ours, theirs);

        var lines = Write(farm.State, ours, 1).Choose(_ => 1, 14);
        string first = lines.Single(l => l.Contains("vedboden")), last = lines.Single(l => l.Contains(" boden"));
        Assert.Contains("fem man med räfsa", first, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("på morgonen", first, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("man med räfsa", last);
        Assert.Matches(@"kom de (en stund|två timmar) senare|^(En stund|Två timmar) senare gick de ", last);
        Assert.DoesNotContain("måndag", string.Join(" ", lines), StringComparison.OrdinalIgnoreCase);

        // Major tog dem, och säger vi. Klockslagen är hans, men dagen står redan överst.
        lines = Write(farm.State, theirs, 1).Choose(_ => 1, 14);
        Assert.Matches(@"^\d\d\.\d\d\. Fem man med räfsa tog vedboden", lines.Single(l => l.Contains("vedboden")));
        Assert.Matches(@"^\d\d\.\d\d\. Vi (tog|stod i dörren till) boden", lines.Single(l => l.Contains(" boden")));
    }

    /// <summary>En katt går efter ljuset. Med klockslag kom "kvart över fem" efter "kvart över sex", för det ena var på morgonen.</summary>
    [Theory]
    [InlineData(0, 0, "natten till onsdagen", "mitt i natten")]
    [InlineData(6, 15, "på onsdagsmorgonen", "på morgonen")]
    [InlineData(10, 15, "på onsdagsförmiddagen", "på förmiddagen")]
    [InlineData(12, 45, "mitt på onsdagen", "mitt på dagen")]
    [InlineData(17, 15, "på onsdagseftermiddagen", "på eftermiddagen")]
    [InlineData(19, 0, "på onsdagskvällen", "på kvällen")]
    [InlineData(23, 30, "sent på onsdagskvällen", "sent på kvällen")]
    public void SixtenTellsTheTimeByTheLight(int hour, int minute, string withDay, string sameDay)
    {
        int At(int day, int h, int m) => GameClock.At(day, h) + (int)((long)m * GameClock.WeekTicks / (7 * 24 * 60)) + 1;
        string Said(string voice, int page, params int[] clocks)
        {
            var p = new DiaryWriter.Page(NarratorLines.Parse(Voices, voice), page, GameClock.At(0, GameClock.StartHour));
            return string.Join(" | ", clocks.Select(p.When));
        }
        int now = At(2, hour, minute);
        Assert.Equal(withDay, Said("sixten", At(4, 12, 0), now));
        Assert.Equal(sameDay, Said("sixten", At(2, 23, 59), now));
        Assert.Equal($"onsdag {hour:00}.{minute:00}", Said("major", At(4, 12, 0), now));
        Assert.Equal($"{hour:00}.{minute:00}", Said("major", At(2, 23, 59), now));
        // En vecka senare är det en annan onsdag.
        Assert.Equal($"{withDay} veckan före", Said("sixten", At(9, 12, 0), now));
        Assert.Equal("andra onsdagen 08.00", Said("major", At(12, 12, 0), At(9, 8, 0)));
        // Två saker samma eftermiddag, och sedan en annan dag.
        Assert.Equal("på onsdagseftermiddagen | en stund senare | två timmar senare | natten till torsdagen | på morgonen",
            Said("sixten", At(4, 12, 0), At(2, 14, 30), At(2, 15, 15), At(2, 17, 15), At(3, 1, 0), At(3, 7, 0)));
    }

    private static IEnumerable<string> Texts(JsonElement e) => (e.ValueKind switch
    {
        JsonValueKind.Array => e.EnumerateArray().SelectMany(Texts), JsonValueKind.Object => e.EnumerateObject().SelectMany(p => Texts(p.Value)), _ => new[] { e.GetString()! },
    }).Where(t => t != "");

    /// <summary>
    /// Varje rad har sina egna ord. Upp till sex av dem står på samma sida, och förut kunde tre sluta med att någon gick hem och tre med
    /// att Sixten såg det från taket. Fyra ord i följd, eller de två sista, får bara återkomma mellan rader som aldrig står tillsammans.
    /// </summary>
    [Theory]
    [InlineData("sixten")]
    [InlineData("major")]
    public void NoLineBorrowsAnotherLinesWords(string voice)
    {
        string[] won = { "vinst", "vinst_manniska", "vinst_flera", "snaret_vi", "sista_vi", "sista_man_vi", "moral_de_vinst" };
        string[] lost = { "forlust", "forlust_manniska", "forlust_flera", "ute", "snaret_de", "sista_de", "sista_man_de" };
        // Bara en ur varje grupp kan stå på en sida.
        string[][] either =
        {
            won.Take(3).Concat(lost.Take(4)).ToArray(), new[] { "langd", "langd_ute" }, new[] { "moral_vi", "moral_de", "moral_de_vinst", "moral_lika" },
            new[] { "snaret_vi", "sista_vi", "sista_man_vi" }, new[] { "snaret_de", "sista_de", "sista_man_de" }, new[] { "storsta", "mindre", "ensam_vi", "ensam_de" },
            new[] { "storsta_platsen", "ensam_platsen", "ensam_hem" }, new[] { "forsta", "forsta_samma", "jagade" }, new[] { "ingen_strid", "inget_motstand" },
            new[] { "oanvand_enhet", "oanvant_hus" }, new[] { "manga_vi", "manga_de" }, new[] { "forsta_huset", "inget_byggt" },
        };
        bool Together(string a, string b) => a != b && !either.Any(g => g.Contains(a) && g.Contains(b)) && !(won.Contains(a) && lost.Contains(b)) && !(lost.Contains(a) && won.Contains(b));

        using var doc = JsonDocument.Parse(Voices);
        var lines = doc.RootElement.GetProperty(voice).EnumerateObject().Where(p => !p.Name.StartsWith("nar") && p.Name is not ("titel" or "plats_samma")).ToList();
        var said = new Dictionary<string, List<string>>();
        void Said(string words, string key)
        {
            if (words.Contains('{')) return;
            if (!said.TryGetValue(words, out var keys)) said[words] = keys = new();
            if (!keys.Contains(key)) keys.Add(key);
        }
        foreach (var line in lines)
            foreach (string text in Texts(line.Value))
            {
                static string[] Words(string t) => Regex.Matches(t.ToLowerInvariant(), @"[\p{L}{}_]+").Select(m => m.Value).ToArray();
                Said("… " + string.Join(" ", Words(text)[^2..]), line.Name);
                foreach (var words in text.Split('.', ':').Select(Words))
                    for (int i = 0; i + 4 <= words.Length; i++) Said(string.Join(" ", words[i..(i + 4)]), line.Name);
            }
        string borrowed = string.Join("\n", from s in said from a in s.Value from b in s.Value where string.CompareOrdinal(a, b) < 0 && Together(a, b) select $"\"{s.Key}\" i {a} och {b}");
        Assert.True(borrowed == "", borrowed);

        // Att gå hem är det som händer den som förlorar en strid, och det sägs där.
        Assert.Subset(new HashSet<string> { "storsta_hem", "ensam_hem" }, lines.Where(l => Texts(l.Value).Any(t => Regex.IsMatch(t, @"\bhem\b"))).Select(l => l.Name).ToHashSet());
    }

    /// <summary>Varje rad finns i båda rösterna, och de säger inte samma sak.</summary>
    [Fact]
    public void SixtenAndMajorSayTheirOwnThings()
    {
        using var doc = JsonDocument.Parse(Voices);
        JsonElement sixten = doc.RootElement.GetProperty("sixten"), major = doc.RootElement.GetProperty("major");
        Assert.Equal(sixten.EnumerateObject().Select(p => p.Name), major.EnumerateObject().Select(p => p.Name));
        Assert.Empty(Texts(sixten).Intersect(Texts(major)));
    }

    [Fact]
    public void EveryUnitCanBeCounted()
    {
        var farm = new Farm();
        foreach (var u in farm.Data.Units)
        {
            Assert.NotEqual("", Narrator.Units(farm.State, u.Index, 1, 0));
            Assert.NotEqual("", Narrator.Units(farm.State, u.Index, 7, 0));
        }
        Assert.Equal("Holger", Narrator.Units(farm.State, farm.Data.Unit("gubben").Index, 1, 1));
    }

    /// <summary>
    /// Hela matcher dator mot dator, sedda från båda gårdarna: sidan blir full, inget är halvskrivet, och samma match
    /// uppspelad från en repris ger samma dagbok.
    /// </summary>
    [Theory]
    [InlineData(301)]
    [InlineData(302)]
    public void AWholeMatchFillsThePage(int seed)
    {
        var setup = MatchSetup.OnMap((ulong)seed, TestData.Map("grannarna"), TestData.Game, new PlayerSetup(Faction.Torpet, true), new PlayerSetup(Faction.Storgarden, true));
        var state = GameState.NewMatch(setup);
        var replay = Hallonkriget.Sim.Replay.Replay.For(setup);
        var live = new[] { new MatchMemory(state, 0), new MatchMemory(state, 1) };
        while (state.Winner < 0 && state.TickCount < 120 * 600)
        {
            replay.Record(state.TickCount, Array.Empty<Command>());
            state.Tick(Array.Empty<Command>());
            replay.AfterTick(state);
            foreach (var m in live) m.Update(state);
        }
        MatchMemory[]? loaded = null;
        var again = replay.Play(TestData.Game, afterTick: s =>
        {
            loaded ??= new[] { new MatchMemory(s, 0), new MatchMemory(s, 1) };
            foreach (var m in loaded) m.Update(s);
        });

        for (int i = 0; i < 2; i++)
        {
            var diary = Write(state, live[i], state.Winner);
            var lines = diary.Choose(t => 1 + t.Length / 54, 12);
            Console.WriteLine($"--- frö {seed}, {diary.Title}, {state.TickCount / 600} minuter\n{string.Join("\n", lines)}\n{diary.Verdict}\n{diary.Length()} {diary.Moral()}\n  ({string.Join(" | ", diary.Everything().Select(l => l.Weight + " " + l.Text))})");
            Assert.InRange(lines.Count, 3, DiaryWriter.MostLines);
            Assert.All(diary.Everything(), l => Assert.DoesNotMatch(@"[{}]|  |\.\.|^\p{Ll}", l.Text));
            // Inget kommer tillbaka på samma sida: vem som gick hem, platsen, dagen eller vilka det var.
            string page = string.Join("\n", lines);
            Assert.All(new[] { @"\bhem\b", "hallonsnåret", "(mån|tis|ons|tors|fre|lör|sön)dag" }, word => Assert.True(Regex.Matches(page, word).Select(m => m.Value).GroupBy(w => w).All(g => g.Count() == 1), page));
            Assert.True(Regex.Matches(page, @"(man|pysslingar?) med (kratta|räfsa|högaffel)").GroupBy(m => m.Value).All(g => g.Count() == 1), page);
            Assert.Equal(lines, Write(again, loaded![i], again.Winner).Choose(t => 1 + t.Length / 54, 12));
        }
    }

    /// <summary>
    /// I ett uppdrag är det målen som avgör. Grannens enda förråd kan vara taget långt innan dess, och då har kärnan en vinnare
    /// fast uppdraget pågår. Minnet slutade lyssna där, så striderna och husen som togs efteråt kom aldrig med i tidningen.
    /// </summary>
    [Fact]
    public void TheMemoryKeepsListeningInAMissionAfterTheNeighbourHasFallen()
    {
        var mission = TestData.Game.Campaign.Find("kaffebrist")!;
        var state = GameState.NewMatch(MatchSetup.ForMission(mission, TestData.Game));
        var memory = new MatchMemory(state, 0);
        typeof(GameState).GetProperty(nameof(GameState.Winner))!.SetValue(state, 0);
        for (int t = 0; t < 20; t++)
        {
            state.Tick(Array.Empty<Command>());
            memory.Update(state);
        }
        Assert.Equal(Sim.Campaign.MissionOutcome.Ongoing, state.Mission!.Outcome);
        Assert.False(memory.IsOver, "Minnet slutade lyssna fast uppdraget pågår");
    }
}
