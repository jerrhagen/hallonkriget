using System.Text.Json.Nodes;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;
using Hallonkriget.Sim.Places;

namespace Hallonkriget.Sim.Tests.Places;

/// <summary>Platserna som Algot och Holger slåss om (sim/Places), i en match där valet Platser är på.</summary>
public class PlaceTests
{
    private const int Second = GameState.TicksPerSecond;
    private static readonly Command[] None = Array.Empty<Command>();
    private static readonly PlaceRules Rules = TestData.Game.Places!;
    private static readonly TilePoint Middle = new(60, 20);

    /// <summary>Två gårdar långt ifrån varandra på en tom karta, med platserna mitt emellan. Med ally är nummer 2 i lag med nummer 0.</summary>
    private static GameState Match(PlaceRule rule, bool ally = false, SightRule sight = SightRule.All, params MapPlace[] places)
    {
        var map = new MapDef("prov", 120, 40, new[] { new TilePoint(5, 12), new TilePoint(105, 12), new TilePoint(5, 28) }, Array.Empty<TerrainArea>()) { Places = places };
        var players = new List<PlayerSetup> { new(Faction.Torpet, false, map.Starts[0], Team: ally ? (byte)1 : (byte)0), new(Faction.Storgarden, false, map.Starts[1], Team: ally ? (byte)2 : (byte)0) };
        if (ally) players.Add(new(Faction.Storgarden, false, map.Starts[2], Team: 1));
        return GameState.NewMatch(new MatchSetup(5, 120, 40, players, TestData.Game, map) { Places = rule, Sight = sight });
    }

    private static GameState With(string kind) => Match(PlaceRule.Places, false, SightRule.All, new MapPlace(kind, Middle));

    private static void Run(GameState s, int ticks)
    {
        for (int i = 0; i < ticks; i++) s.Tick(None);
    }

    private static Person Hero(GameState s, int player) => s.People.Single(p => p.Owner == player && p.Unit >= 0 && s.Data.Units[p.Unit].Hero);

    private static List<GameEvent> RunAndListen(GameState s, int ticks)
    {
        var heard = new List<GameEvent>();
        for (int i = 0; i < ticks; i++)
        {
            s.Tick(None);
            heard.AddRange(s.Events);
        }
        return heard;
    }

    /// <summary>Spelar fram till ticket före det då platsen betalar.</summary>
    private static void RunToPayment(GameState s) => Run(s, s.TicksToPayment(s.Places[0]));

    private static int Stock(GameState s, int player, string good) =>
        s.Buildings.Where(b => b.Owner == player && b.Def.IsStorage).Sum(b => b.OutputCount(s.Data.GoodIndex(good)));

    // ---- Datan och kartan ----

    [Fact]
    public void TheDataSaysWhatWasDecided()
    {
        Assert.Equal((20 * Second, 2, 6), (Rules.TakeTicks, Rules.TakeRadius, Rules.ClearRadius));
        var fish = Rules.Find("kvarndammen")!;
        var bus = Rules.Find("hallplatsen")!;
        var dance = Rules.Find("dansbanan")!;
        var tower = Rules.Find("jakttornet")!;
        Assert.Equal((5, 4), (fish.Hour, Assert.Single(fish.Gift).Count));
        Assert.Equal((9, 3, true), (bus.Hour, Assert.Single(bus.Gift).Count, bus.ClosedSundays));
        Assert.Equal((19, 3), (dance.Hour, dance.Mood));
        Assert.Equal((-1, true, 8, 5 * Second, 14), (tower.Hour, tower.IsTower, tower.TowerRange, tower.TowerReloadTicks, tower.Sight));
        // Vedtraven ser lika långt.
        Assert.Equal(TestData.Game.Sight!.Of(TestData.Game.Building("vedtraven")), tower.Sight);
    }

