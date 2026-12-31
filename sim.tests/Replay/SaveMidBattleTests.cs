using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Tests.Stability;
using Xunit.Abstractions;

namespace Hallonkriget.Sim.Tests.Replay;

/// <summary>
/// Att spara och ladda mitt i det som är svårast att få med: ett snår som hålls, en grupp som stormar, folk som slåss.
/// Sparfilen är reprisen, så det som inte följer av uppsättningen och kommandona kommer inte tillbaka. Matchen sparas i
/// samma tick som snåret hålls och någon springer i en stormning, laddas, och båda spelas hundra tick till med samma
/// kommandon. Kontrollsumman ska vara lika i varje tick, och den laddade ska gå att spara och ladda en gång till. Detsamma
/// gäller ögonblicksbilden, som sparfilen har efter reprisen sedan autosparandet kom.
/// </summary>
[Collection(HeavyTests.Name)]
public class SaveMidBattleTests(ITestOutputHelper output)
{
    /// <summary>
    /// Matcher att leta i. Balansen ändras, så vilka som hamnar där är inte givet: två räcker. Klockan vid snåret går först när någon har
    /// kokat sylt, och det hinner sällan en gård där någon trycker på allt. De här är utvalda ur 240 (fyra kartor, index 0 till 59) sedan en
    /// grupp kunde dra sig ur en strid: då dög 33 av dem, och de som når dit tidigast står här.
    /// </summary>
    private static readonly (string Map, int Index)[] Candidates =
    {
        ("skogstjarnen", 4), ("skogstjarnen", 46), ("myrbacken", 40), ("slatten", 33), ("myrbacken", 8), ("skogstjarnen", 2), ("myrbacken", 38), ("skogstjarnen", 49),
        ("skogstjarnen", 19), ("grannarna", 14),
    };

    [Fact]
    public void ASaveWhileTheThicketIsHeldAndAGroupStormsLoadsToTheSameMatch()
    {
        int found = 0;
        foreach (var (mapId, index) in Candidates)
        {
            if (SaveAndLoadInTheMiddle(mapId, index)) found++;
            if (found == 2) break;
        }
        Assert.True(found > 0, "I ingen av matcherna stormade någon medan snåret hölls");
    }

    private bool SaveAndLoadInTheMiddle(string mapId, int index)
    {
        var map = TestData.Map(mapId);
        var players = map.Starts.Select((_, i) => new PlayerSetup((i + index) % 2 == 0 ? Faction.Torpet : Faction.Storgarden, true, null, Difficulty.Hard)).ToArray();
        var setup = MatchSetup.OnMap((ulong)(9000 + index), map, TestData.Game, players) with { Start = MatchStart.Quick };
        var state = GameState.NewMatch(setup);
        var replay = Sim.Replay.Replay.For(setup);
        var random = new RandomCommands((ulong)(60 + index), percent: 4);
        Assert.True(state.HasThicketVictory, "Matchen går inte att vinna vid snåret");

        void Step(GameState s, Sim.Replay.Replay r, List<Command> commands)
        {
            r.Record(s.TickCount, commands);
            s.Tick(commands);
            r.AfterTick(s);
        }

        bool InTheMiddle() => state.ThicketHolder != GameMap.NoOwner && state.People.Any(p => p.StormTicks > 0) && state.People.Any(p => p.Foe >= 0)
            && state.Players.Any(p => p.ThicketTicks > 0);
        while (state.TickCount < 60 * 600 && state.Winner < 0 && !InTheMiddle()) Step(state, replay, random.Next(state, _ => true));
        if (!InTheMiddle()) return false;
        output.WriteLine($"{mapId} {index}: sparar vid tick {state.TickCount}: snåret hålls av {state.ThicketHolder}, {state.People.Count(p => p.StormTicks > 0)} stormar, {state.People.Count(p => p.Foe >= 0)} slåss");

        byte[] saved = replay.ToBytes();
        var loadedReplay = Sim.Replay.Replay.FromBytes(saved);
        Assert.Equal(setup.Victory, loadedReplay.Victory);
        Assert.Equal(map.Thicket, loadedReplay.Map.Thicket);
        var loaded = loadedReplay.Play(TestData.Game);
        Assert.Equal(state.TickCount, loaded.TickCount);
        Assert.Equal(state.Hash(), loaded.Hash());
        Assert.Equal(state.ThicketHolder, loaded.ThicketHolder);
        Assert.Equal(state.Players.Select(p => p.ThicketTicks), loaded.Players.Select(p => p.ThicketTicks));
        Assert.Equal(state.People.Select(p => (p.Id, p.StormTicks, p.WindedTicks, p.Foe, p.Facing)), loaded.People.Select(p => (p.Id, p.StormTicks, p.WindedTicks, p.Foe, p.Facing)));

        for (int i = 0; i < 100 && state.Winner < 0; i++)
        {
            var commands = random.Next(state, _ => true);
            Step(state, replay, commands);
            Step(loaded, loadedReplay, commands);
            Assert.True(state.Hash() == loaded.Hash(), $"Den laddade matchen går isär {i + 1} tick efter laddningen");
        }

        // Sparfilen har också en ögonblicksbild (Snapshot), som laddas i stället för att matchen spelas upp. Den tas mitt i samma
        // strid, läses tillbaka, och ska sedan gå likadant som matchen den togs av: allt som inte sparas ska räknas fram igen.
        var copy = Sim.Replay.Snapshot.Read<GameState>(Sim.Replay.Snapshot.Write(state, TestData.Game), TestData.Game);
        Assert.Equal(state.Hash(), copy.Hash());
        for (int i = 0; i < 100 && state.Winner < 0; i++)
        {
            var commands = random.Next(state, _ => true);
            Step(state, replay, commands);
            Step(loaded, loadedReplay, commands);
            copy.Tick(commands);
            Assert.True(state.Hash() == copy.Hash(), $"Matchen ur ögonblicksbilden går isär {i + 1} tick efter laddningen");
            Assert.True(state.Hash() == loaded.Hash(), $"Den laddade matchen går isär {i + 101} tick efter laddningen");
        }

        // Och en gång till: det som sparas av den laddade matchen är samma match.
        var again = Sim.Replay.Replay.FromBytes(loadedReplay.ToBytes()).Play(TestData.Game);
        Assert.Equal(state.TickCount, again.TickCount);
        Assert.Equal(state.Hash(), again.Hash());
        Assert.Equal(replay.ToBytes(), loadedReplay.ToBytes());
        return true;
    }

