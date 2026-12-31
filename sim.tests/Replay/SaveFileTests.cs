using System.Collections.Concurrent;
using Hallonkriget.Game.Net;
using Hallonkriget.Game.Ui;
using Hallonkriget.Sim.Advice;
using Hallonkriget.Sim.Campaign;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Replay;
using Hallonkriget.Sim.Tests.Stability;
using Moment = Hallonkriget.Game.Net.SaveFile.Moment;

namespace Hallonkriget.Sim.Tests.Replay;

/// <summary>Ögonblicksbilden i sparfilen: en laddad match är samma match, och är bilden trasig spelas reprisen upp i stället.</summary>
public class SaveFileTests
{
    private static readonly string Lines = TestData.Read("radgivare.json");

    /// <summary>En match med allt som sparas: tillståndet, minnet till dagboken och rådgivaren, som i LocalMatch.</summary>
    private sealed class Game
    {
        public Moment Moment;
        public readonly Sim.Replay.Replay Replay;
        public readonly List<string> Said = new();

        public Game(MatchSetup setup)
        {
            var state = GameState.NewMatch(setup);
            var faction = state.Players[0].Faction;
            var lessons = setup.Mission is { } m ? Lesson.Parse(Lines, m.Id, state.Data) : Lesson.ParseMatch(Lines, faction, state.Data, state.Start, places: state.PlaceRule, gang: state.HasGang);
            Moment = new Moment(state, new MatchMemory(state, 0), new Advisor(AdvisorLines.Parse(Lines, faction), 0) { Lessons = lessons, Firsts = new FirstTimes(Lines, faction, 0) });
            Replay = Sim.Replay.Replay.For(setup);
        }

        public void Tick(IReadOnlyList<Command> commands)
        {
            Replay.Record(Moment.State.TickCount, commands);
            Follow(Moment, commands, Said);
            Replay.AfterTick(Moment.State);
        }

        public byte[] Save() => SaveFile.Write(Replay, Moment);
    }

    private static void Follow(Moment m, IReadOnlyList<Command> commands, List<string> said)
    {
        m.State.Tick(commands);
        m.Memory.Update(m.State);
        if (m.Advisor.Update(m.State) is { } remark) said.Add($"{remark.Tick} {remark.Text}");
    }

    private static readonly string[] Maps = { "hemmanet", "grannarna", "slatten", "skogstjarnen", "myrbacken", "hallonbacken" };

    /// <summary>
    /// Matcher på alla kartor och alla uppdrag, med slumpade kommandon så att allt som finns i spelet kommer med. Den laddade
    /// går vidare bredvid den som aldrig sparades, med samma kommandon. I slutet jämförs hela bilden av dem, byte för byte: då
    /// syns också det som inte ingår i Hash().
    /// </summary>
    [Fact]
    public void ALoadedMatchGoesOnExactlyLikeTheOneThatWasNeverSaved()
    {
        var missions = TestData.Game.Campaign.Missions;
        var wrong = new ConcurrentBag<string>();
        Parallel.For(0, Maps.Length + missions.Count, i =>
        {
            var mission = i < Maps.Length ? null : missions[i - Maps.Length];
            var game = new Game(mission is not null ? MatchSetup.ForMission(mission, TestData.Game, (ulong)i) : OnMap(i));
            var plan = mission is null ? null : new MissionPlanPlayer(MissionPlan.Parse(TestData.Read(Path.Combine("ai", "uppdrag", mission.Id + ".json")), TestData.Game));
            var random = new RandomCommands((ulong)(400 + i), percent: 6);
            string name = mission?.Id ?? Maps[i];

            Moment? copy = null;
            var said = new List<string>();
            for (int t = 0; t < 14 * 600; t++)
            {
                var commands = random.Next(game.Moment.State, p => p == 0 || i % 2 == 0);
                if (plan is not null) commands.AddRange(plan.Next(game.Moment.State));
                game.Tick(commands);
                if (copy is not null) Follow(copy, commands, said);
                if (copy is not null && t % 100 == 0 && copy.State.Hash() != game.Moment.State.Hash())
                {
                    wrong.Add($"{name}: en annan match vid tick {t}");
                    return;
                }
                if (t is not (100 or 4 * 600 or 9 * 600)) continue;
                if (copy is not null) Compare(t);
                copy = SaveFile.Read(game.Save(), TestData.Game).Moment;
                if (copy is null)
                {
                    wrong.Add($"{name}: bilden gick inte att läsa vid tick {t}");
                    return;
                }
                if (copy.State == game.Moment.State || copy.State.Data != TestData.Game) wrong.Add($"{name}: fel objekt i bilden");
                Compare(t);
                said.Clear();
                game.Said.Clear();
            }
            Compare(14 * 600);

            void Compare(int tick)
            {
                if (!Snapshot.Write(copy!, TestData.Game).AsSpan().SequenceEqual(Snapshot.Write(game.Moment, TestData.Game))) wrong.Add($"{name}: något skiljer vid tick {tick}: {Diff(copy!, game.Moment, "", new())}");
                if (!said.SequenceEqual(game.Said) && copy is not null && said.Count > 0) wrong.Add($"{name}: rådgivaren säger något annat före tick {tick}");
            }
        });
        Assert.Empty(wrong.Order());

        MatchSetup OnMap(int i)
        {
            var map = TestData.Map(Maps[i]);
            var players = map.Starts.Select((_, p) => new PlayerSetup((p + i) % 2 == 0 ? Faction.Torpet : Faction.Storgarden, p > 0, null, (Difficulty)(i % 3))).ToArray();
            return MatchSetup.OnMap((ulong)(60 + i), map, TestData.Game, players) with { Start = i % 2 == 0 ? MatchStart.Quick : MatchStart.Normal };
        }
    }

