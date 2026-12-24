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
public sealed partial class Pathfinder
{
    /// <summary>Faktor på stegkostnaden rakt och diagonalt (ungefär 10 och 10·√2).</summary>
    public const int Straight = 10, Diagonal = 14;

    private static readonly int[] Dx = { 1, 0, -1, 0, 1, -1, -1, 1 };
    private static readonly int[] Dy = { 0, 1, 0, -1, 1, 1, -1, -1 };

    private readonly GameMap _map;
    private readonly Cell[] _cells;
    private int _search;
    private int _visited;            // undersökta rutor sedan början, för mätaren

    /// <summary>En rutas läge i sökningen. Det som hör ihop ligger ihop i minnet: där tog det mesta av tiden vägen.</summary>
    private struct Cell
    {
        public int G, Parent;
        public int Seen;    // sökningens nummer när rutan senast fick ett g-värde
        public int Closed;  // sökningens nummer när rutan senast stängdes
    }

    /// <summary>Kostnaden för den senast hittade vägen, i stegkostnad × Straight/Diagonal.</summary>
    public int LastCost { get; private set; }

    /// <summary>Den som tar tid på sökningarna, eller null.</summary>
    internal ITickMeter? Meter { get; set; }

    public Pathfinder(GameMap map)
    {
        _map = map;
        _cells = new Cell[map.TileCount];
    }

