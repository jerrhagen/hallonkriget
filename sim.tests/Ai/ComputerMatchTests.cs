using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Sim.Tests.Ai;

/// <summary>Ett antal hela matcher dator mot dator, spelade en gång och använda av alla testen i klassen.</summary>
public sealed class ComputerMatches
{
    public sealed class Side
    {
        public Faction Faction;
        public int GaveUpAt40, FirstAttack = -1, ArmyThen;
        public int[] Built = Array.Empty<int>(), Produced = Array.Empty<int>(), Equipped = Array.Empty<int>();
    }

    public sealed record Match(int Winner, int Minutes, Side[] Sides);

    public IReadOnlyList<Match> Normal { get; }

    /// <summary>Med snabbstart.</summary>
    public IReadOnlyList<Match> Quick { get; }

    public ComputerMatches()
    {
        Normal = PlayAll(16, Difficulty.Normal, Difficulty.Normal);
        Quick = PlayAll(16, Difficulty.Normal, Difficulty.Normal, MatchStart.Quick);
    }

    /// <summary>Lägren byter sida varannan match, och svårigheterna varannan omgång om två.</summary>
    public static Match[] PlayAll(int count, Difficulty first, Difficulty second, MatchStart start = MatchStart.Normal)
    {
        var map = TestData.Map("grannarna");
        var matches = new Match[count];
        Parallel.For(0, count, i => matches[i] = Play(map, i, first, second, start));
        return matches;
    }

    private static Match Play(MapDef map, int index, Difficulty first, Difficulty second, MatchStart start)
    {
        bool swap = index % 2 == 1, levels = index / 2 % 2 == 1;
        var s = GameState.NewMatch(MatchSetup.OnMap((ulong)(300 + index), map, TestData.Game,
            new PlayerSetup(swap ? Faction.Storgarden : Faction.Torpet, true, null, levels ? second : first),
            new PlayerSetup(swap ? Faction.Torpet : Faction.Storgarden, true, null, levels ? first : second)) with { Start = start });
        var sides = s.Players.Select(p => new Side { Faction = p.Faction }).ToArray();
        var none = Array.Empty<Command>();
        while (s.Winner < 0 && s.TickCount < 120 * 600)
        {
            s.Tick(none);
            foreach (var p in s.Players)
            {
                if (s.TickCount == 40 * 600) sides[p.Id].GaveUpAt40 = p.GaveUp;
                if (sides[p.Id].FirstAttack >= 0 || !s.Computer(p.Id)!.Attacking) continue;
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
        return new Match(s.Winner, s.TickCount / 600, sides);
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
    /// svagdrickan görs bara i var tionde gård, och i sexton matcher kan den saknas av en slump.
    /// </summary>
    [Fact]
    public void TheWholeTreeIsUsed()
    {
        var data = TestData.Game;
        var sides = _matches.Normal.Concat(_matches.Quick).SelectMany(m => m.Sides).ToList();
        var houses = data.Buildings.Where(b => sides.All(s => s.Built[b.Index] == 0)).Select(b => b.Id);
        var goods = data.Goods.Where(g => sides.All(s => s.Produced[g.Index] == 0)).Select(g => g.Id);
        var units = data.Units.Where(u => !u.Hero && u.Fixed is null && sides.All(s => s.Equipped[u.Index] == 0)).Select(u => u.Id);
        Assert.Empty(houses.Concat(goods).Concat(units));
    }

    [Fact]
    public void NobodyGoesHomeHungryInTheFirstFortyMinutes() => Assert.All(Sides, s => Assert.Equal(0, s.GaveUpAt40));

    [Fact]
    public void TheFirstAttackComesLateAndWithMoreThanTwentySoldiers()
    {
        Assert.All(_matches.Normal, m =>
        {
            var first = m.Sides.Where(s => s.FirstAttack >= 0).OrderBy(s => s.FirstAttack).First();
            Assert.True(first.FirstAttack >= 25 * 600, $"anfall redan minut {first.FirstAttack / 600}");
            Assert.True(first.ArmyThen > 20, $"bara {first.ArmyThen} soldater");
        });
    }

    [Fact]
    public void TheArmiesAreMixedAndHaveTheirOwnUnits()
    {
        var data = TestData.Game;
        Assert.True(Sides.Count(s => data.Units.Count(u => !u.Server && s.Equipped[u.Index] > 0) >= 3) >= Sides.Count() * 3 / 4);
        foreach (var faction in new[] { Faction.Torpet, Faction.Storgarden })
        foreach (var own in data.Units.Where(u => u.AllowedFor(faction) && u.Faction != Hallonkriget.Sim.Data.FactionRule.Both))
        {
            var sides = Sides.Where(s => s.Faction == faction).ToList();
            Assert.True(sides.Count(s => s.Equipped[own.Index] > 0) >= sides.Count / 3, $"{own.Id} syns för sällan");
        }
    }

    /// <summary>Av 400 matcher slutar 76–80 procent i tid (O8, F5). Med sexton är gränsen lägre, annars avgör fröna.</summary>
    [Fact]
    public void MostMatchesEndInTime()
    {
        Assert.True(_matches.Normal.Count(m => m.Winner >= 0 && m.Minutes is >= 45 and <= 75) >= _matches.Normal.Count * 5 / 8,
            string.Join(", ", _matches.Normal.Select(m => m.Minutes)));
        Assert.All(new[] { Faction.Torpet, Faction.Storgarden }, f => Assert.Contains(_matches.Normal, m => m.Winner >= 0 && m.Sides[m.Winner].Faction == f));
    }

    /// <summary>
    /// Med snabbstart är matcherna i snitt minst tio minuter kortare än de vanliga (av 400: 47 mot 68), och det första anfallet är
    /// lika stort. Hur många av sexton som slutar före en viss minut avgör fröna.
    /// </summary>
    [Fact]
    public void AQuickMatchIsShortButTheFirstAttackIsJustAsBig()
    {
        var matches = _matches.Quick;
        Assert.All(matches, m => Assert.True(m.Minutes >= 25, $"slut redan minut {m.Minutes}"));
        Assert.True(matches.Sum(m => m.Minutes) + 10 * matches.Count <= _matches.Normal.Sum(m => m.Minutes) * matches.Count / _matches.Normal.Count, string.Join(", ", matches.Select(m => m.Minutes)));
        Assert.All(matches, m =>
        {
            var first = m.Sides.Where(s => s.FirstAttack >= 0).OrderBy(s => s.FirstAttack).First();
            Assert.True(first.ArmyThen > 20, $"bara {first.ArmyThen} soldater");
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