    /// <summary>
    /// Striden och snåret. En datormatch sparas första gången någon stormar, är andfådd, slåss, håller snåret och vinner där,
    /// alltså mitt i det som är svårast att återge. Den laddade går sedan vidare i hundra tick och ska vara samma match i vart och ett.
    /// </summary>
    [Fact]
    public void AMatchSavedInTheMiddleOfAStormOrAtTheThicketGoesOnTheSame()
    {
        var wonders = new (string Name, Func<GameState, bool> Happens)[]
        {
            ("någon stormar", s => s.People.Any(p => p.StormTicks > 0)),
            ("någon är andfådd efter stormningen", s => s.People.Any(p => p.WindedTicks > 0 && p.StormTicks == 0)),
            ("någon slåss med en egen motståndare och är vänd mot den", s => s.People.Any(p => p.Foe >= 0 && p.Facing != 4 && p.StrikeTimer > 0)),
            ("den ena håller snåret och den andra har haft det", s => s.ThicketHolder < 2 && s.Players[1 - s.ThicketHolder].ThicketTicks > 0),
            ("båda har folk vid snåret", s => s.ThicketHolder > 1 && s.Players.All(p => p.ThicketTicks > 0) && s.People.Any(p => p.Foe >= 0 && s.IsAtThicket(p.Tile))),
            ("någon har vunnit vid snåret", s => s.WonAtThicket),
        };
        // De fyra första fröna räcker i dag. Ändras siffrorna i data/ så att något inte händer i dem provas fler.
        SaveWhen(wonders, 46, Enumerable.Range(20, 16).Select(seed => ($"frö {seed}",
            MatchSetup.OnMap((ulong)seed, TestData.Map("grannarna"), TestData.Game, (Faction.Torpet, true), (Faction.Storgarden, true)) with { Start = MatchStart.Quick })).ToArray());
    }

    /// <summary>
    /// Två lag i backarna, på natten: ett hus vars mark är halvt jämnad, ett lass på väg till en lagkamrat, en strid efter
    /// mörkrets inbrott, och ett hus som rivs. Sparas och laddas som ovan.
    /// </summary>
    [Fact]
    public void ATeamMatchSavedInTheHillsAtNightGoesOnTheSame()
    {
        static bool Night(GameState s) => GameClock.Hour(s.Clock) is >= 22 or < 4;
        SaveWhen(new (string, Func<GameState, bool>)[]
        {
            ("marken under ett bygge är halvt jämnad", s => s.Buildings.Any(b => b.GroundPlan is not null && b.GroundWork < b.GroundWorkTotal / 2)),
            ("marken under ett bygge är halvt jämnad, på natten", s => Night(s) && s.Buildings.Any(b => b.GroundPlan is not null && b.GroundWork < b.GroundWorkTotal)),
            ("lagen slåss på natten", s => Night(s) && s.People.Any(p => p.Foe >= 0 && p.CombatTicks > 0)),
            ("ett lass har just skickats", s => s.TickCount > 6000 && s.TickCount % 600 == 1),
        }, 50, Enumerable.Range(0, 4).SelectMany(i => new[] { ("hallonbacken", i), ("myrbacken", i) }).Select(m =>
        {
            var map = TestData.Map(m.Item1);
            var players = map.Starts.Select((_, p) => new PlayerSetup(p % 2 == 0 ? Faction.Torpet : Faction.Storgarden, true, null, Difficulty.Hard, Team: (byte)(1 + p % 2))).ToArray();
            return ($"{m.Item1} {m.Item2}", MatchSetup.OnMap((ulong)(300 + m.Item2), map, TestData.Game, players) with { Start = MatchStart.Quick });
        }).ToArray());
    }

