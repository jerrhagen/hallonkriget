using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Military;

/// <summary>Logen, rekryterna och utrustningen från units.json, designdokumentet (Enheter).</summary>
public class BarracksTests
{
    private static int U(Farm farm, string id) => farm.Data.Unit(id).Index;

    [Fact]
    public void UnitsAreReadFromData()
    {
        var data = TestData.Game;
        Assert.Equal(16, data.Units.Count);
        var fork = data.Unit("hogaffelgardet");
        Assert.Equal((7, 4, 90), (fork.Attack, fork.Defence, fork.Mood));
        // 0,8 rutor per sekund på gräs, i samma enhet som personernas fart.
        Assert.Equal(64, fork.Speed);
        Assert.Equal(10, data.Unit("honschocktruppen").GroupMax);
        Assert.Equal(1, data.Unit("traktorn").GroupMax);
        var barn = data.Building("logen");
        Assert.True(barn.Barracks);
        Assert.Contains(data.GoodIndex("rafsa"), barn.Accepts);
        Assert.Contains(data.GoodIndex("hona"), barn.Accepts);
        Assert.Contains(data.GoodIndex("vedkatapult"), barn.Accepts);
        Assert.Contains(data.GoodIndex("agg"), barn.Accepts);
        Assert.DoesNotContain(data.GoodIndex("brador"), barn.Accepts);
        Assert.Equal(data.Unit("vedtraven").Index, data.Building("vedtraven").FixedUnit);
    }

