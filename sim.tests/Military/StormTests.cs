using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Military;

/// <summary>
/// Att storma: de sista rutorna i språng och ett första slag som känns. Det kostar andan, och mot ett garde som väntar med
/// högafflarna fram, en gärdsgård eller en råttfälla går det illa.
/// </summary>
public class StormTests
{
    private static Farm Field() => new(width: 60, height: 40);
    private static StormRules Rules => TestData.Game.Combat.Storm;

    private static List<Person> Squad(Farm farm, byte owner, string unit, int count, int x, int y, int facing)
    {
        var u = farm.Data.Unit(unit);
        var g = farm.State.NewGroupForTest(owner, u, new TilePoint(x, y), facing, Math.Min(5, count));
        var list = new List<Person>();
        for (int i = 0; i < count; i++) list.Add(farm.State.SpawnSoldierIn(g, u));
        foreach (var p in list) p.MoodTimer = 100_000;
        farm.Run(1);
        return list;
    }

    private static int Apart(Person a, Person b) => GameState.Chebyshev(a.Tile, b.Tile);

    /// <summary>De springer fortare än de går, och det första slaget tar mycket mer än ett vanligt.</summary>
    [Theory]
    [InlineData("rafsbrigaden")]
    [InlineData("hogaffelgardet")]
    [InlineData("flaskkavalleriet")]
    public void TheFirstBlowAfterAStormIsHarder(string unit)
    {
        (int Ticks, int Damage) Attack(bool storm)
        {
            var farm = Field();
            byte owner = (byte)(unit == "flaskkavalleriet" ? 1 : 0), other = (byte)(1 - owner);
            var man = Squad(farm, owner, unit, 1, 20, 20, 2)[0];
            var foe = Squad(farm, other, "rafsbrigaden", 1, 25, 20, 6)[0];
            farm.State.Groups[foe.Group].StillUntil = 100_000;
            farm.Command(CommandType.AttackGroup, man.Group, foe.Group, player: owner);
            if (storm) farm.Command(CommandType.StormGroup, man.Group, player: owner);
            int start = farm.State.TickCount, before = foe.Mood;
            farm.RunUntil(() => foe.Mood < before, 200, "första slaget");
            return (farm.State.TickCount - start, before - foe.Mood);
        }
        var (walk, plain) = Attack(false);
        var (run, hard) = Attack(true);
        Assert.True(run < walk * 3 / 4, $"{run} tick i språng mot {walk} i vanlig takt");
        Assert.True(hard >= plain + farm_storm(unit) - 1, $"{hard} mot {plain}");
        static int farm_storm(string id) => TestData.Game.Unit(id).Storm;
    }

    /// <summary>Kavalleriets chock: den som träffas och står kvar knuffas ett steg bakåt.</summary>
    [Fact]
    public void ThePigsPushTheOneTheyHitBackwards()
    {
        var farm = Field();
        var pig = Squad(farm, 1, "flaskkavalleriet", 1, 26, 20, 6)[0];
        var man = Squad(farm, 0, "rafsbrigaden", 1, 20, 20, 2)[0];
        farm.State.Groups[man.Group].StillUntil = 100_000;
        farm.Command(CommandType.AttackGroup, pig.Group, man.Group, player: 1);
        farm.Command(CommandType.StormGroup, pig.Group, player: 1);
        farm.RunUntil(() => man.Mood < 60, 200, "träffen");
        Assert.Equal(new TilePoint(19, 20), man.Tile);
        farm.Run(30);
        Assert.True(Apart(pig, man) <= 1, "suggan följer efter");
    }

