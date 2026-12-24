using Hallonkriget.Sim.Campaign;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Replay;
using Xunit.Abstractions;

namespace Hallonkriget.Sim.Tests.Campaign;

/// <summary>
/// De tio uppdragen i data/campaign: de går att läsa och starta, de går att vinna med spelplanen i data/ai/uppdrag,
/// och de går att förlora. Ändras ett uppdrag eller balansen och ett test faller: kör
/// <c>dotnet run --project sim.cli -c Release -- uppdrag id</c> och se var det tar stopp.
/// </summary>
public class CampaignTests
{
    private static CampaignDef Campaign => TestData.Game.Campaign;
    private readonly ITestOutputHelper _out;

    public CampaignTests(ITestOutputHelper output) => _out = output;

    private static readonly string[] Ids =
    {
        "midsommar", "prasten", "stenbacken", "skrothogen", "gassen", "kalla_natter", "hallonsnaret", "flaskkavalleriet", "kaffebrist", "mobilisering",
    };

    public static readonly TheoryData<string> All = new(Ids);

    private static MissionPlan Plan(string id) => MissionPlan.Parse(TestData.Read($"ai/uppdrag/{id}.json"), TestData.Game);

    private static GameState Start(string id) => GameState.NewMatch(MatchSetup.ForMission(Campaign.Find(id)!, TestData.Game));

    [Fact]
    public void TheCampaignHasTheTenMissionsInOrder()
    {
        Assert.Equal(Ids, Campaign.Missions.Select(m => m.Id));
        Assert.Equal(Enumerable.Range(1, 10), Campaign.Missions.Select(m => m.Number));
    }

    [Fact]
    public void TheCampaignHasAnEndingAndFiguresOnTheTableForEveryStep()
    {
        Assert.Equal(new[] { "epilog_kaffet", "epilog_festen", "epilog_varen" }, Campaign.Epilogue.Select(d => d.Kind));
        Assert.All(Campaign.Epilogue, d => Assert.InRange(d.Text.Split(' ', '\n').Length, 20, 60));
        Assert.Contains(Campaign.Credits, c => c.Title == "Hallonsnåret");

        // En ställning inför varje uppdrag, och en när allt är över. Båda gårdarna är med hela sommaren.
        Assert.Equal(Campaign.Missions.Count + 1, Campaign.Table.Count);
        foreach (var step in Campaign.Table)
        {
            foreach (var who in new[] { "algot", "holger", "sixten", "major" }) Assert.Single(step, p => p.Name == who);
            Assert.Equal(step.Length, step.Select(p => p.Name).Distinct().Count());
            Assert.All(step, p => Assert.True(p.At.X is >= 30 and <= 970 && p.At.Y is >= 100 and <= 970, $"{p.Name} står utanför kartan"));
        }
    }

    [Theory, MemberData(nameof(All))]
    public void EveryMissionCanBeReadAndStarted(string id)
    {
        var m = Campaign.Find(id)!;
        foreach (var text in new[] { m.Name, m.Date, m.BeforeDate, m.Before, m.Order, m.After.Title, m.After.Text }.Concat(m.Goals.Select(g => g.Text))) Assert.False(string.IsNullOrWhiteSpace(text));
        Assert.Contains(m.After.Kind, new[] { "dagbok", "brev", "rapport", "almanacka" });
        // Texten före läses på en halv minut.
        Assert.InRange(m.Before.Split(' ', '\n').Length, 25, 60);
        Assert.InRange(m.Order.Split(' ', '\n').Length, 15, 50);
        Assert.InRange(m.After.Text.Split(' ', '\n').Length, 20, 65);
        Assert.True(m.NewBuildings.Length + m.NewUnits.Length > 0, "varje uppdrag inför något nytt");
        Assert.InRange(m.Pin.X, 0, 1000);

        var s = Start(id);
        for (int i = 0; i < 1200; i++) s.Tick(Array.Empty<Command>());
        Assert.Equal(MissionOutcome.Ongoing, s.Mission!.Outcome);
        // Alla hus har fått sin arbetare, och alla når stugan.
        var paths = new Pathfinder(s.Map);
        foreach (var b in s.Buildings.Where(b => b.Owner == 0))
        {
            if (b.Def.Worker is not null) Assert.True(b.WorkerId >= 0, $"{b.Def.Id} saknar arbetare");
            Assert.True(paths.FindPath(b.Entrance, s.Buildings[0].Entrance, MoveClass.Foot, new List<TilePoint>()), $"{b.Def.Id} är instängd");
        }
    }