    /// <summary>
    /// Samma match två gånger, där den ena byts mot sin egen ögonblicksbild var femtonde sekund, hela matchen igenom. Det som
    /// inte följer med i bilden ([NotSaved]) är då tomt gång på gång, mitt i byggen, strider, stormningar och spejarnas ärenden,
    /// och ska räknas fram igen utan att något märks: kontrollsumman ska vara lika i varje tick. SaveFileTests laddar tre gånger
    /// under de första fjorton minuterna; här laddas det sent också, när arméerna möts.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void AMatchLoadedFromItsSnapshotAgainAndAgainIsTheSameMatch(int which)
    {
        if (LongMatchTests.Rounds == 0 && which == 2) return;
        int minutes = LongMatchTests.Rounds > 0 ? 90 : 40;
        var (mapId, index) = which == 3 ? ("stora_slaget", 3) : which == 2 ? ("hallonbacken", 5) : LongMatchTests.MatchesWithFighting(minutes, 2000)[which];
        var map = TestData.Map(mapId);
        var alone = LongMatchTests.Match(map, index, Difficulty.Hard);
        var loaded = LongMatchTests.Match(map, index, Difficulty.Hard);
        var random = new RandomCommands((ulong)(60 + index), percent: 4);
        int loads = 0, fights = 0;
        for (int t = 0; t < minutes * 600 && alone.Winner < 0; t++)
        {
            var commands = random.Next(alone, _ => true);
            alone.Tick(commands);
            loaded.Tick(commands);
            Assert.True(alone.Hash() == loaded.Hash(), $"Olika tillstånd vid tick {t}, {t % 150} tick efter den senaste laddningen (nummer {loads})");
            if (alone.People.Any(p => p.Foe >= 0)) fights++;
            if (t % 150 != 149) continue;
            loaded = Sim.Replay.Snapshot.Read<GameState>(Sim.Replay.Snapshot.Write(loaded, TestData.Game), TestData.Game);
            loads++;
        }
        output.WriteLine($"{mapId} {index}: {loads} laddningar, strid i {fights} tick");
        Assert.True(which == 3 ? loads > 10 && fights > 500 : loads > 100 && fights > 1000, $"{loads} laddningar och strid i {fights} tick: provet prövade för lite");
    }
}