    /// <summary>Efteråt är de andfådda: långsammare och lättare att slå, tills de har hämtat andan. Och ordern går inte att ge igen genast.</summary>
    [Fact]
    public void TheyAreWindedAfterwardsAndMustRest()
    {
        var farm = Field();
        var men = Squad(farm, 0, "rafsbrigaden", 5, 20, 20, 2);
        var foes = Squad(farm, 1, "slangbellepojkarna", 5, 26, 20, 6);
        foreach (var f in foes) f.Shots = 0;
        farm.State.Groups[foes[0].Group].StillUntil = 100_000;
        int walking = farm.State.EffectiveSpeed(men[0]);
        Assert.True(farm.State.CanStorm(0, men[0].Group));
        farm.Command(CommandType.StormGroup, men[0].Group);
        Assert.True(men.All(m => m.StormTicks > 0), string.Join(" ", men.Select(m => $"{m.Tile}:{m.StormTicks}:{m.Job}")));
        Assert.False(farm.State.CanStorm(0, men[0].Group));
        Assert.True(farm.State.EffectiveSpeed(men[0]) > walking * 3 / 2);
        farm.RunUntil(() => men.All(m => m.StormTicks == 0), Rules.Ticks + 5, "språnget är slut");
        var winded = men.Where(m => m.WindedTicks > 0).ToList();
        Assert.NotEmpty(winded);
        Assert.All(winded, m => Assert.True(farm.State.EffectiveSpeed(m) < walking));
        farm.Command(CommandType.StormGroup, men[0].Group);
        Assert.All(men, m => Assert.Equal(0, m.StormTicks));
        farm.RunUntil(() => farm.State.TickCount >= farm.State.Groups[men[0].Group].StormReadyAt, Rules.RestTicks + 5, "vilan är över");
        Assert.All(men, m => Assert.Equal(0, m.WindedTicks));
    }

    /// <summary>För tidigt: språnget tar slut på vägen, och de kommer fram trötta utan det hårda slaget.</summary>
    [Fact]
    public void AStormFromTooFarAwayIsWasted()
    {
        var farm = Field();
        var man = Squad(farm, 0, "rafsbrigaden", 1, 10, 20, 2)[0];
        var foe = Squad(farm, 1, "rafsbrigaden", 1, 30, 20, 6)[0];
        farm.State.Groups[foe.Group].StillUntil = 100_000;
        farm.Command(CommandType.AttackGroup, man.Group, foe.Group);
        Assert.False(farm.State.CanStorm(0, man.Group), "ingen fiende inom håll");
        farm.RunUntil(() => farm.State.CanStorm(0, man.Group), 400, "fienden inom håll");
        farm.Command(CommandType.StormGroup, man.Group);
        farm.RunUntil(() => foe.Mood < 60, 400, "första slaget");
        Assert.Equal(60 - 3, foe.Mood);
    }

    /// <summary>Ett garde som står still vänt mot dem tar emot med högafflarna: det är den som stormar som får smällen.</summary>
    [Theory]
    [InlineData("rafsbrigaden")]
    [InlineData("flaskkavalleriet")]
    public void AStandingGuardMeetsTheStormWithItsForks(string unit)
    {
        var farm = Field();
        byte owner = (byte)(unit == "flaskkavalleriet" ? 1 : 0), other = (byte)(1 - owner);
        var man = Squad(farm, owner, unit, 1, 20, 20, 2)[0];
        var guard = Squad(farm, other, "hogaffelgardet", 1, 25, 20, 6)[0];
        farm.State.Groups[guard.Group].StillUntil = 100_000;
        farm.State.Groups[man.Group].StillUntil = farm.State.TickCount + 20;
        farm.Run(20);
        int before = man.Mood;
        farm.Command(CommandType.StormGroup, man.Group, player: owner);
        farm.RunUntil(() => man.Mood < before || guard.Mood < 90, 200, "mötet");
        Assert.True(before - man.Mood >= 2 * (7 - farm.Data.Unit(unit).Defence), $"tappade bara {before - man.Mood}");
        Assert.True(guard.Mood >= 90 - 7, $"gardet tappade {90 - guard.Mood}");
        Assert.True(man.WindedTicks > 0);
    }

