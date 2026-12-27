using System;
using System.Collections.Generic;
using Hallonkriget.Sim.Determinism;

namespace Hallonkriget.Sim.Map;

/// <summary>
/// Rutnätet: terräng, stig, ägare och vad som står på varje ruta. Lagret per egenskap är en
/// array med en plats per ruta, i radordning, så att kontrollsumman går fort.
/// </summary>
public sealed class GameMap
{
    public const byte NoOwner = 255;

    private readonly Terrain[] _terrain;
    private readonly PathState[] _path;
    private readonly byte[] _owner;
    private readonly int[] _occupant;
    private readonly byte[] _taken;
    private readonly byte[] _trees;
    private readonly byte[] _crop;
    private readonly byte[] _height;

    /// <summary>Marken som den låg innan någon grävde i den. Ändras aldrig under matchen.</summary>
    private readonly byte[] _natural;

    /// <summary>Fyra granar ryms på en skogsruta.</summary>
    public const int TreesPerTile = 4;

    public int Width { get; }
    public int Height { get; }
    public int TileCount => _terrain.Length;

    /// <summary>
    /// Ökar varje gång något ändras som påverkar var man kan gå och hur fort.
    /// Sparade sökvägar som räknats på en äldre version ska räknas om.
    /// </summary>
    public int Version { get; private set; }

    public GameMap(int width, int height)
    {
        if (width <= 0 || height <= 0) throw new ArgumentException("Kartan måste ha en storlek");
        Width = width;
        Height = height;
        _terrain = new Terrain[width * height];
        _path = new PathState[width * height];
        _owner = new byte[width * height];
        _occupant = new int[width * height];
        _taken = new byte[width * height];
        _trees = new byte[width * height];
        _crop = new byte[width * height];
        _height = new byte[(width + 1) * (height + 1)];
        _natural = new byte[(width + 1) * (height + 1)];
        _steps = new[] { new byte[width * height], new byte[width * height] };
        Array.Fill(_owner, NoOwner);
        foreach (var steps in _steps) Array.Fill(steps, (byte)TerrainRules.StepCost(Terrain.Clearing, MoveClass.Foot));
    }

    public bool Inside(TilePoint p) => p.X >= 0 && p.Y >= 0 && p.X < Width && p.Y < Height;

    public int Index(TilePoint p) => p.Y * Width + p.X;

    public TilePoint PointOf(int index) => new(index % Width, index / Width);

    public IEnumerable<TilePoint> AllTiles()
    {
        for (int y = 0; y < Height; y++)
        for (int x = 0; x < Width; x++)
            yield return new TilePoint(x, y);
    }

    public Terrain TerrainAt(TilePoint p) => _terrain[Index(p)];
    public PathState PathAt(TilePoint p) => _path[Index(p)];
    public byte OwnerAt(TilePoint p) => _owner[Index(p)];

    /// <summary>Vad som står på rutan: 0 är inget, annars byggnadens id + 1.</summary>
    public int OccupantAt(TilePoint p) => _occupant[Index(p)];

    /// <summary>Hur mycket som redan tagits från rutan: sten, träd eller skrot. Noll när terrängen ändras.</summary>
    public int TakenAt(TilePoint p) => _taken[Index(p)];

    public void SetTaken(TilePoint p, int taken) => _taken[Index(p)] = (byte)IntMath.Clamp(taken, 0, 255);

    public void SetTerrain(TilePoint p, Terrain terrain)
    {
        int i = Index(p);
        if (_terrain[i] == terrain) return;
        NoteWalkable(TerrainRules.IsPassable(_terrain[i], MoveClass.Foot) != TerrainRules.IsPassable(terrain, MoveClass.Foot)
            || TerrainRules.IsPassable(_terrain[i], MoveClass.Vehicle) != TerrainRules.IsPassable(terrain, MoveClass.Vehicle));
        _terrain[i] = terrain;
        _taken[i] = 0;
        _crop[i] = 0;
        _trees[i] = terrain == Terrain.Forest ? MixedForest(i) : (byte)0;
        if (!TerrainRules.IsBuildable(terrain)) _path[i] = PathState.None;
        NoteStep(i);
    }

