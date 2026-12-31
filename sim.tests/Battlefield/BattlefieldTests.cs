using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;
using SimReplay = Hallonkriget.Sim.Replay.Replay;

namespace Hallonkriget.Sim.Tests.Battlefield;

/// <summary>Slagfältet: arméer utan gårdar, till sista man (sim/Battlefield).</summary>
public class BattlefieldTests
{
    private static readonly Command[] None = Array.Empty<Command>();

    public static readonly TheoryData<string, int> Fields = new() { { "slagfaltet", 2 }, { "stora_slaget", 4 } };

    private static GameState Start(string map = "slagfaltet", ulong seed = 1, bool computers = false, Difficulty level = Difficulty.Normal, bool teams = false, SightRule sight = SightRule.All)
    {
        var def = TestData.Map(map);
        var players = def.Starts.Select((_, i) => new PlayerSetup((Faction)(i % 2), computers, null, level, teams ? (byte)(1 + i % 2) : (byte)0)).ToArray();
        return GameState.NewMatch(MatchSetup.OnMap(seed, def, TestData.Game, players) with { Sight = sight });
    }

    private static void Run(GameState s, int ticks)
    {
        for (int i = 0; i < ticks; i++) s.Tick(None);
    }

    private static void Give(GameState s, byte player, CommandType type, int a = 0, int b = 0, int c = 0) => s.Tick(new[] { new Command(s.TickCount, player, type, a, b, c) });

    private static List<Person> Army(GameState s, int player) => s.People.Where(p => p.Owner == player).ToList();

    private static void SendHome(GameState s, IEnumerable<Person> men)
    {
        foreach (var p in men) s.HurtForTest(p, 10_000);
    }

    // ---- Kartorna och början ----

    [Theory, MemberData(nameof(Fields))]
    public void EveryoneStandsInStraightLinesFromTheStart(string map, int armies)
    {
        var def = TestData.Map(map);
        Assert.True(def.IsBattlefield);
        Assert.Equal(armies, def.Starts.Length);
        Assert.NotEmpty(def.Name);
        Assert.NotEmpty(def.About);
        Assert.Null(def.Thicket);
        Assert.Empty(def.Places);

        var s = Start(map);
        Assert.True(s.IsBattlefield);
        Assert.Empty(s.Buildings);
        Assert.All(s.People, p => Assert.Equal(PersonRole.Soldier, p.Role));
        Assert.Equal(armies, s.Players.Count);
        for (int i = 0; i < armies; i++)
        {
            Assert.Null(s.ScoutOf(i));
            Assert.NotNull(s.HeroOf(i));
            Assert.InRange(Army(s, i).Count, 40, 110);
            Assert.True(s.Groups.Where(g => g.Owner == i).Select(g => g.Unit).Distinct().Count() >= 6, "för få slags förband");
        }
        Assert.DoesNotContain(s.Groups, g => s.Data.Units[g.Unit].Server);
        foreach (var g in s.Groups)
        for (int k = 0; k < g.Members.Count; k++)
        {
            var p = s.People.Single(q => q.Id == g.Members[k]);
            Assert.True(p.Tile == g.SlotTile(k), $"{s.Data.Units[g.Unit].Id} nummer {k} står på {p.Tile} i stället för {g.SlotTile(k)}");
            Assert.Equal(g.Facing, p.Facing);
        }
        // De står där de står, tills någon säger något.
        var before = s.People.ToDictionary(p => p.Id, p => p.Tile);
        Run(s, 600);
        Assert.All(s.People, p => Assert.Equal(before[p.Id], p.Tile));
    }

