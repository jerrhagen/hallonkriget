using System.Text.Json;
using System.Text.RegularExpressions;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Military;

/// <summary>
/// Lägrens arméer heter olika och ser olika ut ("camps" i units.json) men följer samma regler, och enheterna som är avstängda
/// ("off") finns inte i spelet.
/// </summary>
public class CampArmiesTests
{
    private static readonly string[] Planned = { "rosa", "angpiskan", "hoskrindan", "cykelkaren" };
    private static readonly string[] PlannedGoods = { "ko", "angpiska", "hast", "skrinda", "cykel" };
    private static readonly Lazy<GameData> All = new(() => GameData.FromFiles(TestData.Read, everything: true));

    private static GameData With(string units) => GameData.FromFiles(f => f == "units.json" ? units : TestData.Read(f));

    // ---- Namnen och figurerna ----

    [Fact]
    public void TheSharedUnitsHaveTheirOwnNameAndFigureInEachCamp()
    {
        foreach (var id in new[] { "rafsbrigaden", "hogaffelgardet", "slangbellepojkarna", "gasskvadronen", "kaffedrangen", "gubben" })
        {
            var u = TestData.Game.Unit(id);
            Assert.NotEqual(u.NameIn(Faction.Torpet), u.NameIn(Faction.Storgarden));
            Assert.NotEqual(u.Torpet.Figure, u.Storgarden.Figure);
            Assert.NotEqual(u.Torpet.Story, u.Storgarden.Story);
        }
    }

    [Fact]
    public void EveryUnitIsDescribedWhereItCanBeOrdered()
    {
        foreach (var u in All.Value.Units.Where(u => u.Fixed is null))
            foreach (var camp in new[] { Faction.Torpet, Faction.Storgarden }.Where(u.AllowedFor))
            {
                var look = u.LookOf(camp);
                Assert.True(look.Name.Length > 0 && look.Line.Length > 0 && look.Story.Length > 0, $"{u.Id} saknar namn eller text på {camp}");
                // Namnen står mitt i meningar och i en smal panel.
                Assert.InRange(look.Name.Length, 3, 20);
            }
    }

