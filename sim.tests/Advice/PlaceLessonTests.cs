using System.Text.Json;
using Hallonkriget.Sim.Advice;
using Hallonkriget.Sim.Ai;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;
using Hallonkriget.Sim.Places;
using Hallonkriget.Sim.Tests.Campaign;

namespace Hallonkriget.Sim.Tests.Advice;

/// <summary>Råden om platserna (sim/Places): skicka gubben till den närmaste som ger något, och var där när den gör det.</summary>
public class PlaceLessonTests
{
    private const int Second = GameState.TicksPerSecond;
    private static readonly TilePoint Near = new(30, 10), Far = new(60, 30);

    private static Lesson[] Of(Faction faction) => Lesson.ParseMatch(TestData.Read("radgivare.json"), faction, TestData.Game, places: PlaceRule.Places, gang: true);

    private static GameState Match(params MapPlace[] places)
    {
        var map = new MapDef("prov", 120, 40, new[] { new TilePoint(5, 12), new TilePoint(105, 12) }, Array.Empty<TerrainArea>()) { Places = places };
        return GameState.NewMatch(new MatchSetup(5, 120, 40, new List<PlayerSetup> { new(Faction.Torpet, false, map.Starts[0]), new(Faction.Storgarden, false, map.Starts[1]) }, TestData.Game, map) { Places = PlaceRule.Places });
    }

    private static Lesson Take(Faction faction, string kind) => Of(faction).Single(l => l.TakePlace == TestData.Game.Places!.Find(kind)!.Index);
    private static Lesson BeAt(Faction faction, string kind) => Of(faction).Single(l => l.BeAtPlace == TestData.Game.Places!.Find(kind)!.Index);

    private static void Raise(GameState s, int place, int player)
    {
        Field.Put(s, s.HeroOf(player)!, s.Places[place].Tile);
        s.Run(22 * Second);
        Assert.Equal((byte)player, s.Places[place].Flag);
    }

    /// <summary>Var och en av platserna som ger något har två råd av var och en, och de säger rätt gubbe, rätt plats och rätt klockslag.</summary>
    [Theory]
    [InlineData(Faction.Torpet, "Algot")]
    [InlineData(Faction.Storgarden, "Holger")]
    public void EveryPlaceThatGivesSomethingHasItsAdvice(Faction faction, string hero)
    {
        Assert.DoesNotContain(Lesson.ParseMatch(TestData.Read("radgivare.json"), faction, TestData.Game), l => l.TakePlace >= 0 || l.BeAtPlace >= 0);
        foreach (var place in TestData.Game.Places!.Kinds)
        {
            if (place.Hour < 0)
            {
                Assert.DoesNotContain(Of(faction), l => l.TakePlace == place.Index || l.BeAtPlace == place.Index);
                continue;
            }
            Assert.Contains($"Klicka på {hero} och högerklicka på {(place.Id == "kvarndammen" ? "dammen" : place.Name)}", Take(faction, place.Id).Text);
            string at = BeAt(faction, place.Id).Text, hour = Advisor.Word(place.Hour > 12 ? place.Hour - 12 : place.Hour);
            Assert.Contains($"lockan {hour} ", at);
            Assert.Contains(place.Name, at);
            Assert.Contains(hero, at);
        }
    }

    /// <summary>Ingen säger att gubben får något i fickan som ännu är avstängt i datan.</summary>
    [Fact]
    public void NobodyPromisesWhatIsOff()
    {
        using var heroes = JsonDocument.Parse(TestData.Read("gubbarna.json"));
        using var places = JsonDocument.Parse(TestData.Read("platser.json"));
        var off = heroes.RootElement.GetProperty("pocket").EnumerateArray().Where(p => p.TryGetProperty("off", out var o) && o.GetBoolean()).Select(p => p.GetProperty("id").GetString()).ToHashSet();
        foreach (var p in places.RootElement.GetProperty("places").EnumerateArray())
        {
            if (!p.TryGetProperty("pocket", out var thing)) continue;
            var s = Match(new MapPlace(p.GetProperty("id").GetString()!, Near));
            s.Run(1);
            Raise(s, 0, 0);
            Field.Put(s, s.HeroOf(0)!, new TilePoint(12, 14));
            s.Run(Math.Max(0, s.TicksToPayment(s.Places[0]) - 60 * Second));
            Assert.Equal(!off.Contains(thing.GetString()), BeAt(Faction.Torpet, s.Places[0].Def.Id).IsDue(s, 0));
        }
    }

    [Fact]
    public void TheNearestPlaceThatGivesSomethingIsTheOne()
    {
        // Jakttornet ligger närmast, men ger inget.
        var s = Match(new MapPlace("kvarndammen", Far), new MapPlace("jakttornet", new TilePoint(20, 14)), new MapPlace("dansbanan", Near));
        s.Run(1);
        var dance = Take(Faction.Torpet, "dansbanan");
        Assert.True(dance.IsDue(s, 0));
        Assert.Equal(2, dance.PlaceOf(s, 0)!.Id);
        Assert.False(Take(Faction.Torpet, "kvarndammen").IsDue(s, 0));
        Assert.Null(Take(Faction.Torpet, "kvarndammen").PlaceOf(s, 0));
        Assert.Null(Of(Faction.Torpet)[0].PlaceOf(s, 0));
    }

