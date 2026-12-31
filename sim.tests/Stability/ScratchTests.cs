using System.Collections;
using System.Reflection;
using Hallonkriget.Sim.Determinism;
using Xunit.Abstractions;

namespace Hallonkriget.Sim.Tests.Stability;

/// <summary>
/// Arbetsminnet bär inget mellan två tick. Det som står i HashCoverageTests.NotState med skälet "räknas om i varje tick"
/// ska verkligen räknas om innan någon läser det: annars är det tillstånd som inte står i kontrollsumman. Här spelas samma
/// match två gånger. I den ena fylls allt sådant med skräp efter varje tick. Kontrollsummorna ska vara lika hela vägen, och
/// inget får kasta. Skiljer de sig prövas fälten ett i taget, så att felet har ett namn.
/// </summary>
[Collection(HeavyTests.Name)]
public class ScratchTests(ITestOutputHelper output)
{
    /// <summary>Det som är arbetsminne. Samma namn som i HashCoverageTests.NotState.</summary>
    private static readonly string[] Fields =
    {
        "GameState._soldierAt", "GameState._soldiersOn", "GameState._soldierOwner", "GameState._claimed", "GameState._standing", "GameState._gear",
        "GameState._cost", "GameState._cameFrom", "GameState._done", "GameState._byCost", "Person.Pursuers", "Group.InBattle", "Group.Pace",
        "GameState._guests", "GameState._atTable", "GameState._lit",
    };

    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void WhatIsCountedAgainInEveryTickCarriesNothingOver(int which)
    {
        // Två matcher där det slåss, stormas och hålls ett snår. Med HALLON_LANGKORNING också den stora kartan, och längre.
        if (LongMatchTests.Rounds == 0 && which == 2) return;
        int minutes = LongMatchTests.Rounds > 0 ? 90 : 40;
        var (mapId, index) = which == 3 ? ("stora_slaget", 3) : which == 2 ? ("hallonbacken", 5) : LongMatchTests.MatchesWithFighting(minutes, 2000)[which];
        output.WriteLine($"{mapId} {index}");
        var (differs, fights, why) = Play(mapId, index, minutes, Fields);
        output.WriteLine($"strid i {fights} tick");
        if (differs >= 0)
        {
            var guilty = Fields.Select(f => (Field: f, Run: Play(mapId, index, minutes, new[] { f }))).Where(r => r.Run.Differs >= 0)
                .Select(r => $"{r.Field} (tick {r.Run.Differs}{r.Run.Why})").ToList();
            Assert.Fail($"Olika tillstånd vid tick {differs}{why}: arbetsminne lästes innan det räknades om. Var för sig: {(guilty.Count > 0 ? string.Join(", ", guilty) : "inget ensamt")}");
        }
        // Ett slag är över på några minuter.
        Assert.True(fights > (which == 3 ? 500 : 2000), $"Det slogs bara i {fights} tick, så stridens arbetsminne prövades knappt");
    }

    /// <summary>Första ticket där matchen med skräp i fälten skiljer sig från den utan, eller -1.</summary>
    private static (int Differs, int Fights, string Why) Play(string mapId, int index, int minutes, string[] fields)
    {
        var map = TestData.Map(mapId);
        var disturbed = LongMatchTests.Match(map, index, Difficulty.Hard);
        var alone = LongMatchTests.Match(map, index, Difficulty.Hard);
        var random = new RandomCommands((ulong)(60 + index), percent: 4);
        var junk = new Rng((ulong)(17 + index));
        int fights = 0;
        for (int t = 0; t < minutes * 600 && alone.Winner < 0; t++)
        {
            var commands = random.Next(alone, _ => true);
            alone.Tick(commands);
            try
            {
                disturbed.Tick(commands);
            }
            catch (Exception e)
            {
                return (t, fights, $", {e.GetType().Name} i {e.TargetSite?.Name}");
            }
            if (alone.Hash() != disturbed.Hash()) return (t, fights, "");
            if (alone.People.Any(p => p.Foe >= 0)) fights++;
            Disturb(disturbed, junk, fields);
        }
        return (-1, fights, "");
    }

