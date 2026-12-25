using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Campaign;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Sim.Tests.Campaign;

/// <summary>Målen, händelserna och det som ett uppdrag låser, vart och ett för sig.</summary>
public class MissionRulesTests
{
    private const int Minute = 600;
    private const string Start = """ "start": { "stock": { "brador": 10, "sten": 5, "kaffe": 2 }, "people": { "barare": 2, "hantlangare": 2 } }""";
    private static int Good(string id) => TestData.Game.GoodIndex(id);
    private static int House(string id) => TestData.Game.Building(id).Index;

    [Fact]
    public void TheMissionDecidesWhatTheFarmStartsWith()
    {
        var s = TestMission.Start("""
            "start": { "stock": { "brador": 3 }, "people": { "barare": 2, "bagare": 1 },
              "buildings": [ { "id": "boden", "at": [10, 6], "stock": { "ved": 7 } }, { "id": "brunnen", "at": [13, 7] } ], "paths": [ [[6, 8], [14, 8]] ] },
            "goals": [ { "make": "agg" } ]
            """);
        Assert.Equal(3, s.Stored(0, Good("brador")));
        Assert.Equal(7, s.Stored(0, Good("ved")));
        // Två bärare, bagaren och brunnens vattenbärare. Ingen gubbe i fält om det inte står "hero".
        Assert.Equal(4, s.People.Count);
        Assert.All(s.Buildings, b => Assert.Equal(BuildingStage.Done, b.Stage));
        Assert.Equal(PathState.Trodden, s.Map.PathAt(new TilePoint(9, 8)));
        s.Run(100);
        Assert.True(s.Own("brunnen").HasWorker);
    }

    /// <summary>Den som river huset som inte får falla har förlorat. Förut gick uppdraget varken att vinna eller förlora då.</summary>
    [Fact]
    public void DemolishingTheHouseToKeepLosesTheMission()
    {
        MissionState Play(bool rebuild)
        {
            var s = TestMission.Start($$"""
                "start": { "people": { "barare": 1 }, "buildings": [ { "id": "honshuset", "at": [12, 6] } ] }, "buildings": ["honshuset"],
                "goals": [ { "endure_minutes": 10 }, { "keep": "honshuset", "text": "" } ]
                """);
            if (rebuild) s.Give(CommandType.PlaceBuilding, House("honshuset"), 20, 12);
            s.Give(CommandType.Demolish, s.Own("honshuset").Id);
            s.Run(GameState.DemolishTicks + 20);
            return s.Mission!;
        }
        Assert.Equal(MissionOutcome.Lost, Play(rebuild: false).Outcome);
        Assert.Equal(MissionOutcome.Ongoing, Play(rebuild: true).Outcome);
    }

    [Fact]
    public void OnlyUnlockedHousesCanBeBuilt()
    {
        var s = TestMission.Start($$"""{{Start}}, "buildings": ["brunnen"], "goals": [ { "make": "agg" } ]""");
        Assert.False(s.CanPlace(0, TestData.Game.Building("boden"), new TilePoint(12, 12)));
        s.Give(CommandType.PlaceBuilding, House("boden"), 12, 12);
        Assert.Single(s.Buildings);
        s.Give(CommandType.PlaceBuilding, House("brunnen"), 12, 12);
        Assert.Equal(2, s.Buildings.Count);
    }

    /// <summary>Innan kaffedrängen finns i kampanjen kan ingen komma med kaffet, och då är det ingen rast.</summary>
    [Theory, InlineData("", false), InlineData(", \"kaffedrangen\"", true)]
    public void TheCoffeeBreakComesWithTheCoffeeHand(string more, bool expected)
    {
        var s = TestMission.Start($$"""
            "start": { "fed": true, "soldiers": [ { "unit": "rafsbrigaden", "count": 1, "at": [15, 15] } ] },
            "units": ["rafsbrigaden"{{more}}], "goals": [ { "make": "agg" } ]
            """);
        var man = s.People.Single(p => p.Role == Hallonkriget.Sim.People.PersonRole.Soldier);
        s.Run(10 * Minute + 5);
        Assert.Equal(expected, man.CoffeeDue);
        Assert.Equal(expected, s.HasCoffeeBreak(0));
    }

