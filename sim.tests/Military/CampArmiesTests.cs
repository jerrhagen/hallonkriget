using System.Text.Json;
using System.Text.RegularExpressions;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Military;

/// <summary>
/// Lägrens arméer heter olika och ser olika ut ("camps" i units.json) men följer samma regler. De fyra egna enheterna slåss med de
/// regler som finns, och det som stängs av ("off") finns inte i spelet.
/// </summary>
public class CampArmiesTests
{
    private static readonly string[] Four = { "rosa", "angpiskan", "hoskrindan", "cykelkaren" };

    private static GameData With(string units) => GameData.FromFiles(f => f == "units.json" ? units : TestData.Read(f));

    /// <summary>Datafilen med de här enheterna, och utan cykelkåren i datorns plan: den som är avstängd kan inte stå där.</summary>
    private static string WithoutBicycles(string file, string units) => file == "units.json" ? units
        : file.EndsWith("dator.json") ? Regex.Replace(TestData.Read(file), @"\{ ""unit"": ""cykelkaren""[^}]*\},\s*", "") : TestData.Read(file);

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
        foreach (var u in TestData.Game.Units.Where(u => u.Fixed is null))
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
        foreach (var rig in new[] { "people/folk_rig.json", "people/ganget_rig.json", "animals/djur_rig.json" })
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(ArchitectureTests.RepoRoot(), "game", "art", rig)));
            foreach (var f in doc.RootElement.GetProperty("figurer").EnumerateObject())
            {
                drawn.Add(f.Name);
                // Gubbens kamrater har ett eget ark: den som spelar utan platser ska inte ha deras bilder i minnet (DollLibrary).
                Assert.Equal(rig.Contains("ganget"), f.Name.Contains("_ganget"));
            }
        }
        foreach (var u in TestData.Game.Units.Where(u => u.Fixed is null))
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

    /// <summary>
    /// En enhet som får "off": true i datan finns inte alls: inte i logen, och kontrollsumman är densamma som om raden inte
    /// stod där. everything läser den ändå, så att den går att rita och prova.
    /// </summary>
    [Fact]
    public void WhatIsSwitchedOffLeavesNoTrace()
    {
        static GameData Read(string units) => GameData.FromFiles(f => WithoutBicycles(f, units));
        string units = TestData.Read("units.json"), row = units.Split('\n').Single(l => l.Contains("\"id\": \"cykelkaren\""));
        // Cykeln används inte av någon annan, så dess gräns faller med den.
        string rest = units.Replace(", \"cykel\": 4", ""), off = rest.Replace(row, row.Replace("{ \"id\"", "{ \"off\": true, \"id\"")), gone = Regex.Replace(rest.Replace(row, ""), @",\s*""cykelkaren"": \{[^}]*\}", "");
        Assert.NotEqual(off, rest);
        Assert.DoesNotContain(Read(off).Units, u => u.Id == "cykelkaren");
        Assert.Equal(TestData.Game.Units.Count - 1, Read(off).Units.Count);
        Assert.Equal(Read(gone).Fingerprint, Read(off).Fingerprint);
        Assert.Contains(GameData.FromFiles(f => WithoutBicycles(f, off), everything: true).Units, u => u.Id == "cykelkaren");
    }

    // ---- Lägrens egna fyra ----

    /// <summary>Alla fyra slår eller skjuter, och samma strid blir likadan två gånger.</summary>
    [Fact]
    public void TheFourOfTheirOwnFight()
    {
        ulong Battle()
        {
            var farm = new Farm(width: 60, height: 40, data: TestData.Game);
            var u = TestData.Game;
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
            Assert.Equal(Four.OrderBy(x => x), struck.OrderBy(x => x));
            return farm.State.Hash();
        }
        Assert.Equal(Battle(), Battle());
    }
}
