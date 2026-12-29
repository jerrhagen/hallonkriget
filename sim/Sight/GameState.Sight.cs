using System;
using System.Collections.Generic;
using System.Numerics;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;
using Hallonkriget.Sim.Scouts;
using Hallonkriget.Sim.Sight;

namespace Hallonkriget.Sim;

/// <summary>
/// Vad var och en ser, i en match där valet Sikt är Bara det man ser (SightRule.Seen, sim/Sight/README.md). Med Allt syns finns
/// inga ögon: då räknas ingenting, och varje fråga här svarar ja.
///
/// Den som spelar ser det som de egna och lagkamraternas folk, hus, Sixten och Major ser. Det avgör vad vyn visar och vilka en
/// order kan gälla. Datorn frågar aldrig: den ser allt.
/// </summary>
public sealed partial class GameState
{
    /// <summary>Så ofta tittar varje lag efter, i tick. De turas om, så att arbetet sprids ut.</summary>
    private const int SightEvery = 5;

    /// <summary>Vad spelarna ser i den här matchen.</summary>
    public SightRule Sight { get; private init; }

    /// <summary>Är hustypen en utkik i den här matchen, alltså en som ser längre än de andra husen när den är bemannad (SightOf)?</summary>
    public bool IsLookout(BuildingDef house) => Sight == SightRule.Seen && Data.Sight!.Of(house) > Data.Sight.Houses;

    /// <summary>
    /// Så många rutor ser det färdiga huset just nu, noll där allt syns. En utkik ser långt bara medan dess arbetare är på plats: den som är
    /// på väg dit, äter eller vilar ser inget därifrån, och då ser huset som alla andra. En utkik utan yrke är alltid bemannad.
    /// </summary>
    public int SightOf(Building b) =>
        Sight != SightRule.Seen ? 0 : IsLookout(b.Def) && b.Def.Worker is not null && !b.HasWorker ? Data.Sight!.Houses : Data.Sight!.Of(b.Def);

    /// <summary>Ögonen per spelare, eller null där allt syns. Lagkamrater har samma.</summary>
    private Eyes[]? _eyes;

    /// <summary>Rutorna som laget ser, medan de räknas ut. Nollställs före varje användning.</summary>
    [Replay.NotSaved] private ulong[]? _lit;

    // ---- Frågorna ----

    /// <summary>
    /// Ser spelaren allt? Så är det med valet Allt syns, för den som inte spelar (-1), när matchen är avgjord och när hela laget
    /// är ute.
    /// </summary>
    public bool SeesEverything(int player)
    {
        if (_eyes is null || (uint)player >= (uint)_eyes.Length || Winner >= 0) return true;
        foreach (var p in _players)
            if (!p.Defeated && !AreEnemies(p.Id, player)) return false;
        return true;
    }

    /// <summary>Ser någon av de egna rutan just nu?</summary>
    public bool Sees(int player, TilePoint p) => SeesEverything(player) || (Map.Inside(p) && _eyes![player].IsLit(p.X, p.Y));

    /// <summary>Ser spelaren personen, eller såg den för en liten stund sedan?</summary>
    public bool Sees(int player, Person p) => SeesEverything(player) || !AreEnemies(player, p.Owner) || IsInView(p.SeenUntil, player);

    /// <summary>Samma sak om Sixten eller Major.</summary>
    public bool Sees(int player, Scout s) => SeesEverything(player) || !AreEnemies(player, s.Owner) || IsInView(s.SeenUntil, player);

    /// <summary>Ser spelaren någon i gruppen?</summary>
    public bool Sees(int player, Group g)
    {
        if (SeesEverything(player) || !AreEnemies(player, g.Owner)) return true;
        foreach (int m in g.Members)
            if (FindPerson(m) is { } p && IsInView(p.SeenUntil, player)) return true;
        return false;
    }

    /// <summary>Ser spelaren huset just nu, eller åtminstone ett hörn av det?</summary>
    public bool Sees(int player, Building b) => SeesEverything(player) || !AreEnemies(player, b.Owner) || IsLit(_eyes![player], b);

    /// <summary>Vet spelaren att huset finns? Det gör den som ser det, och den som har sett det någon gång.</summary>
    public bool Knows(int player, Building b) => Sees(player, b) || MemoryOf(player, b).IsKnown;

    /// <summary>Huset som spelaren känner det: som det är för den som ser det nu, och annars som det såg ut sist.</summary>
    public HouseMemory MemoryOf(int player, Building b) =>
        Sees(player, b) ? HouseMemory.Of(b, TickCount) : b.Id < _eyes![player].Houses.Count ? _eyes[player].Houses[b.Id] : HouseMemory.Unknown;

    /// <summary>
    /// Rutan som spelaren känner den, för GameMap.SetLook: som den är om någon ser den eller om marken är gårdens egen, och
    /// annars som den såg ut sist.
    /// </summary>
    public ulong GroundAsSeen(int player, TilePoint p)
    {
        if (!Map.Inside(p)) return 0;
        int i = Map.Index(p);
        return SeesEverything(player) || IsUpToDate(player, p) ? Map.LookAt(i) : _eyes![player].Ground[i];
    }

