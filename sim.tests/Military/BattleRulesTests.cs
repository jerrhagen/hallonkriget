using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Military;

/// <summary>Stridens regler från O3: en soldat per ruta, vem som jagas, skotten och skrämseln, och vem som slår vem.</summary>
public class BattleRulesTests
{
    private static Farm Field() => new(width: 60, height: 40);

    private static List<Person> Squad(Farm farm, byte owner, string unit, int count, int x, int y, int columns = 5)
    {
        var u = farm.Data.Unit(unit);
        var list = new List<Person>();
        for (int i = 0; i < count; i++) list.Add(farm.State.SpawnSoldier(owner, u, new TilePoint(x + i / columns, y + i % columns)));
        farm.Run(2);
        return list;
    }

    [Fact]
    public void OnlyOneSoldierFightsOnEachTile()
    {
        var farm = Field();
        var ours = Squad(farm, 0, "rafsbrigaden", 12, 10, 10);
        var theirs = Squad(farm, 1, "hogaffelgardet", 4, 30, 10);
        farm.Command(CommandType.AttackGroup, ours[0].Group, theirs[0].Group);
        int fights = 0;
        for (int t = 0; t < 1200; t++)
        {
            farm.Run(1);
            var striking = ours.Concat(theirs).Where(p => p.Role == PersonRole.Soldier && p.StrikeTimer == farm.Data.Combat.StrikeTicks).ToList();
            fights += striking.Count;
            Assert.Equal(striking.Count, striking.Select(p => p.Tile).Distinct().Count());
        }
        Assert.True(fights > 20, "det ska ha varit en strid");
    }

    /// <summary>Armén ska ta gården, inte springa efter bärarna: folk slås bara av den de står intill.</summary>
    [Fact]
    public void SoldiersDoNotChasePeopleWhoWork()
    {
        var farm = Field();
        var store = farm.PlaceDone("boden", 40, 10);
        var man = Squad(farm, 1, "rafsbrigaden", 1, 30, 12)[0];
        var carrier = farm.State.SpawnPerson(0, PersonRole.Carrier, new TilePoint(34, 16));
        farm.Command(CommandType.AttackBuilding, man.Group, store.Id, player: 1);
        farm.RunUntil(() => store.IsTaken, 1000 + farm.State.TicksToTake(store), "boden är tagen");
        Assert.Equal(PersonRole.Carrier, carrier.Role);
        Assert.Equal(0, farm.State.Players[0].GaveUp);
    }

    [Fact]
    public void AScareIsNotWorseWithMoreGeese()
    {
        int Loss(int geese)
        {
            var farm = Field();
            Squad(farm, 0, "gasskvadronen", geese, 10, 10);
            var man = farm.State.SpawnSoldier(1, farm.Data.Unit("rafsbrigaden"), new TilePoint(12, 11));
            man.MoodTimer = 10_000;
            foreach (var p in farm.State.People.Where(p => p.Owner == 0)) p.StrikeTimer = 10_000; // bara väsandet
            int before = man.Mood;
            farm.Run(20);
            return before - man.Mood;
        }
        Assert.Equal(2 * TestData.Game.Unit("gasskvadronen").Scare!.PerSecond, Loss(1));
        Assert.Equal(Loss(1), Loss(5));
    }

    [Fact]
    public void WithoutShotsAndFarFromTheBarnTheHensPeckInstead()
    {
        var farm = Field();
        var hens = Squad(farm, 0, "honschocktruppen", 10, 10, 10);
        var man = Squad(farm, 1, "rafsbrigaden", 1, 14, 12)[0];
        foreach (var h in hens) h.Shots = 0;
        farm.RunUntil(() => man.Role != PersonRole.Soldier, 1200, "räfsan ger upp för näbbarna");
        Assert.All(hens, h => Assert.Equal(0, h.Shots));
    }

