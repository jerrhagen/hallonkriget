using Hallonkriget.Game.Ui;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Diary;

/// <summary>
/// Aron på telefonen: "Kan man se tydligt på en byggnad om den har en arbetare tilldelad eller ej?" Skylten på kartan sitter på de hus som
/// inte har någon, och bara där (game/Ui/Staffing.cs).
/// </summary>
public class StaffingTests
{
    private static readonly (Building, ProfessionDef)[] NoQueue = Array.Empty<(Building, ProfessionDef)>();

    private static Farm Fed(out GameState s)
    {
        var farm = new Farm(start: new TilePoint(8, 8));
        s = farm.State;
        foreach (var q in s.People) q.Mood = s.MaxMood(q);
        return farm;
    }

    private static ProfessionDef Trade(string id) => TestData.Game.Professions[TestData.Game.ProfessionIndex(id)];

    [Fact]
    public void AHouseWithoutAWorkerHasASignUntilSomeoneIsOnTheWay()
    {
        var farm = Fed(out var s);
        var bakery = farm.PlaceDone("bagarstugan", 20, 20);
        Assert.Equal((bakery, false), Assert.Single(Staffing.Vacant(s, 0, NoQueue)));
        s.SpawnPerson(0, PersonRole.Worker, new TilePoint(12, 12), "bagare");
        farm.Run(20);
        // Bagaren är inte framme, men huset är bagarens.
        Assert.False(bakery.HasWorker);
        Assert.Empty(Staffing.Vacant(s, 0, NoQueue));
    }

    [Fact]
    public void TheStudentInTheQueueGoesToTheNearestHouse()
    {
        var farm = Fed(out var s);
        var school = farm.PlaceDone("lillstugan", 14, 14);
        var far = farm.PlaceDone("bagarstugan", 30, 24);
        var near = farm.PlaceDone("bagarstugan", 20, 14);
        var smithy = farm.PlaceDone("smedjan", 14, 24);
        Assert.Equal(new[] { (far, true), (near, true), (smithy, false) }, Staffing.Vacant(s, 0, new[] { (school, Trade("bagare")), (school, Trade("bagare")) }));
        Assert.Equal(new[] { (far, false), (near, true), (smithy, false) }, Staffing.Vacant(s, 0, new[] { (school, Trade("bagare")), (school, Trade("mjolnare")) }));
    }

    /// <summary>Den som är ute, äter eller vilar hemma har kvar sitt hus. Det som ingen arbetar i, det grannen har tagit och grannens egna hus har ingen skylt.</summary>
    [Fact]
    public void OnlyAHouseThatLacksItsWorkerHasASign()
    {
        var farm = Fed(out var s);
        farm.PlaceDone("boden", 26, 8);
        farm.PlaceDone("kafferepet", 30, 8);
        farm.PlaceDone("lillstugan", 14, 14);
        var theirs = farm.PlaceDone("smedjan", 14, 24);
        theirs.TakenBy = 1;
        var bakery = farm.PlaceDone("bagarstugan", 20, 20);
        var baker = s.SpawnPerson(0, PersonRole.Worker, new TilePoint(18, 24), "bagare");
        farm.RunUntil(() => bakery.HasWorker, 600, "bagaren på plats");
        Assert.Empty(Staffing.Vacant(s, 0, NoQueue));
        baker.Mood = baker.MoodTimer = 1;
        farm.RunUntil(() => baker.Job == PersonJob.Resting, 600, "hemma");
        Assert.Empty(Staffing.Vacant(s, 0, NoQueue));
        // Huset var taget en stund, så platsen är ledig. Bagaren kommer ändå tillbaka.
        bakery.WorkerId = -1;
        Assert.Empty(Staffing.Vacant(s, 0, NoQueue));
    }
}