    /// <summary>Bakifrån har gardet inga högafflar framme.</summary>
    [Fact]
    public void TheGuardDoesNotStopAStormFromBehind()
    {
        var farm = Field();
        var pig = Squad(farm, 1, "flaskkavalleriet", 1, 26, 20, 6)[0];
        var guard = Squad(farm, 0, "hogaffelgardet", 1, 20, 20, 6)[0];
        farm.State.Groups[guard.Group].StillUntil = 100_000;
        var front = farm.State.SpawnSoldier(1, farm.Data.Unit("rafsbrigaden"), new TilePoint(19, 20));
        farm.RunUntil(() => guard.Foe == front.Id && guard.CombatTicks > 0, 100, "gardet är upptaget");
        front.StrikeTimer = 10_000;
        int before = guard.Mood;
        farm.Command(CommandType.StormGroup, pig.Group, player: 1);
        farm.RunUntil(() => pig.StormTicks == 0, 200, "träffen");
        Assert.Equal(100 - 10, pig.Mood + (100 - 10 - farm.Data.Unit("flaskkavalleriet").Mood));
        Assert.True(before - guard.Mood > 20, $"bara {before - guard.Mood}");
    }

    /// <summary>Den som stormar rakt på en gärdsgård springer in i den, och en råttfälla är dubbelt så elak i språng.</summary>
    [Fact]
    public void WallsAndTrapsEndTheStormBadly()
    {
        var farm = Field();
        for (int y = 0; y < 40; y++) farm.State.PlaceForTest(1, farm.Data.Building("gardsgard"), new TilePoint(24, y)).CompleteAtOnce(Array.Empty<GoodAmount>());
        var men = Squad(farm, 0, "rafsbrigaden", 3, 20, 20, 2);
        var foes = Squad(farm, 1, "rafsbrigaden", 3, 27, 20, 6);
        farm.State.Groups[foes[0].Group].StillUntil = 100_000;
        farm.Command(CommandType.StormGroup, men[0].Group);
        farm.RunUntil(() => men.Any(m => m.Mood < 60), 200, "någon springer in i muren");
        var hit = men.First(m => m.Mood < 60);
        Assert.Equal(60 - Rules.CrashMood, hit.Mood);
        Assert.Equal(0, hit.StormTicks);
        Assert.True(hit.WindedTicks > 0);

        int Trapped(bool storm)
        {
            var f = Field();
            var man = Squad(f, 0, "hogaffelgardet", 1, 20, 20, 2)[0];
            var foe = Squad(f, 1, "rafsbrigaden", 1, 26, 20, 6)[0];
            f.State.Groups[foe.Group].StillUntil = 100_000;
            f.Command(CommandType.PlaceTrap, 23, 20, player: 1);
            f.State.Traps[0].Armed = true;
            f.Command(CommandType.AttackGroup, man.Group, foe.Group);
            if (storm) f.Command(CommandType.StormGroup, man.Group);
            f.RunUntil(() => man.Mood < 90, 200, "fällan");
            return 90 - man.Mood;
        }
        Assert.Equal(GameState.TrapDamage, Trapped(false));
        Assert.Equal(2 * GameState.TrapDamage, Trapped(true));
    }

    /// <summary>Skyttar, djur, maskiner, kaffedrängar och andras grupper stormar inte, och ett konstigt kommando gör ingenting.</summary>
    [Fact]
    public void OnlyMenOnFootAndPigsStorm()
    {
        var farm = Field();
        Squad(farm, 1, "rafsbrigaden", 2, 24, 20, 6);
        foreach (var (unit, y) in new[] { ("slangbellepojkarna", 18), ("gasskvadronen", 20), ("kaffedrangen", 22) })
        {
            var g = Squad(farm, 0, unit, 1, 20, y, 2)[0].Group;
            Assert.False(farm.State.CanStorm(0, g), unit);
            farm.Command(CommandType.StormGroup, g);
        }
        farm.Command(CommandType.StormGroup, 0);
        farm.Command(CommandType.StormGroup, 999);
        farm.Command(CommandType.StormGroup, -1);
        Assert.All(farm.State.People, p => Assert.Equal(0, p.StormTicks));
    }