    // ---- Höjder ----

    /// <summary>Högsta höjden ett hörn kan ha.</summary>
    public const int MaxHeight = 255;

    /// <summary>Ökar varje gång ett hörn får en ny höjd, så att vyn vet när marken ska ritas om. Hör inte till tillståndet.</summary>
    public int HeightVersion { get; private set; }

    /// <summary>
    /// Höjden i ett hörn i rutnätet, i steg. Hörnet (x, y) är rutan (x, y):s övre vänstra, så det finns ett hörn
    /// mer än rutor åt varje håll. Höjden ändrar varken var man kan gå eller hur fort: brant mark är terrängen Cliff.
    /// </summary>
    public int HeightAt(int cornerX, int cornerY) => _height[cornerY * (Width + 1) + cornerX];

    /// <summary>Lägger landskapet: hörnet får höjden, och det är så marken ligger av sig själv.</summary>
    public void SetHeight(int cornerX, int cornerY, int height)
    {
        int i = cornerY * (Width + 1) + cornerX;
        byte h = (byte)IntMath.Clamp(height, 0, MaxHeight);
        _natural[i] = h;
        if (_height[i] == h) return;
        _height[i] = h;
        HeightVersion++;
    }

    /// <summary>Gräver eller fyller i ett hörn. Marken som den låg av sig själv (NaturalSlopeAt) minns hur det var.</summary>
    internal void Dig(int cornerX, int cornerY, int height)
    {
        int i = cornerY * (Width + 1) + cornerX;
        byte h = (byte)IntMath.Clamp(height, 0, MaxHeight);
        if (_height[i] == h) return;
        _height[i] = h;
        HeightVersion++;
    }

    /// <summary>Alla hörn på en gång, rad för rad: (Width + 1) × (Height + 1) tal.</summary>
    public void SetHeights(ReadOnlySpan<byte> heights)
    {
        if (heights.Length != _height.Length) throw new ArgumentException("En höjd per hörn i rutnätet");
        heights.CopyTo(_height);
        heights.CopyTo(_natural);
        HeightVersion++;
    }

    /// <summary>
    /// Rutans lutning innan någon grävde: det är den som avgör var det går att bygga. När ett hus jämnas in i en backe
    /// blir slänten intill brantare, och räknades den skulle grannen till ett hus plötsligt vara för brant att bygga på.
    /// </summary>
    public int NaturalSlopeAt(TilePoint p) => Slope(_natural, p);

    /// <summary>
    /// Hörnets höjd innan någon grävde. Reglerna läser bara lutningen; vyn läser höjden för att rita stödmuren och
    /// slänten kring ett hus som har jämnats in i en backe.
    /// </summary>
    public int NaturalHeightAt(int cornerX, int cornerY) => _natural[cornerY * (Width + 1) + cornerX];

    /// <summary>Rutans lutning: skillnaden mellan dess högsta och lägsta hörn.</summary>
    public int SlopeAt(TilePoint p) => Slope(_height, p);

    private int Slope(byte[] heights, TilePoint p)
    {
        int i = p.Y * (Width + 1) + p.X;
        int a = heights[i], b = heights[i + 1], c = heights[i + Width + 1], d = heights[i + Width + 2];
        return IntMath.Max(IntMath.Max(a, b), IntMath.Max(c, d)) - IntMath.Min(IntMath.Min(a, b), IntMath.Min(c, d));
    }

    /// <summary>Höjden mitt på rutan: medelvärdet av de fyra hörnen, avrundat.</summary>
    public int HeightOf(TilePoint p)
    {
        int i = p.Y * (Width + 1) + p.X;
        return (_height[i] + _height[i + 1] + _height[i + Width + 1] + _height[i + Width + 2] + 2) / 4;
    }

    // ---- Granar ----

    /// <summary>Granen på en av skogsrutans fyra platser.</summary>
    public TreeStage TreeAt(TilePoint p, int slot) => (TreeStage)(_trees[Index(p)] >> (slot * 2) & 3);

