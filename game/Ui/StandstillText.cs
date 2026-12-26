using System;
using Hallonkriget.Sim.Advice;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Varför varan inte kommer, på sidan om huset som står stilla och vid musen. Rådgivaren säger samma sak med egna ord
/// (data/radgivare.json), men först när det har dröjt. Utan Godot, så att sim.tests kan läsa raderna.
/// </summary>
public static class StandstillText
{
    /// <summary>"Vedboden väntar på timmer. Det görs i Skogshuggarkojan så fort det går."</summary>
    public static string Of(GameData data, Standstill why)
    {
        string lacks = data.Goods[why.Lacks].Name.ToLowerInvariant();
        string source = why.Source?.Name ?? "", at = why.At?.Def.Name ?? "", worker = why.Source?.Worker is { } id ? data.Professions[data.ProfessionIndex(id)].Name.ToLowerInvariant() : "";
        string first = why.Stops == why.House ? "" : $"{why.Stops.Def.Name} väntar på {lacks}. ";
        return first + why.Kind switch
        {
            StandstillKind.TooSlow => $"{source} gör mer så fort det går.",
            StandstillKind.Shared => $"{source} gör mer så fort det går. {why.Other!.Def.Name} tar av samma.",
            StandstillKind.NothingLeft => $"{source} hittar inget mer i närheten.",
            StandstillKind.Locked => $"Det är spärrat i {at}.",
            StandstillKind.HeldBack => $"Det finns i {at}, som inte lämnar ut det.",
            StandstillKind.NotFetched => $"Det finns i {at}. Alla bärare är upptagna.",
            StandstillKind.NoMaker => $"Inget hus här gör {lacks}. Bygg {source}.",
            StandstillKind.NotChosen when why.IsItsOwn => $"{source} kan göra {lacks} själv. Klicka på det som är valt, så turas det om.",
            StandstillKind.NotChosen => $"{source} gör något annat. Välj {lacks} där.",
            StandstillKind.Unstaffed => $"{at} saknar {worker}.",
            StandstillKind.OnItsWay => why.At!.Stage == BuildingStage.Construction ? $"{at} byggs." : $"{at} väntar på sin {worker}.",
            _ => throw new ArgumentOutOfRangeException(nameof(why), why.Kind, "okänd orsak"),
        };
    }
}
