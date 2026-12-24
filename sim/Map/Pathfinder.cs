using System;
using System.Collections.Generic;
using Hallonkriget.Sim.Determinism;

namespace Hallonkriget.Sim.Map;

/// <summary>
/// A* på rutnätet, åtta riktningar, med kostnad per terräng och stig. Diagonaler över hörn
/// som inte går att gå på är stängda. Samma fråga ger alltid samma väg: grannar prövas i fast
/// ordning och lika billiga rutor tas i den ordning de hittades.
///
/// Arrayerna återanvänds mellan sökningar, så en Pathfinder per karta räcker.
/// Den är inte en del av tillståndet och behöver inte vara med i Hash().
/// </summary>
public sealed class Pathfinder
{
    /// <summary>Faktor på stegkostnaden rakt och diagonalt (ungefär 10 och 10·√2).</summary>
    public const int Straight = 10, Diagonal = 14;

    private static readonly int[] Dx = { 1, 0, -1, 0, 1, -1, -1, 1 };
    private static readonly int[] Dy = { 0, 1, 0, -1, 1, 1, -1, -1 };

    private readonly GameMap _map;
    private readonly int[] _g;
    private readonly int[] _parent;
    private readonly int[] _seen;    // sökningens nummer när rutan senast fick ett g-värde
    private readonly int[] _closed;  // sökningens nummer när rutan senast stängdes
    private int _search;

    private Node[] _heap = new Node[256];
    private int _heapCount;
    private int _sequence;

    /// <summary>Kostnaden för den senast hittade vägen, i stegkostnad × Straight/Diagonal.</summary>
    public int LastCost { get; private set; }

    public Pathfinder(GameMap map)
    {
        _map = map;
        _g = new int[map.TileCount];
        _parent = new int[map.TileCount];
        _seen = new int[map.TileCount];
        _closed = new int[map.TileCount];
    }

    /// <summary>
    /// Letar en väg från start till mål och lägger den i result, start och mål inräknade.
    /// Målet får vara en ruta som ett hus eller en mur står på, men inte vatten, och inte myr för den som kör.
    /// Den som står i en byggnad, för att den ställdes ut där hen stod, får gå ut genom den, också snett mellan stängda hörn.
    /// Med mirrored prövas väster före öster: då blir vägen på en speglad karta en spegelbild när flera är lika korta.
    /// </summary>
    public bool FindPath(TilePoint start, TilePoint goal, MoveClass move, List<TilePoint> result, bool mirrored = false)
    {
        result.Clear();
        LastCost = 0;
        if (!CanReach(start, goal, move)) return false;
        // Först som alla andra går. Bara den som inte kommer ut ur huset hen står i på det sättet får tränga sig ut snett.
        return Search(start, goal, move, result, mirrored, null) || Search(start, goal, move, result, mirrored, null, squeeze: true);
    }

    /// <summary>
    /// Den första stängda rutan på den kortaste vägen, för den som kan slå sönder det som står på rutorna som breakable säger
    /// ja till. En sådan ruta räknas som en lång omväg, så att vägen går genom så få hus som möjligt. Null när vägen är öppen
    /// eller när det inte hjälper att slå sönder något.
    /// </summary>
    public TilePoint? FirstObstacle(TilePoint start, TilePoint goal, MoveClass move, Func<int, bool> breakable)
    {
        if (!_map.Inside(start) || !_map.Inside(goal) || !TerrainRules.IsPassable(_map.TerrainAt(goal), move)
            || CanReach(start, goal, move) || !Search(start, goal, move, _through, false, breakable)) return null;
        for (int i = 1; i < _through.Count; i++)
            if (!_map.IsWalkable(_through[i], move) && breakable(_map.Index(_through[i]))) return _through[i];
        return null;
    }

    private const int BreakCost = 400;
    private readonly List<TilePoint> _through = new();

    private bool Search(TilePoint start, TilePoint goal, MoveClass move, List<TilePoint> result, bool mirrored, Func<int, bool>? breakable, bool squeeze = false)
    {
        result.Clear();
        LastCost = 0;
        int home = _map.OccupantAt(start);

        _search++;
        _heapCount = 0;
        _sequence = 0;
        int startIndex = _map.Index(start), goalIndex = _map.Index(goal);
        _g[startIndex] = 0;
        _parent[startIndex] = -1;
        _seen[startIndex] = _search;
        Push(startIndex, Heuristic(start, goal));

        while (_heapCount > 0)
        {
            int current = Pop();
            if (_closed[current] == _search) continue;
            _closed[current] = _search;

            if (current == goalIndex)
            {
                LastCost = _g[current];
                for (int i = current; i >= 0; i = _parent[i]) result.Add(_map.PointOf(i));
                result.Reverse();
                return true;
            }

            int cx = current % _map.Width, cy = current / _map.Width;
            for (int d = 0; d < 8; d++)
            {
                int nx = cx + (mirrored ? -Dx[d] : Dx[d]), ny = cy + Dy[d];
                if (nx < 0 || ny < 0 || nx >= _map.Width || ny >= _map.Height) continue;
                int next = ny * _map.Width + nx;
                if (_closed[next] == _search) continue;
                if (next != goalIndex && !Open(next)) continue;

                // Snett går ingen mellan två stängda hörn. Med squeeze får den som står i ett hus eller en mur som ställdes ut där
                // hen stod ta sig ut till öppen mark ändå: annars blir hen stående där för alltid när de raka rutorna är stängda.
                bool diagonal = d >= 4;
                if (diagonal && (!Open(cy * _map.Width + nx) || !Open(ny * _map.Width + cx)) && !(squeeze && IsSameHouse(current, home, move) && _map.IsWalkable(next, move))) continue;

                int g = _g[current] + (diagonal ? Diagonal : Straight) * (breakable is not null && !_map.IsWalkable(next, move) ? BreakCost : _map.StepCost(next, move));
                if (_seen[next] == _search && g >= _g[next]) continue;
                _g[next] = g;
                _parent[next] = current;
                _seen[next] = _search;
                Push(next, g + Heuristic(new TilePoint(nx, ny), goal));
            }
        }
        return false;

        bool Open(int index) => _map.IsWalkable(index, move) || IsSameHouse(index, home, move) || breakable?.Invoke(index) == true;
    }

