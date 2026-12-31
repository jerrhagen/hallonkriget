using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Ai;

/// <summary>Ett antal hela matcher dator mot dator, spelade en gång och använda av alla testen i klassen.</summary>
public sealed class ComputerMatches
{
    public sealed class Side
    {
        public Faction Faction;
        public int HungryAt40, FirstAttack = -1, ArmyThen, FalseStarts;
        public int[] Built = Array.Empty<int>(), Produced = Array.Empty<int>(), Equipped = Array.Empty<int>();
    }

    public sealed record Match(int Winner, int Minutes, Side[] Sides, bool AtThicket);

    public IReadOnlyList<Match> Normal { get; }

    /// <summary>Med snabbstart.</summary>
    public IReadOnlyList<Match> Quick { get; }

    /// <summary>Bara förråden räknas, som i de första versionerna.</summary>
    public IReadOnlyList<Match> StoresOnly { get; }

    public ComputerMatches()
    {
        Normal = PlayAll(24, Difficulty.Normal, Difficulty.Normal);
        Quick = PlayAll(24, Difficulty.Normal, Difficulty.Normal, MatchStart.Quick);
        StoresOnly = PlayAll(8, Difficulty.Normal, Difficulty.Normal, victory: VictoryRule.StoresOnly);
    }

    /// <summary>Lägren byter sida varannan match, och svårigheterna varannan omgång om två.</summary>
    public static Match[] PlayAll(int count, Difficulty first, Difficulty second, MatchStart start = MatchStart.Normal, VictoryRule victory = VictoryRule.ThicketOrStores)
    {
        var map = TestData.Map("grannarna");
        var matches = new Match[count];
        Parallel.For(0, count, i => matches[i] = Play(map, i, first, second, start, victory));
        return matches;
    }

    private static Match Play(MapDef map, int index, Difficulty first, Difficulty second, MatchStart start, VictoryRule victory)
    {
        bool swap = index % 2 == 1, levels = index / 2 % 2 == 1;
        var s = GameState.NewMatch(MatchSetup.OnMap((ulong)(300 + index), map, TestData.Game,
            new PlayerSetup(swap ? Faction.Storgarden : Faction.Torpet, true, null, levels ? second : first),
            new PlayerSetup(swap ? Faction.Torpet : Faction.Storgarden, true, null, levels ? first : second)) with { Start = start, Victory = victory });
        var sides = s.Players.Select(p => new Side { Faction = p.Faction }).ToArray();
        var none = Array.Empty<Command>();
        var starving = new HashSet<int>();
        var began = new int[sides.Length];
        while (s.Winner < 0 && s.TickCount < 120 * 600)
        {
            bool early = s.TickCount < 40 * 600;
            if (early)
            {
                starving.Clear();
                foreach (var p in s.People) if (p.Mood == 1 && p.Role != PersonRole.Soldier) starving.Add(p.Id);
            }
            s.Tick(none);
            // Hungern tar ett humör i taget. Den som blir slagen vid snåret, eller får sitt hus taget, går också hem, men inte hungrig.
            if (early)
                foreach (var e in s.Events)
                    if (e.Kind == GameEventKind.GaveUp && starving.Contains(e.Person) && !s.Events.Any(x => x.Kind == GameEventKind.Strike && x.Target == e.Person)) sides[e.Player].HungryAt40++;
            foreach (var p in s.Players)
            {
                bool attacking = s.Computer(p.Id)!.Attacking;
                if (attacking && began[p.Id] == 0) began[p.Id] = s.TickCount;
                else if (!attacking && began[p.Id] > 0)
                {
                    if (s.TickCount - began[p.Id] < 100 && s.Winner < 0) sides[p.Id].FalseStarts++;
                    began[p.Id] = 0;
                }
                if (sides[p.Id].FirstAttack >= 0 || !attacking) continue;
                sides[p.Id].FirstAttack = s.TickCount;
                sides[p.Id].ArmyThen = s.ArmySize(p.Id);
            }
        }
        foreach (var p in s.Players)
        {
            sides[p.Id].Produced = p.Produced;
            sides[p.Id].Equipped = p.Equipped;
            sides[p.Id].Built = new int[s.Data.Buildings.Count];
            foreach (var b in s.Buildings)
                if (b.Owner == p.Id && b.Stage != BuildingStage.Construction) sides[p.Id].Built[b.Def.Index]++;
        }
        return new Match(s.Winner, s.TickCount / 600, sides, s.WonAtThicket);
    }
}