    [Theory, MemberData(nameof(Fields))]
    public void TheArmiesAreMirroredAndFarApart(string map, int armies)
    {
        var def = TestData.Map(map);
        // Samma läger på alla platser: då är varje armé ruta för ruta en spegelbild av den första.
        var s = GameState.NewMatch(MatchSetup.OnMap(1, def, TestData.Game, def.Starts.Select(_ => new PlayerSetup(Faction.Storgarden, false)).ToArray()));
        var first = Army(s, 0).Select(p => (p.Unit, p.Tile)).ToList();
        for (int i = 1; i < armies; i++)
            Assert.Equal(first.Select(p => (p.Unit, Turned(p.Tile, i))).ToHashSet(), Army(s, i).Select(p => (p.Unit, p.Tile)).ToHashSet());
        for (int a = 0; a < armies; a++)
        for (int b = a + 1; b < armies; b++)
            Assert.True(Army(s, a).Min(p => Army(s, b).Min(q => Math.Max(Math.Abs(p.Tile.X - q.Tile.X), Math.Abs(p.Tile.Y - q.Tile.Y)))) >= 30, $"{a} och {b} står för nära varandra");
        // Det går att komma fram till alla, också med traktorn.
        var paths = new Pathfinder(s.Map);
        foreach (var p in s.People) Assert.True(paths.CanReach(p.Tile, Army(s, 0)[0].Tile, MoveClass.Vehicle), $"{p.Tile} är avskuren");

        TilePoint Turned(TilePoint p, int i) => new(i is 1 or 2 ? def.Width - 1 - p.X : p.X, i is 2 or 3 ? def.Height - 1 - p.Y : p.Y);
    }

    /// <summary>
    /// Inte bara armén utan varje led: den som är nummer tre i en grupp i norr är nummer tre i samma grupp i söder, på den speglade rutan,
    /// också när grupperna har vänt sig mot varandra. Förut speglades leden bara mellan öst och väst, och de södra arméerna vann oftare.
    /// </summary>
    [Fact]
    public void EveryLineInTheSouthIsTheMirrorImageOfTheOneInTheNorth()
    {
        var def = TestData.Map("stora_slaget");
        var s = GameState.NewMatch(MatchSetup.OnMap(1, def, TestData.Game, def.Starts.Select(_ => new PlayerSetup(Faction.Storgarden, false)).ToArray()));
        var armies = Enumerable.Range(0, 4).Select(i => s.Groups.Where(g => g.Owner == i).ToList()).ToArray();
        Compare();
        // Mot varandra: de i norr åt söder, och de i söder åt norr.
        for (byte i = 0; i < 4; i++)
            foreach (var g in armies[i]) Give(s, i, CommandType.TurnGroup, g.Id, i < 2 ? 4 : 0);
        Assert.All(armies[0], g => Assert.Equal(4, g.Facing));
        Assert.All(armies[3], g => Assert.Equal(0, g.Facing));
        Compare();

        void Compare()
        {
            for (int i = 1; i < 4; i++)
            for (int n = 0; n < armies[0].Count; n++)
            {
                var (north, other) = (armies[0][n], armies[i][n]);
                Assert.Equal((north.Unit, north.Members.Count), (other.Unit, other.Members.Count));
                for (int k = 0; k < north.Members.Count; k++)
                {
                    var t = north.SlotTile(k);
                    var turned = new TilePoint(i is 1 or 2 ? def.Width - 1 - t.X : t.X, i is 2 or 3 ? def.Height - 1 - t.Y : t.Y);
                    Assert.True(turned == other.SlotTile(k), $"armé {i}, {s.Data.Units[north.Unit].Id} nummer {k}: {other.SlotTile(k)} i stället för {turned}");
                }
            }
        }
    }

    [Fact]
    public void TheArmyFollowsTheCampAndThePlace()
    {
        var def = TestData.Map("stora_slaget");
        // Två på en karta för fyra, på den andra och den tredje platsen.
        var setup = new MatchSetup(1, def.Width, def.Height, new[] { new PlayerSetup(Faction.Storgarden, false, def.Starts[2]), new PlayerSetup(Faction.Torpet, false, def.Starts[1]) }, TestData.Game, def);
        var s = GameState.NewMatch(setup);
        Assert.All(Army(s, 0), p => Assert.True(p.Tile.X > def.Width / 2 && p.Tile.Y > def.Height / 2));
        Assert.All(Army(s, 1), p => Assert.True(p.Tile.X > def.Width / 2 && p.Tile.Y < def.Height / 2));
        Assert.Contains(Army(s, 0), p => s.Data.Units[p.Unit].Id == "flaskkavalleriet");
        Assert.Contains(Army(s, 1), p => s.Data.Units[p.Unit].Id == "honschocktruppen");
    }