    /// <summary>Rutorna som kartan nollställs på i nästa tick, för de kartor som inte nollställs helt.</summary>
    private static HashSet<int>? Listed(GameState s, string name)
    {
        string? list = name switch { "_soldierAt" or "_soldiersOn" or "_soldierOwner" or "_claimed" => "_noted", "_standing" => "_stoodOn", _ => null };
        return list is null ? null : new HashSet<int>((List<int>)typeof(GameState).GetField(list, Hidden)!.GetValue(s)!);
    }

    private static void Disturb(GameState s, Rng junk, string[] fields)
    {
        foreach (string field in fields)
        {
            string name = field[(field.IndexOf('.') + 1)..];
            switch (field)
            {
                case "Person.Pursuers":
                    foreach (var p in s.People) p.Pursuers = junk.Next(6);
                    break;
                case "Group.InBattle":
                    foreach (var g in s.Groups) g.InBattle = junk.Chance(50);
                    break;
                case "Group.Pace":
                    foreach (var g in s.Groups) g.Pace = junk.Next(40);
                    break;
                case "GameState._guests":
                    // En rad per hus, och gärna några för många: listan töms och fylls på nytt i varje tick.
                    var guests = (List<int>)typeof(GameState).GetField(name, Hidden)!.GetValue(s)!;
                    for (int i = 0; i < guests.Count; i++) guests[i] = junk.Chance(30) ? 0 : junk.Range(1, 400);
                    for (int i = junk.Next(3); i > 0; i--) guests.Add(junk.Range(1, 400));
                    break;
                case "GameState._atTable":
                    // Nollställs bara vid bordens dörrar: skräpet läggs där, och utanför dem ska kartan vara tom.
                    if (typeof(GameState).GetField(name, Hidden)!.GetValue(s) is not int[] atTable) break;
                    var doors = s.Buildings.Where(b => b.Def.Table > 0).Select(b => s.Map.Index(b.Entrance)).ToHashSet();
                    for (int i = 0; i < atTable.Length; i++)
                        if (!doors.Contains(i) && atTable[i] != 0) throw new InvalidOperationException($"{name} har något på ruta {i}, som inte är dörren till ett bord");
                    foreach (int i in doors) atTable[i] = junk.Chance(30) ? 0 : junk.Range(1, 12);
                    break;
                case "GameState._byCost":
                    foreach (var bucket in (List<int>[])typeof(GameState).GetField(name, Hidden)!.GetValue(s)!)
                        if (junk.Chance(20)) bucket.Add(junk.Next(300));
                    break;
                default:
                    if (typeof(GameState).GetField(name, Hidden)!.GetValue(s) is not IList array) break;
                    // Stridens kartor nollställs bara på rutorna som står i en lista bredvid (_noted, _stoodOn): skräpet läggs där
                    // något redan står. Utanför dem ska kartan vara tom, och det kontrolleras här.
                    var listed = Listed(s, name);
                    if (listed is not null && name != "_soldierOwner")
                        for (int i = 0; i < array.Count; i++)
                            if (!listed.Contains(i) && Convert.ToInt32(array[i]) != 0) throw new InvalidOperationException($"{name} har något på ruta {i} som inte står i listan över rutor att nollställa");
                    // Stort nog att peka utanför allt: den som läser skräpet kastar hellre än går i en slinga.
                    foreach (int i in listed as IEnumerable<int> ?? Enumerable.Range(0, array.Count))
                        array[i] = array switch
                        {
                            bool[] => junk.Chance(50),
                            byte[] => (byte)junk.Next(4),
                            ulong[] => junk.NextULong(),
                            _ => (object)(junk.Chance(30) ? 0 : junk.Chance(50) ? junk.Range(1, 40) : 1_000_000 + junk.Next(1000)),
                        };
                    break;
            }
        }
    }
}