/// <summary>
/// Balansens golv: det som ska gälla efter varje ändring av siffror eller regler. De noggranna siffrorna
/// kommer från <c>dotnet run --project sim.cli -c Release -- dator 1000 normal</c>.
/// </summary>
public class ComputerMatchTests : IClassFixture<ComputerMatches>
{
    private readonly ComputerMatches _matches;

    public ComputerMatchTests(ComputerMatches matches) => _matches = matches;

    private IEnumerable<ComputerMatches.Side> Sides => _matches.Normal.SelectMany(m => m.Sides);

    /// <summary>
    /// Ett hus som ingen behöver, eller en vara som inget hus gör, ska synas här. De snabbstartade matcherna räknas med:
    /// svagdrickan görs bara i var tionde gård, och i tjugofyra matcher kan den saknas av en slump.
    /// </summary>
    [Fact]
    public void TheWholeTreeIsUsed()
    {
        var data = TestData.Game;
        var sides = _matches.Normal.Concat(_matches.Quick).SelectMany(m => m.Sides).ToList();
        var houses = data.Buildings.Where(b => sides.All(s => s.Built[b.Index] == 0)).Select(b => b.Id);
        var goods = data.Goods.Where(g => sides.All(s => s.Produced[g.Index] == 0)).Select(g => g.Id);
        var units = data.Units.Where(u => !u.Household && u.Fixed is null && sides.All(s => s.Equipped[u.Index] == 0)).Select(u => u.Id);
        Assert.Empty(houses.Concat(goods).Concat(units));
    }

    /// <summary>
    /// Soldaterna räknas inte: den som är slagen till ett humör kvar ger upp av nästa hungriga minut. Förut räknades alla andra
    /// som gick hem, och testet slog fel sedan snåret kom. Av 96 matcher (frö 300–395) gick ingen hem av hunger, men i 26 en
    /// bärplockare som en vakt hade slagit eller tagit huset för.
    /// </summary>
    [Fact]
    public void NobodyGoesHomeHungryInTheFirstFortyMinutes() => Assert.All(Sides, s => Assert.Equal(0, s.HungryAt40));

    [Fact]
    public void TheFirstAttackComesLateAndWithMoreThanTwentySoldiers()
    {
        static ComputerMatches.Side? First(ComputerMatches.Match m) => m.Sides.Where(s => s.FirstAttack >= 0).OrderBy(s => s.FirstAttack).FirstOrDefault();
        Assert.All(_matches.StoresOnly, m =>
        {
            var first = First(m)!;
            Assert.True(first.FirstAttack >= 25 * 600, $"anfall redan minut {first.FirstAttack / 600}");
            Assert.True(first.ArmyThen > 20, $"bara {first.ArmyThen} soldater");
        });
        // Kriget om snåret börjar före det stora anfallet, och den som har tagit ut sig där får ibland ett mindre.
        var attacks = _matches.Normal.Select(First).OfType<ComputerMatches.Side>().ToList();
        Assert.All(attacks, a => Assert.True(a.FirstAttack >= 25 * 600, $"anfall redan minut {a.FirstAttack / 600}"));
        Assert.True(attacks.Count(a => a.ArmyThen > 20) * 2 >= attacks.Count, string.Join(", ", attacks.Select(a => a.ArmyThen)));
    }

    /// <summary>
    /// Ett anfall som har börjat blåses inte av inom tio sekunder. Förut hände det sex gånger per match, också med arton man mot tre:
    /// vakten vid snåret tog folk ur armén medan den gav sig av, och krigen blev därför långa (F7a).
    /// </summary>
    [Fact]
    public void AnAttackIsNotCalledOffAsItBegins() => Assert.InRange(Sides.Sum(s => s.FalseStarts), 0, _matches.Normal.Count / 4);

