using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.View;
using Hallonkriget.Sim.Advice;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Campaign;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Huset som det rådgivaren säger handlar om, så att Sixten eller Major kan gå dit (game/View/Mascots.cs). Är något
/// inringat med rödpenna på kartan är det alltid det huset. Null när rådet gäller något som inte finns på kartan än.
/// </summary>
public static class AdvisedPlace
{
    public static (Building House, bool Warning)? Of(Hud hud, AdvisorCorner advisor)
    {
        if (advisor.Warning is { } kind && OfWarning(hud, kind) is { } troubled) return (troubled, true);
        return advisor.Advice is { } lesson && OfLesson(hud, lesson) is { } house ? (house, false) : null;
    }

    /// <summary>Husen och platsen som det han säger handlar om, som de ligger på skärmen, med ringen som MapOverlay.Circle ritar runt dem.</summary>
    public static IEnumerable<Rect2> OnScreen(Hud hud, AdvisorCorner advisor)
    {
        var toScreen = hud.GetViewport().GetCanvasTransform();
        var houses = hud.AdvisedHouses().ToList();
        if (Of(hud, advisor) is { } place) houses.Add(place.House);
        foreach (var b in houses.Distinct())
        {
            var (middle, reach) = MapOverlay.RingAround(b);
            yield return toScreen * new Rect2(middle - reach, reach * 2);
        }
        if (hud.PlaceInAdvice is { } wanted)
        {
            var (middle, reach) = MapOverlay.RingAround(wanted);
            yield return toScreen * new Rect2(middle - reach, reach * 2);
        }
    }

    private static Building? OfLesson(Hud hud, Lesson lesson)
    {
        if (hud.AdvisedHouses().FirstOrDefault() is { } circled) return circled;
        var mine = Mine(hud);
        if (lesson.PathTo >= 0) return mine.LastOrDefault(b => b.Def.Index == lesson.PathTo);
        if (lesson.Recruits > 0) return mine.FirstOrDefault(b => b.Def.School is not null);
        foreach (var c in lesson.Until)
        {
            if (hud.State.Meets(hud.Me, c)) continue;
            var house = c.Kind switch
            {
                // Bygget som väntar på material.
                ConditionKind.Built => mine.LastOrDefault(b => b.Def.Index == c.Index && b.Stage == BuildingStage.Construction),
                ConditionKind.Staffed => mine.FirstOrDefault(b => b.Def.Index == c.Index && !b.HasWorker),
                ConditionKind.Profession => mine.FirstOrDefault(b => b.Def.School is not null),
                ConditionKind.Made or ConditionKind.Have => mine.FirstOrDefault(b => b.Def.Recipes.Any(r => r.Out.Any(a => a.Good == c.Index))),
                ConditionKind.Trades => mine.FirstOrDefault(b => b.Def.IsTrade),
                ConditionKind.Equipped => mine.FirstOrDefault(b => b.Def.Barracks),
                _ => null,
            };
            if (house is not null) return house;
        }
        return null;
    }

    private static Building? OfWarning(Hud hud, WarningKind kind)
    {
        var mine = Mine(hud).Where(b => b.Stage == BuildingStage.Done && !b.IsTaken).ToList();
        Building? Table() => mine.FirstOrDefault(b => b.Def.Table > 0);
        Building? School() => mine.FirstOrDefault(b => b.Def.School is not null && b.TrainingQueue.Count > 0) ?? mine.FirstOrDefault(b => b.Def.School is not null);
        Building? Home() => mine.FirstOrDefault(b => b.Def.StartPeople.Length > 0) ?? mine.FirstOrDefault(b => b.Def.IsStorage);
        Building? Trade() => mine.FirstOrDefault(b => b.Def.IsTrade);
        return kind switch
        {
            WarningKind.HouseFalls => Alarms.Threatened(hud).FirstOrDefault() ?? Home(),
            WarningKind.ThicketFalls or WarningKind.ThicketJam or WarningKind.ArmyToThicket or WarningKind.GuardTired => mine.FirstOrDefault(b => b.Def.Recipes.Any(r => r.Gather?.Terrain == Hallonkriget.Sim.Map.Terrain.RaspberryThicket)) ?? Home(),
            WarningKind.ArmyTakes => hud.Approaching.FirstOrDefault(a => a.House >= 0) is { } army ? hud.State.Buildings[army.House] : Home(),
            WarningKind.RecruitsReady or WarningKind.RecruitsWithoutGear or WarningKind.GearWithoutRecruits => mine.FirstOrDefault(b => b.Def.Barracks) ?? Home(),
            WarningKind.ShutInHouse => hud.State.ShutIn(hud.Me) is { Building: >= 0 } shut ? hud.State.Buildings[shut.Building] : Home(),
            WarningKind.EmptyTable or WarningKind.Starving => Table() ?? Home(),
            // Samma hus som Advisor.Check talar om.
            WarningKind.NoWorker => mine.FirstOrDefault(b => b.Def.Worker is { } worker && !b.HasWorker && !hud.State.People.Any(p => p.Owner == hud.Me && p.Profession == worker)),
            // Där mest ligger och väntar på att bli hämtat är det också trångt på stigen.
            WarningKind.CarriersBusy or WarningKind.NoCarriers => mine.Where(b => !b.Def.IsStorage && b.Def.Recipes.Length > 0)
                .OrderByDescending(b => b.Def.Recipes.SelectMany(r => r.Out).Select(a => a.Good).Distinct().Sum(b.OutputCount)).ThenBy(b => b.Id).FirstOrDefault(),
            WarningKind.StorageFull => mine.FirstOrDefault(b => b.Def.IsStorage && b.StoredTotal >= b.Def.Storage),
            WarningKind.NoBeds or WarningKind.SchoolWaits => School(),
            WarningKind.LowCoffeeSaturday or WarningKind.NoTrader => Trade() ?? School(),
            // Bygget som väntar på det som görs för hand.
            WarningKind.HandWork => Mine(hud).FirstOrDefault(b => b.Stage == BuildingStage.Construction),
            // Huset i kedjan som bygget, eller köket, hänger på, och det som tar veden handlaren skulle ha betalat med.
            WarningKind.SiteWaits or WarningKind.HouseWaits or WarningKind.TradeWaits => hud.WarnedHouse,
            _ => Home(),
        };
    }

    private static List<Building> Mine(Hud hud) => hud.MyBuildings.Where(b => !b.Def.IsWall).ToList();
}
