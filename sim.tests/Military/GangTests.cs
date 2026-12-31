using Hallonkriget.Sim.Ai;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;
using Hallonkriget.Sim.Places;
using Hallonkriget.Sim.Tests.Campaign;

namespace Hallonkriget.Sim.Tests.Military;

/// <summary>
/// Kortlaget och Jaktlaget, Algots och Holgers kamrater (gang i data/units.json): finns från start när två gårdar möts med platser, tar inga hus,
/// räknas inte vid husen eller i snåret och kommer tillbaka när de har vilat. Datorns går med gubben till platserna och aldrig till grannens gård.
/// </summary>
public class GangTests
{
    private const int Second = GameState.TicksPerSecond, Minute = 60 * Second;

    private static readonly Command[] Nothing = Array.Empty<Command>();

    private static UnitDef Unit => TestData.Game.Unit("ganget");

    private static GameState Match(string map, bool computer = false, bool places = true, Difficulty level = Difficulty.Normal, ulong seed = 5, MatchStart start = MatchStart.Normal, int farms = 2, GameData? data = null)
    {
        var def = TestData.Map(map);
        return GameState.NewMatch(MatchSetup.OnMap(seed, def, data ?? TestData.Game, def.Starts.Take(farms).Select((_, i) => new PlayerSetup((Faction)(i % 2), computer && i > 0, null, level)).ToArray()) with
        {
            Start = start,
            Places = places ? PlaceRule.Places : PlaceRule.None,
        });
    }

