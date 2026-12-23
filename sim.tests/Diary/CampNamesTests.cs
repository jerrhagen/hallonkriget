using System.Text.RegularExpressions;
using Hallonkriget.Game.Ui;
using Hallonkriget.Sim.Data;

namespace Hallonkriget.Sim.Tests.Diary;

/// <summary>Berättaren kallar arméerna vid det de heter på var gård (game/Ui/NarratorLines.cs, berattaren.json och units.json).</summary>
public class CampNamesTests
{
    private static readonly NarratorLines Lines = NarratorLines.Parse(TestData.Read("berattaren.json"));

    [Fact]
    public void TheClashNamesTheCompanyOfEachCamp()
    {
        var s = new Farm().State;
        int rakes = s.Data.Unit("rafsbrigaden").Index, hero = s.Data.Unit("gubben").Index;
        string line = Lines.Say("sammanstotning", 0, ("tid", "14.10"), ("plats", "vid hallonsnåret"),
            ("vi", NarratorLines.UnitName(s, rakes, 0)), ("de", NarratorLines.UnitName(s, rakes, 1)));
        Assert.Equal("14.10, vid hallonsnåret. Krattkompaniet mötte räfsbrigaden. Utgången oviss.", line);
        Assert.Equal("Algot", NarratorLines.UnitName(s, hero, 0));
        Assert.Equal("Holger", NarratorLines.UnitName(s, hero, 1));
    }

    [Fact]
    public void ThePeopleAreCountedAsTheyAre()
    {
        var s = new Farm().State;
        int forks = s.Data.Unit("hogaffelgardet").Index;
        Assert.Equal("fyra dörrvakter", Lines.Units(s, forks, 4, 0));
        Assert.Equal("fyra man med högaffel", Lines.Units(s, forks, 4, 1));
    }

    [Fact]
    public void TheCoffeeIsCarriedByAPysslingOrAMaid()
    {
        var s = new Farm().State;
        Assert.Contains("av kaffepysslingen.", Lines.Say("gast", 0, Lines.ServerOf(s, 0)));
        Assert.Contains("hade kaffepigan kaffe över", Lines.Say("gast_hos_oss", 0, Lines.ServerOf(s, 1)));
        Assert.Contains("En kaffepiga räcker till tio man", Lines.Say("utan_kaffe_med_barare", 0, Lines.ServerOf(s, 1)));
    }

    /// <summary>Alla enheter går att räkna, också de som är avstängda, och ingen lucka blir kvar i raderna.</summary>
    [Fact]
    public void EveryUnitCanBeCounted()
    {
        foreach (var u in GameData.FromFiles(TestData.Read, everything: true).Units.Where(u => !u.Hero))
            foreach (var camp in new[] { Faction.Torpet, Faction.Storgarden }.Where(u.AllowedFor))
                foreach (int n in new[] { 1, 7 })
                    Assert.Matches(new Regex(@"^[a-zåäö -]+$"), Lines.Units(u, camp, n));
    }
}