    /// <summary>Hela kartan som spelaren känner den: shown får varje ruta (GroundAsSeen), och lit vilka rutor någon ser just nu, rad för rad.</summary>
    public void CopyGroundAsSeen(int player, GameMap shown, bool[] lit)
    {
        bool all = SeesEverything(player);
        for (int y = 0, i = 0; y < MapHeight; y++)
        for (int x = 0; x < MapWidth; x++, i++)
        {
            lit[i] = all || _eyes![player].IsLit(x, y);
            shown.SetLook(i, lit[i] || IsUpToDate(player, new TilePoint(x, y)) ? Map.LookAt(i) : _eyes![player].Ground[i]);
        }
    }

    /// <summary>Vet spelaren hur rutan är just nu? Det gör den som ser den, och marken som är gårdens egen vet man alltid allt om.</summary>
    private bool IsUpToDate(int player, TilePoint p) =>
        _eyes![player].IsLit(p.X, p.Y) || (Map.OwnerAt(p) is not GameMap.NoOwner and var owner && !AreEnemies(player, owner));

    private bool IsInView(int[]? until, int player) => until is not null && until[_eyes![player].Side] > TickCount;

    private static bool IsLit(Eyes eyes, Building b)
    {
        for (int y = b.Origin.Y; y < b.Origin.Y + b.Def.Height; y++)
        for (int x = b.Origin.X; x < b.Origin.X + b.Def.Width; x++)
            if (eyes.IsLit(x, y)) return true;
        return false;
    }

    // ---- Order ----

    /// <summary>Gäller siktens regler för den här spelarens order? Datorn ser allt.</summary>
    private bool OrdersBySight(int player) => _eyes is not null && !_players[player].IsComputer;

    /// <summary>En order mot en grupp kräver att man ser den.</summary>
    private bool CanAimAtGroup(byte player, int group) => !OrdersBySight(player) || ((uint)group < (uint)_groups.Count && Sees(player, _groups[group]));

    /// <summary>En order mot ett hus kräver att man vet att det finns.</summary>
    private bool CanAimAtHouse(byte player, int building) => !OrdersBySight(player) || ((uint)building < (uint)_buildings.Count && Knows(player, _buildings[building]));

    /// <summary>Syns inte längre de som gruppen följer efter? Då går den dit de sågs sist.</summary>
    private bool HasLostSight(Group g) => OrdersBySight(g.Owner) && !Sees(g.Owner, _groups[g.Target]);

    /// <summary>
    /// Huset är borta eller taget av någon annan, men ingen av de egna har sett det än. Gruppen går dit ändå, och där framme
    /// syns det.
    /// </summary>
    private bool IsYetToFindOut(Group g, Building b) => OrdersBySight(g.Owner) && !Sees(g.Owner, b) && MemoryOf(g.Owner, b) is { Stage: not BuildingStage.Ruined, TakenBy: GameMap.NoOwner };

    // ---- Uträkningen ----

    /// <summary>När allt står på plats och matchen börjar: kartan och husen är kända, och var och en ser sitt.</summary>
    private void SetUpSight()
    {
        if (Sight == SightRule.All) return;
        if (Data.Sight is null) throw new ArgumentException("Speldatan säger inte hur långt man ser");
        _eyes = new Eyes[_players.Count];
        for (int i = 0; i < _eyes.Length; i++)
        {
            for (int k = 0; k < i && _eyes[i] is null; k++)
                if (!AreEnemies(i, k)) _eyes[i] = _eyes[k];
            if (_eyes[i] is not null) continue;
            var eyes = _eyes[i] = new Eyes((byte)i, MapWidth, MapHeight);
            for (int t = 0; t < eyes.Ground.Length; t++) eyes.Ground[t] = Map.LookAt(t);
            foreach (var b in _buildings) eyes.Houses.Add(HouseMemory.Of(b, 0));
        }
        for (int i = 0; i < _eyes.Length; i++)
            if (_eyes[i].Side == i) LookAround(_eyes[i], Data.Sight);
    }

    private void UpdateSight()
    {
        if (_eyes is null || Winner >= 0) return;
        for (int i = 0; i < _eyes.Length; i++)
            if (_eyes[i].Side == i && (TickCount + i) % SightEvery == 0 && !SeesEverything(i)) LookAround(_eyes[i], Data.Sight!);
    }