    private static List<Person> Of(GameState s, int player) => s.People.Where(p => p.Owner == player && p.Unit == Unit.Index).ToList();
    private static Building Home(GameState s, int player) => s.Buildings.First(b => b.Owner == player);
    private static int Apart(TilePoint a, TilePoint b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));

    [Theory, MemberData(nameof(QuickStartTests.Maps), MemberType = typeof(QuickStartTests))]
    public void EveryFarmHasItsOwnFromTheStart(string map)
    {
        foreach (var start in new[] { MatchStart.Normal, MatchStart.Quick })
        {
            var s = Match(map, start: start);
            s.Run(20 * Second);
            foreach (var p in s.Players)
            {
                var own = Of(s, p.Id);
                Assert.Equal(TestData.Game.Places!.Gang, own.Count);
                Assert.Single(own.Select(g => g.Group).Distinct());
                Assert.All(own, g => Assert.True(Apart(g.Tile, Home(s, p.Id).Entrance) <= 12, $"{g.Tile} är långt från {Home(s, p.Id).Entrance}"));
                // Ingen armé och ingen befolkning: gården har samma sängar och samma väg till de första soldaterna som förut.
                Assert.Equal(0, s.ArmySize(p.Id));
            }
        }
    }

    /// <summary>
    /// Med fler än två gårdar är gubbarna ensamma, och matchen är som om gänget inte fanns i speldatan: samma summor hur många och hur starka
    /// de än är. Det är antalet gårdar i matchen som räknas, inte kartan: två på Hallonbacken har sina gäng (EveryFarmHasItsOwnFromTheStart).
    /// </summary>
    [Theory, InlineData(3), InlineData(4)]
    public void WithMoreThanTwoFarmsThereIsNoGang(int farms)
    {
        var other = GameData.FromFiles(file => file switch
        {
            "platser.json" => TestData.Read(file).Replace("\"gang\": 4", "\"gang\": 9"),
            "units.json" => TestData.Read(file).Replace("\"id\": \"ganget\", \"name\": \"Gänget\", \"faction\": \"both\", \"attack\": 3", "\"id\": \"ganget\", \"name\": \"Gänget\", \"faction\": \"both\", \"attack\": 9"),
            _ => TestData.Read(file),
        });
        Assert.NotEqual(Unit.Attack, other.Unit("ganget").Attack);
        Assert.Equal(9, other.Places!.Gang);
        GameState a = Match("hallonbacken", computer: true, farms: farms), b = Match("hallonbacken", computer: true, farms: farms, data: other);
        Assert.False(a.HasGang);
        Assert.NotEmpty(a.Places);
        for (int minute = 0; minute < 8; minute++)
        {
            a.Run(Minute);
            b.Run(Minute);
            Assert.All(a.Players, p => Assert.Empty(Of(a, p.Id)));
            Assert.Equal(a.Hash(), b.Hash());
        }
    }

    /// <summary>
    /// Gänget följer valet Platser. Utan platser, i uppdragen och på slagfälten finns det inte, och där är matchen som förut: kontrollsummorna
    /// i DeterminismTests och reprisen i sim.tests/Replays är spelade innan gänget fanns.
    /// </summary>
    [Fact]
    public void WithoutPlacesThereIsNoGang()
    {
        foreach (var file in Directory.GetFiles(Path.Combine(ArchitectureTests.RepoRoot(), "data", "maps"), "*.json"))
        {
            var s = Match(Path.GetFileNameWithoutExtension(file), places: false);
            Assert.False(s.HasGang);
            Assert.All(s.Players, p => Assert.Empty(Of(s, p.Id)));
        }
        foreach (var m in TestData.Game.Campaign.Missions)
        {
            var s = GameState.NewMatch(MatchSetup.ForMission(m, TestData.Game));
            Assert.All(s.Players, p => Assert.Empty(Of(s, p.Id)));
        }
    }

    /// <summary>Den som ger upp vilar hemma, är sedan i gänget igen med fullt humör, och går till de andra där de är.</summary>
    [Fact]
    public void TheOneWhoGivesUpRestsAndGoesBackToTheOthers()
    {
        var s = Match("grannarna");
        s.Run(20 * Second);
        var man = Of(s, 0)[0];
        int group = man.Group, recruits = s.People.Count(p => p.Role == PersonRole.Recruit);
        var away = new TilePoint(Home(s, 0).Entrance.X + 24, Home(s, 0).Entrance.Y + 6);
        s.Tick(new[] { new Command(s.TickCount, 0, CommandType.MoveGroup, group, away.X, away.Y) });
        s.HurtForTest(man, 1000);
        Assert.Equal((PersonRole.Soldier, Unit.Index, -1), (man.Role, man.Unit, man.Group));
        Assert.Equal((4, recruits), (Of(s, 0).Count, s.People.Count(p => p.Role == PersonRole.Recruit)));
        while (man.Group < 0 && s.TickCount < 4 * Minute) s.Tick(Nothing);
        Assert.Equal((group, s.MaxMood(man)), (man.Group, man.Mood));
        s.Run(Minute);
        Assert.True(Apart(man.Tile, away) <= 4, $"{man.Tile} är långt från {away}");
        Assert.Equal(GroupOrder.Idle, s.Groups[group].Order);
    }

    /// <summary>Alla fyra slagna: de som kommer tillbaka blir en grupp igen, vid stugan.</summary>
    [Fact]
    public void WhenAllHaveGivenUpTheyMeetAgainAtHome()
    {
        var s = Match("grannarna");
        s.Run(20 * Second);
        foreach (var p in Of(s, 0)) s.HurtForTest(p, 1000);
        s.Run(4 * Minute);
        Assert.Single(Of(s, 0).Select(p => p.Group).Distinct());
        Assert.All(Of(s, 0), p => Assert.True(p.Group >= 0 && p.Mood == s.MaxMood(p)));
    }

    [Fact]
    public void TheyAreNeverHungryAndRecoverAtHome()
    {
        var s = Match("grannarna");
        s.Run(20 * Second);
        var own = Of(s, 0);
        s.Run(8 * Minute);
        Assert.All(own, p => Assert.Equal(s.MaxMood(p), p.Mood));
        foreach (var p in own) s.HurtForTest(p, 30);
        s.Run(Minute);
        Assert.All(own, p => Assert.Equal(s.MaxMood(p), p.Mood));
    }

    [Fact]
    public void NobodyCanOrderMoreOfThem()
    {
        var s = Match("grannarna");
        var home = Home(s, 0);
        var barn = s.PlaceForTest(0, s.Data.Building("logen"), new TilePoint(home.Origin.X + 8, home.Origin.Y + 8));
        barn.CompleteAtOnce(Array.Empty<GoodAmount>());
        s.Tick(new[] { new Command(s.TickCount, 0, CommandType.OrderUnits, barn.Id, Unit.Index, 1) });
        Assert.Empty(barn.Orders);
        Assert.DoesNotContain(TestData.Game.Units, u => u.Gang && (u.Hero || u.Recruits > 0 || u.Gear.Length > 0));
    }

    /// <summary>
    /// De räknas inte vid husen. De tar inget tillbaka, och de hindrar inte en räfsa vid dörren: den som kommer tillbaka från stugan hur många
    /// gånger som helst skulle annars hålla de sista husen i evighet.
    /// </summary>
    [Fact]
    public void TheyNeitherHoldAHouseNorTakeItBack()
    {
        var s = Match("grannarna");
        s.Run(10);
        var home = Home(s, 0);
        var door = home.Entrance;
        var hero = s.HeroOf(0)!;
        // Gubben räknas, så han får vara långt borta.
        void Stand(Person? rake)
        {
            Field.Put(s, hero, new TilePoint(door.X + 15, door.Y));
            foreach (var p in Of(s, 0)) (p.Tile, p.Mood) = (new TilePoint(door.X, door.Y + 2), s.MaxMood(p));
            if (rake is not null) (rake.Tile, rake.Mood) = (new TilePoint(door.X, door.Y + 1), s.MaxMood(rake));
        }
        var rake = s.SpawnSoldier(1, s.Data.Unit("rafsbrigaden"), new TilePoint(door.X, door.Y + 1));
        for (int t = 0; t < 5 * Minute && !home.IsTaken; t++)
        {
            Stand(rake);
            s.Tick(Nothing);
        }
        Assert.True(home.IsTaken);
        s.HurtForTest(rake, 1000);
        for (int t = 0; t < 2 * Minute; t++)
        {
            Stand(null);
            s.Tick(Nothing);
        }
        Assert.True(home.IsTaken);
    }

    /// <summary>Den som har gett upp går inte ut igen så länge det står en fiendesoldat på gården, men sedan gör den det.</summary>
    [Fact]
    public void NobodyComesOutInTheMiddleOfAnAttack()
    {
        var s = Match("grannarna");
        s.Run(10);
        var door = Home(s, 0).Entrance;
        foreach (var p in Of(s, 0)) s.HurtForTest(p, 1000);
        var rake = s.SpawnSoldier(1, s.Data.Unit("rafsbrigaden"), new TilePoint(door.X + 6, door.Y + 6));
        for (int t = 0; t < 6 * Minute; t++)
        {
            // Gubben skulle skjuta räfsan, så han står en bit bort.
            Field.Put(s, s.HeroOf(0)!, new TilePoint(door.X + 25, door.Y + 6));
            (rake.Tile, rake.Mood) = (new TilePoint(door.X + 6, door.Y + 6), s.MaxMood(rake));
            s.Tick(Nothing);
        }
        Assert.All(Of(s, 0), p => Assert.Equal(PersonJob.Resting, p.Job));
        s.HurtForTest(rake, 1000);
        s.Run(5 * Second);
        Assert.All(Of(s, 0), p => Assert.Equal(PersonJob.Soldiering, p.Job));
    }

    /// <summary>De tar inte grannens hus.</summary>
    [Fact]
    public void TheyTakeNoneOfTheNeighboursHouses()
    {
        var s = Match("grannarna");
        s.Run(10);
        foreach (var p in s.People.Where(p => p.Owner == 1 && p.Role == PersonRole.Soldier).ToList()) Field.Put(s, p, new TilePoint(Home(s, 0).Entrance.X - 2, Home(s, 0).Entrance.Y + 10));
        var door = Home(s, 1).Entrance;
        foreach (var p in Of(s, 0)) Field.Put(s, p, new TilePoint(door.X, door.Y + 1));
        s.Tick(new[] { new Command(s.TickCount, 0, CommandType.AttackBuilding, Of(s, 0)[0].Group, Home(s, 1).Id) });
        s.Run(3 * Minute);
        Assert.False(Home(s, 1).IsTaken);
        Assert.Equal(-1, s.Winner);
    }

    /// <summary>De räknas inte i snåret: där håller en räfsa det, fast grannens gäng står bredvid.</summary>
    [Fact]
    public void TheyDoNotCountInTheThicket()
    {
        var s = Match("grannarna");
        s.Run(10);
        var middle = new TilePoint((s.Thicket!.Value.X0 + s.Thicket.Value.X1) / 2, (s.Thicket.Value.Y0 + s.Thicket.Value.Y1) / 2);
        foreach (var p in Of(s, 0)) Field.Put(s, p, middle);
        s.Run(2 * Second);
        Assert.Contains(Of(s, 0), p => s.IsAtThicket(p.Tile));
        Assert.Equal(GameMap.NoOwner, s.ThicketHolder);
    }

    /// <summary>De stormar som de enkla förbanden, så att en ny spelare får prova det tidigt.</summary>
    [Fact]
    public void TheyCanStorm()
    {
        var s = Match("grannarna");
        s.Run(20 * Second);
        Assert.InRange(Unit.Storm, 1, TestData.Game.Unit("rafsbrigaden").Storm);
        var (ours, theirs) = (Of(s, 0), Of(s, 1));
        var field = new TilePoint(Home(s, 0).Entrance.X + 12, Home(s, 0).Entrance.Y + 4);
        for (int i = 0; i < 4; i++)
        {
            Field.Put(s, ours[i], new TilePoint(field.X, field.Y + i));
            Field.Put(s, theirs[i], new TilePoint(field.X + 5, field.Y + i));
        }
        s.Tick(new[] { new Command(s.TickCount, 0, CommandType.StormGroup, ours[0].Group) });
        s.Run(3);
        Assert.Contains(ours, p => p.StormTicks > 0);
    }

    /// <summary>Var och en ser ut som sig själv: fyra utseenden på varje gård, och numren går i följd.</summary>
    [Fact]
    public void NoTwoOfThemLookAlike()
    {
        var s = Match("grannarna");
        foreach (var p in s.Players)
        {
            var look = Unit.LookOf(p.Faction);
            Assert.Equal(TestData.Game.Places!.Gang, Of(s, p.Id).Select(q => look.FigureOf(q.Id)).Distinct().Count());
        }
    }

    /// <summary>De avgör aldrig ett stort slag: fyra av dem förlorar mot fyra räfsor, åt vilket håll de än kommer, och också när de stormar.</summary>
    [Theory, InlineData(false), InlineData(true)]
    public void FourOfThemLoseToFourRakes(bool storms)
    {
        int lost = 0;
        for (ulong seed = 1; seed <= 40; seed++) if (Fight(4, 4, "rafsbrigaden", storms, seed).Ours == 0) lost++;
        Assert.True(lost >= 36, $"förlorade bara {lost} av 40");
    }

    /// <summary>Mot en hel grupp räfsor sent i matchen är de borta utan att det märks.</summary>
    [Fact]
    public void AFullGroupHardlyNoticesThem()
    {
        int left = 0;
        for (ulong seed = 1; seed <= 10; seed++)
        {
            var (ours, theirs) = Fight(4, 12, "rafsbrigaden", true, seed);
            Assert.Equal(0, ours);
            left += theirs;
        }
        Assert.True(left >= 110, $"bara {left} av 120 var kvar");
    }

    /// <summary>Så många är kvar av gänget och av de andra när den ena sidan har gett upp.</summary>
    private static (int Ours, int Theirs) Fight(int gang, int others, string unit, bool storms, ulong seed, GameData? data = null)
    {
        var farm = new Farm(width: 60, height: 40, data: data);
        var s = farm.State;
        for (ulong i = 0; i < seed; i++) s.Rng.Next(100);
        byte side = (byte)(seed % 2);
        Group Squad(byte owner, UnitDef u, int count, int x)
        {
            var men = Enumerable.Range(0, count).Select(i => s.SpawnSoldier(owner, u, new TilePoint(x, 14 + i))).ToList();
            farm.Run(2);
            return s.Groups[men[0].Group];
        }
        var ours = Squad(side, s.Data.Unit("ganget"), gang, side == 0 ? 22 : 32);
        var rakes = Squad((byte)(1 - side), s.Data.Unit(unit), others, side == 0 ? 32 : 22);
        farm.Command(CommandType.AttackGroup, ours.Id, rakes.Id, player: side);
        farm.Command(CommandType.AttackGroup, rakes.Id, ours.Id, player: (byte)(1 - side));
        for (int i = 0; i < 2 * Minute && !ours.IsEmpty && !rakes.IsEmpty; i++)
        {
            if (storms && i % 5 == 0) farm.Command(CommandType.StormGroup, ours.Id, player: side);
            else s.Tick(Nothing);
        }
        return (ours.Members.Count(m => m >= 0), rakes.Members.Count(m => m >= 0));
    }

    /// <summary>
    /// Datorns gäng går med gubben till platserna och hem, och aldrig till grannens gård. Där någon är går ingen av dem till anfall
    /// tidigare än förut för gängets skull.
    /// </summary>
    [Theory, InlineData(Difficulty.Easy), InlineData(Difficulty.Normal), InlineData(Difficulty.Hard)]
    public void TheComputersFollowTheHeroToThePlacesAndNeverToTheNeighbour(Difficulty level)
    {
        var s = Match("grannarna", computer: true, level: level);
        int there = 0, near = 0, out_ = 0, home = 0, left = 0;
        while (s.TickCount < 20 * Minute)
        {
            s.Tick(Nothing);
            if (s.TickCount % Second != 0) continue;
            var own = Of(s, 1).Where(p => p.Job == PersonJob.Soldiering).ToList();
            // En plats kan ligga nära grannens gård. Annars har de ingenting där att göra, och de får aldrig order att ta ett hus.
            Assert.DoesNotContain(own, p => Apart(Home(s, 0).Entrance, p.Tile) < 15 && !s.Places.Any(q => Apart(q.Tile, p.Tile) <= 10));
            Assert.DoesNotContain(own, p => p.Group >= 0 && s.Groups[p.Group].Order == GroupOrder.AttackBuilding);
            if (own.Exists(p => s.Places.Any(q => Apart(q.Tile, p.Tile) <= 4))) there++;
            if (s.HeroOf(1) is not { } hero || own.Count == 0) continue;
            if (s.Computer(1)!.Hero!.Errand is not (HeroErrand.Visit or HeroErrand.Fight))
            {
                // Han sitter i tornet, vaktar eller är med armén. Då står de vid stugan, eller är på väg dit.
                home += own.Count(p => Apart(p.Tile, Home(s, 1).Entrance) <= 12);
                left += own.Count;
                continue;
            }
            out_++;
            if (own.Exists(p => Apart(p.Tile, hero.Tile) <= 12)) near++;
        }
        Assert.True(there > 60, $"bara {there} sekunder vid en plats");
        Assert.True(near * 10 >= out_ * 7, $"hos gubben {near} av {out_} sekunder");
        Assert.True(home * 10 >= left * 6, $"hemma {home} av {left}");
        Assert.False(s.Computer(1)!.WasAttacked);
    }

    /// <summary>Alla förråd tagna och bara gänget kvar: då är det slut, som förut. Annars kom de tillbaka i en evighet.</summary>
    [Fact]
    public void AFarmWithOnlyThemLeftHasLost()
    {
        var s = Match("grannarna");
        s.Run(10);
        foreach (var p in s.People.Where(p => p.Owner == 1 && p.Role == PersonRole.Soldier && p.Unit != Unit.Index).ToList()) s.HurtForTest(p, 1000);
        foreach (var b in s.Buildings.Where(b => b.Owner == 1)) b.TakenBy = 0;
        s.Run(Second);
        Assert.True(s.Players[1].Defeated);
    }
}