    public void SetTree(TilePoint p, int slot, TreeStage stage)
    {
        int i = Index(p), shift = slot * 2;
        _trees[i] = (byte)(_trees[i] & ~(3 << shift) | (int)stage << shift);
    }

    /// <summary>Hur många av rutans granar som är i det här steget.</summary>
    public int TreeCount(TilePoint p, TreeStage stage)
    {
        int n = 0;
        for (int slot = 0; slot < TreesPerTile; slot++)
            if (TreeAt(p, slot) == stage) n++;
        return n;
    }

    /// <summary>Granar som står på rutan, i vilket steg som helst utom stubbe.</summary>
    public int StandingTrees(TilePoint p) => TreesPerTile - TreeCount(p, TreeStage.Stump);

    /// <summary>
    /// En skog på kartan börjar med blandade åldrar: de flesta granarna fullvuxna, några unga och
    /// någon planta. Åldern följer av rutans plats, så att samma karta alltid ger samma skog.
    /// </summary>
    private static byte MixedForest(int index)
    {
        int trees = 0;
        for (int slot = 0; slot < TreesPerTile; slot++)
        {
            uint h = (uint)(index * 4 + slot) * 2654435761u;
            h ^= h >> 15;
            var stage = (h % 10) switch { 0 => TreeStage.Seedling, 1 or 2 => TreeStage.Young, _ => TreeStage.Grown };
            trees |= (int)stage << (slot * 2);
        }
        return (byte)trees;
    }

    // ---- Åkrar ----

    /// <summary>Hur långt grödan på en åkerruta har kommit.</summary>
    public CropStage CropAt(TilePoint p) => (CropStage)(_crop[Index(p)] & 7);

    /// <summary>Vad som är sått på rutan: receptets nummer i åkern (0 säd, 1 potatis).</summary>
    public int CropKindAt(TilePoint p) => _crop[Index(p)] >> 3;

    public void SetCrop(TilePoint p, CropStage stage, int kind) => _crop[Index(p)] = (byte)((int)stage | kind << 3);

    /// <summary>Granarna och grödan på rutan som ett tal, så att vyn ser när något har vuxit.</summary>
    public int GrowthLook(TilePoint p) => _trees[Index(p)] | _crop[Index(p)] << 8;

    // ---- Hur en ruta ser ut ----

    /// <summary>Allt om en ruta utom höjden, i ett tal: det den som har sett rutan minns (sim/Sight).</summary>
    public ulong LookAt(int index) =>
        (ulong)_terrain[index] | (ulong)_path[index] << 8 | (ulong)_owner[index] << 16 | (ulong)_taken[index] << 24
        | (ulong)_trees[index] << 32 | (ulong)_crop[index] << 40 | (ulong)_occupant[index] << 48;

    /// <summary>
    /// Ger rutan utseendet från en annan karta (LookAt). För vyns egen karta, som visar det spelaren har sett. Simuleringens
    /// karta ändras aldrig så. Det som växer, fälls eller tas ur en ruta ökar inte Version, och så är det i simuleringens karta också.
    /// </summary>
    public void SetLook(int index, ulong look)
    {
        ulong before = LookAt(index);
        if (before == look) return;
        const ulong growing = 0xffffffUL << 24;
        _taken[index] = (byte)(look >> 24);
        _trees[index] = (byte)(look >> 32);
        _crop[index] = (byte)(look >> 40);
        if ((before | growing) == (look | growing)) return;
        _terrain[index] = (Terrain)(byte)look;
        _path[index] = (PathState)(byte)(look >> 8);
        _owner[index] = (byte)(look >> 16);
        _occupant[index] = (int)(look >> 48);
        NoteWalkable(true);
        NoteStep(index);
    }

    // ---- Det som växer ----