    /// <summary>
    /// Spelar matcherna, sparar första gången varje läge uppstår och låter den laddade gå hundra tick bredvid den som aldrig
    /// sparades. Alla lägen ska ha uppstått i någon av matcherna. En gång i minuten går det lass mellan lagkamrater.
    /// </summary>
    private static void SaveWhen((string Name, Func<GameState, bool> Happens)[] wonders, int minutes, (string Name, MatchSetup Setup)[] matches)
    {
        var seen = new ConcurrentDictionary<string, string>();
        var wrong = new ConcurrentBag<string>();
        for (int first = 0; first < matches.Length && seen.Count < wonders.Length && wrong.IsEmpty; first += 4) Parallel.ForEach(matches.Skip(first).Take(4), match =>
        {
            var (name, setup) = match;
            var game = new Game(setup);
            var loads = new Rng(setup.Seed + 1);
            var copies = new List<(string Name, Moment Moment, List<string> Said, int Until)>();
            var left = wonders.ToList();
            for (int t = 0; t < minutes * 600 && (left.Count > 0 || copies.Count > 0); t++)
            {
                var commands = new List<Command>();
                LongMatchTests.SendLoads(game.Moment.State, commands, loads);
                game.Tick(commands);
                var state = game.Moment.State;
                foreach (var (what, copy, said, until) in copies)
                {
                    Follow(copy, commands, said);
                    if (copy.State.Hash() != state.Hash()) wrong.Add($"{name}, {what}: en annan match vid tick {state.TickCount}");
                    if (state.TickCount == until && !Snapshot.Write(copy, TestData.Game).AsSpan().SequenceEqual(Snapshot.Write(game.Moment, TestData.Game)))
                        wrong.Add($"{name}, {what}: något skiljer efter hundra tick: {Diff(copy, game.Moment, "", new())}");
                }
                if (!wrong.IsEmpty) return;
                copies.RemoveAll(c => c.Until == state.TickCount);
                for (int k = left.Count - 1; k >= 0; k--)
                {
                    if (!left[k].Happens(state)) continue;
                    var copy = SaveFile.Read(game.Save(), TestData.Game).Moment;
                    if (copy is null || copy.State.Hash() != state.Hash()) wrong.Add($"{name}, {left[k].Name}: bilden är en annan");
                    else copies.Add((left[k].Name, copy, new List<string>(), state.TickCount + 100));
                    seen.TryAdd(left[k].Name, $"{name}, tick {state.TickCount}");
                    left.RemoveAt(k);
                }
            }
        });
        Assert.Empty(wrong.Order());
        // Händer något av det aldrig prövar testet inte det det ska.
        Assert.Equal(wonders.Select(w => w.Name).Order(), seen.Keys.Order());
    }

    internal static string Diff(object? a, object? b, string path, HashSet<object> seen)
    {
        if (a is null || b is null) return a is null && b is null ? "" : $" {path}: {a ?? "null"} / {b ?? "null"}";
        var t = a.GetType();
        if (t != b.GetType()) return $" {path}: {t} / {b.GetType()}";
        if (t.IsPrimitive || t.IsEnum || a is string) return a.Equals(b) ? "" : $" {path}: {a} / {b}";
        if (!t.IsValueType && !seen.Add(a)) return "";
        var l = Layout.Of(t);
        string r = "";
        if (l.Element is null) { foreach (var f in l.Fields) r += Diff(f.GetValue(a), f.GetValue(b), path + "." + f.Name, seen); return r.Length > 900 ? r[..900] : r; }
        var (x, y) = (l.Elements(a), l.Elements(b));
        if (x.Length != y.Length) return $" {path}: {x.Length} / {y.Length} st";
        for (int i = 0; i < x.Length && r.Length < 500; i++) r += Diff(x.GetValue(i), y.GetValue(i), $"{path}[{i}]", seen);
        return r;
    }