    [Fact]
    public void AFieldHasNothingThatBelongsToAFarm()
    {
        var def = TestData.Map("slagfaltet");
        var plain = MatchSetup.OnMap(4, def, TestData.Game, new PlayerSetup(Faction.Torpet, false), new PlayerSetup(Faction.Storgarden, false));
        var chosen = GameState.NewMatch(plain with { Start = MatchStart.Quick, Places = PlaceRule.Places });
        Assert.Empty(chosen.Buildings);
        Assert.Empty(chosen.Places);
        Assert.False(chosen.HasThicketVictory);

        // Ingen bygger eller trampar stig där.
        var s = GameState.NewMatch(plain);
        Give(s, 0, CommandType.PlaceBuilding, s.Data.Building("vedboden").Index, 30, 30);
        Give(s, 0, CommandType.PlanPath, 30, 30);
        Give(s, 0, CommandType.PlaceTrap, 31, 30);
        Assert.Empty(s.Buildings);
        Assert.Equal(PathState.None, s.Map.PathAt(new TilePoint(30, 30)));
        Assert.Empty(s.Traps);
    }

    [Theory]
    [InlineData("\"storgarden\"", "\"grannen\"")]
    [InlineData("\"facing\": 2, \"columns\": 9", "\"facing\": 8, \"columns\": 9")]
    [InlineData("\"count\": 14", "\"count\": 0")]
    [InlineData("\"at\": [20, 28]", "\"at\": [120, 28]")]
    public void ABrokenArmyIsRefusedWhenTheMapIsRead(string from, string to)
    {
        string json = TestData.Read("maps/slagfaltet.json");
        Assert.Contains(from, json);
        Assert.Throws<GameDataException>(() => MapDef.Parse(json.Replace(from, to)));
    }

    [Theory]
    [InlineData("\"unit\": \"rosa\"", "\"unit\": \"traktorn\"")]
    [InlineData("\"unit\": \"rosa\"", "\"unit\": \"finns_inte\"")]
    [InlineData("\"unit\": \"rosa\"", "\"unit\": \"hundkojan\"")]
    [InlineData("\"count\": 14", "\"count\": 21")]
    public void AnArmyTheCampCannotHaveIsRefusedWhenTheMatchStarts(string from, string to)
    {
        var def = MapDef.Parse(TestData.Read("maps/slagfaltet.json").Replace(from, to));
        Assert.Throws<ArgumentException>(() => GameState.NewMatch(MatchSetup.OnMap(1, def, TestData.Game, (Faction.Torpet, false), (Faction.Storgarden, false))));
    }

    // ---- Orken ----

    /// <summary>Alla orkar lika mycket mer, så att förbanden är värda lika mycket mot varandra som på gården.</summary>
    [Fact]
    public void EveryoneLastsLongerThanAtHome()
    {
        var s = Start();
        int percent = s.Data.Battlefield.MoodPercent;
        Assert.InRange(percent, 200, 400);
        Assert.All(s.People, p =>
        {
            var u = s.Data.Units[p.Unit];
            Assert.Equal((u.Mood * percent / 100, u.Mood * percent / 100), (p.Mood, s.MaxMood(p)));
            // Den som träffas av salthagel går hem direkt hur mycket humör den än har, så gubben har samma skott som annars.
            Assert.Equal(u.Hero ? u.MaxShots : u.MaxShots * percent / 100, p.Shots);
            Assert.Equal(p.Shots, s.MaxShots(p));
        });

        var home = GameState.NewMatch(MatchSetup.OnMap(1, TestData.Map("grannarna"), TestData.Game, new PlayerSetup(Faction.Torpet, false), new PlayerSetup(Faction.Storgarden, false)));
        Assert.All(home.People.Where(p => p.Unit >= 0), p => Assert.Equal((home.Data.Units[p.Unit].Mood, home.Data.Units[p.Unit].MaxShots), (home.MaxMood(p), home.MaxShots(p))));
    }