    /// <summary>Också i språng är det en man per ruta, och ingen springer igenom en fiende.</summary>
    [Fact]
    public void AStormDoesNotRunThroughTheEnemy()
    {
        var farm = Field();
        var pigs = Squad(farm, 1, "flaskkavalleriet", 6, 28, 20, 6);
        var men = Squad(farm, 0, "rafsbrigaden", 15, 20, 20, 2);
        farm.Command(CommandType.AttackGroup, men[0].Group, pigs[0].Group);
        farm.Command(CommandType.StormGroup, pigs[0].Group, player: 1);
        farm.Command(CommandType.StormGroup, men[0].Group);
        int shocks = 0;
        for (int t = 0; t < 600; t++)
        {
            farm.Run(1);
            shocks += farm.State.Events.Count(e => e.Kind == GameEventKind.Shock);
            var all = farm.State.People.Where(p => p.Role == PersonRole.Soldier && p.Job == PersonJob.Soldiering).ToList();
            foreach (var p in all)
            foreach (var q in all.Where(q => q.Owner > p.Owner))
                Assert.False(p.Tile == q.Tile, $"tick {t}: {p.Id} och {q.Id} är på samma ruta");
        }
        Assert.True(shocks >= 3, $"bara {shocks} stormande slag");
    }

    /// <summary>Datorn stormar när den anfaller, men inte rakt på ett garde som väntar.</summary>
    [Theory]
    [InlineData("rafsbrigaden", true)]
    [InlineData("hogaffelgardet", false)]
    public void TheComputerStormsButNotAStandingGuard(string foes, bool storms)
    {
        var s = GameState.NewMatch(new MatchSetup(7, 60, 40, new[]
        {
            new PlayerSetup(Faction.Storgarden, true, new TilePoint(5, 18)), new PlayerSetup(Faction.Torpet, false, new TilePoint(52, 18)),
        }, TestData.Game));
        var pigs = s.NewGroupForTest(0, s.Data.Unit("flaskkavalleriet"), new TilePoint(28, 21), 2, 5);
        for (int i = 0; i < 5; i++) s.SpawnSoldierIn(pigs, s.Data.Unit("flaskkavalleriet"));
        var guard = s.NewGroupForTest(1, s.Data.Unit(foes), new TilePoint(40, 21), 6, 5);
        for (int i = 0; i < 5; i++) s.SpawnSoldierIn(guard, s.Data.Unit(foes));
        guard.StillUntil = 100_000;
        s.Tick(new[] { new Command(s.TickCount, 0, CommandType.AttackBuilding, pigs.Id, 1) });
        bool stormed = false;
        for (int t = 0; t < 200; t++)
        {
            s.Tick(Array.Empty<Command>());
            stormed |= s.People.Any(p => p.Owner == 0 && p.StormTicks > 0);
        }
        Assert.Equal(storms, stormed);
    }

    /// <summary>På väg till samlingsplatsen håller den sig till planen: en stormning gör om marschen till ett anfall.</summary>
    [Fact]
    public void TheComputerDoesNotStormOnTheMarch()
    {
        var farm = new Farm(width: 60, height: 40);
        var pigs = Squad(farm, 0, "flaskkavalleriet", 5, 20, 20, 2);
        var rakes = Squad(farm, 1, "rafsbrigaden", 5, 25, 20, 6);
        var g = farm.State.Groups[pigs[0].Group];
        farm.Command(CommandType.MoveGroup, g.Id, 45, 20);
        Assert.Equal(GroupOrder.Move, g.Order);
        Assert.True(farm.State.CanStorm(0, g.Id));
        farm.State.StormWhenItPays(0);
        Assert.Equal(GroupOrder.Move, g.Order);
        Assert.All(pigs, p => Assert.Equal(0, p.StormTicks));

        farm.Command(CommandType.AttackGroup, g.Id, rakes[0].Group);
        farm.State.StormWhenItPays(0);
        Assert.Contains(pigs, p => p.StormTicks > 0);
    }