    [Fact]
    public void AMapSaysWhereItsPlacesAre()
    {
        MapDef Parse(string places) => MapDef.Parse("""{ "id": "prov", "size": [40, 30], "symmetry": "mirror", "starts": [[4, 10]], "places": """ + places + " }");
        var map = Parse("""[{ "place": "dansbanan", "at": [12, 3] }, { "place": "jakttornet", "at": [30, 25] }]""");
        // De speglas inte: varje plats står i filen.
        Assert.Equal(new[] { new MapPlace("dansbanan", new TilePoint(12, 3)), new MapPlace("jakttornet", new TilePoint(30, 25)) }, map.Places);
        Assert.Throws<GameDataException>(() => Parse("""[{ "place": "dansbanan", "at": [40, 3] }]"""));
        Assert.Throws<GameDataException>(() => Parse("""[{ "place": "dansbanan", "at": [4, 3] }, { "place": "jakttornet", "at": [4, 3] }]"""));
        Assert.Throws<ArgumentException>(() => With("lekparken"));
    }

    [Fact]
    public void WithoutTheChoiceNothingIsThere()
    {
        var place = new MapPlace("dansbanan", Middle);
        var off = Match(PlaceRule.None, false, SightRule.All, place);
        var bare = Match(PlaceRule.None);
        Assert.Empty(off.Places);
        Assert.False(off.BelongsToPlace(Middle));
        Run(off, 600);
        Run(bare, 600);
        Assert.Equal(bare.Hash(), off.Hash());
        Assert.NotEqual(bare.Hash(), Match(PlaceRule.Places, false, SightRule.All, place).Hash());
    }

    [Fact]
    public void ThereAreNoPlacesInTheCampaign()
    {
        var setup = MatchSetup.ForMission(TestData.Game.Campaign.Missions[0], TestData.Game) with { Places = PlaceRule.Places };
        Assert.Equal(PlaceRule.None, GameState.NewMatch(setup).PlaceRule);
        Assert.Equal(TestData.Game.FingerprintFor(setup.Mission), TestData.Game.FingerprintFor(setup.Mission, SightRule.All, PlaceRule.Places));
    }

    [Fact]
    public void NobodyBuildsOnAPlace()
    {
        var s = With("dansbanan");
        var house = s.Data.Building("vedboden");
        Assert.False(s.CanPlace(0, house, Middle));
        Assert.False(s.CanPlace(0, house, new TilePoint(Middle.X + 1, Middle.Y + 1)));
        Assert.True(s.CanPlace(0, house, new TilePoint(Middle.X + 2, Middle.Y)));
        Assert.True(s.Map.IsWalkable(Middle, MoveClass.Foot));
    }

    // ---- Vimpeln ----

    [Fact]
    public void TheHeroRaisesTheFlagAndItStaysWhenHeLeaves()
    {
        var s = With("dansbanan");
        var hero = Hero(s, 0);
        Field.Put(s, hero, new TilePoint(Middle.X + 2, Middle.Y));
        var heard = RunAndListen(s, 19 * Second);
        Assert.Equal((GameMap.NoOwner, (byte)0), (s.Places[0].Flag, s.Places[0].Taker));
        heard.AddRange(RunAndListen(s, 2 * Second));
        Assert.Equal((byte)0, s.Places[0].Flag);
        Assert.Equal(new[] { GameEventKind.PlaceTaking, GameEventKind.PlaceTaken }, heard.Where(e => e.Place == 0).Select(e => e.Kind));
        Assert.Equal(-1, heard.Single(e => e.Kind == GameEventKind.PlaceTaken).Target);

        Field.Put(s, hero, new TilePoint(20, 20));
        Run(s, 60 * Second);
        Assert.Equal((byte)0, s.Places[0].Flag);

        // Den andra gubben byter den.
        Field.Put(s, Hero(s, 1), Middle);
        heard = RunAndListen(s, 21 * Second);
        Assert.Equal((byte)1, s.Places[0].Flag);
        Assert.Equal(0, heard.Single(e => e.Kind == GameEventKind.PlaceTaken).Target);
    }