    /// <summary>Rådet är följt så snart gubben är på väg, till vilken plats som helst, och sedan när en vimpel är vår.</summary>
    [Fact]
    public void TheAdviceIsFollowedWhenHeIsOnHisWay()
    {
        var s = Match(new MapPlace("kvarndammen", Far), new MapPlace("dansbanan", Near));
        s.Run(1);
        var advice = Take(Faction.Torpet, "dansbanan");
        Assert.False(advice.IsFollowed(s, 0));
        s.Give(CommandType.MoveGroup, s.HeroOf(0)!.Group, 45, 20);
        Assert.False(advice.IsFollowed(s, 0));
        s.Give(CommandType.MoveGroup, s.HeroOf(0)!.Group, Far.X, Far.Y);
        Assert.True(advice.IsFollowed(s, 0));
        Raise(s, 0, 0);
        Field.Put(s, s.HeroOf(0)!, new TilePoint(12, 14));
        Assert.True(advice.IsFollowed(s, 0));
        Assert.False(advice.IsFollowed(s, 1));
    }

    /// <summary>När den första vimpeln är uppe är det nästa plats: den närmaste som är kvar. Rådet är följt när gubben är på väg dit.</summary>
    [Theory]
    [InlineData(Faction.Torpet, 0)]
    [InlineData(Faction.Storgarden, 1)]
    public void AfterTheFirstFlagComesTheNextPlace(Faction faction, byte me)
    {
        var s = Match(new MapPlace("kvarndammen", Far), new MapPlace("dansbanan", Near), new MapPlace("jakttornet", new TilePoint(50, 20)));
        s.Run(1);
        var next = Of(faction).Single(l => l.NextPlace);
        Assert.False(next.IsDue(s, me));
        int first = me == 0 ? 1 : 0;
        Raise(s, first, me);
        Assert.True(next.IsDue(s, me));
        Assert.Equal(1 - first, next.PlaceOf(s, me)!.Id);
        Assert.False(next.IsFollowed(s, me));
        s.Tick(new[] { new Command(s.TickCount, me, CommandType.MoveGroup, s.HeroOf(me)!.Group, s.Places[1 - first].Tile.X, s.Places[1 - first].Tile.Y) });
        Assert.True(next.IsFollowed(s, me));
        Raise(s, 1 - first, me);
        Assert.True(next.IsFollowed(s, me));
        Assert.DoesNotContain(Lesson.ParseMatch(TestData.Read("radgivare.json"), faction, TestData.Game), l => l.NextPlace);
    }

    /// <summary>Strax innan platsen ger något ska gubben dit. Inte när han är där, inte när fickan är full, och aldrig efteråt.</summary>
    [Fact]
    public void HeIsSentThereJustBeforeItGives()
    {
        var s = Match(new MapPlace("kvarndammen", Near));
        s.Run(1);
        var advice = BeAt(Faction.Torpet, "kvarndammen");
        Raise(s, 0, 0);
        Field.Put(s, s.HeroOf(0)!, new TilePoint(12, 14));
        Assert.False(advice.IsDue(s, 0));
        s.Run(s.TicksToPayment(s.Places[0]) - 60 * Second);
        Assert.True(advice.IsDue(s, 0));
        Assert.False(advice.IsDue(s, 1));
        Assert.False(advice.IsPast(s, 0));
        Assert.Equal(0, advice.PlaceOf(s, 0)!.Id);
        Assert.False(advice.IsFollowed(s, 0));
        s.Give(CommandType.MoveGroup, s.HeroOf(0)!.Group, Near.X, Near.Y);
        Assert.True(advice.IsFollowed(s, 0));
        s.Run(62 * Second);
        Assert.True(s.Players[0].Pocket >= 0);
        Assert.False(advice.IsDue(s, 0));
        Assert.True(advice.IsPast(s, 0));

        // Nästa dag har han den kvar.
        Field.Put(s, s.HeroOf(0)!, new TilePoint(12, 14));
        s.Run(s.TicksToPayment(s.Places[0]) - 60 * Second);
        Assert.False(advice.IsDue(s, 0));
    }

    /// <summary>Hinner han inte dit är det ingen idé att säga det.</summary>
    [Fact]
    public void HeIsNotSentWhenItIsTooLate()
    {
        var s = Match(new MapPlace("kvarndammen", Far));
        s.Run(1);
        Raise(s, 0, 0);
        Field.Put(s, s.HeroOf(0)!, new TilePoint(12, 14));
        s.Run(s.TicksToPayment(s.Places[0]) - 10 * Second);
        Assert.False(BeAt(Faction.Torpet, "kvarndammen").IsDue(s, 0));
    }

