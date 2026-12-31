using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Sim.Tests.Commands;

/// <summary>
/// Kommandona från steg O4 i en hel match, givna på måfå och ofta fel: samma kommandon genom byteformatet
/// ger samma tillstånd och samma händelser.
/// </summary>
public class NewCommandsReplayTests
{
    private static List<Command>[] Script(int ticks)
    {
        var rng = new Rng(77);
        var script = CommandScript.Generate(42, ticks, players: 4);
        CommandType[] types = { CommandType.Demolish, CommandType.RemovePath, CommandType.SetPriority, CommandType.HoldGood,
            CommandType.FeedGroup, CommandType.StormGroup, CommandType.CancelTraining, CommandType.BlockGood, CommandType.Train, CommandType.CancelFeeding, CommandType.RetreatGroup };
        for (int t = 0; t < ticks; t++)
        {
            // Varannan stig grusas också.
            foreach (var c in script[t].Where(c => c.Type == CommandType.PlanPath).ToList())
                if (rng.Chance(50)) script[t].Add(c with { Type = CommandType.PlanGravel });
            if (!rng.Chance(8)) continue;
            var type = types[rng.Next(types.Length)];
            int a = type == CommandType.RemovePath ? rng.Range(-2, 98) : rng.Range(-1, 60);
            int b = type == CommandType.RemovePath ? rng.Range(-2, 98) : rng.Range(-1, 45);
            // Riv inte allt på en gång.
            if (type == CommandType.Demolish && !rng.Chance(15)) continue;
            script[t].Add(new Command(t, (byte)rng.Range(0, 4), type, a, b, rng.Range(0, 1)));
        }
        return script;
    }

    [Fact]
    public void EveryCommandSurvivesTheByteFormat()
    {
        foreach (var type in Enum.GetValues<CommandType>())
        {
            var c = new Command(123456, 3, type, -1, 70000, int.MinValue);
            Assert.Equal(c, CommandCodec.Decode(CommandCodec.Encode(new[] { c })).Single());
        }
    }

    [Fact]
    public void TheSameCommandsGiveTheSameStateAndTheSameEvents()
    {
        const int ticks = 9000;
        var script = Script(ticks);
        var a = GameState.NewMatch(CommandScript.Setup(5));
        var b = GameState.NewMatch(CommandScript.Setup(5));
        int events = 0;
        for (int t = 0; t < ticks; t++)
        {
            a.Tick(script[t]);
            b.Tick(CommandCodec.Decode(CommandCodec.Encode(script[t])));
            events += a.Events.Count;
            Assert.True(a.Events.SequenceEqual(b.Events), $"olika händelser i tick {t}");
            if (t % 50 == 0) Assert.True(a.Hash() == b.Hash(), $"olika tillstånd efter tick {t}");
        }
        Assert.Equal(a.Hash(), b.Hash());
        Assert.True(events > 15, $"bara {events} händelser");
        Assert.Contains(a.Buildings, x => x.Demolished);
        Assert.NotEmpty(a.GravelSites);
        Assert.Contains(a.Buildings, x => (x.Priority == Priority.High) != x.Def.HighPriority && !x.Demolished);
    }

    [Fact]
    public void LookingAtTheEventsIsNotPartOfTheState()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var wall = farm.PlaceDone("gardsgard", 14, 14);
        farm.Command(CommandType.Demolish, wall.Id);
        Assert.NotEmpty(farm.State.Events);
        farm.Run(1);
        Assert.DoesNotContain(farm.State.Events, e => e.Kind == GameEventKind.Demolished);
    }

    [Fact]
    public void TheNewFieldsAreInTheHash()
    {
        void Differs(string what, Action<Farm, Building> change)
        {
            var farm = new Farm(start: new TilePoint(5, 5));
            var shed = farm.PlaceDone("boden", 14, 14);
            ulong before = farm.State.Hash();
            change(farm, shed);
            Assert.True(farm.State.Hash() != before, $"{what} saknas i Hash()");
        }
        Differs("prioriteten", (_, b) => b.SetPriority(0));
        Differs("spärren ut", (_, b) => b.SetHeld(3, true));
        Differs("den som tar huset", (_, b) => b.CaptureBy = 1);
        Differs("måltiden", (f, _) => f.State.People[0].MealDue = true);
    }
}
