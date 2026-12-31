using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Replay;
using Hallonkriget.Sim.Tests.Stability;
using Xunit.Abstractions;

namespace Hallonkriget.Sim.Tests.Replay;

/// <summary>
/// En sparfil som har gått sönder ska inte kunna hänga spelet eller ta allt minne när den laddas. Att ladda är att spela
/// upp, så en fil som säger att matchen var två miljarder tick lång, eller att kartan är hundra tusen rutor bred, måste
/// vägras redan när den läses. Det som går att läsa ska gå att spela upp på en stund, eller vägras med ett fel.
/// </summary>
public class BrokenSaveTests(ITestOutputHelper output)
{
    private static MatchSetup Farms => MatchSetup.OnMap(11, TestData.Map("grannarna"), TestData.Game, (Faction.Torpet, true), (Faction.Storgarden, true));

    private static Sim.Replay.Replay Record(MatchSetup? match = null)
    {
        var setup = match ?? Farms;
        var state = GameState.NewMatch(setup);
        var replay = Sim.Replay.Replay.For(setup);
        var random = new RandomCommands(12, percent: 30);
        for (int t = 0; t < 450; t++)
        {
            var commands = random.Next(state, _ => true);
            replay.Record(t, commands);
            state.Tick(commands);
            replay.AfterTick(state);
        }
        return replay;
    }

    [Fact]
    public void ABrokenSaveNeverAsksForMoreThanAWholeMatchCanBe()
    {
        var whole = Record();
        var bytes = whole.ToBytes();
        var rng = new Rng(77);
        int refused = 0, read = 0;
        var worst = new List<string>();
        for (int i = 0; i < 6000; i++)
        {
            var broken = (byte[])bytes.Clone();
            for (int k = rng.Range(1, 3); k > 0; k--) broken[rng.Range(8, broken.Length - 1)] = (byte)rng.Next(256);
            Sim.Replay.Replay replay;
            try
            {
                replay = Sim.Replay.Replay.FromBytes(broken);
            }
            catch (Exception e) when (e is InvalidDataException or EndOfStreamException)
            {
                refused++;
                continue;
            }
            read++;
            if (replay.Map.Width > Sim.Map.MapDef.MaxSize || replay.Map.Height > Sim.Map.MapDef.MaxSize || replay.Map.Width < 1 || replay.Map.Height < 1)
                worst.Add($"en karta på {replay.Map.Width}×{replay.Map.Height} rutor");
            if (replay.EndTick > whole.EndTick + Sim.Replay.Replay.ChecksumInterval) worst.Add($"en match på {replay.EndTick} tick, den riktiga var {whole.EndTick}");
        }
        output.WriteLine($"{refused} vägrade, {read} lästa");
        Assert.True(worst.Count == 0, $"{worst.Count} trasiga filer lästes som om de var hela, till exempel: {string.Join("; ", worst.Distinct().Take(8))}");
    }

    /// <summary>Det som går att läsa spelas upp, eller vägras. Inget annat fel än de tre som den som laddar väntar sig.</summary>
    [Fact]
    public void ABrokenSaveIsPlayedOrRefused() => PlaysOrRefuses(Farms, 78);

    /// <summary>Slagfältets arméer, platserna, lagen och valet av sikt står också i filen.</summary>
    [Theory]
    [InlineData("stora_slaget")]
    [InlineData("hallonbacken")]
    public void ABrokenSaveWithArmiesPlacesAndTeamsIsPlayedOrRefused(string id)
    {
        var map = TestData.Map(id);
        var players = map.Starts.Select((_, p) => new PlayerSetup(p % 2 == 0 ? Faction.Torpet : Faction.Storgarden, true, null, Difficulty.Normal, (byte)(p / 2 + 1))).ToArray();
        PlaysOrRefuses(MatchSetup.OnMap(12, map, TestData.Game, players) with { Start = MatchStart.Quick, Sight = SightRule.Seen, Places = PlaceRule.Places }, 79);
    }

    private void PlaysOrRefuses(MatchSetup setup, ulong seed)
    {
        var bytes = Record(setup).ToBytes();
        var rng = new Rng(seed);
        var thrown = new Dictionary<string, int>();
        int played = 0;
        for (int i = 0; i < (LongMatchTests.Rounds > 0 ? 3000 : 300); i++)
        {
            var broken = (byte[])bytes.Clone();
            for (int k = rng.Range(1, 2); k > 0; k--) broken[rng.Range(8, broken.Length - 1)] = (byte)rng.Next(256);
            try
            {
                Sim.Replay.Replay.FromBytes(broken).Play(TestData.Game);
                played++;
            }
            catch (Exception e) when (e is InvalidDataException or EndOfStreamException or ReplayMismatchException)
            {
            }
            catch (Exception e)
            {
                string what = $"{e.GetType().Name}: {e.Message.Split('\n')[0]}";
                thrown[what] = thrown.GetValueOrDefault(what) + 1;
            }
        }
        foreach (var (what, count) in thrown.OrderByDescending(t => t.Value)) output.WriteLine($"{count} gånger {what}");
        output.WriteLine($"{played} spelades upp");
        Assert.True(thrown.Count == 0, "Andra fel än de väntade:\n" + string.Join("\n", thrown.OrderByDescending(t => t.Value).Select(t => $"{t.Value} gånger {t.Key}")));
    }