    /// <summary>
    /// Bilden frågar IsBraced och regeln frågar IsMetByForks. I vart och ett av fallen ska de vara ense: säger frågan ja får den som stormar
    /// framifrån slaget, och säger den nej går stormningen fram.
    /// </summary>
    [Theory]
    [InlineData("stått länge", true)]
    [InlineData("stått kort", false)]
    [InlineData("precis så länge som krävs", true)]
    [InlineData("andfådd", false)]
    [InlineData("i strid med en annan", false)]
    [InlineData("i strid med den som stormar", true)]
    [InlineData("motståndaren är borta", true)]
    [InlineData("uppställd i paus", false)]
    [InlineData("inget garde", false)]
    public void TheQuestionAndTheRuleAgree(string now, bool braced)
    {
        var (farm, man, guard) = Face(now == "inget garde" ? "rafsbrigaden" : "hogaffelgardet", manAt: new TilePoint(21, 20));
        var other = farm.State.SpawnSoldier(0, farm.Data.Unit("rafsbrigaden"), new TilePoint(26, 20));
        guard.LastStepAt = farm.State.TickCount - (now == "stått kort" ? 14 : now.StartsWith("precis") ? 15 : 100);
        if (now == "andfådd") guard.WindedTicks = 5;
        if (now == "uppställd i paus") guard.Pause = PauseKind.LinedUp;
        if (now is "i strid med en annan" or "motståndaren är borta") (guard.Foe, guard.CombatTicks) = (other.Id, 20);
        if (now == "motståndaren är borta") other.Tile = new TilePoint(40, 20);
        if (now == "i strid med den som stormar") (guard.Foe, guard.CombatTicks) = (man.Id, 20);
        man.Tile = new TilePoint(24, 20);
        man.StormTicks = 10;

        ulong before = farm.State.Hash();
        bool asked = farm.State.IsBraced(guard);
        Assert.Equal(before, farm.State.Hash());
        Assert.Equal(braced, asked);
        int mood = man.Mood;
        Assert.Equal(braced, farm.State.IsMetByForks(man, guard));
        Assert.Equal(braced, man.Mood < mood);
    }

    /// <summary>Gaffeln pekar åt ett håll. Den är fälld, men den som kommer från sidan eller bakifrån springer inte på den.</summary>
    [Theory]
    [InlineData(24, 20, true)]
    [InlineData(24, 19, true)]
    [InlineData(24, 21, true)]
    [InlineData(25, 19, false)]
    [InlineData(25, 21, false)]
    [InlineData(26, 20, false)]
    public void OnlyTheFrontIsCovered(int x, int y, bool met)
    {
        var (farm, man, guard) = Face("hogaffelgardet", manAt: new TilePoint(x, y));
        Assert.True(farm.State.IsBraced(guard));
        Assert.Equal(met, farm.State.IsMetByForks(man, guard));
    }

    /// <summary>I en riktig stormning säger frågan ja hela vägen tills den första är framme, och nej medan gardet går.</summary>
    [Fact]
    public void TheForksAreDownUntilTheStormArrives()
    {
        var farm = Field();
        var man = Squad(farm, 0, "rafsbrigaden", 1, 20, 20, 2)[0];
        var guard = Squad(farm, 1, "hogaffelgardet", 1, 27, 20, 6)[0];
        farm.Command(CommandType.MoveGroup, guard.Group, 26, 20, player: 1);
        farm.RunUntil(() => guard.StepProgress < guard.StepTotal, 50, "gardet går");
        Assert.False(farm.State.IsBraced(guard));
        farm.RunUntil(() => farm.State.IsBraced(guard), 100, "gardet står");
        farm.Command(CommandType.StormGroup, man.Group);
        // Också medan gardet måttar mot den som tar det sista steget
        while (man.Mood == 60)
        {
            Assert.True(farm.State.IsBraced(guard));
            farm.Run(1);
        }
        Assert.Equal(90, guard.Mood);
        Assert.False(farm.State.IsBraced(guard), "nu slåss gardet");
    }