    [Fact]
    public void EveryPlayerStartsWithTheOldMan()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var hero = Assert.Single(farm.State.People, p => p.Role == PersonRole.Soldier);
        Assert.Equal("gubben", farm.Data.Units[hero.Unit].Id);
        Assert.Equal(6, hero.Shots);
        farm.Run(10);
        Assert.Equal(PersonJob.Soldiering, hero.Job);
        Assert.Single(farm.State.Groups);
        // Han står inte på stigar eller dörrar, där bärarna går.
        Assert.NotEqual(farm.Home.Entrance, hero.Tile);
    }

    [Fact]
    public void ARecruitWaitsInTheBarnAndBecomesARakeSoldier()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var barn = farm.PlaceDone("logen", 14, 5);
        var school = farm.PlaceDone("lillstugan", 10, 5);
        farm.Command(CommandType.Train, school.Id, farm.Data.ProfessionIndex("rekryt"));
        farm.Put(school, "kaffe");
        farm.RunUntil(() => farm.State.RecruitsIn(barn).Count == 1, 2000, "rekryten i logen");
        var recruit = farm.State.RecruitsIn(barn)[0];
        Assert.True(recruit.Inside);

        // Utan utrustning händer inget.
        farm.Command(CommandType.Equip, barn.Id, U(farm, "rafsbrigaden"), 1);
        Assert.Equal(PersonRole.Recruit, recruit.Role);

        farm.Put(barn, "rafsa");
        farm.Command(CommandType.Equip, barn.Id, U(farm, "rafsbrigaden"), 1);
        Assert.Equal(PersonRole.Soldier, recruit.Role);
        Assert.Equal(60, recruit.Mood);
        Assert.False(recruit.Inside);
        Assert.Equal(0, barn.InputCount(farm.G("rafsa")));
        farm.Run(5);
        Assert.True(recruit.Group >= 0);
        Assert.Equal(1, farm.State.Players[0].Equipped[U(farm, "rafsbrigaden")]);
    }

    [Theory]
    [InlineData("rafsbrigaden", 1, "rafsa:1")]
    [InlineData("hogaffelgardet", 1, "hogaffel:1 kastrullock:1 stickad_mossa:1")]
    [InlineData("slangbellepojkarna", 1, "slangbella:1")]
    [InlineData("gasskvadronen", 0, "gas:1")]
    [InlineData("kaffedrangen", 1, "")]
    [InlineData("honschocktruppen", 0, "hona:1 syfingerborgar:1")]
    [InlineData("vedkatapulten", 2, "vedkatapult:1")]
    [InlineData("flaskkavalleriet", 1, "sugga:1 tralans:1 lader:1 stickad_mossa:1")]
    [InlineData("traktorn", 1, "traktor:1 bensin:1")]
    public void GearFollowsTheSmallerTree(string unit, int recruits, string gear)
    {
        // beslut.md 2026-12-22, Enheternas utrustning. Utrustningen är per figur.
        var u = TestData.Game.Unit(unit);
        Assert.Equal(recruits, u.Recruits);
        Assert.Equal(gear, string.Join(" ", u.Gear.Select(a => $"{TestData.Game.Goods[a.Good].Id}:{a.Count}")));
    }

    private static Person Recruit(Farm farm, Hallonkriget.Sim.Buildings.Building barn)
    {
        int before = farm.State.RecruitsIn(barn).Count;
        var p = farm.State.SpawnPerson(barn.Owner, PersonRole.Recruit, barn.Entrance);
        farm.RunUntil(() => farm.State.RecruitsIn(barn).Count > before, 200, "rekryten i logen");
        return p;
    }

    /// <summary>
    /// Logen tar ingen ved förrän den första katapulten är på plats, så att veden räcker till annat. Då börjar den hämta
    /// av sig själv, och katapulten rullar ut med något att kasta (tredje speltestet: ingen hittade spärren).
    /// </summary>
    [Fact]
    public void TheFirstCatapultInTheBarracksUnblocksItsFirewood()
    {
        var farm = new Farm(width: 60, height: 30, start: new TilePoint(5, 5));
        for (int i = 0; i < 12; i++) farm.Home.AddByHand(farm.G("ved"));
        var barn = farm.PlaceDone("logen", 14, 5);
        farm.Run(300);
        Assert.True(barn.IsBlocked(farm.G("ved")));
        Assert.Equal(0, barn.InputCount(farm.G("ved")));
        Recruit(farm, barn);
        Recruit(farm, barn);
        farm.Home.AddByHand(farm.G("vedkatapult"));
        farm.RunUntil(() => barn.InputCount(farm.G("vedkatapult")) == 1, 600, "katapulten är buren till logen");
        Assert.False(barn.IsBlocked(farm.G("ved")));
        farm.RunUntil(() => barn.InputCount(farm.G("ved")) >= 10, 2000, "veden är buren till logen");
        farm.Command(CommandType.Equip, barn.Id, U(farm, "vedkatapulten"), 1);
        var catapult = Assert.Single(farm.State.People, p => p.Unit == U(farm, "vedkatapulten"));
        Assert.Equal(10, catapult.Shots);
        // Den som sedan själv spärrar veden får ha det så.
        farm.Command(CommandType.BlockGood, barn.Id, farm.G("ved"), 1);
        farm.Home.AddByHand(farm.G("vedkatapult"));
        farm.RunUntil(() => barn.InputCount(farm.G("vedkatapult")) == 1, 600, "nästa katapult");
        Assert.True(barn.IsBlocked(farm.G("ved")));
    }

    [Fact]
    public void ACatapultWithoutFirewoodLoadsWhenItComes()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var barn = farm.PlaceDone("logen", 14, 5);
        Recruit(farm, barn);
        Recruit(farm, barn);
        farm.Put(barn, "vedkatapult");
        farm.Command(CommandType.Equip, barn.Id, U(farm, "vedkatapulten"), 1);
        var catapult = Assert.Single(farm.State.People, p => p.Unit == U(farm, "vedkatapulten"));
        Assert.Equal(0, catapult.Shots);
        Assert.False(barn.IsBlocked(farm.G("ved")));
        // Den går tillbaka till logen och laddar när veden har kommit.
        farm.Put(barn, "ved", 10);
        farm.RunUntil(() => catapult.Shots == 10, 1500, "katapulten är laddad");
        Assert.Equal(1, farm.State.Players[0].Equipped[U(farm, "vedkatapulten")]);
    }

    /// <summary>
    /// Hönorna gick hem när hälften av skotten var borta, men ett helt ägg fick inte plats förrän alla var det. Då stod de
    /// kvar vid logens dörr tills de gav upp av hunger.
    /// </summary>
    [Fact]
    public void AHalfEmptyHenGetsAnEggAndGoesBackToHerPlace()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var barn = farm.PlaceDone("logen", 14, 5);
        farm.Put(barn, "agg", 2);
        var hen = farm.State.SpawnSoldier(0, farm.Data.Unit("honschocktruppen"), new TilePoint(20, 14));
        farm.Run(100);
        var at = hen.Tile;
        hen.Shots = 4;
        farm.RunUntil(() => hen.Shots == 10, 600, "hönan har laddat");
        Assert.Equal(1, barn.InputCount(farm.G("agg")));
        farm.RunUntil(() => hen.Tile == at, 600, "hönan är tillbaka");
    }

    /// <summary>Katapultens andra man går inte att använda en gång till i samma tick: då stod han kvar som en död själ i en grupp.</summary>
    [Fact]
    public void TheSecondManOfTheCatapultIsNotEquippedAgain()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var barn = farm.PlaceDone("logen", 14, 5);
        for (int i = 0; i < 3; i++) Recruit(farm, barn);
        farm.Put(barn, "vedkatapult");
        farm.Put(barn, "rafsa", 3);
        farm.State.Tick(new[]
        {
            new Command(farm.State.TickCount, 0, CommandType.Equip, barn.Id, U(farm, "vedkatapulten"), 1),
            new Command(farm.State.TickCount, 0, CommandType.Equip, barn.Id, U(farm, "rafsbrigaden"), 3),
        });
        farm.Run(20);
        Assert.Equal(1, farm.State.Players[0].Equipped[U(farm, "rafsbrigaden")]);
        var alive = farm.State.People.Select(p => p.Id).ToHashSet();
        Assert.All(farm.State.Groups.SelectMany(g => g.Members), m => Assert.Contains(m, alive));
    }

    [Fact]
    public void EachSideOnlyAsksForItsOwnGear()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var ours = farm.PlaceDone("logen", 14, 5);
        farm.Command(CommandType.PlaceBuilding, ours.Def.Index, 25, 15, player: 1);
        var theirs = farm.State.Buildings[^1];
        theirs.CompleteAtOnce(System.Array.Empty<Hallonkriget.Sim.Data.GoodAmount>());
        foreach (var good in new[] { "sugga", "tralans", "lader", "traktor", "bensin" })
        {
            Assert.Equal(0, ours.InputSpace(farm.G(good)));
            Assert.True(theirs.InputSpace(farm.G(good)) > 0, good);
        }
        foreach (var good in new[] { "hona", "syfingerborgar", "agg", "vedkatapult" })
        {
            Assert.True(ours.InputSpace(farm.G(good)) > 0, good);
            Assert.Equal(0, theirs.InputSpace(farm.G(good)));
        }
    }

    [Fact]
    public void TheOldManReloadsAtHomeWithoutCartridges()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var hero = farm.State.People.Single(p => p.Role == PersonRole.Soldier);
        Assert.Null(farm.Data.Units[hero.Unit].Ammo);
        farm.Run(20);
        hero.Shots = 0;
        int took = farm.RunUntil(() => hero.Shots == 6, 1000, "gubben har laddat om i stugan");
        Assert.True(took >= 300, $"omladdningen tar en halv minut vid dörren, inte {took} tick");
    }

    [Fact]
    public void TenHensMakeOneChickenShockTroop()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var barn = farm.PlaceDone("logen", 14, 5);
        foreach (var good in new[] { "hona", "syfingerborgar", "agg" }) farm.Put(barn, good, 10);
        farm.Command(CommandType.Equip, barn.Id, U(farm, "honschocktruppen"), 1);
        farm.Run(5);
        var hens = farm.State.People.Where(p => p.Unit == U(farm, "honschocktruppen")).ToList();
        Assert.Equal(10, hens.Count);
        Assert.All(hens, h => Assert.Equal(10, h.Shots)); // ett ägg räcker till tio kast
        Assert.Single(hens.Select(h => h.Group).Distinct());
        // Hönsen är inte folk och behöver inga sovplatser.
        Assert.Equal(14, farm.State.Population(0));
    }

    [Fact]
    public void StorgardenCannotMakeHens()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var barn = farm.PlaceDone("logen", 14, 5);
        foreach (var good in new[] { "hona", "syfingerborgar", "agg" }) farm.Put(barn, good, 10);
        // Spelare 1 är Storgården men logen är spelare 0:s, så kommandot gäller inte.
        farm.Command(CommandType.Equip, barn.Id, U(farm, "honschocktruppen"), 1, player: 1);
        Assert.DoesNotContain(farm.State.People, p => p.Unit == U(farm, "honschocktruppen"));
    }
}