    /// <summary>Datorns folk är trötta från början på lätt. Den som spelar själv har alltid utvilat folk.</summary>
    [Theory]
    [InlineData(Difficulty.Easy)]
    [InlineData(Difficulty.Normal)]
    [InlineData(Difficulty.Hard)]
    public void OnEasyTheComputersMenAreTiredFromTheStart(Difficulty level)
    {
        var s = GameState.NewMatch(MatchSetup.OnMap(1, TestData.Map("slagfaltet"), TestData.Game, new PlayerSetup(Faction.Torpet, false, null, level), new PlayerSetup(Faction.Storgarden, true, null, level)));
        Assert.All(Army(s, 0), p => Assert.Equal(s.MaxMood(p), p.Mood));
        int percent = level == Difficulty.Easy ? s.Data.Battlefield.EasyMoodPercent : 100;
        Assert.All(Army(s, 1), p => Assert.Equal(s.MaxMood(p) * percent / 100, p.Mood));
        Assert.InRange(s.Data.Battlefield.EasyMoodPercent, 50, 90);
    }

    /// <summary>Termosen går att använda en gång, så den ska räcka lika långt som på gården.</summary>
    [Fact]
    public void TheThermosHelpsAsMuchAsAtHome()
    {
        var s = Start();
        s.Tick(None);
        var thermos = s.Data.Heroes.Abilities.Single(a => a.Kind == TrickKind.Cheer);
        var hero = s.HeroOf(1)!;
        var near = Army(s, 1).Where(p => Math.Max(Math.Abs(p.Tile.X - hero.Tile.X), Math.Abs(p.Tile.Y - hero.Tile.Y)) <= thermos.Radius && s.MaxMood(p) > 100).ToList();
        Assert.NotEmpty(near);
        foreach (var p in near) s.HurtForTest(p, 90);
        var before = near.ToDictionary(p => p.Id, p => p.Mood);
        Give(s, 1, CommandType.UseAbility, thermos.Index);
        Assert.All(near, p => Assert.Equal(before[p.Id] + thermos.Mood * s.Data.Battlefield.MoodPercent / 100, p.Mood));
    }

    /// <summary>
    /// Den som stormar slår en gång i språnget, och det slaget tar lika stor del av den andres humör som på gården. Annars vore räfsorna,
    /// suggorna och cyklarna värda mindre mot de andra på ett slagfält.
    /// </summary>
    [Theory]
    [InlineData("rafsbrigaden", 0)]
    [InlineData("flaskkavalleriet", 1)]
    [InlineData("cykelkaren", 1)]
    public void ToStormIsWorthAsMuchAsAtHome(string unit, byte owner)
    {
        int home = StormStrike(new Farm(width: 60, height: 40).State, unit, owner);
        var field = Start();
        int here = StormStrike(field, unit, owner);
        Assert.Equal(home * field.Data.Battlefield.MoodPercent / 100, here);
    }

    /// <summary>Hur mycket humör det tar när en ensam soldat stormar en ensam räfsa, på en bit av kartan där ingen annan är.</summary>
    private static int StormStrike(GameState s, string unit, byte owner)
    {
        foreach (var p in Army(s, 0).Concat(Army(s, 1)).ToList()) s.HurtForTest(p, 100_000);
        int y = s.MapHeight / 2, x = s.MapWidth / 2;
        Person One(byte of, string id, int at, int facing) =>
            s.SpawnSoldierIn(s.NewGroupForTest(of, s.Data.Unit(id), new TilePoint(at, y), facing, 1), s.Data.Unit(id));
        var man = One(owner, unit, x - 3, 2);
        var foe = One((byte)(1 - owner), "rafsbrigaden", x + 2, 6);
        s.Groups[foe.Group].StillUntil = 100_000;
        s.Tick(new[] { new Command(s.TickCount, owner, CommandType.AttackGroup, man.Group, foe.Group) });
        s.Tick(new[] { new Command(s.TickCount, owner, CommandType.StormGroup, man.Group) });
        Assert.True(man.StormTicks > 0, "stormar inte");
        int before = foe.Mood;
        for (int i = 0; i < 200 && foe.Mood == before; i++) s.Tick(None);
        return before - foe.Mood;
    }