    /// <summary>
    /// Snåret står i filen sedan format 6. Det ska ligga på kartan som startplatserna, terrängen och tomterna: annars
    /// lästes en fil som hel fast platsen runt snåret låg utanför allt.
    /// </summary>
    [Fact]
    public void ASaveWithTheThicketOutsideTheMapIsRefused()
    {
        var map = TestData.Map("grannarna");
        var setup = MatchSetup.OnMap(11, map, TestData.Game, (Faction.Torpet, true), (Faction.Storgarden, true));
        Assert.Equal(map.Thicket, Sim.Replay.Replay.FromBytes(Sim.Replay.Replay.For(setup).ToBytes()).Map.Thicket);

        var outside = map with { Thicket = map.Thicket!.Value with { X1 = map.Width + 40 } };
        byte[] bytes = Sim.Replay.Replay.For(setup with { Map = outside }).ToBytes();
        Assert.Throws<InvalidDataException>(() => Sim.Replay.Replay.FromBytes(bytes));
    }

    /// <summary>En sparfil som spelet skriver den: reprisen, och efter den ögonblicksbilden med matchens minne och rådgivaren.</summary>
    private static (byte[] File, int Picture, ulong Hash, int Tick) SaveWithPicture()
    {
        var setup = MatchSetup.OnMap(11, TestData.Map("grannarna"), TestData.Game, (Faction.Torpet, true), (Faction.Storgarden, true));
        var state = GameState.NewMatch(setup);
        var replay = Sim.Replay.Replay.For(setup);
        var random = new RandomCommands(12, percent: 30);
        for (int t = 0; t < 450; t++)
        {
            var commands = random.Next(state, _ => true);
            replay.Record(t, commands);
            state.Tick(commands);
            replay.AfterTick(state);
        }
        string lines = TestData.Read("radgivare.json");
        var moment = new Hallonkriget.Game.Net.SaveFile.Moment(state, new Hallonkriget.Game.Ui.MatchMemory(state, 0), new Sim.Advice.Advisor(Sim.Advice.AdvisorLines.Parse(lines, Faction.Torpet), 0));
        return (Hallonkriget.Game.Net.SaveFile.Write(replay, moment), replay.ToBytes().Length, state.Hash(), state.TickCount);
    }

    /// <summary>
    /// Hela sparfilen, med bilden efter reprisen, förstörd var som helst. Antingen vägras filen som en trasig repris, eller så
    /// går matchen att ladda: ur bilden om den är hel, annars ur reprisen. Inget annat fel, och aldrig en bild som är nästan rätt.
    /// </summary>
    [Fact]
    public void ABrokenSaveFileWithASnapshotIsLoadedOrRefused()
    {
        var (whole, picture, hash, tick) = SaveWithPicture();
        Assert.NotNull(Hallonkriget.Game.Net.SaveFile.Read(whole, TestData.Game).Moment);
        var rng = new Rng(79);
        var thrown = new Dictionary<string, int>();
        int refused = 0, pictures = 0, replays = 0;
        for (int i = 0; i < (LongMatchTests.Rounds > 0 ? 6000 : 1500); i++)
        {
            var broken = (byte[])whole.Clone();
            // Varannan gång i bildens huvud, där bygget, ticket, summorna och längden står.
            for (int k = rng.Range(1, 3); k > 0; k--) broken[i % 2 == 0 ? rng.Range(8, broken.Length - 1) : rng.Range(picture, picture + 39)] = (byte)rng.Next(256);
            try
            {
                var (replay, moment) = Hallonkriget.Game.Net.SaveFile.Read(broken, TestData.Game);
                if (moment is null) replays++;
                else
                {
                    pictures++;
                    Assert.True(moment.State.Hash() == hash && moment.State.TickCount == tick, "En trasig bild lästes som en annan match");
                }
            }
            catch (Exception e) when (e is InvalidDataException or EndOfStreamException)
            {
                refused++;
            }
            catch (Exception e) when (e is not Xunit.Sdk.XunitException)
            {
                string what = $"{e.GetType().Name}: {e.Message.Split('\n')[0]}";
                thrown[what] = thrown.GetValueOrDefault(what) + 1;
            }
        }
        output.WriteLine($"{refused} vägrade, {pictures} lästa ur bilden, {replays} lämnade till reprisen");
        Assert.True(thrown.Count == 0, "Andra fel än de väntade:\n" + string.Join("\n", thrown.OrderByDescending(t => t.Value).Select(t => $"{t.Value} gånger {t.Key}")));
    }

    /// <summary>
    /// Bildens längd står i filen. En längd som är större än filen ska ge samma svar som en bild som saknas: matchen spelas upp
    /// ur reprisen. Med den största längden som går att skriva bad läsaren om två miljarder byte, och felet som då kommer
    /// (minnet räcker inte) är det enda som sparfilen inte fångar.
    /// </summary>
    [Fact]
    public void ASnapshotLongerThanTheFileIsNotAskedFor()
    {
        var (whole, picture, _, tick) = SaveWithPicture();
        // Huvudet: åtta tecken, bygget (8), ticket (4), kontrollsumman av tillståndet (8) och av bilden (8), sedan längden.
        foreach (int length in new[] { int.MaxValue, int.MaxValue - 100, whole.Length, 1 << 30 })
        {
            var broken = (byte[])whole.Clone();
            BitConverter.GetBytes(length).CopyTo(broken, picture + 36);
            var (replay, moment) = Hallonkriget.Game.Net.SaveFile.Read(broken, TestData.Game);
            Assert.Null(moment);
            Assert.Equal(tick, replay.EndTick);
        }
    }
}
