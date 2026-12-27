using System;
using System.Collections.Generic;
using System.Linq;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Places;

namespace Hallonkriget.Game;

/// <summary>
/// Platserna som Algot och Holger slåss om (game/View/Landmark.cs), alla fyra bredvid varandra eller en i taget:
///
///     --visa=platser                 alla fyra (--zoom=0.8). --vimpel=0,1,-,0 säger vems vimpel som hänger på var och en
///     --visa=platser_hissar          Algot hissar vid dansbanan (--plats=hallplatsen för en annan, --byter: Storgårdens vimpel hänger där)
///     --visa=platser_tornet          Algot står uppe i jakttornet
///
/// --timme, --regn och --vind låser ljuset och vädret som vanligt.
/// </summary>
public partial class Stridsprov
{
    private static readonly string[] AllPlaces = { "kvarndammen", "hallplatsen", "dansbanan", "jakttornet" };

    /// <summary>Platserna som scenen lägger på kartan i stället för kartans egna, eller null.</summary>
    private static MapPlace[]? _staged;

    private static void StagePlaces(string scene)
    {
        _staged = null;
        if (!scene.StartsWith("platser")) return;
        Middle = new(33, 25);
        string one = Godot.OS.GetCmdlineUserArgs().Select(a => a.TrimStart('-').Split('=')).FirstOrDefault(a => a[0] == "plats")?[1] ?? (scene == "platser_tornet" ? "jakttornet" : "dansbanan");
        _staged = scene == "platser" ? AllPlaces.Select((p, i) => new MapPlace(p, At(-5 + i * 3 + i / 2, 0))).ToArray() : new[] { new MapPlace(one, At(0, 0)) };
    }

    private bool PlaceScene(string name, Dictionary<string, string> args)
    {
        if (!name.StartsWith("platser")) return false;
        Ground(Terrain.Clearing, -14, -9, 14, 9);
        var flags = args.GetValueOrDefault("vimpel", name == "platser_tornet" ? "0" : args.ContainsKey("byter") ? "1" : "").Split(',', StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < flags.Length; i++)
            if (flags[i] != "-") Set(State.Places[i], nameof(Sim.Places.Place.Flag), byte.Parse(flags[i]));
        switch (name)
        {
            case "platser_hissar":
                Squad(0, "gubben", 1, At(1, 1), West, 1);
                break;
            case "platser_tornet":
                Squad(0, "gubben", 1, At(0, 0), South, 1);
                break;
        }
        return true;
    }
}
