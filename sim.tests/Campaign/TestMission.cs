using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Campaign;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Campaign;

/// <summary>Små uppdrag skrivna direkt i testet, på en tom karta med stugan uppe till vänster.</summary>
internal static class TestMission
{
    public const string Map = """{ "id": "prov", "size": [40, 30], "starts": [[5, 5]], "terrain": [ { "terrain": "stony", "rect": [20, 5, 22, 6] }, { "terrain": "road", "rect": [0, 28, 39, 28] } ] }""";

    /// <summary>rules är uppdragets fält utöver id, karta och texter, utan yttersta klamrarna.</summary>
    public static Mission Parse(string rules, string map = Map) => MissionReader.Parse(TestData.Game,
        """{ "id": "prov", "map": "prov", "seed": 5, "pin": [0, 0], "after": {},""" + rules + "}", _ => map, 1);

    public static GameState Start(string rules, string map = Map) => Start(Parse(rules, map));

    public static GameState Start(Mission mission) => GameState.NewMatch(MatchSetup.ForMission(mission, TestData.Game));

    public static void Run(this GameState s, int ticks)
    {
        for (int i = 0; i < ticks; i++) s.Tick(Array.Empty<Command>());
    }

    public static void Give(this GameState s, CommandType type, int a = 0, int b = 0, int c = 0) =>
        s.Tick(new[] { new Command(s.TickCount, 0, type, a, b, c) });

    public static int Soldiers(this GameState s, int owner) => s.People.Count(p => p.Owner == owner && p.Role == PersonRole.Soldier);

    public static Building Own(this GameState s, string id) => s.Buildings.First(b => b.Owner == 0 && b.Def.Id == id);
}
