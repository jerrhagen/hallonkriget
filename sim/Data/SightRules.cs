using System.Text.Json;
using Hallonkriget.Sim.Determinism;

namespace Hallonkriget.Sim.Data;

/// <summary>
/// Hur långt var och en ser när man bara ser det man ser (SightRule.Seen), från data/sikt.json: i rutor för folket, ett färdigt
/// hus och Sixten och Major, och hur många tick den syns som har gått ur sikte.
/// </summary>
public sealed record SightRules(int People, int Houses, int Scouts, int LingerTicks)
{
    /// <summary>Längre än så ser ingen: då syns hela den minsta kartan från ett enda hus.</summary>
    public const int Farthest = 40;

    internal static SightRules Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        int Int(string name) => doc.RootElement.GetProperty(name).GetInt32();
        var rules = new SightRules(Int("people"), Int("houses"), Int("scouts"), Int("linger_seconds") * GameState.TicksPerSecond);
        foreach (int radius in new[] { rules.People, rules.Houses, rules.Scouts })
            if (radius is < 1 or > Farthest) throw new GameDataException($"sikt.json: man ser mellan 1 och {Farthest} rutor");
        // Var och en tittar efter två gånger i sekunden. Den som syns ska inte blinka däremellan.
        if (rules.LingerTicks is < GameState.TicksPerSecond or > 600) throw new GameDataException("sikt.json: linger_seconds ska vara 1 till 60");
        return rules;
    }

    internal void AddToHash(ref StateHasher h)
    {
        h.Add(People);
        h.Add(Houses);
        h.Add(Scouts);
        h.Add(LingerTicks);
    }
}
