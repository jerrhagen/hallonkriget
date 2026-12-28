using System.Collections.Generic;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Sim.Scouts;

public enum ScoutState : byte
{
    /// <summary>Hemma, och ingen har bett den om något. Vyn bestämmer vad den gör, och i reglerna är den vid dörren.</summary>
    Home,

    /// <summary>På väg dit den är skickad.</summary>
    Going,

    /// <summary>Framme: tar något, sitter på bordet, skrämmer folk eller bara tittar.</summary>
    Busy,

    /// <summary>På väg hem av sig själv.</summary>
    Returning,

    /// <summary>Jagar den andra. Då är ärendet glömt.</summary>
    Chasing,

    /// <summary>Bortjagad, och springer hem.</summary>
    Fleeing,

    /// <summary>Under stugan. Kommer fram när den känner för det.</summary>
    Hiding,

    /// <summary>Major springer med på Holgers visselpipa, med hundarna ur kojorna, och biter soldaterna där.</summary>
    Charging,
}

/// <summary>
/// Sixten eller Major i reglerna, en per gård. Ingen soldat: ingen slår den och den räknas inte i armén, men en fientlig
/// soldat eller hund som kommer nära får den att springa hem. Rör sig ruta för ruta som folket.
/// </summary>
public sealed class Scout
{
    public byte Owner { get; }

    /// <summary>Torpets katt. Storgårdens är en hund.</summary>
    public bool IsCat { get; }
    public ScoutState State { get; internal set; }
    public TilePoint Tile { get; internal set; }
    public TilePoint From { get; internal set; }
    public int StepProgress { get; internal set; }
    public int StepTotal { get; internal set; }

    /// <summary>Dit den är skickad, och huset när det gäller ett, annars -1.</summary>
    public TilePoint Goal { get; internal set; }
    public int House { get; internal set; } = -1;

    /// <summary>Tick kvar av det den gör.</summary>
    public int Timer { get; internal set; }

    /// <summary>Hur länge den har stått och väntat på att det ska finnas något att ta.</summary>
    public int Waited { get; internal set; }

    /// <summary>Varan i munnen, eller -1.</summary>
    public int Carrying { get; internal set; } = -1;

    /// <summary>Gården som varan i munnen är tagen från, eller NoOwner för det som låg på marken.</summary>
    public byte TakenFrom { get; internal set; } = GameMap.NoOwner;

    /// <summary>Tidigast då får katten ta något igen.</summary>
    public int NextTheft { get; internal set; }

    /// <summary>Tick kvar tills hunden biter igen.</summary>
    public int BiteTimer { get; internal set; }

    /// <summary>Spelaren vars katt eller hund den jagar, eller -1.</summary>
    public int Quarry { get; internal set; } = -1;

    /// <summary>Kojorna vars hundar har följt med. De står tomma så länge.</summary>
    public IReadOnlyList<int> Pack => _pack;
    internal readonly List<int> _pack = new();

    /// <summary>När datorn skickar den nästa gång, eller noll innan den har bestämt sig.</summary>
    internal int NextErrand;

    /// <summary>Till vilket tick varje lag ser den (Eyes.Side), eller null när ingen har gjort det. Se sim/Sight.</summary>
    internal int[]? SeenUntil { get; set; }

    internal readonly List<TilePoint> Path = new();
    internal int PathIndex;

    internal Scout(byte owner, bool isCat, TilePoint tile)
    {
        Owner = owner;
        IsCat = isCat;
        Tile = From = Goal = tile;
    }

    public bool IsMoving => PathIndex < Path.Count - 1 || StepProgress < StepTotal;

    /// <summary>Ute på kartan, så att reglerna vet var den är. Annars är det vyn som bestämmer.</summary>
    public bool IsOut => State is not (ScoutState.Home or ScoutState.Hiding);

    internal void AddToHash(ref StateHasher h)
    {
        h.Add(Owner);
        h.Add(IsCat);
        h.Add((byte)State);
        foreach (var p in new[] { Tile, From, Goal })
        {
            h.Add(p.X);
            h.Add(p.Y);
        }
        h.Add(StepProgress);
        h.Add(StepTotal);
        h.Add(House);
        h.Add(Timer);
        h.Add(Waited);
        h.Add(Carrying);
        h.Add(TakenFrom);
        h.Add(NextTheft);
        h.Add(BiteTimer);
        h.Add(Quarry);
        h.Add(NextErrand);
        h.Add(_pack.Count);
        foreach (int b in _pack) h.Add(b);
        h.Add(PathIndex);
        h.Add(Path.Count);
        foreach (var p in Path)
        {
            h.Add(p.X);
            h.Add(p.Y);
        }
    }
}