    /// <summary>Datorns gubbe räknar en utvilad soldat lika högt på ett slagfält som på gården, mot sig själv.</summary>
    [Fact]
    public void TheComputersHeroCountsTheOthersAsAtHome()
    {
        var field = Start();
        var home = new Farm(width: 60, height: 40).State;
        foreach (var id in new[] { "rafsbrigaden", "hogaffelgardet", "slangbellepojkarna", "gubben" })
        {
            var u = field.Data.Unit(id);
            var there = home.SpawnSoldierIn(home.NewGroupForTest(0, u, new TilePoint(20, 20), 2, 1), u);
            var here = field.People.First(p => p.Unit == u.Index);
            Assert.Equal(home.WorthOf(there), field.WorthOf(here));
        }
    }

    // ---- Medan det pågår ----

    [Fact]
    public void NobodyGetsHungryAndNobodySitsDownForCoffee()
    {
        var s = Start();
        var fuel = s.People.ToDictionary(p => p.Id, p => p.Fuel);
        // Sju dygn: söndagen och alla kafferaster är med.
        for (int i = 0; i < GameClock.WeekTicks; i++)
        {
            s.Tick(None);
            Assert.False(s.IsCoffeeBreak);
            Assert.False(s.HasCoffeeBreak(0));
        }
        Assert.All(s.People, p => Assert.Equal((s.MaxMood(p), PersonJob.Soldiering, fuel[p.Id]), (p.Mood, p.Job, p.Fuel)));
        Assert.Equal(-1, s.Winner);
    }

    [Fact]
    public void TheOneWhoGivesUpWalksOffTheField()
    {
        var s = Start();
        s.Tick(None);
        var p = Army(s, 1).First(q => s.Data.Units[q.Unit].Id == "rafsbrigaden");
        int group = p.Group, men = s.Groups[group].Members.Count, all = Army(s, 1).Count;
        SendHome(s, new[] { p });
        Assert.Equal(PersonJob.ToHome, p.Job);
        Assert.Equal(men - 1, s.Groups[group].Members.Count);
        Assert.Equal(all - 1, s.FightersLeft(1));
        TilePoint last = p.Tile;
        for (int i = 0; i < 600 && s.People.Any(q => q.Id == p.Id); i++)
        {
            last = p.Tile;
            s.Tick(None);
        }
        Assert.DoesNotContain(s.People, q => q.Id == p.Id);
        Assert.Equal(s.Battle!.Exits[1], last);
        Assert.Equal(1, s.Players[1].SoldiersLost);
    }

    [Fact]
    public void TheCatapultWithoutWoodGoesHome()
    {
        var s = Start();
        s.Tick(None);
        var thrower = Army(s, 0).First(q => s.Data.Units[q.Unit].Id == "vedkatapulten");
        var boy = Army(s, 0).First(q => s.Data.Units[q.Unit].Id == "slangbellepojkarna");
        thrower.Shots = boy.Shots = 0;
        Run(s, 20);
        Assert.Equal(PersonJob.ToHome, thrower.Job);
        // Pojken har händerna kvar.
        Assert.Equal(PersonJob.Soldiering, boy.Job);
    }

    [Fact]
    public void WhatCostsSomethingFromTheStoreCanBeUsedOnce()
    {
        var s = Start();
        s.Tick(None);
        var abilities = s.Data.Heroes.Abilities;
        int sling = abilities.Single(a => a.Kind == TrickKind.Sling).Index, thermos = abilities.Single(a => a.Kind == TrickKind.Cheer).Index;
        Assert.Equal(TrickAnswer.Ready, s.CanUseAbility(0, sling));
        Give(s, 0, CommandType.UseAbility, sling);
        Assert.Single(s.Slings);
        Assert.Equal(TrickAnswer.Empty, s.CanUseAbility(0, sling));
        foreach (var p in Army(s, 1)) s.HurtForTest(p, 20);
        Give(s, 1, CommandType.UseAbility, thermos);
        Assert.Equal(TrickAnswer.Empty, s.CanUseAbility(1, thermos));
        Run(s, 2 * 60 * GameState.TicksPerSecond);
        Assert.Equal(TrickAnswer.Empty, s.CanUseAbility(0, sling));
        Assert.Equal(TrickAnswer.Empty, s.CanUseAbility(1, thermos));
    }