    [Fact]
    public void TheOneWhoLeavesStartsOver()
    {
        var s = With("dansbanan");
        var hero = Hero(s, 0);
        Field.Put(s, hero, Middle);
        Run(s, 15 * Second);
        Field.Put(s, hero, new TilePoint(Middle.X + 3, Middle.Y));
        Run(s, 2 * Second);
        Assert.Equal(0, s.Places[0].TakeTicks);
        Field.Put(s, hero, Middle);
        Run(s, 15 * Second);
        Assert.Equal(GameMap.NoOwner, s.Places[0].Flag);
    }

    [Fact]
    public void SoldiersGuardButDoNotTake()
    {
        var s = With("dansbanan");
        var guard = s.SpawnSoldier(1, s.Data.Unit("rafsbrigaden"), Middle);
        Run(s, 30 * Second);
        Assert.Equal(GameMap.NoOwner, s.Places[0].Flag);

        // Med en fiende sex rutor bort väntar gubben. De hålls på sina platser, så att bara avståndet prövas.
        Hold(6);
        Assert.Equal(GameMap.NoOwner, s.Places[0].Flag);
        Hold(7);
        Assert.Equal((byte)0, s.Places[0].Flag);

        void Hold(int distance)
        {
            for (int i = 0; i < 30 * Second; i++)
            {
                Field.Put(s, Hero(s, 0), Middle);
                Field.Put(s, guard, new TilePoint(Middle.X + distance, Middle.Y));
                s.Tick(None);
            }
        }
    }

    [Fact]
    public void AnAllysFlagIsLeftAlone()
    {
        var s = Match(PlaceRule.Places, true, SightRule.All, new MapPlace("dansbanan", Middle));
        Field.Put(s, Hero(s, 0), Middle);
        Run(s, 21 * Second);
        Field.Put(s, Hero(s, 0), new TilePoint(20, 20));
        Field.Put(s, Hero(s, 2), Middle);
        Run(s, 30 * Second);
        Assert.Equal((byte)0, s.Places[0].Flag);
    }

    // ---- Gåvan ----

    [Theory]
    [InlineData("kvarndammen", "abborre", 4)]
    [InlineData("hallplatsen", "kaffe", 3)]
    public void OnceADayTheFarmWithTheFlagGetsItsGift(string kind, string good, int count)
    {
        var s = With(kind);
        s.Places[0].Flag = 1;
        RunToPayment(s);
        int before = Stock(s, 1, good), other = Stock(s, 0, good);
        s.Tick(None);
        Assert.Equal((before + count, other), (Stock(s, 1, good), Stock(s, 0, good)));
        var paid = Assert.Single(s.Events, e => e.Kind == GameEventKind.PlacePaid);
        Assert.Equal(((byte)1, count, 0, Middle), (paid.Player, paid.Count, paid.Place, paid.At));
        Assert.DoesNotContain(s.Events, e => e.Kind == GameEventKind.PocketFilled);
        // Nästa gång är om en dag.
        Assert.InRange(s.TicksToPayment(s.Places[0]), GameClock.WeekTicks / 7 - 2, GameClock.WeekTicks / 7 + 1);
    }

    /// <summary>Gåvorna och termosens kaffe står i böckerna, tick för tick i två dygn av en match mellan två datorer.</summary>
    [Fact]
    public void TheGiftsAreInTheBooks()
    {
        var s = GameState.NewMatch(MatchSetup.OnMap(3, TestData.Map("grannarna"), TestData.Game, (Faction.Torpet, true), (Faction.Storgarden, true)) with { Start = MatchStart.Quick, Places = PlaceRule.Places });
        foreach (var place in s.Places) place.Flag = (byte)(place.Id % 2);
        var ledger = new Stability.GoodsLedger(s);
        int thermos = s.Data.Heroes.Abilities.Single(a => a.Id == "termosen").Index, gifts = 0, filled = 0;
        for (int t = 0; t < 2 * GameClock.WeekTicks / 7; t++)
        {
            if (t % 600 == 0 && s.HeroOf(1) is { } holger) holger.Mood = 60;
            s.Tick(t % 600 == 0 ? new[] { new Command(t, 1, CommandType.UseAbility, thermos) } : None);
            ledger.AfterTick();
            gifts += s.Events.Count(e => e.Kind == GameEventKind.PlacePaid && e.Good >= 0);
            filled += s.Events.Count(e => e.Kind == GameEventKind.AbilityFilled);
        }
        Assert.Empty(ledger.Found);
        Assert.True(gifts >= 1 && filled >= 1, $"{gifts} gåvor och {filled} fyllningar");
    }