    [Fact]
    public void OnlyUnlockedUnitsAreMadeAndTheBarnFetchesNothingElse()
    {
        var s = TestMission.Start("""
            "start": { "buildings": [ { "id": "logen", "at": [12, 10], "in": { "rafsa": 2 } } ], "people": { "rekryt": 2 } },
            "units": ["rafsbrigaden"], "goals": [ { "equip": "rafsbrigaden", "count": 2, "text": "" } ]
            """);
        var barn = s.Own("logen");
        Assert.False(barn.IsBlocked(Good("rafsa")));
        Assert.True(barn.IsBlocked(Good("hogaffel")));
        Assert.True(barn.IsBlocked(Good("agg")));
        s.Run(200);
        s.Give(CommandType.Equip, barn.Id, TestData.Game.Unit("kaffedrangen").Index, 1);
        Assert.Equal(0, s.Soldiers(0));
        s.Give(CommandType.Equip, barn.Id, TestData.Game.Unit("rafsbrigaden").Index, 2);
        Assert.Equal(new GoalProgress(2, 2, true, false), s.Progress(0));
        s.Run(10);
        Assert.Equal(MissionOutcome.Won, s.Mission!.Outcome);
    }

    [Fact]
    public void GoodsAreCountedAsMadeOrAsStored()
    {
        var s = TestMission.Start($$"""{{Start}}, "goals": [ { "have": "kaffe", "count": 4 }, { "have": "brador", "count": 6 }, { "make": "agg", "count": 3 } ]""");
        Assert.Equal((2, 4), (s.Progress(0).Done, s.Progress(0).Need));
        Assert.Equal((6, 6), (s.Progress(1).Done, s.Progress(1).Need));
        Assert.True(s.Progress(1).Met);
        s.Players[0].Produced[Good("agg")] = 2;
        Assert.Equal(2, s.Progress(2).Done);
        // Alla mål ska gälla på samma gång.
        s.Players[0].Produced[Good("agg")] = 3;
        s.Run(20);
        Assert.Equal(MissionOutcome.Ongoing, s.Mission!.Outcome);
        s.Buildings[0].PutInput(Good("kaffe"));
        s.Buildings[0].PutInput(Good("kaffe"));
        s.Run(20);
        Assert.Equal(MissionOutcome.Won, s.Mission.Outcome);
    }

    [Fact]
    public void HousesAndClearedLandCount()
    {
        var s = TestMission.Start($$"""{{Start}}, "buildings": ["brunnen"], "goals": [ { "build": "brunnen" }, { "clear": "stony", "rect": [19, 4, 23, 7], "count": 2 } ]""");
        s.Give(CommandType.PlaceBuilding, House("brunnen"), 12, 7);
        Assert.Equal(0, s.Progress(0).Done);
        s.Buildings[1].CompleteAtOnce(Array.Empty<GoodAmount>());
        Assert.True(s.Progress(0).Met);
        Assert.Equal((0, 2), (s.Progress(1).Done, s.Progress(1).Need));
        // Femte speltestet: "0 av 3" stod still i flera minuter. Turerna räknas ned, och de rutor som är närmast klara räknas först.
        Assert.Equal(24, s.TripsLeft(1));
        s.Map.SetTaken(new TilePoint(20, 5), 5);
        s.Map.SetTaken(new TilePoint(21, 6), 2);
        Assert.Equal(17, s.TripsLeft(1));
        s.Map.SetTerrain(new TilePoint(20, 5), Terrain.Clearing);
        Assert.Equal(10, s.TripsLeft(1));
        for (int x = 20; x <= 22; x++) s.Map.SetTerrain(new TilePoint(x, 5), Terrain.Clearing);
        Assert.Equal((2, 2), (s.Progress(1).Done, s.Progress(1).Need));
        Assert.Equal(0, s.TripsLeft(1));
    }

    [Fact]
    public void RunningOutOfTimeLoses()
    {
        var s = TestMission.Start($$"""{{Start}}, "minutes": 2, "goals": [ { "make": "agg" } ]""");
        s.Run(Minute);
        Assert.Equal(Minute, s.Mission!.TimeLeft(s.TickCount));
        s.Run(Minute - 1);
        Assert.Equal(MissionOutcome.Ongoing, s.Mission.Outcome);
        s.Run(11);
        Assert.Equal(MissionOutcome.Lost, s.Mission.Outcome);
        Assert.True(s.Mission.TimeRanOut);
        int ended = s.Mission.EndedAt;
        s.Players[0].Produced[Good("agg")] = 1;
        s.Run(100);
        Assert.Equal((MissionOutcome.Lost, ended), (s.Mission.Outcome, s.Mission.EndedAt));
    }