    // ---- Slutet ----

    [Fact]
    public void TheLastOneStandingWins()
    {
        var s = Start();
        s.Tick(None);
        SendHome(s, Army(s, 1).Where(p => p.Id != s.HeroOf(1)!.Id));
        Run(s, 20);
        // Holger står kvar, och då är det inte slut.
        Assert.False(s.Players[1].Defeated);
        Assert.Equal(-1, s.Winner);
        SendHome(s, new[] { s.HeroOf(1)! });
        Run(s, 20);
        Assert.True(s.Players[1].Defeated);
        Assert.Equal(0, s.Winner);
        Assert.False(s.WonAtThicket);
    }

    [Fact]
    public void FourArmiesFightUntilOneIsLeft()
    {
        var s = Start("stora_slaget");
        s.Tick(None);
        foreach (int out_ in new[] { 0, 3, 1 })
        {
            Assert.Equal(-1, s.Winner);
            SendHome(s, Army(s, out_));
            Run(s, 20);
            Assert.True(s.Players[out_].Defeated);
        }
        Assert.Equal(2, s.Winner);
    }

    [Fact]
    public void ATeamStandsAsLongAsOneOfItsArmiesDoes()
    {
        var s = Start("stora_slaget", teams: true);
        s.Tick(None);
        SendHome(s, Army(s, 0));
        SendHome(s, Army(s, 1));
        Run(s, 20);
        Assert.Equal(-1, s.Winner);
        SendHome(s, Army(s, 3));
        Run(s, 20);
        Assert.True(s.HasWon(0));
        Assert.True(s.HasWon(2));
        Assert.False(s.HasWon(1));
    }

    [Fact]
    public void WhenTheLastOnesLeaveTogetherTheyDrawLots()
    {
        var winners = new HashSet<int>();
        for (ulong seed = 1; seed <= 12; seed++)
        {
            var s = Start(seed: seed);
            s.Tick(None);
            SendHome(s, s.People.ToList());
            Run(s, 20);
            Assert.InRange(s.Winner, 0, 1);
            winners.Add(s.Winner);
        }
        Assert.Equal(2, winners.Count);
    }

    // ---- Repriserna och sparfilerna ----

    [Theory, MemberData(nameof(Fields))]
    public void TheReplayCarriesTheArmies(string map, int armies)
    {
        var def = TestData.Map(map);
        var setup = MatchSetup.OnMap(3, def, TestData.Game, def.Starts.Select((_, i) => new PlayerSetup((Faction)(i % 2), i > 0, null, Difficulty.Hard)).ToArray());
        var s = GameState.NewMatch(setup);
        var replay = SimReplay.For(setup);
        for (int i = 0; i < 3000 && s.Winner < 0; i++)
        {
            var commands = i == 50 ? new[] { new Command(i, 0, CommandType.MoveGroup, 1, 30, 30) } : None;
            replay.Record(i, commands);
            s.Tick(commands);
            replay.AfterTick(s);
        }
        var read = SimReplay.FromBytes(replay.ToBytes());
        Assert.Equal(def.Troops, read.Map.Troops);
        Assert.True(read.Map.IsBattlefield);
        Assert.Equal(armies, read.Map.Starts.Length);
        Assert.Equal(s.Hash(), read.Play(TestData.Game).Hash());
        var copy = Sim.Replay.Snapshot.Read<GameState>(Sim.Replay.Snapshot.Write(s, TestData.Game), TestData.Game);
        Assert.Equal(s.Hash(), copy.Hash());
        for (int i = 0; i < 300; i++)
        {
            s.Tick(None);
            copy.Tick(None);
        }
        Assert.Equal(s.Hash(), copy.Hash());
    }
}