    [Fact]
    public void TheDanceCheersEveryoneOnTheFarm()
    {
        var s = With("dansbanan");
        s.Places[0].Flag = 0;
        RunToPayment(s);
        foreach (var p in s.People) p.Mood = 40;
        s.Tick(None);
        Assert.All(s.People.Where(p => p.Owner == 0), p => Assert.InRange(p.Mood, 42, 43));
        Assert.All(s.People.Where(p => p.Owner == 1), p => Assert.InRange(p.Mood, 39, 40));
    }

    [Fact]
    public void TheBusDoesNotComeOnSundays()
    {
        var s = With("hallplatsen");
        s.Places[0].Flag = 0;
        var paid = new List<int>();
        for (int t = 0; t < GameClock.WeekTicks; t++)
        {
            s.Tick(None);
            if (s.Events.Any(e => e.Kind == GameEventKind.PlacePaid)) paid.Add(GameClock.Weekday(s.ClockAt(s.TickCount - 1)));
        }
        Assert.Equal(new[] { 0, 1, 2, 3, 4, 5 }, paid);
    }

    [Fact]
    public void TheTimeToThePaymentIsRight()
    {
        var s = With("hallplatsen");
        s.Places[0].Flag = 0;
        // Också från lördagen, då det är två dagar kvar.
        for (int day = 0; day < 7; day++)
        {
            int left = s.TicksToPayment(s.Places[0]);
            for (int t = 0; t < left; t++)
            {
                s.Tick(None);
                Assert.DoesNotContain(s.Events, e => e.Kind == GameEventKind.PlacePaid);
            }
            s.Tick(None);
            Assert.Contains(s.Events, e => e.Kind == GameEventKind.PlacePaid);
        }
        Assert.Equal(-1, With("jakttornet").TicksToPayment(With("jakttornet").Places[0]));
    }

    [Fact]
    public void TheHeroWhoIsThereGetsSomethingInHisPocket()
    {
        var s = With("kvarndammen");
        s.Places[0].Flag = 0;
        RunToPayment(s);
        var hero = Hero(s, 0);
        Field.Put(s, hero, Middle);
        s.Tick(None);
        Assert.Equal("rokt_abborre", s.Data.Heroes.Pocket[s.Players[0].Pocket].Id);
        Assert.Contains(s.Events, e => e.Kind == GameEventKind.PocketFilled && e.Person == hero.Id && e.Trick == s.Players[0].Pocket);

        // Mätt på humör äter han inte upp den i onödan.
        hero.Mood = s.MaxMood(hero);
        s.Tick(new[] { new Command(s.TickCount, 0, CommandType.UsePocket) });
        Assert.Equal(TrickAnswer.NobodyNear, s.CanUsePocket(0));
        Assert.True(s.Players[0].Pocket >= 0);
        hero.Mood = 30;
        Assert.Equal(TrickAnswer.Ready, s.CanUsePocket(0));
        s.Tick(new[] { new Command(s.TickCount, 0, CommandType.UsePocket) });
        Assert.InRange(hero.Mood, 89, 90);
        Assert.Equal(-1, s.Players[0].Pocket);
        Assert.Equal(TrickAnswer.None, s.CanUsePocket(0));
    }

    // ---- Tornet ----

