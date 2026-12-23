using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Military;

/// <summary>
/// Två lika arméer som möts på ett speglat fält vinner lika ofta från väster som från öster. Förut tog
/// soldaterna alltid den västra av två lika bra rutor, så att den ena sidan oftare kom i den andras rygg.
/// </summary>
public class MirroredBattleTests
{
    private const int Width = 60;

    /// <summary>Vinner den västra armén? Null när ingen gör det.</summary>
    private static bool? WestWins(ulong seed)
    {
        // Varannan strid är det spelare 0 som står i öster, så att platsen i listan inte räknas in.
        int west = (int)(seed % 2);
        var homes = new[] { new TilePoint(3, 18), new TilePoint(Width - 6, 18) };
        var s = GameState.NewMatch(new MatchSetup(seed * 7919, Width, 40, new[]
        {
            new PlayerSetup(Faction.Torpet, false, homes[west]), new PlayerSetup(Faction.Torpet, false, homes[1 - west]),
        }, TestData.Game));
        var place = new Random((int)seed);
        foreach (var (unit, count) in new[] { ("rafsbrigaden", 10), ("hogaffelgardet", 8), ("slangbellepojkarna", 6), ("honschocktruppen", 6) })
        {
            int x = place.Next(14, 22), y = place.Next(4, 32);
            for (int k = 0; k < count; k++)
            for (byte p = 0; p < 2; p++)
            {
                int column = x + k / 5;
                s.SpawnSoldier(p, s.Data.Unit(unit), new TilePoint(p == west ? column : Width - 1 - column, y + k % 5));
            }
            for (int t = 0; t < 2; t++) s.Tick(Array.Empty<Command>());
        }
        int Left(int owner) => s.People.Count(p => p.Owner == owner && p.Role == PersonRole.Soldier && !s.Data.Units[p.Unit].Hero);
        for (int t = 0; t < 6000 && Left(0) > 0 && Left(1) > 0; t++)
        {
            var orders = new List<Command>();
            if (t % 50 == 0)
                foreach (var g in s.Groups.Where(g => !g.IsEmpty && g.Order == Hallonkriget.Sim.Military.GroupOrder.Idle && !s.Data.Units[g.Unit].Hero))
                    if (s.Groups.Where(o => o.Owner != g.Owner && !o.IsEmpty && !s.Data.Units[o.Unit].Hero).MinBy(o => GameState.Distance(o.Anchor, g.Anchor)) is { } enemy)
                        orders.Add(new Command(s.TickCount, g.Owner, CommandType.AttackGroup, g.Id, enemy.Id));
            s.Tick(orders);
        }
        return (Left(west), Left(1 - west)) switch { ( > 0, 0) => true, (0, > 0) => false, _ => null };
    }

    [Fact]
    public void EqualArmiesWinAsOftenFromBothSides()
    {
        const int battles = 600;
        var results = new bool?[battles];
        Parallel.For(0, battles, i => results[i] = WestWins((ulong)i + 1));
        int west = results.Count(r => r == true), east = results.Count(r => r == false);
        Assert.True(west + east > battles * 9 / 10, $"bara {west + east} strider avgjordes");
        // Slumpen ensam ger ungefär fyra procentenheter hit eller dit.
        Assert.True(west * 100 / (west + east) is >= 44 and <= 56, $"den västra armén vann {west} av {west + east}");
    }
}