    /// <summary>
    /// Letar en väg från start till mål och lägger den i result, start och mål inräknade.
    /// Målet får vara en ruta som ett hus eller en mur står på, men inte vatten eller berg i dagen, och inte myr för den som kör.
    /// Den som står i en byggnad, för att den ställdes ut där hen stod, får gå ut genom den, också snett mellan stängda hörn.
    /// Med mirrored prövas väster före öster: då blir vägen på en speglad karta en spegelbild när flera är lika korta.
    /// offPath: så mycket dyrare räknas en ruta utan stig, grusväg eller landsväg i letandet, för den som helst håller sig på
    /// stigen. Att gå på den tar inte längre tid för det. laying: vägen är till för att lägga en stig på, så det som är dyrare är i
    /// stället rutorna där ingen stig får läggas, och en planerad stig räknas som en färdig.
    /// </summary>
    public bool FindPath(TilePoint start, TilePoint goal, MoveClass move, List<TilePoint> result, bool mirrored = false, int offPath = 0, bool laying = false)
    {
        result.Clear();
        LastCost = 0;
        // Först som alla andra går. Bara den som inte kommer ut ur huset hen står i på det sättet får tränga sig ut snett.
        if (Meter is null)
            return CanReach(start, goal, move) && (Search(start, goal, move, result, mirrored, null, offPath, laying)
                || Search(start, goal, move, result, mirrored, null, offPath, laying, squeeze: true));
        Meter.PathBegins();
        int before = _visited;
        bool found = CanReach(start, goal, move) && (Search(start, goal, move, result, mirrored, null, offPath, laying)
            || Search(start, goal, move, result, mirrored, null, offPath, laying, squeeze: true));
        Meter.PathEnds(_visited - before);
        return found;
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

    private bool Search(TilePoint start, TilePoint goal, MoveClass move, List<TilePoint> result, bool mirrored, Func<int, bool>? breakable, int offPath = 0, bool laying = false, bool squeeze = false)
    {
        result.Clear();
        LastCost = 0;
        int home = _map.OccupantAt(start), width = _map.Width, height = _map.Height;
        var cells = _cells;
        byte[] steps = _map.Steps(move);

        int search = ++_search;
        EmptyQueue();
        int startIndex = _map.Index(start), goalIndex = _map.Index(goal);
        cells[startIndex] = new Cell { G = 0, Parent = -1, Seen = search, Closed = cells[startIndex].Closed };
        Push(startIndex, Heuristic(start.X, start.Y, goal));

        while (_queued > 0)
        {
            int current = Pop();
            if (cells[current].Closed == search) continue;
            cells[current].Closed = search;
            _visited++;

            if (current == goalIndex)
            {
                LastCost = cells[current].G;
                int length = 0;
                for (int i = current; i >= 0; i = cells[i].Parent) length++;
                result.EnsureCapacity(length); // annars växer listan i flera steg, och det gamla blir skräp varje gång
                for (int i = current; i >= 0; i = cells[i].Parent) result.Add(_map.PointOf(i));
                result.Reverse();
                return true;
            }

            int cx = current % width, cy = current / width, reached = cells[current].G;
            int open = 0; // vilka av de fyra raka grannarna som är öppna, för hörnen
            for (int d = 0; d < 8; d++)
            {
                int nx = cx + (mirrored ? -Dx[d] : Dx[d]), ny = cy + Dy[d];
                if ((uint)nx >= (uint)width || (uint)ny >= (uint)height) continue;
                int next = ny * width + nx;
                int step = steps[next];
                bool isOpen = step != 0 || (home != 0 && IsSameHouse(next, home, move)) || breakable?.Invoke(next) == true;
                if (d < 4)
                {
                    if (isOpen) open |= 1 << d;
                }
                // Snett går ingen mellan två stängda hörn. Med squeeze får den som står i ett hus eller en mur som ställdes ut där
                // hen stod ta sig ut till öppen mark ändå: annars blir hen stående där för alltid när de raka rutorna är stängda.
                else if ((open & Corners[d - 4]) != Corners[d - 4] && !(squeeze && step != 0 && IsSameHouse(current, home, move))) continue;
                ref var cell = ref cells[next];
                if (cell.Closed == search || (!isOpen && next != goalIndex)) continue;

                // Målet får vara stängt, och den som går ut ur ett hus går på husets rutor: då gäller terrängen.
                if (step == 0) step = breakable is null ? _map.StepCost(next, move) : BreakCost;
                if (offPath != 0) step = Preferred(next, step);
                int g = reached + (d >= 4 ? Diagonal : Straight) * step;
                if (cell.Seen == search && g >= cell.G) continue;
                cell.G = g;
                cell.Parent = current;
                cell.Seen = search;
                Push(next, g + Heuristic(nx, ny, goal));
            }
        }
        return false;

        // Kostnaden för den som helst håller sig på stigen, eller som ska lägga en (FindPath).
        int Preferred(int index, int step)
        {
            if (_map.IsWay(index)) return step;
            if (!laying) return step + offPath;
            if (_map.IsPlannedPath(index)) return TerrainRules.PathStepCost;
            return step + (_map.CanLayPath(_map.PointOf(index)) ? 0 : offPath);
        }
    }

    /// <summary>De två raka riktningarna som ska vara öppna för varje sned riktning, i samma ordning som Dx och Dy.</summary>
    private static readonly int[] Corners = { 0b0011, 0b0110, 0b1100, 0b1001 };

    /// <summary>
    /// Finns det en väg? Samma svar som FindPath, men utan att leta: kartan vet vilka rutor som hänger ihop. Den som ska
    /// välja det närmaste av flera mål frågar här först, annars väljer hen om och om igen det som inte går att nå.
    /// </summary>
    public bool CanReach(TilePoint start, TilePoint goal, MoveClass move)
    {
        if (!_map.Inside(start) || !_map.Inside(goal)) return false;
        if (start == goal) return true;
        // Målet får vara stängt av ett hus eller en mur, men inte av terrängen: ut i sjön eller upp på berget går ingen, och ingen kör ut i myren.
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
    private static int Heuristic(int x, int y, TilePoint goal)
    {
        int dx = IntMath.Abs(x - goal.X), dy = IntMath.Abs(y - goal.Y);
        int diag = dx < dy ? dx : dy, straight = (dx > dy ? dx : dy) - diag;
        return (Straight * straight + Diagonal * diag) * TerrainRules.MinStepCost;
    }

    // ---- Kön ----

    // Rutorna som väntar, den med lägst uppskattad kostnad (F) först och av lika den som kom först. F blir aldrig lägre
    // under en sökning, eftersom inget steg är billigare än MinStepCost, och ett steg höjer det med högst MostPerStep. Allt
    // som väntar ryms därför i en ring av fack, ett per F, och i varje fack ligger rutorna i den ordning de kom. Det är
    // samma ordning som i en hög, men att lägga i och ta ur kostar lika lite hur många som än väntar. Alla kostnader är jämna.
    private const int MostPerStep = Diagonal * (BreakCost + TerrainRules.MinStepCost);
    private const int Slots = 4096; // en tvåpotens större än MostPerStep / 2
    private readonly int[] _first = new int[Slots], _last = new int[Slots];
    private readonly ulong[] _filled = new ulong[Slots / 64];
    private (int Index, int Next)[] _waiting = new (int, int)[256];
    private int _queued, _used, _lowest;

    private void EmptyQueue()
    {
        Array.Clear(_filled);
        _queued = _used = 0;
        _lowest = -1;
    }

    private void Push(int index, int f)
    {
        int slot = f / 2 & Slots - 1;
        if (_lowest < 0) _lowest = slot;
        if (_used == _waiting.Length) Array.Resize(ref _waiting, _waiting.Length * 2);
        int node = _used++;
        _waiting[node] = (index, -1);
        ref ulong word = ref _filled[slot >> 6];
        ulong bit = 1UL << (slot & 63);
        if ((word & bit) == 0)
        {
            word |= bit;
            _first[slot] = node;
        }
        else _waiting[_last[slot]].Next = node;
        _last[slot] = node;
        _queued++;
    }

    private int Pop()
    {
        // Första fyllda facket från och med det förra, runt ringen.
        int at = _lowest >> 6;
        ulong word = _filled[at] & ulong.MaxValue << (_lowest & 63);
        while (word == 0) word = _filled[at = at + 1 & Slots / 64 - 1];
        int slot = _lowest = at << 6 | System.Numerics.BitOperations.TrailingZeroCount(word);
        var (index, next) = _waiting[_first[slot]];
        if (next < 0) _filled[at] &= ~(1UL << (slot & 63));
        else _first[slot] = next;
        _queued--;
        return index;
    }
}