    [Fact]
    public void OnlyTheHeroWithHisOwnFlagIsUpInTheTower()
    {
        var s = With("jakttornet");
        var hero = Hero(s, 0);
        Field.Put(s, hero, Middle);
        Assert.Null(s.TowerOf(hero));
        Run(s, 21 * Second);
        Assert.Same(s.Places[0], s.TowerOf(hero));
        var soldier = s.SpawnSoldier(0, s.Data.Unit("rafsbrigaden"), Middle);
        Assert.Null(s.TowerOf(soldier));
        Field.Put(s, hero, new TilePoint(Middle.X + 1, Middle.Y));
        Assert.Null(s.TowerOf(hero));
        s.Places[0].Flag = 1;
        Field.Put(s, hero, Middle);
        Assert.Null(s.TowerOf(hero));
    }

    [Fact]
    public void TheFlagSeesAroundItself()
    {
        var s = Match(PlaceRule.Places, false, SightRule.Seen, new MapPlace("jakttornet", Middle));
        var far = new TilePoint(Middle.X + 14, Middle.Y);
        Run(s, Second);
        Assert.False(s.Sees(0, Middle));
        s.Places[0].Flag = 0;
        Run(s, Second);
        Assert.True(s.Sees(0, far));
        Assert.False(s.Sees(0, new TilePoint(far.X + 1, far.Y)));
        Assert.False(s.Sees(1, Middle));
    }

    // ---- Kontrollsumman och reprisen ----

    [Fact]
    public void TheChoiceIsKeptInTheReplay()
    {
        var map = TestData.Map("grannarna") with { Places = new[] { new MapPlace("dansbanan", new TilePoint(36, 4)), new MapPlace("jakttornet", new TilePoint(71, 14)) } };
        var setup = MatchSetup.OnMap(9, map, TestData.Game, (Faction.Torpet, false), (Faction.Storgarden, false)) with { Places = PlaceRule.Places };
        var replay = Sim.Replay.Replay.For(setup);
        var s = GameState.NewMatch(setup);
        for (int i = 0; i < 80 * Second; i++)
        {
            // Algot går till dansbanan så fort han är ute.
            var commands = i == 1 ? new[] { new Command(i, 0, CommandType.MoveGroup, Hero(s, 0).Group, 36, 4) } : None;
            replay.Record(i, commands);
            s.Tick(commands);
            replay.AfterTick(s);
        }
        Assert.Equal((byte)0, s.Places[0].Flag);

        var back = Sim.Replay.Replay.FromBytes(replay.ToBytes());
        Assert.Equal((PlaceRule.Places, true), (back.Places, back.Fits(TestData.Game)));
        Assert.Equal(map.Places, back.Map.Places);
        Assert.Equal(s.Hash(), back.Play(TestData.Game).Hash());

        // En fil från före platserna har inga.
        var old = Sim.Replay.Replay.FromBytes(replay.ToBytes(9));
        Assert.Equal((PlaceRule.None, 0), (old.Places, old.Map.Places.Length));
    }

    [Fact]
    public void TheRulesAreCountedOnlyWhenTheyApply()
    {
        var root = JsonNode.Parse(TestData.Read("platser.json"))!;
        root["take_seconds"] = 25;
        var other = GameData.FromFiles(f => f == "platser.json" ? root.ToJsonString() : TestData.Read(f));
        Assert.Equal(TestData.Game.Fingerprint, other.Fingerprint);
        Assert.Equal(TestData.Game.FingerprintFor(null, SightRule.Seen), other.FingerprintFor(null, SightRule.Seen));
        Assert.NotEqual(TestData.Game.FingerprintFor(null, SightRule.All, PlaceRule.Places), other.FingerprintFor(null, SightRule.All, PlaceRule.Places));
        var sums = new[] { (SightRule.All, PlaceRule.None), (SightRule.Seen, PlaceRule.None), (SightRule.All, PlaceRule.Places), (SightRule.Seen, PlaceRule.Places) };
        Assert.Equal(4, sums.Select(x => other.FingerprintFor(null, x.Item1, x.Item2)).Distinct().Count());
    }
}
