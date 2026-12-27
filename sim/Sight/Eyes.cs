using System.Collections.Generic;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Determinism;

namespace Hallonkriget.Sim.Sight;

/// <summary>
/// Ett hus som det såg ut när någon av de egna såg det sist. SeenAt är ticket, eller -1 för ett hus som ingen har sett.
/// Resten är det som syns utifrån: hur långt bygget eller rivningen har kommit, vem som har tagit huset och hur illa det är däran.
/// Gone: någon har sett att huset är borta.
/// </summary>
public readonly record struct HouseMemory(int SeenAt, BuildingStage Stage, int WorkDone, int GroundWork, byte TakenBy, int Damage, bool Gone)
{
    public static readonly HouseMemory Unknown = new(-1, BuildingStage.Construction, 0, 0, Map.GameMap.NoOwner, 0, false);

    /// <summary>Har någon sett huset?</summary>
    public bool IsKnown => SeenAt >= 0;

    /// <summary>Står det något där, vad den som minns det vet?</summary>
    public bool Stands => IsKnown && !Gone;

    /// <summary>Hade någon annan tagit huset?</summary>
    public bool IsTaken => TakenBy != Map.GameMap.NoOwner;

    internal static HouseMemory Of(Building b, int tick) => new(tick, b.Stage, b.WorkDone, b.GroundWork, b.TakenBy, b.Damage, b.Demolished);

    internal void AddToHash(ref StateHasher h)
    {
        h.Add(SeenAt);
        h.Add((uint)Stage | (uint)TakenBy << 8 | (Gone ? 1u << 16 : 0));
        h.Add(WorkDone);
        h.Add(GroundWork);
        h.Add(Damage);
    }
}

/// <summary>
/// Det ett lag, eller den som spelar själv, ser just nu och minns sedan förut. Lagkamrater har samma ögon. Finns bara i en match
/// där man bara ser det man ser.
/// </summary>
public sealed class Eyes
{
    /// <summary>Den i laget som har lägst nummer.</summary>
    public byte Side { get; }

    /// <summary>Så många ord är en rad av kartan i Lit.</summary>
    internal int WordsPerRow { get; }

    /// <summary>Rutorna som någon ser: en bit var, rad för rad, 64 rutor i varje ord.</summary>
    internal ulong[] Lit { get; }

    /// <summary>
    /// Varje ruta som den såg ut när den gick ur sikte (GameMap.LookAt), och från början som när matchen började. För en ruta som
    /// syns just nu gäller kartan själv, och det som står här är gammalt.
    /// </summary>
    internal ulong[] Ground { get; }

    /// <summary>Husen, med samma nummer som i GameState.Buildings. De egna står inte här: dem vet man alltid allt om.</summary>
    internal List<HouseMemory> Houses { get; } = new();

    internal Eyes(byte side, int width, int height)
    {
        Side = side;
        WordsPerRow = (width + 63) / 64;
        Lit = new ulong[WordsPerRow * height];
        Ground = new ulong[width * height];
    }

    internal bool IsLit(int x, int y) => (Lit[y * WordsPerRow + (x >> 6)] >> (x & 63) & 1) != 0;

    internal void AddToHash(ref StateHasher h)
    {
        h.Add(Side);
        foreach (ulong word in Lit) h.Add(word);
        foreach (ulong look in Ground) h.Add(look);
        h.Add(Houses.Count);
        foreach (var house in Houses) house.AddToHash(ref h);
    }
}