    /// <summary>Två sätt att vinna, och inget av dem är det enda. Målet är 25–50 procent vid snåret över många matcher (F7a, docs/beslut.md).</summary>
    [Fact]
    public void MatchesAreWonBothAtTheThicketAndByTakingTheStores()
    {
        int there = _matches.Normal.Count(m => m.AtThicket), all = _matches.Normal.Count;
        Assert.InRange(there, all / 8, all * 7 / 8);
        Assert.All(_matches.StoresOnly, m => Assert.False(m.AtThicket));
    }

    /// <summary>
    /// Lägrets egna enheter räknas också i de snabbstartade matcherna. Rosa är med i hälften av tusen matcher, både före och efter
    /// regelversion 29, men av de tjugofyra här i sju och av alla fyrtioåtta i femton. Gränsen är därför en fjärdedel av
    /// fyrtioåtta, förut en tredjedel av tjugofyra: annars avgör fröna.
    /// </summary>
    [Fact]
    public void TheArmiesAreMixedAndHaveTheirOwnUnits()
    {
        var data = TestData.Game;
        Assert.True(Sides.Count(s => data.Units.Count(u => !u.Server && s.Equipped[u.Index] > 0) >= 3) >= Sides.Count() * 3 / 4);
        foreach (var faction in new[] { Faction.Torpet, Faction.Storgarden })
        foreach (var own in data.Units.Where(u => u.AllowedFor(faction) && u.Faction != Hallonkriget.Sim.Data.FactionRule.Both))
        {
            var sides = _matches.Normal.Concat(_matches.Quick).SelectMany(m => m.Sides).Where(s => s.Faction == faction).ToList();
            int seen = sides.Count(s => s.Equipped[own.Index] > 0);
            Assert.True(seen >= sides.Count / 4, $"{own.Id} syns för sällan: i {seen} av {sides.Count}");
        }
    }

    /// <summary>Målet är tre av fyra matcher i tid, mätt på många (F7a, docs/beslut.md). Med tjugofyra är gränsen lägre, annars avgör fröna.</summary>
    [Fact]
    public void MostMatchesEndInTime()
    {
        Assert.True(_matches.Normal.Count(m => m.Winner >= 0 && m.Minutes is >= 45 and <= 75) >= _matches.Normal.Count * 5 / 8,
            string.Join(", ", _matches.Normal.Select(m => m.Minutes)));
        Assert.All(new[] { Faction.Torpet, Faction.Storgarden }, f => Assert.Contains(_matches.Normal, m => m.Winner >= 0 && m.Sides[m.Winner].Faction == f));
    }

    /// <summary>
    /// Med snabbstart är matcherna i snitt minst tio minuter kortare än de vanliga (sjutton till tjugo när många mäts). Hur många som slutar före en viss minut avgör fröna.
    /// </summary>
    [Fact]
    public void AQuickMatchIsShort()
    {
        var matches = _matches.Quick;
        Assert.All(matches, m => Assert.True(m.Minutes >= 25, $"slut redan minut {m.Minutes}"));
        Assert.True(matches.Sum(m => m.Minutes) + 10 * matches.Count <= _matches.Normal.Sum(m => m.Minutes) * matches.Count / _matches.Normal.Count, string.Join(", ", matches.Select(m => m.Minutes)) + " mot " + string.Join(", ", _matches.Normal.Select(m => m.Minutes)));
        Assert.All(matches, m =>
        {
            Assert.All(m.Sides, s => Assert.True(s.Produced[TestData.Game.GoodIndex("knackebrod")] > 0));
        });
    }

    /// <summary>Svår slår normal, och normal slår lätt. Med åtta matcher är gränsen låg; målet är fyra av fem.</summary>
    [Theory]
    [InlineData(Difficulty.Hard, Difficulty.Normal)]
    [InlineData(Difficulty.Normal, Difficulty.Easy)]
    public void AHarderComputerWinsMoreOften(Difficulty harder, Difficulty easier)
    {
        var matches = ComputerMatches.PlayAll(8, harder, easier);
        // Den svårare är spelare 0 i de två första av varje fyra, sedan spelare 1.
        int wins = matches.Select((m, i) => m.Winner == (i / 2 % 2 == 1 ? 1 : 0)).Count(won => won);
        Assert.True(wins >= 5, $"{harder} vann {wins} av {matches.Length} mot {easier}");
    }
}