    [Fact]
    public void EnduringWins()
    {
        var s = TestMission.Start($$"""{{Start}}, "goals": [ { "endure_minutes": 1 } ]""");
        s.Run(Minute);
        Assert.Equal(MissionOutcome.Ongoing, s.Mission!.Outcome);
        s.Run(11);
        Assert.Equal(MissionOutcome.Won, s.Mission.Outcome);
    }

    [Fact]
    public void AWaveTakesTheHouseItCameForAndThatLoses()
    {
        var s = TestMission.Start("""
            "start": { "buildings": [ { "id": "honshuset", "at": [12, 10] }, { "id": "boden", "at": [20, 14] } ] }, "neighbour": { "kind": "raiders" },
            "goals": [ { "endure_minutes": 10 }, { "keep": "honshuset", "text": "" } ],
            "events": [ { "minute": 1, "wave": [ { "unit": "rafsbrigaden", "count": 3, "at": [30, 12], "targets": ["honshuset"] } ] } ]
            """);
        Assert.True(s.Progress(1).Met);
        s.Run(Minute);
        Assert.Equal(0, s.Soldiers(1));
        s.Run(20);
        Assert.Equal(3, s.Soldiers(1));
        s.Run(2 * Minute);
        Assert.True(s.Own("honshuset").IsTaken);
        Assert.Equal((MissionOutcome.Lost, 1), (s.Mission!.Outcome, s.Mission.FailedGoal));
        Assert.False(s.Mission.TimeRanOut);
    }

    [Fact]
    public void ThoseWhoGiveUpLeaveTheMapAndTheWaveIsRepelled()
    {
        var s = TestMission.Start("""
            "start": { "stock": { "ved": 2 } }, "neighbour": { "kind": "raiders" }, "goals": [ { "repel": 1 } ],
            "events": [ { "wave": [ { "unit": "rafsbrigaden", "count": 2, "at": [30, 12], "go_to": [22, 12] } ] } ]
            """);
        s.Run(20);
        Assert.Equal(2, s.Soldiers(1));
        Assert.Equal(0, s.Progress(0).Done);
        // De har ingen mat med sig, och går hem när humöret är slut.
        for (int i = 0; i < 15 && s.Mission!.Outcome == MissionOutcome.Ongoing; i++) s.Run(Minute);
        Assert.Equal(MissionOutcome.Won, s.Mission!.Outcome);
        Assert.Equal(0, s.Soldiers(1));
    }

    [Fact]
    public void AFedNeighbourDoesNotStarve()
    {
        var s = TestMission.Start("""
            "start": {}, "neighbour": { "kind": "raiders", "fed": true }, "goals": [ { "repel": 1 } ],
            "events": [ { "wave": [ { "unit": "rafsbrigaden", "count": 2, "at": [30, 12], "go_to": [22, 12] } ] } ]
            """);
        s.Run(15 * Minute);
        Assert.Equal(2, s.Soldiers(1));
    }

    [Fact]
    public void APlaceIsHeldWhileOurSoldiersStandThereAlone()
    {
        var s = TestMission.Start("""
            "start": { "soldiers": [ { "unit": "rafsbrigaden", "count": 2, "at": [20, 12] } ] }, "neighbour": { "kind": "raiders", "fed": true },
            "goals": [ { "hold": [20, 12], "radius": 5, "minutes": 2 } ],
            "events": [ { "minute": 1, "wave": [ { "unit": "hogaffelgardet", "count": 6, "at": [36, 12], "go_to": [20, 12] } ] } ]
            """);
        s.Run(Minute);
        Assert.Equal(Minute, s.Progress(0).Done);
        s.Run(3 * Minute);
        // Grannens folk är där: räkningen står still.
        Assert.InRange(s.Progress(0).Done, Minute, 2 * Minute - 1);
        Assert.Equal(MissionOutcome.Ongoing, s.Mission!.Outcome);
    }

    [Fact]
    public void AnEventHappensOnceAndWhenItsConditionHolds()
    {
        var s = TestMission.Start($$"""
            {{Start}}, "goals": [ { "make": "agg", "count": 9 } ],
            "events": [ { "when": { "made": { "agg": 2 } }, "say": "" }, { "minute": 1, "say": "" }, { "minute": 1, "when": { "goal": 1 } } ]
            """);
        s.Run(20);
        Assert.Equal(new[] { -1, -1, -1 }, s.Mission!.FiredAt);
        s.Players[0].Produced[Good("agg")] = 2;
        s.Run(10);
        int fired = s.Mission.FiredAt[0];
        Assert.True(fired > 0);
        s.Run(Minute);
        Assert.Equal(fired, s.Mission.FiredAt[0]);
        Assert.Equal(Minute, s.Mission.FiredAt[1]);
        Assert.Equal(-1, s.Mission.FiredAt[2]);
    }