    /// <summary>Den som ser ut att vara på sin vakt ska kunna storma. Vilar gruppen, har rast eller har språnget bakom sig står den som vanligt.</summary>
    [Theory]
    [InlineData("utvilad", true)]
    [InlineData("vilar", false)]
    [InlineData("har rast", false)]
    [InlineData("andfådd", false)]
    [InlineData("uppställd i paus", false)]
    [InlineData("skjuter", false)]
    public void OnlyThoseWhoMayStormArePoised(string now, bool poised)
    {
        var farm = Field();
        var man = Squad(farm, 0, now == "skjuter" ? "slangbellepojkarna" : "rafsbrigaden", 1, 20, 20, 2)[0];
        Squad(farm, 1, "rafsbrigaden", 1, 27, 20, 6);
        farm.Run(1);
        var g = farm.State.Groups[man.Group];
        if (now == "vilar") g.StormReadyAt = farm.State.TickCount + 5;
        if (now == "har rast") g.StillUntil = farm.State.TickCount + 5;
        if (now == "andfådd") man.WindedTicks = 5;
        if (now == "uppställd i paus") man.Pause = PauseKind.LinedUp;
        ulong before = farm.State.Hash();
        Assert.Equal(poised, farm.State.IsPoised(man));
        Assert.Equal(before, farm.State.Hash());
    }

    /// <summary>
    /// I hela slag mellan datorer: bilden visar hållningen när IsPoised gäller, en fiende är inom räckvidd och ingen står intill
    /// (PersonView.Falld.cs). Då ska gruppen alltid få storma. Utan frågan om vilan var det fel i de flesta tick.
    /// </summary>
    [Theory]
    [InlineData("slagfaltet", 1958)]
    [InlineData("slagfaltet", 7)]
    [InlineData("stora_slaget", 1958)]
    public void WhoeverLooksReadyMayStorm(string map, ulong seed)
    {
        var def = TestData.Map(map);
        var s = GameState.NewMatch(MatchSetup.OnMap(seed, def, TestData.Game, def.Starts.Select((_, i) => new PlayerSetup((Faction)(i % 2), true)).ToArray()));
        int shown = 0, wrong = 0, rests = 0;
        for (int i = 0; i < 3000; i++)
        {
            s.Tick(Array.Empty<Command>());
            foreach (var p in s.People)
            {
                if (p.Role != PersonRole.Soldier || p.Group < 0 || s.Data.Units[p.Unit].Storm <= 0) continue;
                int near = s.People.Where(q => q.Role == PersonRole.Soldier && !q.Inside && q.Job is not (PersonJob.ToHome or PersonJob.Resting) && s.AreEnemies(q.Owner, p.Owner))
                    .Select(q => Math.Max(Math.Abs(q.Tile.X - p.Tile.X), Math.Abs(q.Tile.Y - p.Tile.Y))).DefaultIfEmpty(int.MaxValue).Min();
                if (near <= 1 || near > s.Data.Combat.Storm.Reach) continue;
                if (s.TickCount < s.Groups[p.Group].StormReadyAt) rests++;
                if (!s.IsPoised(p)) continue;
                shown++;
                if (!s.CanStorm(p.Owner, p.Group)) wrong++;
            }
        }
        Assert.Equal(0, wrong);
        Assert.True(shown > 50, $"hållningen visades bara i {shown} tick");
        Assert.True(rests > 50, $"ingen vilade nära en fiende ({rests} tick), så provet säger inget");
    }

    /// <summary>En som stormar, och en på (25, 20) som är vänd åt vänster.</summary>
    private static (Farm Farm, Person Man, Person Guard) Face(string unit, TilePoint manAt)
    {
        var farm = Field();
        var man = Squad(farm, 0, "rafsbrigaden", 1, manAt.X, manAt.Y, 2)[0];
        var guard = Squad(farm, 1, unit, 1, 25, 20, 6)[0];
        farm.Run(1);
        (guard.LastStepAt, guard.Foe, guard.CombatTicks, guard.Facing) = (farm.State.TickCount - 100, -1, 0, 6);
        return (farm, man, guard);
    }
}