    [Fact]
    public void WhatIsUnlockedStaysUnlocked()
    {
        for (int i = 1; i < Campaign.Missions.Count; i++)
        {
            var (before, now) = (Campaign.Missions[i - 1], Campaign.Missions[i]);
            foreach (var b in TestData.Game.Buildings.Where(before.Allows)) Assert.True(now.Allows(b), $"{now.Id} saknar {b.Id}");
            foreach (var u in TestData.Game.Units.Where(before.Allows)) Assert.True(now.Allows(u), $"{now.Id} saknar {u.Id}");
            foreach (int b in now.NewBuildings) Assert.False(before.Unlocked[b], $"{TestData.Game.Buildings[b].Id} är inte nytt i {now.Id}");
        }
    }

    [Fact]
    public void TheFirstFourHaveNoFighting()
    {
        foreach (var m in Campaign.Missions.Take(4)) Assert.Null(m.Neighbour);
        foreach (var m in Campaign.Missions.Skip(4)) Assert.NotNull(m.Neighbour);
    }

    /// <summary>Spelplanen vinner. Finns en tidsgräns är minst en fjärdedel av tiden kvar.</summary>
    [Theory, MemberData(nameof(All))]
    public void TheWrittenPlanWins(string id)
    {
        var s = Start(id);
        var player = new MissionPlanPlayer(Plan(id));
        var limit = s.Mission!.Mission.TimeLimit;
        while (s.Mission.Outcome == MissionOutcome.Ongoing && s.TickCount < 100 * 600) s.Tick(player.Next(s));
        _out.WriteLine($"{id}: {s.Mission.Outcome} efter {s.TickCount / 600} minuter av {limit / 600}");
        Assert.Empty(player.Problems);
        Assert.Equal(MissionOutcome.Won, s.Mission.Outcome);
        if (limit > 0) Assert.True(s.TickCount <= limit * 3 / 4, $"{s.TickCount / 600} av {limit / 600} minuter");
        // En knapp seger för spelplanen är en förlust för en människa.
        if (s.Mission.Mission.Neighbour is not null)
            Assert.True(s.ArmySize(0) > s.Players[0].SoldiersLost, $"{s.ArmySize(0)} soldater kvar, {s.Players[0].SoldiersLost} gav upp");
    }

    /// <summary>
    /// Speltestet: den som följde råden i uppdrag 5 vann på fjärde försöket. En ny spelare är sen, tittar till armén
    /// ibland och slutar utbilda för tidigt, och ska ändå klara uppdragen med mycket strid, med vilket frö som helst.
    /// </summary>
    [Theory, InlineData("gassen"), InlineData("hallonsnaret"), InlineData("flaskkavalleriet"), InlineData("kaffebrist"), InlineData("mobilisering")]
    public void ANewPlayerWhoFollowsTheAdviceWins(string id)
    {
        foreach (ulong seed in new ulong[] { Campaign.Find(id)!.Seed, 7, 23 })
        {
            var s = GameState.NewMatch(MatchSetup.ForMission(Campaign.Find(id)!, TestData.Game, seed));
            var player = new MissionPlanPlayer(Plan(id + "_ny"));
            while (s.Mission!.Outcome == MissionOutcome.Ongoing && s.TickCount < 100 * 600) s.Tick(player.Next(s));
            _out.WriteLine($"{id}, frö {seed}: {s.Mission.Outcome} efter {s.TickCount / 600} minuter, {s.ArmySize(0)} kvar, {s.Players[0].SoldiersLost} gav upp");
            Assert.Empty(player.Problems);
            Assert.Equal(MissionOutcome.Won, s.Mission.Outcome);
            // Den nya i uppdrag 5 hinner bara rusta åtta, och en får ge upp.
            Assert.True(s.ArmySize(0) >= 7, $"frö {seed}: bara {s.ArmySize(0)} soldater kvar");
            // Fjärde speltestet: den som följer råden ska ha mer än hälften av sitt folk kvar.
            Assert.True(s.ArmySize(0) > s.Players[0].SoldiersLost, $"frö {seed}: {s.ArmySize(0)} soldater kvar, {s.Players[0].SoldiersLost} gav upp");
        }
    }