    /// <summary>
    /// Finns det en väg? Samma svar som FindPath, men utan att leta: kartan vet vilka rutor som hänger ihop. Den som ska
    /// välja det närmaste av flera mål frågar här först, annars väljer hen om och om igen det som inte går att nå.
    /// </summary>
    public bool CanReach(TilePoint start, TilePoint goal, MoveClass move)
    {
        if (!_map.Inside(start) || !_map.Inside(goal)) return false;
        if (start == goal) return true;
        // Målet får vara stängt av ett hus eller en mur, men inte av terrängen: ut i sjön går ingen, och ingen kör ut i myren.
        if (!TerrainRules.IsPassable(_map.TerrainAt(goal), move)) return false;
        int from = _map.Index(start), to = _map.Index(goal);
        int region = _map.RegionAt(from, move);
        if (region != 0) return Touches(to, region, move);

        // Starten är inte en öppen ruta: en mur någon lagar, eller ett hus som ställdes ut där hen stod.
        int home = _map.OccupantAt(start);
        _inside.Clear();
        _inside.Add(from);
        for (int k = 0; k < _inside.Count; k++)
            for (int d = 0; d < 4; d++)
            {
                if (Beside(_inside[k], d) is not (>= 0 and var next)) continue;
                if (next == to) return true;
                int outside = _map.RegionAt(next, move);
                if (outside != 0 && Touches(to, outside, move)) return true;
                if (IsSameHouse(next, home, move) && !_inside.Contains(next)) _inside.Add(next);
            }
        // Och snett ut till öppen mark, som i Search.
        for (int k = 0; home != 0 && k < _inside.Count; k++)
            for (int d = 4; d < 8; d++)
                if (Beside(_inside[k], d) is >= 0 and var corner && _map.RegionAt(corner, move) is not 0 and var outside && Touches(to, outside, move)) return true;
        return false;
    }

    private readonly List<int> _inside = new();

    /// <summary>Hör rutan till området, eller ligger den intill det? Målet får vara en stängd ruta.</summary>
    private bool Touches(int index, int region, MoveClass move)
    {
        int own = _map.RegionAt(index, move);
        if (own != 0) return own == region;
        for (int d = 0; d < 4; d++)
            if (Beside(index, d) is >= 0 and var next && _map.RegionAt(next, move) == region) return true;
        return false;
    }

    /// <summary>Rutan bredvid i en av de fyra raka riktningarna, eller -1 utanför kartan.</summary>
    private int Beside(int index, int d)
    {
        int x = index % _map.Width + Dx[d], y = index / _map.Width + Dy[d];
        return x < 0 || y < 0 || x >= _map.Width || y >= _map.Height ? -1 : y * _map.Width + x;
    }

    /// <summary>En ruta i huset home (husets id + 1), som den som står i det kan gå över på väg ut.</summary>
    private bool IsSameHouse(int index, int home, MoveClass move) => home != 0 && _map.IsOccupiedBy(index, home, move);

    /// <summary>Oktilavstånd med den billigaste stegkostnaden. Överskattar aldrig.</summary>
    private static int Heuristic(TilePoint a, TilePoint b)
    {
        int dx = IntMath.Abs(a.X - b.X), dy = IntMath.Abs(a.Y - b.Y);
        int diag = dx < dy ? dx : dy, straight = (dx > dy ? dx : dy) - diag;
        return (Straight * straight + Diagonal * diag) * TerrainRules.MinStepCost;
    }

    private struct Node
    {
        public int F;
        public int Sequence;
        public int Index;
    }

    private static bool Before(in Node a, in Node b) => a.F != b.F ? a.F < b.F : a.Sequence < b.Sequence;

    private void Push(int index, int f)
    {
        if (_heapCount == _heap.Length) Array.Resize(ref _heap, _heap.Length * 2);
        var node = new Node { F = f, Sequence = _sequence++, Index = index };
        int i = _heapCount++;
        while (i > 0)
        {
            int parent = (i - 1) / 2;
            if (!Before(node, _heap[parent])) break;
            _heap[i] = _heap[parent];
            i = parent;
        }
        _heap[i] = node;
    }

    private int Pop()
    {
        int top = _heap[0].Index;
        var last = _heap[--_heapCount];
        int i = 0;
        while (true)
        {
            int child = 2 * i + 1;
            if (child >= _heapCount) break;
            if (child + 1 < _heapCount && Before(_heap[child + 1], _heap[child])) child++;
            if (!Before(_heap[child], last)) break;
            _heap[i] = _heap[child];
            i = child;
        }
        _heap[i] = last;
        return top;
    }
}