    private static Game Short(int ticks)
    {
        var map = TestData.Map("grannarna");
        var game = new Game(MatchSetup.OnMap(7, map, TestData.Game, (Faction.Torpet, true), (Faction.Storgarden, true)) with { Start = MatchStart.Quick });
        for (int t = 0; t < ticks; t++) game.Tick(Array.Empty<Command>());
        return game;
    }

    /// <summary>Filen är också en vanlig repris, för den som inte vet något om bilden.</summary>
    [Fact]
    public void TheFileIsStillAReplay()
    {
        var game = Short(900);
        var replay = Sim.Replay.Replay.FromBytes(game.Save());
        Assert.Equal(900, replay.EndTick);
        Assert.Equal(game.Moment.State.Hash(), replay.Play(TestData.Game).Hash());
        Assert.Equal(game.Replay.ToBytes(), replay.ToBytes());
    }

    [Fact]
    public void AFileWithoutASnapshotIsPlayedFromTheStart()
    {
        var game = Short(300);
        foreach (var bytes in new[] { game.Replay.ToBytes(), SaveFile.Write(game.Replay, null) })
        {
            var (replay, moment) = SaveFile.Read(bytes, TestData.Game);
            Assert.Null(moment);
            Assert.Equal(300, replay.EndTick);
        }
    }