    [Fact]
    public void TheCatapultHitsAGroupButNotTheOneWhoStandsNextToIt()
    {
        var farm = Field();
        var catapult = Squad(farm, 0, "vedkatapulten", 1, 10, 12)[0];
        var crowd = Squad(farm, 1, "rafsbrigaden", 9, 17, 11, columns: 3);
        foreach (var p in crowd) farm.State.Groups[p.Group].StillUntil = 100_000;
        farm.RunUntil(() => crowd.Count(p => p.Mood < 60 - 10) >= 3, 200, "ett lass träffar flera");

        var near = Field();
        var alone = Squad(near, 0, "vedkatapulten", 1, 10, 12)[0];
        var man = near.State.SpawnSoldier(1, near.Data.Unit("rafsbrigaden"), new TilePoint(11, 12));
        near.RunUntil(() => alone.Role != PersonRole.Soldier, 3000, "den som når fram vinner");
        Assert.Equal(PersonRole.Soldier, man.Role);
    }

    /// <summary>Soldater som står hemma äter innan de är riktigt hungriga, så att de är mätta när ordern kommer.</summary>
    [Fact]
    public void SoldiersAtHomeEatBeforeTheyAreHungry()
    {
        var farm = new Farm(width: 40, height: 30);
        var table = farm.PlaceDone("kafferepet", 10, 10);
        farm.Put(table, "knackebrod", 5);
        var man = Squad(farm, 0, "rafsbrigaden", 1, 14, 14)[0];
        man.Mood = 60 * farm.Data.Combat.SoldierEatAt / 100;
        farm.RunUntil(() => farm.State.Players[0].Eaten[farm.G("knackebrod")] > 0, 400, "soldaten äter");
    }

    /// <summary>
    /// Sten, sax, påse med ungefär lika dyra grupper, från designdokumentet: gardet stoppar kavalleriet och
    /// räfsorna, höns slår slangbellor, gäss slår höns, och katapulten slår den som skjuter men inte den som hinner fram till den.
    /// </summary>
    [Theory]
    [InlineData("hogaffelgardet", 8, "rafsbrigaden", 16)]
    [InlineData("hogaffelgardet", 8, "flaskkavalleriet", 6)]
    [InlineData("flaskkavalleriet", 6, "rafsbrigaden", 16)]
    [InlineData("flaskkavalleriet", 6, "slangbellepojkarna", 9)]
    [InlineData("honschocktruppen", 20, "slangbellepojkarna", 9)]
    [InlineData("gasskvadronen", 15, "honschocktruppen", 20)]
    [InlineData("vedkatapulten", 4, "slangbellepojkarna", 9)]
    [InlineData("rafsbrigaden", 16, "vedkatapulten", 4)]
    public void TheDearerUnitsPayOffAgainstWhatTheyAreMadeFor(string winner, int n, string loser, int m)
    {
        // Båda sidorna av fältet, så att ingen vinner på platsen.
        int Fight(bool west)
        {
            var farm = Field();
            byte w = (byte)(west ? 0 : 1), l = (byte)(west ? 1 : 0);
            var good = Squad(farm, w, winner, n, west ? 12 : 40, 14, columns: 8);
            var bad = Squad(farm, l, loser, m, west ? 40 : 12, 14, columns: 8);
            for (int t = 0; t < 6000; t++)
            {
                if (t % 100 == 0)
                    foreach (var g in farm.State.Groups.Where(g => !g.IsEmpty && g.Order == GroupOrder.Idle).ToList())
                        if (farm.State.Groups.FirstOrDefault(o => o.Owner != g.Owner && !o.IsEmpty) is { } foe)
                            farm.Command(CommandType.AttackGroup, g.Id, foe.Id, player: g.Owner);
                farm.Run(1);
                if (good.All(p => p.Unit < 0 || p.Mood <= 0) || bad.All(p => p.Unit < 0 || p.Mood <= 0)) break;
            }
            int Left(List<Person> squad) => squad.Where(p => p.Unit >= 0 && p.Mood > 0).Sum(p => p.Mood) * 100 / squad.Count / farm.Data.Unit(squad == good ? winner : loser).Mood;
            return Left(good) - Left(bad);
        }
        int margin = Fight(true) + Fight(false);
        Assert.True(margin > 0, $"{winner} förlorade mot {loser} med {-margin / 2} procent");
    }
}