    private void LookAround(Eyes eyes, SightRules rules)
    {
        var lit = _lit ??= new ulong[eyes.Lit.Length];
        Array.Clear(lit);
        foreach (var p in _people)
            if (!p.Inside && !AreEnemies(p.Owner, eyes.Side)) Light(lit, eyes, p.Tile, 1, 1, rules.People);
        foreach (var b in _buildings)
            if (b.Stage == BuildingStage.Done && !b.IsTaken && !b.Def.IsWall && !AreEnemies(b.Owner, eyes.Side)) Light(lit, eyes, b.Origin, b.Def.Width, b.Def.Height, SightOf(b));
        foreach (var s in _scouts)
            if (s is not null && s.State != ScoutState.Hiding && !AreEnemies(s.Owner, eyes.Side)) Light(lit, eyes, s.Tile, 1, 1, rules.Scouts);

        foreach (var place in _places)
            if (place.Flag != GameMap.NoOwner && !AreEnemies(place.Flag, eyes.Side)) Light(lit, eyes, place.Tile, 1, 1, place.Def.Sight);

        // Det som just gick ur sikte minns man som det är nu.
        for (int w = 0; w < lit.Length; w++)
        {
            for (ulong gone = eyes.Lit[w] & ~lit[w]; gone != 0; gone &= gone - 1)
            {
                int tile = w / eyes.WordsPerRow * MapWidth + w % eyes.WordsPerRow * 64 + BitOperations.TrailingZeroCount(gone);
                eyes.Ground[tile] = Map.LookAt(tile);
            }
            eyes.Lit[w] = lit[w];
        }
        foreach (var b in _buildings)
        {
            if (b.Id == eyes.Houses.Count) eyes.Houses.Add(HouseMemory.Unknown);
            if (AreEnemies(b.Owner, eyes.Side) && IsLit(eyes, b)) eyes.Houses[b.Id] = HouseMemory.Of(b, TickCount);
        }

        int until = TickCount + rules.LingerTicks;
        foreach (var p in _people)
        {
            // Den som slåss med någon av de egna syns alltid, också den som skjuter på långt håll.
            if (!AreEnemies(p.Owner, eyes.Side))
            {
                if (p.Foe >= 0 && FindPerson(p.Foe) is { } foe && AreEnemies(foe.Owner, eyes.Side)) See(foe);
            }
            else if (!p.Inside && (eyes.IsLit(p.Tile.X, p.Tile.Y) || Fights(p, eyes.Side))) See(p);
        }
        foreach (var s in _scouts)
            if (s is not null && AreEnemies(s.Owner, eyes.Side) && s.State != ScoutState.Hiding && eyes.IsLit(s.Tile.X, s.Tile.Y))
                (s.SeenUntil ??= new int[_players.Count])[eyes.Side] = until;

        void See(Person p) => (p.SeenUntil ??= new int[_players.Count])[eyes.Side] = until;
    }

    /// <summary>Slår eller skjuter fienden på någon eller något av lagets?</summary>
    private bool Fights(Person p, int side) =>
        (p.Foe >= 0 && FindPerson(p.Foe) is { } foe && !AreEnemies(foe.Owner, side)) || (p.FoeBuilding >= 0 && !AreEnemies(_buildings[p.FoeBuilding].Owner, side));

    /// <summary>
    /// Tänder rutorna som syns från en rektangel, till exempel ett hus. Runt den är det rundat: man ser lika långt åt alla håll.
    /// </summary>
    private void Light(ulong[] lit, Eyes eyes, TilePoint at, int width, int height, int radius)
    {
        int[] reach = Reach(radius);
        int top = IntMath.Max(0, at.Y - radius), bottom = IntMath.Min(MapHeight - 1, at.Y + height - 1 + radius);
        for (int y = top; y <= bottom; y++)
        {
            int away = y < at.Y ? at.Y - y : IntMath.Max(0, y - (at.Y + height - 1));
            int first = IntMath.Max(0, at.X - reach[away]), last = IntMath.Min(MapWidth - 1, at.X + width - 1 + reach[away]);
            if (first > last) continue;
            int row = y * eyes.WordsPerRow, from = first >> 6, to = last >> 6;
            ulong left = ulong.MaxValue << (first & 63), right = ulong.MaxValue >> (63 - (last & 63));
            if (from == to) lit[row + from] |= left & right;
            else
            {
                lit[row + from] |= left;
                for (int w = from + 1; w < to; w++) lit[row + w] = ulong.MaxValue;
                lit[row + to] |= right;
            }
        }
    }

    /// <summary>Hur långt åt sidan man ser på varje rad, så många rader bort. Räknas ut en gång per radie.</summary>
    private static int[] Reach(int radius) => Reaches[radius] ??= RoundReach(radius);

    private static readonly int[]?[] Reaches = new int[]?[SightRules.Farthest + 1];

    private static int[] RoundReach(int radius)
    {
        var reach = new int[radius + 1];
        // Radien och en halv ruta till, så att cirkeln inte får en ensam ruta längst ut åt varje håll.
        for (int away = 0; away <= radius; away++)
            while ((reach[away] + 1) * (reach[away] + 1) + away * away <= radius * radius + radius) reach[away]++;
        return reach;
    }

    private void AddSightToHash(ref StateHasher h)
    {
        if (_eyes is null) return;
        Data.Sight!.AddToHash(ref h);
        for (int i = 0; i < _eyes.Length; i++)
        {
            h.Add(_eyes[i].Side);
            if (_eyes[i].Side == i) _eyes[i].AddToHash(ref h);
        }
        foreach (var p in _people)
            if (p.SeenUntil is not null) h.AddSparse(p.SeenUntil);
        foreach (var s in _scouts)
            if (s?.SeenUntil is not null) h.AddSparse(s.SeenUntil);
    }
}