    /// <summary>
    /// Spelet sparar av sig självt medan matchen går. Filen packas vid sidan av, och matchen hinner långt innan den är klar: det
    /// som står i filen ska ändå vara ögonblicket då den skrevs av, och den ska öppnas ur bilden och inte ur reprisen.
    /// </summary>
    [Fact]
    public void AMatchThatWasSavedByItselfOpensAtOnce()
    {
        string folder = Directory.CreateTempSubdirectory("hallon").FullName;
        try
        {
            var game = Short(900);
            ulong then = game.Moment.State.Hash();
            var saves = new AutoSaves(folder, every: 1);
            using var gate = new ManualResetEventSlim();
            saves.Update(1, () =>
            {
                var pack = SaveFile.Take(game.Replay, game.Moment);
                return () =>
                {
                    gate.Wait();
                    return pack();
                };
            });
            for (int t = 0; t < 200; t++) game.Tick(Array.Empty<Command>());
            gate.Set();
            saves.Wait();

            var file = Assert.Single(Directory.GetFiles(folder, "*.hkr"));
            var (replay, moment) = SaveFile.Read(File.ReadAllBytes(file), TestData.Game);
            Assert.Equal(900, replay.EndTick);
            Assert.NotNull(moment);
            Assert.Equal(then, moment!.State.Hash());
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    /// <summary>Vad som än har hänt med bilden finns reprisen kvar, och ingen får se ett tillstånd som är nästan rätt.</summary>
    [Fact]
    public void ABrokenSnapshotIsNeverUsed()
    {
        var game = Short(300);
        byte[] whole = game.Save();
        int start = game.Replay.ToBytes().Length;
        Assert.NotNull(SaveFile.Read(whole, TestData.Game).Moment);
        var rng = new Rng(4);
        for (int i = 0; i < 400; i++)
        {
            byte[] broken = i % 4 == 0 ? whole[..rng.Range(start, whole.Length - 1)] : (byte[])whole.Clone();
            // Var fjärde i huvudet, där det står vilket bygge och vilken match det är.
            if (i % 4 != 0) broken[rng.Range(start, i % 4 == 1 ? start + 43 : whole.Length - 1)] ^= (byte)(1 << rng.Next(8));
            var (replay, moment) = SaveFile.Read(broken, TestData.Game);
            Assert.Null(moment);
            Assert.Equal(300, replay.EndTick);
        }
    }

    [Fact]
    public void ASnapshotFromOtherDataIsNotUsed()
    {
        var other = GameData.FromFiles(name => name == "goods.json" ? TestData.Read(name).Replace("Timmer", "Stockar") : TestData.Read(name));
        Assert.NotEqual(Snapshot.Build(typeof(Moment), TestData.Game), Snapshot.Build(typeof(Moment), other));
        Assert.Null(SaveFile.Read(Short(50).Save(), other).Moment);
    }

    /// <summary>Datan läses om vid varje start av spelet, och ska då få samma nummer.</summary>
    [Fact]
    public void TheSameDataReadAgainFits()
    {
        var again = GameData.FromFiles(TestData.Read);
        var game = Short(200);
        var moment = SaveFile.Read(game.Save(), again).Moment;
        Assert.NotNull(moment);
        Assert.Same(again, moment.State.Data);
        Assert.Same(again.Buildings[moment.State.Buildings[0].Def.Index], moment.State.Buildings[0].Def);
        Assert.Equal(game.Moment.State.Hash(), moment.State.Hash());
    }

    private sealed class Everything
    {
        public int? Some = -5, None = null;
        public long Far = long.MinValue;
        public ulong Big = ulong.MaxValue;
        public char Letter = 'å';
        public WarningKind Kind = WarningKind.Starving;
        public string Text = "räksmörgås", Same = "räksmörgås", Nothing = null!;
        public readonly (byte A, (int B, string C) Inner) Pair = (3, (-7, "x"));
        public int[] Numbers = { 1, -2, int.MaxValue };
        public WarningKind[] Kinds = { WarningKind.NoBeds, WarningKind.HouseFalls };
        public bool[] Flags = { true, false, true };
        public string?[] Words = { "a", null, "a" };
        public List<(int, byte)> List = new() { (1, 2), (3, 4) };
        public Queue<string> Queue = new(new[] { "först", "sedan" });
        public Dictionary<int, string> Map = new() { [9] = "nio", [1] = "ett" };
        public HashSet<int> Set = new() { 4, 2 };
        public IReadOnlyList<object> Mixed = null!;
        public Everything? Self;
        [NotSaved] public Func<int>? Skipped = () => 1;
    }

    [Fact]
    public void EverySortOfFieldComesBack()
    {
        var one = new Everything();
        one.Self = one;
        one.Mixed = new object[] { one, one.List, "räksmörgås", TestData.Game.Goods[1] };
        byte[] bytes = Snapshot.Write(one, TestData.Game);
        var two = Snapshot.Read<Everything>(bytes, TestData.Game);

        Assert.Equal((one.Some, one.None, one.Far, one.Big, one.Letter, one.Kind, one.Text, one.Same, one.Pair), (two.Some, two.None, two.Far, two.Big, two.Letter, two.Kind, two.Text, two.Same, two.Pair));
        Assert.Null(two.Nothing);
        Assert.Equal(one.Numbers, two.Numbers);
        Assert.Equal(one.Kinds, two.Kinds);
        Assert.Equal(one.Flags, two.Flags);
        Assert.Equal(one.Words, two.Words);
        Assert.Equal(one.List, two.List);
        Assert.Equal(one.Queue, two.Queue);
        Assert.Equal(one.Map, two.Map);
        Assert.Equal(one.Set, two.Set);
        Assert.Same(two, two.Self);
        Assert.Same(two, two.Mixed[0]);
        Assert.Same(two.List, two.Mixed[1]);
        Assert.Same(TestData.Game.Goods[1], two.Mixed[3]);
        Assert.Null(two.Skipped);
        Assert.Equal(bytes, Snapshot.Write(two, TestData.Game));
    }

    private sealed class WithDelegate { public Func<int> Ask = () => 1; }
    private sealed class WithForeign { public System.Text.StringBuilder Text = new("a"); }
    private sealed class WithOrder { public HashSet<string> Names = new(StringComparer.OrdinalIgnoreCase) { "A" }; }

    /// <summary>Det som inte går att skriva av säger ifrån i stället för att försvinna.</summary>
    [Fact]
    public void WhatCannotBeSavedIsRefused()
    {
        Assert.Throws<NotSupportedException>(() => Snapshot.Write(new WithDelegate(), TestData.Game));
        Assert.Throws<NotSupportedException>(() => Snapshot.Write(new WithOrder(), TestData.Game));
        Assert.Throws<NotSupportedException>(() => Snapshot.Write(new WithForeign(), TestData.Game));
    }
}