    /// <summary>
    /// Tredje speltestet: uppdrag 7, 9 och 10 var vunna innan motståndet kom, och det de skulle lära ut behövdes aldrig.
    /// Nu har vågorna kommit när spelplanen vinner, det nya är med bland målen, och uppdragen blir längre mot slutet.
    /// </summary>
    [Fact]
    public void TheLaterMissionsAreNotOverBeforeTheyHaveBegun()
    {
        int last = 0;
        foreach (var (id, waves, news) in new[] { ("hallonsnaret", 4, "gardsgard"), ("kaffebrist", 3, "honschocktruppen"), ("mobilisering", 3, "vedkatapulten") })
        {
            var s = Start(id);
            var player = new MissionPlanPlayer(Plan(id));
            while (s.Mission!.Outcome == MissionOutcome.Ongoing && s.TickCount < 100 * 600) s.Tick(player.Next(s));
            var mission = s.Mission.Mission;
            Assert.Equal(MissionOutcome.Won, s.Mission.Outcome);
            Assert.Equal(waves, mission.Events.Where((e, i) => e.Wave.Length > 0 && s.Mission.FiredAt[i] >= 0).Count());
            Assert.Contains(mission.Goals, g => g.Kind switch
            {
                GoalKind.Build => TestData.Game.Buildings[g.Index].Id == news,
                GoalKind.Equip => TestData.Game.Units[g.Index].Id == news,
                _ => false,
            });
            Assert.True(s.TickCount > last, $"{id} är kortare än uppdraget före");
            last = s.TickCount;
        }
        Assert.True(last > 28 * 600, "det sista uppdraget ska kännas som slutet");
    }

    /// <summary>Tio rutor gärdsgård mellan de två delarna av bäcken: då är bron den enda vägen till snåret från öster.</summary>
    [Fact]
    public void TheWallInTheRaspberryMissionSendsThemOverTheBridge()
    {
        var s = Start("hallonsnaret");
        var paths = new Pathfinder(s.Map);
        var (from, to) = (new TilePoint(62, 20), new TilePoint(48, 20));
        var way = new List<TilePoint>();
        Assert.True(paths.FindPath(from, to, MoveClass.Foot, way));
        Assert.True(way.Count < 20);
        foreach (int y in Enumerable.Range(15, 10)) s.PlaceForTest(0, TestData.Game.Building("gardsgard"), new TilePoint(57, y));
        way.Clear();
        Assert.True(paths.FindPath(from, to, MoveClass.Foot, way));
        Assert.Contains(way, p => p.Y == 36);
    }

    /// <summary>Den som inte gör något förlorar, utom på midsommar, som inte går att förlora.</summary>
    [Theory, MemberData(nameof(All))]
    public void DoingNothingLoses(string id)
    {
        var s = Start(id);
        while (s.Mission!.Outcome == MissionOutcome.Ongoing && s.TickCount < 100 * 600) s.Tick(Array.Empty<Command>());
        Assert.Equal(id == "midsommar" ? MissionOutcome.Ongoing : MissionOutcome.Lost, s.Mission.Outcome);
    }

    /// <summary>En sparfil mitt i ett uppdrag spelas upp till samma tillstånd, med samma kontrollsummor längs vägen.</summary>
    [Theory, InlineData("midsommar"), InlineData("flaskkavalleriet"), InlineData("mobilisering")]
    public void TheReplayOfAMissionGivesTheSameChecksums(string id)
    {
        var setup = MatchSetup.ForMission(Campaign.Find(id)!, TestData.Game);
        var s = GameState.NewMatch(setup);
        var replay = Sim.Replay.Replay.For(setup);
        var player = new MissionPlanPlayer(Plan(id));
        for (int t = 0; t < 15 * 600 && s.Mission!.Outcome == MissionOutcome.Ongoing; t++)
        {
            var commands = player.Next(s);
            replay.Record(s.TickCount, commands);
            s.Tick(commands);
            replay.AfterTick(s);
        }
        var read = Sim.Replay.Replay.FromBytes(replay.ToBytes());
        Assert.Equal(id, read.MissionId);
        Assert.True(read.Fits(TestData.Game));
        var loaded = read.Play(TestData.Game);
        Assert.Equal(s.Hash(), loaded.Hash());
        Assert.Equal(id, loaded.Mission!.Mission.Id);
        Assert.Equal(s.Mission!.FiredAt, loaded.Mission.FiredAt);
    }

    [Fact]
    public void AReplayOfAnUnknownOrChangedMissionIsRefused()
    {
        var setup = MatchSetup.ForMission(Campaign.Missions[0], TestData.Game);
        var unknown = new Sim.Replay.Replay(1, setup.Map!, setup.Players, TestData.Game.Fingerprint) { MissionId = "finns_inte" };
        var changed = new Sim.Replay.Replay(1, setup.Map!, setup.Players, TestData.Game.Fingerprint) { MissionId = "midsommar" };
        foreach (var replay in new[] { unknown, changed })
        {
            Assert.False(replay.Fits(TestData.Game));
            Assert.Throws<ReplayMismatchException>(() => replay.Play(TestData.Game));
        }
    }
}
