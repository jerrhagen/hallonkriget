using System.Diagnostics;
using Hallonkriget.Game.Net;
using Hallonkriget.Sim.Advice;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Game.Ui;
using Hallonkriget.Sim.Replay;
using Xunit.Abstractions;
using Moment = Hallonkriget.Game.Net.SaveFile.Moment;

namespace Hallonkriget.Sim.Tests.Stability;

/// <summary>
/// Målen för hur fort kärnan ska gå, på den största kartan med fyra gårdar en bra bit in i matchen. Den bästa av fem omgångar
/// räknas, och gränserna är flera gånger högre än det som mäts (det står i docs/beslut.md, Prestanda): testet ska bli rött när
/// något har blivit en annan storleksordning, inte när datorn är långsam. Det noggranna måttet är sim.cli prestanda.
/// </summary>
[Collection("Tidsmatning")]
public class SpeedTests(ITestOutputHelper output)
{
    [Fact]
    public void ALongMatchWithFourFarmsKeepsUpAndOpensAtOnce()
    {
        var map = TestData.Map("hallonbacken");
        var setup = MatchSetup.OnMap(13, map, TestData.Game, map.Starts.Select((_, i) => new PlayerSetup(i % 2 == 0 ? Faction.Torpet : Faction.Storgarden, true)).ToArray()) with { Start = MatchStart.Quick, Victory = VictoryRule.StoresOnly };
        var state = GameState.NewMatch(setup);
        var replay = Sim.Replay.Replay.For(setup);
        void Tick()
        {
            state.Tick(Array.Empty<Command>());
            replay.AfterTick(state);
        }
        while (state.TickCount < 40 * 600) Tick();
        Assert.True(state.People.Count > 200 && state.Buildings.Count > 100, $"bara {state.People.Count} personer och {state.Buildings.Count} hus: det här mäter inte en stor match");

        // Ett tick räknas i samma bildruta som bilden ritas, och en bildruta är 16,7 ms. Femhundra tick är 50 sekunder av matchen.
        double mean = double.MaxValue, worst = double.MaxValue;
        for (int round = 0; round < 5; round++)
        {
            long total = 0, most = 0;
            for (int i = 0; i < 500; i++)
            {
                long before = Stopwatch.GetTimestamp();
                Tick();
                long took = Stopwatch.GetTimestamp() - before;
                (total, most) = (total + took, Math.Max(most, took));
            }
            (mean, worst) = (Math.Min(mean, Milliseconds(total) / 500), Math.Min(worst, Milliseconds(most)));
        }

        // Fortsätt i huvudmenyn: filen har en bild av tillståndet, så att matchen inte spelas om från början.
        var moment = new Moment(state, new MatchMemory(state, 0), new Advisor(AdvisorLines.Parse(TestData.Read("radgivare.json"), Faction.Torpet), 0));
        double take = Best(() => SaveFile.Take(replay, moment));
        byte[] file = SaveFile.Write(replay, moment);
        Moment? read = null;
        double open = Best(() => read = SaveFile.Read(file, TestData.Game).Moment);

        output.WriteLine($"{state.People.Count} personer, {state.Buildings.Count} hus. Tick {mean:F2} ms, värst {worst:F1} ms. Spara {take:F1} ms i spelets tråd, {file.Length / 1000} kB, öppna {open:F0} ms");
        Assert.Equal(state.Hash(), read!.State.Hash());
        Assert.True(mean < 2, $"ett tick tar {mean:F2} ms i medel");
        Assert.True(worst < 16, $"det värsta ticket tar {worst:F1} ms");
        Assert.True(take < 60, $"att spara stoppar spelet i {take:F1} ms");
        Assert.True(open < 200, $"att öppna en sparad match tar {open:F0} ms");
    }

    private static double Milliseconds(long ticks) => ticks * 1000.0 / Stopwatch.Frequency;

    private static double Best(Action what)
    {
        double best = double.MaxValue;
        for (int round = 0; round < 5; round++)
        {
            long before = Stopwatch.GetTimestamp();
            what();
            best = Math.Min(best, Milliseconds(Stopwatch.GetTimestamp() - before));
        }
        return best;
    }
}