    /// <summary>
    /// Låter granar och grödor växa. Varje ruta har sin egen tur inom perioden, utspridd över kartan, så
    /// att en skog eller en åker aldrig byter steg på en gång. En planta blir fullvuxen efter en till
    /// två trädperioder, och det som är sått är moget efter en till två åkerperioder.
    /// </summary>
    internal void Grow(int tick, int treePeriod, int cropPeriod)
    {
        for (int i = FirstInTurn(tick, treePeriod); i < _terrain.Length; i += treePeriod)
        {
            if (_terrain[i] != Terrain.Forest) continue;
            int trees = _trees[i];
            for (int shift = 0; shift < TreesPerTile * 2; shift += 2)
            {
                int stage = trees >> shift & 3;
                if (stage is (int)TreeStage.Seedling or (int)TreeStage.Young) trees += 1 << shift;
            }
            _trees[i] = (byte)trees;
        }
        for (int i = FirstInTurn(tick, cropPeriod); i < _terrain.Length; i += cropPeriod)
        {
            if (_terrain[i] != Terrain.Field) continue;
            int stage = _crop[i] & 7;
            if (stage is (int)CropStage.Sown or (int)CropStage.Growing) _crop[i]++;
        }
    }

    /// <summary>Den första rutan vars tur det är: i × 7919 + tick ≡ 0 (mod period), med 7919 utbytt mot sin invers.</summary>
    private static int FirstInTurn(int tick, int period)
    {
        long inverse = Inverse(7919 % period, period);
        return (int)((period - tick % period) % period * inverse % period);
    }

    /// <summary>Talet som gånger a ger 1 modulo m (Euklides utökade algoritm). a och m ska sakna gemensam delare.</summary>
    private static long Inverse(long a, long m)
    {
        long r0 = a, r1 = m, s0 = 1, s1 = 0;
        while (r1 != 0)
        {
            long q = r0 / r1;
            (r0, r1) = (r1, r0 - q * r1);
            (s0, s1) = (s1, s0 - q * s1);
        }
        return (s0 % m + m) % m;
    }

    public void SetPath(TilePoint p, PathState state)
    {
        int i = Index(p);
        if (state != PathState.None && !CanLayPath(p))
            throw new InvalidOperationException($"Stig kan inte läggas på {p}");
        if (_path[i] == state) return;
        _path[i] = state;
        NoteStep(i);
    }

    public void SetOwner(TilePoint p, byte owner) => _owner[Index(p)] = owner;

    public void SetOccupant(TilePoint p, int occupant)
    {
        int i = Index(p);
        if (_occupant[i] == occupant) return;
        NoteWalkable(_occupant[i] == 0 || occupant == 0);
        _occupant[i] = occupant;
        NoteStep(i);
    }

    /// <summary>Stigar läggs bara på glänta, och inte där något står.</summary>
    public bool CanLayPath(TilePoint p) =>
        Inside(p) && TerrainRules.IsBuildable(_terrain[Index(p)]) && _occupant[Index(p)] == 0;

    /// <summary>Kan man gå in på rutan? Byggnader stänger rutan, utom som mål (se Pathfinder).</summary>
    public bool IsWalkable(TilePoint p, MoveClass move) => IsWalkable(Index(p), move);

    internal bool IsWalkable(int index, MoveClass move) =>
        _occupant[index] == 0 && TerrainRules.IsPassable(_terrain[index], move);

    /// <summary>Står huset (id + 1) på rutan, och vore den annars öppen?</summary>
    internal bool IsOccupiedBy(int index, int occupant, MoveClass move) =>
        _occupant[index] == occupant && TerrainRules.IsPassable(_terrain[index], move);

    /// <summary>
    /// Per sätt att ta sig fram: vad det kostar att gå in på varje ruta (StepCost), eller noll där det inte går. Det är det
    /// enda Pathfinder behöver veta om en ruta, och den frågar om hundratals per sökväg. Följer av de andra lagren.
    /// </summary>
    private readonly byte[][] _steps;

    internal byte[] Steps(MoveClass move) => _steps[(int)move];

    private void NoteStep(int i)
    {
        for (int m = 0; m < _steps.Length; m++) _steps[m][i] = IsWalkable(i, (MoveClass)m) ? (byte)StepCost(i, (MoveClass)m) : (byte)0;
        Version++;
    }

