using System.Collections.Generic;
using System.Text.Json;
using Hallonkriget.Sim.Determinism;

namespace Hallonkriget.Sim.Data;

/// <summary>
/// Hur långt var och en ser när man bara ser det man ser (SightRule.Seen), från data/sikt.json: i rutor för folket, ett färdigt
/// hus och Sixten och Major, och hur många tick den syns som har gått ur sikte. En hustyp kan ha en egen synvidd (per_house).
/// ShadePercent är hur mörk skuggan är över det man inte ser. Den syns bara i bild och står därför inte i kontrollsumman.
/// </summary>
public sealed record SightRules(int People, int Houses, int Scouts, int LingerTicks, int ShadePercent)
{
    /// <summary>Längre än så ser ingen: då syns hela den minsta kartan från ett enda hus.</summary>
    public const int Farthest = 40;

    /// <summary>Synvidden för varje hustyp, efter BuildingDef.Index.</summary>
    private int[] _perHouse = System.Array.Empty<int>();

    /// <summary>Så långt ser ett färdigt hus av den här typen.</summary>
    public int Of(BuildingDef house) => _perHouse[house.Index];

    internal static SightRules Parse(string json, IReadOnlyList<BuildingDef> buildings)
    {
        using var doc = JsonDocument.Parse(json);
        int Int(string name) => doc.RootElement.GetProperty(name).GetInt32();
        var rules = new SightRules(Int("people"), Int("houses"), Int("scouts"), Int("linger_seconds") * GameState.TicksPerSecond, Int("shade_percent"));
        foreach (int radius in new[] { rules.People, rules.Houses, rules.Scouts })
            if (radius is < 1 or > Farthest) throw new GameDataException($"sikt.json: man ser mellan 1 och {Farthest} rutor");
        // Var och en tittar efter två gånger i sekunden. Den som syns ska inte blinka däremellan.
        if (rules.LingerTicks is < GameState.TicksPerSecond or > 600) throw new GameDataException("sikt.json: linger_seconds ska vara 1 till 60");
        if (rules.ShadePercent is < 0 or > 90) throw new GameDataException("sikt.json: shade_percent ska vara 0 till 90");
        rules._perHouse = new int[buildings.Count];
        System.Array.Fill(rules._perHouse, rules.Houses);
        if (!doc.RootElement.TryGetProperty("per_house", out var own)) return rules;
        foreach (var house in own.EnumerateObject())
        {
            int k = 0;
            while (k < buildings.Count && buildings[k].Id != house.Name) k++;
            if (k == buildings.Count || buildings[k].IsWall) throw new GameDataException($"sikt.json: {house.Name} är inget hus som ser något");
            if ((rules._perHouse[k] = house.Value.GetInt32()) is < 1 or > Farthest) throw new GameDataException($"sikt.json: {house.Name} ser mellan 1 och {Farthest} rutor");
        }
        return rules;
    }

    internal void AddToHash(ref StateHasher h)
    {
        h.Add(People);
        h.Add(Houses);
        h.Add(Scouts);
        h.Add(LingerTicks);
        for (int k = 0; k < _perHouse.Length; k++)
            if (_perHouse[k] != Houses)
            {
                h.Add(k);
                h.Add(_perHouse[k]);
            }
    }
}