    [Fact]
    public void TheShopCanCloseAndBeSoldOut()
    {
        var s = TestMission.Start("""
            "start": { "buildings": [ { "id": "lanthandeln", "at": [10, 26], "in": {} } ] }, "sold_out": ["verktyg"], "goals": [ { "make": "agg" } ],
            "events": [ { "minute": 1, "trade": "closes" }, { "minute": 3, "trade": "opens" } ]
            """);
        var shop = s.Own("lanthandeln");
        int Offer(string good) => Array.FindIndex(shop.Def.Recipes, r => r.Out[0].Good == Good(good) && r.In[0].Good == Good("ved"));
        s.Give(CommandType.SelectRecipe, shop.Id, Offer("verktyg"));
        Assert.Equal(-1, shop.SelectedRecipe);
        s.Give(CommandType.SelectRecipe, shop.Id, Offer("kaffe"));
        Assert.Equal(Offer("kaffe"), shop.SelectedRecipe);

        int Bought() => s.Players[0].Produced[Good("kaffe")];
        void Trade(int minutes)
        {
            for (int i = 0; i < minutes * Minute; i++)
            {
                if (shop.InputCount(Good("ved")) < 2 && shop.InputSpace(Good("ved")) > 0) shop.PutInput(Good("ved"));
                shop.TakeOutput(Good("kaffe"));
                s.Run(1);
            }
        }
        Trade(1);
        int before = Bought();
        Assert.True(before > 0);
        s.Run(200);
        before = Bought();
        Trade(1);
        Assert.Equal(before, Bought());
        Trade(2);
        Assert.True(Bought() > before);
    }

    [Fact]
    public void ABrokenMissionSaysWhatIsWrong()
    {
        void Fails(string rules, string expect) => Assert.Contains(expect, Assert.Throws<GameDataException>(() => TestMission.Parse(rules)).Message);
        Fails(Start, "inga mål");
        Fails($$"""{{Start}}, "goals": [ { "make": "guld" } ]""", "guld");
        Fails($$"""{{Start}}, "goals": [ { "vinn": 1 } ]""", "okänt mål");
        Fails($$"""{{Start}}, "goals": [ { "keep": "boden" } ]""", "behålla");
        Fails($$"""{{Start}}, "goals": [ { "make": "agg" } ], "events": [ { "wave": [ { "unit": "rafsbrigaden", "at": [1, 1] } ] } ]""", "granne");
        Fails($$"""{{Start}}, "goals": [ { "make": "agg" } ], "new": ["boden"]""", "upplåst");
        Fails($$"""{{Start}}, "goals": [ { "make": "agg" } ], "neighbour": { "kind": "farm" }""", "startplats");
    }

    [Fact]
    public void TheFingerprintCoversTheRulesButNotTheWords()
    {
        string Rules(int count, string text, string minute = "5") => $$"""{{Start}}, "minutes": {{minute}}, "goals": [ { "make": "agg", "count": {{count}}, "text": "{{text}}" } ]""";
        ulong first = TestMission.Parse(Rules(3, "Tre ägg")).Fingerprint;
        Assert.Equal(first, TestMission.Parse(Rules(3, "Tre hårda ägg")).Fingerprint);
        Assert.NotEqual(first, TestMission.Parse(Rules(4, "Tre ägg")).Fingerprint);
        Assert.NotEqual(first, TestMission.Parse(Rules(3, "Tre ägg", "6")).Fingerprint);
        Assert.NotEqual(first, TestMission.Parse(Rules(3, "Tre ägg"), TestMission.Map.Replace("[20, 5, 22, 6]", "[20, 5, 22, 7]")).Fingerprint);
    }

    [Fact]
    public void TheMissionIsPartOfTheHash()
    {
        string With(string goals) => $$"""{{Start}}, "goals": [ {{goals}} ]""";
        var a = TestMission.Start(With("""{ "endure_minutes": 3 }"""));
        var b = TestMission.Start(With("""{ "endure_minutes": 3 }"""));
        var c = TestMission.Start(With("""{ "endure_minutes": 4 }"""));
        Assert.Equal(a.Hash(), b.Hash());
        Assert.NotEqual(a.Hash(), c.Hash());
    }
}