    /// <summary>Datan och klippdockorna ska säga samma sak: saknas en figur ritas en bärare i stället för en soldat.</summary>
    [Fact]
    public void EveryLookIsDrawn()
    {
        var drawn = new HashSet<string>();
        foreach (var rig in new[] { "people/folk_rig.json", "animals/djur_rig.json" })
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(ArchitectureTests.RepoRoot(), "game", "art", rig)));
            foreach (var f in doc.RootElement.GetProperty("figurer").EnumerateObject()) drawn.Add(f.Name);
        }
        foreach (var u in All.Value.Units.Where(u => u.Fixed is null))
            foreach (var look in new[] { Faction.Torpet, Faction.Storgarden }.Where(u.AllowedFor).Select(u.LookOf))
            {
                for (int i = 0; i < look.Looks; i++) Assert.Contains(look.FigureOf(i), drawn);
                Assert.DoesNotContain($"{look.Figure}_{look.Looks + 1}", drawn);
            }
    }

    [Fact]
    public void NamesAndFiguresAreNotRules()
    {
        string units = TestData.Read("units.json");
        string renamed = units.Replace("Krattkompaniet", "Kvastkompaniet").Replace("\"looks\": 3", "\"looks\": 2").Replace("gas_parad", "gas");
        Assert.NotEqual(units, renamed);
        Assert.Equal("Kvastkompaniet", With(renamed).Unit("rafsbrigaden").NameIn(Faction.Torpet));
        Assert.Equal(TestData.Game.Fingerprint, With(renamed).Fingerprint);
    }

    [Fact]
    public void AMisspelledUnitAmongTheCampsIsAnError() =>
        Assert.Throws<GameDataException>(() => With(TestData.Read("units.json").Replace("\"kaffedrangen\": {", "\"kaffedrängen\": {")));

    // ---- Det som är avstängt ----

    [Fact]
    public void ThePlannedUnitsAreNotInTheGame()
    {
        foreach (var id in Planned) Assert.DoesNotContain(TestData.Game.Units, u => u.Id == id);
        foreach (var id in PlannedGoods)
        {
            Assert.DoesNotContain(TestData.Game.Goods, g => g.Id == id);
            int good = All.Value.GoodIndex(id);
            Assert.Contains(All.Value.Buildings, b => b.Recipes.Any(r => r.Out.Any(a => a.Good == good)));
        }
        Assert.Equal(12, TestData.Game.Units.Count);
        Assert.Equal(12 + Planned.Length, All.Value.Units.Count);
    }

    /// <summary>
    /// Reglerna, datorspelaren, sparfilerna och repriserna ser samma speldata som om raderna inte fanns: utan dem är
    /// kontrollsumman densamma, och en beställning på något utanför listan händer inte.
    /// </summary>
    [Fact]
    public void ThePlannedUnitsLeaveNoTrace()
    {
        string units = TestData.Read("units.json");
        string without = Regex.Replace(units, @"^ *\{ ""id"": ""[a-z]+"", ""name"": ""[^""]+"", ""off"": true.*\n", "", RegexOptions.Multiline);
        foreach (var id in Planned)
        {
            Assert.Contains($"\"id\": \"{id}\"", units);
            Assert.DoesNotContain($"\"id\": \"{id}\"", without);
            without = Regex.Replace(without, $@" *""{id}"": \{{[^}}]*\}},?\n", "");
        }
        without = Regex.Replace(without, @"\},(\s*\})", "}$1");
        Assert.Equal(With(without).Fingerprint, TestData.Game.Fingerprint);
        Assert.NotEqual(All.Value.Fingerprint, TestData.Game.Fingerprint);

        var farm = new Farm(start: new TilePoint(5, 5));
        var barn = farm.PlaceDone("logen", 14, 5);
        foreach (int unit in All.Value.Units.Where(u => Planned.Contains(u.Id)).Select(u => TestData.Game.Units.Count + u.Index)) farm.Command(CommandType.OrderUnits, barn.Id, unit, 1);
        Assert.Empty(barn.Orders);
    }

    [Fact]
    public void TheComputerDoesNotKnowThePlannedUnits()
    {
        string plan = TestData.Read(Path.Combine("ai", "dator.json"));
        foreach (var id in Planned.Concat(PlannedGoods)) Assert.DoesNotContain($"\"{id}\"", plan);
    }

    /// <summary>När de slås på ska det räcka att ta bort "off": datan går ihop, och de slåss efter reglerna som finns.</summary>
    [Fact]
    public void ThePlannedUnitsWorkWhenTheyAreSwitchedOn()
    {
        ulong Battle()
        {
            var farm = new Farm(width: 60, height: 40, data: All.Value);
            var u = All.Value;
            for (int i = 0; i < 2; i++)
            {
                farm.State.SpawnSoldier(0, u.Unit("rosa"), new TilePoint(14, 8 + i * 4));
                farm.State.SpawnSoldier(0, u.Unit("angpiskan"), new TilePoint(14, 18 + i * 4)).Fuel = 1200;
                farm.State.SpawnSoldier(1, u.Unit("hoskrindan"), new TilePoint(40, 10 + i * 6));
            }
            for (int i = 0; i < 8; i++) farm.State.SpawnSoldier(1, u.Unit("cykelkaren"), new TilePoint(38 + i / 4, 22 + i % 4));
            farm.Run(2);
            foreach (var g in farm.State.Groups.ToList())
                farm.Command(CommandType.AttackGroup, g.Id, farm.State.Groups.First(o => o.Owner != g.Owner && !o.IsEmpty).Id, player: g.Owner);
            var struck = new HashSet<string>();
            for (int t = 0; t < 1500; t++)
            {
                farm.Run(1);
                foreach (var e in farm.State.Events)
                    if (e.Kind is GameEventKind.Strike or GameEventKind.Shot && farm.State.People.FirstOrDefault(p => p.Id == e.Person) is { Unit: >= 0 } p) struck.Add(u.Units[p.Unit].Id);
            }
            Assert.Equal(Planned.OrderBy(x => x), struck.OrderBy(x => x));
            return farm.State.Hash();
        }
        Assert.Equal(Battle(), Battle());
    }
}
