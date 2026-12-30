using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Vad folket heter, ur data/namn.json. Namnet räknas ur personens nummer, så att samma person heter samma sak hela
/// matchen utan att simuleringen vet om det. Klarar sig utan Godot och provas i sim.tests/Diary.
/// </summary>
public sealed class PersonNames
{
    /// <summary>
    /// De yrken på Storgården som har en kvinna på bilden, och på Torpet en pyssling i kjol. Yrket ändras aldrig, inte heller när man
    /// blir soldat. Kaffepigan är också en.
    /// </summary>
    private static readonly HashSet<string> Women = new() { "honsvakterska", "ladugardspiga", "kokerska", "stickerska", "barplockare" };

    private readonly Dictionary<string, string[]> _lists = new();

    public static PersonNames Parse(string json)
    {
        var names = new PersonNames();
        using var doc = JsonDocument.Parse(json);
        foreach (var p in doc.RootElement.EnumerateObject())
            if (p.Value.ValueKind == JsonValueKind.Array) names._lists[p.Name] = p.Value.EnumerateArray().Select(v => v.GetString()!).ToArray();
        return names;
    }

    public string Of(GameState state, Person p)
    {
        bool torpet = state.Players[p.Owner].Faction == Faction.Torpet;
        var unit = p.Unit >= 0 ? state.Data.Units[p.Unit] : null;
        if (unit is { Hero: true }) return unit.NameIn(state.Players[p.Owner].Faction);
        if (unit?.Id == "honschocktruppen") return Lap("hons", "forled", p.Id);
        if (unit?.Id == "gasskvadronen") return Lap("gass", "gass_forled", p.Id);
        if (!torpet) return $"{Pick(IsWoman(state, p) ? "kvinnor" : "man", p.Id)} {Pick("efternamn", p.Id)}";
        return Lap("pysslingar", "forled", p.Id);
    }

    /// <summary>Är det en kvinna på bilden? Gäller Storgården; Torpets folk är pysslingar.</summary>
    public static bool IsWoman(GameState state, Person p) =>
        state.Players[p.Owner].Faction != Faction.Torpet && (Women.Contains(p.Profession) || p.Unit >= 0 && state.Data.Units[p.Unit].Server);

    /// <summary>Är yrket ritat med kjol och förkläde? På Torpet är det en pyssling som är det.</summary>
    public static bool WearsSkirt(string profession) => Women.Contains(profession);

    /// <summary>När alla namn är upptagna kommer Lill-Kotte.</summary>
    private string Lap(string list, string before, int number) => Pick(before, number / _lists[list].Length) + Pick(list, number);

    private string Pick(string list, int number) => _lists[list][number % _lists[list].Length];
}