    // ---- Vad som hänger ihop ----

    /// <summary>
    /// Per sätt att ta sig fram: vilket område varje ruta hör till, eller noll där det inte går att gå. Från en ruta når man
    /// precis de rutor som har samma nummer. Räknas ut när någon frågar och något har stängts eller öppnats sedan sist,
    /// så det hör inte till tillståndet.
    /// </summary>
    private readonly int[]?[] _regions = new int[]?[2];
    private readonly Queue<int> _toVisit = new();

    private void NoteWalkable(bool changed)
    {
        if (changed) _regions[0] = _regions[1] = null;
    }

    internal int RegionAt(int index, MoveClass move) => (_regions[(int)move] ??= FindRegions(move))[index];

    /// <summary>Sneda steg kräver att båda hörnen är öppna, så det räcker att följa de fyra raka.</summary>
    private int[] FindRegions(MoveClass move)
    {
        var region = new int[_terrain.Length];
        int count = 0;
        for (int first = 0; first < region.Length; first++)
        {
            if (region[first] != 0 || !IsWalkable(first, move)) continue;
            region[first] = ++count;
            _toVisit.Enqueue(first);
            while (_toVisit.TryDequeue(out int i))
            {
                int x = i % Width;
                if (x > 0) Visit(i - 1);
                if (x < Width - 1) Visit(i + 1);
                if (i >= Width) Visit(i - Width);
                if (i < region.Length - Width) Visit(i + Width);
            }
        }
        return region;

        void Visit(int i)
        {
            if (region[i] != 0 || !IsWalkable(i, move)) return;
            region[i] = count;
            _toVisit.Enqueue(i);
        }
    }

    /// <summary>Kostnaden för att gå in på rutan, rakt. Upptrampad stig går före terrängen.</summary>
    public int StepCost(TilePoint p, MoveClass move) => StepCost(Index(p), move);

    internal int StepCost(int index, MoveClass move) => _path[index] switch
    {
        PathState.Trodden => TerrainRules.PathStepCost,
        PathState.Gravel => TerrainRules.GravelStepCost,
        _ => TerrainRules.StepCost(_terrain[index], move),
    };

    /// <summary>Går det fort här: en upptrampad stig eller en grusväg?</summary>
    public bool IsTrodden(TilePoint p) => _path[Index(p)] is PathState.Trodden or PathState.Gravel;

    /// <summary>En väg att hålla sig på: upptrampad stig, grusväg eller landsväg.</summary>
    public bool IsWay(TilePoint p) => IsWay(Index(p));

    internal bool IsWay(int index) => _path[index] is PathState.Trodden or PathState.Gravel || _terrain[index] == Terrain.Road;

    internal bool IsPlannedPath(int index) => _path[index] == PathState.Planned;

    public void AddToHash(ref StateHasher h)
    {
        h.Add(Width);
        h.Add(Height);
        for (int i = 0; i < _terrain.Length; i++)
        {
            h.Add((uint)_terrain[i] | (uint)_path[i] << 8 | (uint)_owner[i] << 16);
            h.Add(_occupant[i]);
            h.Add((uint)_taken[i] | (uint)_trees[i] << 8 | (uint)_crop[i] << 16);
        }
        // Fyra hörn i taget. Platt mark, som i kartorna före höjderna, ger en rad nollor.
        for (int i = 0; i < _height.Length; i += 4)
        {
            uint four = 0;
            for (int k = 0; k < 4 && i + k < _height.Length; k++) four |= (uint)_height[i + k] << (8 * k);
            h.Add(four);
        }
        // Marken som den låg från början ändras aldrig, men den avgör var det går att bygga.
        for (int i = 0; i < _natural.Length; i += 4)
        {
            uint four = 0;
            for (int k = 0; k < 4 && i + k < _natural.Length; k++) four |= (uint)_natural[i + k] << (8 * k);
            h.Add(four);
        }
    }
}
