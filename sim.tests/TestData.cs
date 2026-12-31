using Hallonkriget.Sim.Ai;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Sim.Tests;

/// <summary>Speldatan i data/, läst en gång per testkörning.</summary>
public static class TestData
{
    private static readonly Lazy<GameData> Real = new(() => GameData.FromFiles(Read));

    public static GameData Game => Real.Value;

    private static readonly Lazy<GameData> Unguarded = new(() => WithGuard("")), Raked = new(() => WithGuard("\"guard\": { \"rafsbrigaden\": 4 },"));

    private static GameData WithGuard(string guard) => GameData.FromFiles(name =>
        name is "start.json" or "snabbstart.json" ? System.Text.RegularExpressions.Regex.Replace(Read(name), "\"guard\": \\{[^}]*\\},?", guard) : Read(name));

    /// <summary>
    /// Samma speldata utan följet från start, för det som ställer upp sina egna soldater och räknar dem. Det som handlar om hur en
    /// match börjar ska ha <see cref="Game"/>.
    /// </summary>
    public static GameData NoGuard => Unguarded.Value;

    /// <summary>Samma speldata med fyra vanliga räfsor från start i stället för följet: det andra valet i guard.</summary>
    public static GameData RakeGuard => Raked.Value;

    public static string Read(string name) => File.ReadAllText(Path.Combine(ArchitectureTests.RepoRoot(), "data", name));

    public static MapDef Map(string id) => MapDef.Parse(Read(Path.Combine("maps", id + ".json")));

    public static BuildOrder Order(string id) => BuildOrder.Parse(Read(Path.Combine("ai", id + ".json")), Game);
}