    /// <summary>Rådet om att vara där står inte kvar i hörnet när han inte hinner dit längre.</summary>
    [Fact]
    public void TheAdviceGoesAwayWhenItIsTooLate()
    {
        var s = Match(new MapPlace("kvarndammen", Near));
        s.Run(1);
        var advice = BeAt(Faction.Torpet, "kvarndammen");
        var advisor = new Advisor(AdvisorLines.Parse(TestData.Read("radgivare.json"), Faction.Torpet), 0) { Lessons = new[] { advice } };
        Raise(s, 0, 0);
        Field.Put(s, s.HeroOf(0)!, new TilePoint(12, 14));
        s.Run(s.TicksToPayment(s.Places[0]) - 100 * Second);
        int said = 0;
        for (int i = 0; i < 40 * Second; i++)
        {
            s.Run(1);
            if (advisor.Update(s) is { } r && r.Text == advice.Text) said++;
        }
        Assert.Equal((1, advice), (said, advisor.Current));
        for (int i = 0; i < 40 * Second; i++)
        {
            s.Run(1);
            advisor.Update(s);
        }
        Assert.Null(advisor.Current);
    }

    /// <summary>Den som inte bryr sig om platserna får höra det en gång, och sedan kommer råden om gården som vanligt.</summary>
    [Fact]
    public void ThePlaceDoesNotHoldUpTheFarm()
    {
        var s = Match(new MapPlace("dansbanan", Near));
        s.Run(1);
        var take = Take(Faction.Torpet, "dansbanan");
        var table = Of(Faction.Torpet).First(l => l.Text.Contains("Nu Kafferepet"));
        var advisor = new Advisor(AdvisorLines.Parse(TestData.Read("radgivare.json"), Faction.Torpet), 0) { Lessons = new[] { take, table } };
        var said = new List<(int Tick, string Text)>();
        for (int i = 0; i < 5 * 60 * Second; i++)
        {
            s.Run(1);
            if (advisor.Update(s) is { Warning: null } r) said.Add((r.Tick, r.Text));
        }
        Assert.Single(said, l => l.Text == take.Text);
        Assert.Equal(2, said.Count(l => l.Text == table.Text));
        Assert.InRange(said.First(l => l.Text == table.Text).Tick - said.First(l => l.Text == take.Text).Tick, Advisor.LessonPause, 30 * Second);
    }

    /// <summary>Råden om platserna nämner kamraterna när de är med, och bara då. I övrigt är det samma råd.</summary>
    [Theory, InlineData(Faction.Torpet), InlineData(Faction.Storgarden)]
    public void TheAdviceNamesTheGangOnlyWhenItIsThere(Faction faction)
    {
        Lesson[] Places(bool gang) => Lesson.ParseMatch(TestData.Read("radgivare.json"), faction, TestData.Game, places: PlaceRule.Places, gang: gang).Where(l => l.TakePlace >= 0 || l.NextPlace).ToArray();
        static bool Names(Lesson l) => l.Text.Contains("Kortlaget") || l.Text.Contains("Jaktlaget");
        string own = TestData.Game.Unit("ganget").NameIn(faction);
        Lesson[] with = Places(true), without = Places(false);
        Assert.Equal(4, with.Length);
        Assert.All(with, l => Assert.Contains(own, l.Text));
        Assert.All(without, l => Assert.False(Names(l), l.Text));
        Assert.Equal(with.Select(l => (l.TakePlace, l.NextPlace)), without.Select(l => (l.TakePlace, l.NextPlace)));
        Assert.DoesNotContain(Lesson.ParseMatch(TestData.Read("radgivare.json"), faction, TestData.Game, places: PlaceRule.Places), Names);
    }

    /// <summary>Den som följer råden har en vimpel uppe innan den första gåvan kommer, och något i fickan.</summary>
    [Theory]
    [InlineData(Faction.Torpet, 0)]
    [InlineData(Faction.Storgarden, 1)]
    public void TheOneWhoFollowsTheAdviceTakesAPlace(Faction faction, byte me)
    {
        var data = TestData.Game;
        var player = new PlayerSetup(faction, false);
        var foe = new PlayerSetup(faction == Faction.Torpet ? Faction.Storgarden : Faction.Torpet, true, null, Difficulty.Easy);
        var map = TestData.Map("grannarna") with { Places = new[] { new MapPlace("kvarndammen", new TilePoint(36, 4)), new MapPlace("kvarndammen", new TilePoint(61, 38)) } };
        var s = GameState.NewMatch(MatchSetup.OnMap(400_000, map, data, me == 0 ? player : foe, me == 0 ? foe : player) with { Places = PlaceRule.Places });
        var newcomer = new AdvicePlayer(data, TestData.Read("radgivare.json"), faction, me, places: PlaceRule.Places, gang: true);
        while (s.TickCount < 20 * 60 * Second && s.Players[me].Pocket < 0) s.Tick(newcomer.Next(s));
        Assert.Contains(s.Places, p => p.Flag == me);
        Assert.True(s.Players[me].Pocket >= 0, "fickan är tom efter tjugo minuter");
    }
}
