using System;
using System.Collections.Generic;
using Godot;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.View;

/// <summary>
/// Var soldaterna ritas inom och strax intill sin ruta. Reglerna avgör vem som står på vilken ruta, vem hen slåss med och
/// åt vilket håll hen är vänd. En ruta är stor för en man, så här dras de ihop utan att någon byter plats:
///
/// - En grupp ritas i sina rader och kolumner (Group.SlotTile), men tätare än en ruta per man, med ledaren
///   ett steg framför.
/// - En strid krymps mot sin mitt. Alla rutor krymps lika mycket, så att den som står framför, bakom eller vid
///   flanken i reglerna gör det också i bild.
/// - Två som slåss med varandra ställer sig så nära att vapnet når. Flera mot en ställer sig runt hen, var och en på
///   den sida hen har i reglerna.
/// - Den som är tung (Rosa, suggorna och allt på hjul) står kvar där den har ställt sig, och de andra ställer sig efter den.
/// - Sist knuffas de som ändå skulle stå i varandra isär.
/// </summary>
public sealed class BattleOrder
{
    private const float T = WorldView.Tile;

    /// <summary>Så tätt ritas en strid, som del av rutorna.</summary>
    private const float Press = 0.62f;

    /// <summary>Så långt från sin ruta får någon ritas.</summary>
    private const float Reach = T * 1.6f;

    /// <summary>Så nära måste två vara, i rutor, för att höra till samma strid.</summary>
    private const int Together = 2;

    private sealed class Fighter
    {
        public Person Person = null!;
        public Person? Foe;
        public Vector2 Home, At, Middle;
        public float Size;
        public bool Placed, Still;

        /// <summary>Tung och framme: står där den står. Kan den flytta fötterna medan den slåss, som en soldat med räfsa?</summary>
        public bool Fixed, Nimble;
        public int Clash = -1;
    }

    private readonly GameData _data;
    private readonly Dictionary<int, Fighter> _byId = new();
    private readonly List<Fighter> _fighters = new();
    private readonly Dictionary<int, Vector2> _middles = new(), _middlesBefore = new();
    private readonly Dictionary<TilePoint, List<int>> _mates = new();

    public BattleOrder(GameData data) => _data = data;

    /// <summary>Var soldaten ska stå i striden (fötterna i världen), eller null för den som inte är med i någon.</summary>
    public Vector2? InClash(int person) => _byId.TryGetValue(person, out var f) && f.Still ? f.At : null;

    /// <summary>Hur mycket den som går i en strid ritas vid sidan av sin plats i reglerna.</summary>
    public Vector2? Pull(int person, Vector2 sim) => _byId.TryGetValue(person, out var f) ? Pressed(sim, f.Middle) - sim : null;

    /// <summary>Så stor plats figuren tar åt sidan, från mitten räknat. Två som slåss står så här långt isär tillsammans.</summary>
    private static float SizeOf(UnitDef u) => u.Id switch
    {
        "honschocktruppen" => 14,
        "gasskvadronen" => 18,
        "flaskkavalleriet" => 36,
        "traktorn" => 34,
        "vedkatapulten" => 46,
        "rosa" => 34,
        "angpiskan" => 40,
        "hoskrindan" => 70,
        "cykelkaren" => 32,
        _ => OnFoot,
    };

    private const float OnFoot = 23;

    /// <summary>Hur tätt en grupp ritas, som del av en ruta per plats.</summary>
    private static float Tightness(UnitDef u) => u.Id switch
    {
        "honschocktruppen" => 0.36f,
        "gasskvadronen" => 0.44f,
        "flaskkavalleriet" => 0.8f,
        "cykelkaren" => 0.7f,
        _ => 0.56f,
    };

    /// <summary>Så långt från platsen den borde ha får den som är tung stå och ändå stå kvar.</summary>
    private const float Stays = 80;

    /// <summary>Är marken fri mellan två punkter, så att den som backar inte kör på någon?</summary>
    public bool IsFree(int person, Vector2 from, Vector2 to)
    {
        foreach (var f in _fighters)
            if (f.Person.Id != person && Geometry2D.GetClosestPointToSegment(f.At, from, to).DistanceTo(f.At) < f.Size + 6 && f.At.DistanceTo(to) < f.At.DistanceTo(from)) return false;
        return true;
    }

    /// <summary>Var cyklarna står medan cyklisterna slåss. Ingen ställer sig i en cykel.</summary>
    private readonly List<Vector2> _bikes = new();

    /// <summary>Så långt från mitten av en cykel står man, i sidled och på djupet.</summary>
    private static readonly Vector2 Bike = new(46, 27);

    public void Update(GameState state, Func<int, Person?> person, Func<int, PersonView?> view, IEnumerable<Vector2> bikes)
    {
        _bikes.Clear();
        _bikes.AddRange(bikes);
        _byId.Clear();
        _fighters.Clear();
        _middlesBefore.Clear();
        foreach (var (id, m) in _middles) _middlesBefore[id] = m;
        _middles.Clear();
        foreach (var list in _mates.Values) list.Clear();
        foreach (var p in state.People)
        {
            if (p.Role != PersonRole.Soldier || p.Inside || p.Job != PersonJob.Soldiering) continue;
            bool still = p.StepProgress >= p.StepTotal;
            if (p.Foe >= 0 && person(p.Foe) is { Role: PersonRole.Soldier, Job: PersonJob.Soldiering } foe && Distance(p.Tile, foe.Tile) <= 3 && !_data.Units[p.Unit].IsRanged
                || p.CombatTicks > 0 && NearFoe(p))
            {
                var u = _data.Units[p.Unit];
                bool afoot = view(p.Id)?.Afoot == true;
                var f = new Fighter { Person = p, Home = WorldView.TileCenter(p.Tile), Size = afoot ? OnFoot : SizeOf(u), Still = still, Nimble = afoot || u is { Recruits: > 0, Vehicle: false, GroupMax: not 1 } or { Gang: true } };
                if (still && view(p.Id)?.Planted is { } at) (f.At, f.Fixed) = (at, true);
                _fighters.Add(f);
                _byId[p.Id] = f;
                continue;
            }
            if (!still) continue;
            if (!_mates.TryGetValue(p.Tile, out var mates)) _mates[p.Tile] = mates = new List<int>();
            mates.Add(p.Id);
        }
        foreach (var f in _fighters)
            if (f.Person.Foe >= 0 && _byId.TryGetValue(f.Person.Foe, out _)) f.Foe = _byId[f.Person.Foe].Person;
        if (_fighters.Count > 0) Clashes(state);

        // Skytten som får någon inpå sig hör till striden, men inte den som står bakom och skjuter.
        bool NearFoe(Person p)
        {
            foreach (var q in state.People)
                if (state.AreEnemies(q.Owner, p.Owner) && q.Role == PersonRole.Soldier && q.Job == PersonJob.Soldiering && Distance(p.Tile, q.Tile) <= 1) return true;
            return false;
        }
    }

    private static int Distance(TilePoint a, TilePoint b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));

    // ---- I formation ----

    /// <summary>Förskjutningen från rutans mitt för en soldat som inte är med i en strid. Den som är framme (stands) får sin egen fläck av Places.</summary>
    public Vector2 Offset(GameState state, Person p, Group? group, bool stands)
    {
        if (!stands && _mates.TryGetValue(p.Tile, out var mates) && mates.Count > 1 && mates.IndexOf(p.Id) is >= 0 and var place) return Crowd(place, mates.Count);
        if (group is null || group.Members.Count < 2) return Vector2.Zero;
        int slot = group.Members.IndexOf(p.Id);
        if (slot < 0) return Vector2.Zero;
        int cols = Math.Max(1, Math.Min(group.Columns, group.Members.Count));
        int row = slot / cols, side = slot % cols - (cols - 1) / 2;
        var (fx, fy) = Group.Directions[group.Facing];
        var forward = new Vector2(fx, fy) * T;
        var right = new Vector2(-fy, fx) * T;
        if (group.Mirrored) right = -right;
        float middle = (cols - 1) / 2f - (cols - 1) / 2;
        // Snett är det längre mellan rutorna, så där får de gå ihop mer för att stå lika tätt.
        float loose = 1 - Tightness(_data.Units[group.Unit]) * (fx != 0 && fy != 0 ? 0.72f : 1);
        var offset = (-right * (side - middle) + forward * row) * loose;
        if (offset.Length() > T * 1.6f) offset = offset.Normalized() * T * 1.6f;
        if (slot == 0) offset += forward.Normalized() * 26;
        // Ingen ritas inne i ett hus eller ute i sjön.
        return IsOpen(state, WorldView.TileCenter(p.Tile) + offset) ? offset : Vector2.Zero;
    }

    private static bool IsOpen(GameState state, Vector2 at)
    {
        var tile = WorldView.TileAt(at);
        return state.Map.Inside(tile) && state.Map.IsWalkable(tile, MoveClass.Foot);
    }

    /// <summary>Flera på samma ruta: tre i bredd, raderna lite förskjutna.</summary>
    private static Vector2 Crowd(int place, int count)
    {
        int row = place / 3, inRow = Math.Min(3, count - row * 3), rows = (count + 2) / 3;
        return new Vector2((place % 3 - (inRow - 1) / 2f) * 36 + row % 2 * 12, (row - (rows - 1) / 2f) * 24 + place % 3 * 5);
    }

    // ---- I strid ----

    private static Vector2 Pressed(Vector2 at, Vector2 middle)
    {
        var pull = (middle - at) * (1 - Press);
        return at + (pull.Length() > Reach ? pull.Normalized() * Reach : pull);
    }

    private void Clashes(GameState state)
    {
        var clash = new List<Fighter>();
        var queue = new Queue<Fighter>();
        for (int i = 0; i < _fighters.Count; i++)
        {
            if (_fighters[i].Clash >= 0) continue;
            clash.Clear();
            _fighters[i].Clash = i;
            queue.Enqueue(_fighters[i]);
            while (queue.Count > 0)
            {
                var f = queue.Dequeue();
                clash.Add(f);
                foreach (var g in _fighters)
                {
                    if (g.Clash >= 0 || Distance(f.Person.Tile, g.Person.Tile) > Together) continue;
                    g.Clash = i;
                    queue.Enqueue(g);
                }
            }
            Arrange(state, clash);
        }
    }

    private void Arrange(GameState state, List<Fighter> all)
    {
        // Mitten är där de slåss, och den glider sakta när folk kommer till och faller ifrån, så att ingen rycker till.
        Vector2 sum = Vector2.Zero, before = Vector2.Zero;
        int close = 0, known = 0;
        foreach (var f in all)
        {
            if (f.Foe is { } foe && Distance(f.Person.Tile, foe.Tile) <= 1)
            {
                sum += f.Home;
                close++;
            }
            if (!_middlesBefore.TryGetValue(f.Person.Id, out var m)) continue;
            before += m;
            known++;
        }
        if (close == 0)
        {
            foreach (var f in all) sum += f.Home;
            close = all.Count;
        }
        var middle = sum / close;
        if (known > 0) middle = (before / known).MoveToward(middle, 5);
        foreach (var f in all)
        {
            _middles[f.Person.Id] = f.Middle = middle;
            var place = Pressed(f.Home, middle);
            f.Fixed &= f.At.DistanceTo(place) < Stays;
            if (!f.Fixed) f.At = place;
        }

        // Par om par: mitt emellan sina platser, precis så långt isär att vapnen når.
        foreach (var f in all)
        {
            if (f.Placed || !f.Still || f.Foe is null || !_byId.TryGetValue(f.Foe.Id, out var g) || g.Placed || !g.Still || g.Foe != f.Person || Distance(f.Person.Tile, g.Person.Tile) > 1) continue;
            var half = Stance(f, g) / 2;
            if (f.Fixed || g.Fixed)
            {
                if (!g.Fixed) g.At = f.At + half * 2;
                else if (!f.Fixed) f.At = g.At - half * 2;
                f.Placed = g.Placed = true;
                continue;
            }
            // Inget par står exakt i linje med nästa, och två soldater rör sig fram och tillbaka medan de slåss. Djur och hjul står.
            var r = new TileRandom(Math.Min(f.Person.Id, g.Person.Id), Math.Max(f.Person.Id, g.Person.Id), 76);
            float beat = state.TickCount * r.Range(0.05f, 0.09f) + r.Next() * Mathf.Tau;
            var between = (f.At + g.At) / 2 + new Vector2(r.Range(-10, 10), r.Range(-7, 7)) + (f.Nimble && g.Nimble ? half.Normalized() * Mathf.Sin(beat) * 7 : Vector2.Zero);
            (f.At, g.At, f.Placed, g.Placed) = (between - half, between + half, true, true);
        }
        // De andra ställer sig runt den de slår på, var och en från sitt håll.
        for (int round = 0; round < 3; round++)
            foreach (var f in all)
            {
                if (f.Placed || f.Fixed || !f.Still || f.Foe is null || !_byId.TryGetValue(f.Foe.Id, out var g) || Distance(f.Person.Tile, g.Person.Tile) > 1) continue;
                if (!g.Placed && !g.Fixed && round < 2) continue;
                var wanted = g.At - Stance(f, g);
                f.At = f.At.MoveToward(wanted, T * 0.45f);
                f.Placed = true;
            }

        // Ingen står i någon annan. Figurerna är högre än de är breda, så uppåt och nedåt räcker det med mindre.
        for (int round = 0; round < 5; round++)
        for (int i = 0; i < all.Count; i++)
        for (int j = i + 1; j < all.Count; j++)
        {
            Fighter a = all[i], b = all[j];
            if (!a.Still || !b.Still) continue;
            var d = b.At - a.At;
            float wide = (a.Size + b.Size) * 0.86f, deep = 26 + (a.Size + b.Size) * 0.36f;
            float near = new Vector2(d.X / wide, d.Y / deep).Length();
            if (near >= 1) continue;
            // Samma punkt: isär i sidled, den med lägst nummer åt vänster.
            var push = near < 0.05f ? new Vector2(wide / 2, 0) : new Vector2(d.X, d.Y) / near * (1 - near) / 2;
            if (a.Fixed && b.Fixed) continue;
            if (!a.Fixed) a.At -= b.Fixed ? push * 2 : push;
            if (!b.Fixed) b.At += a.Fixed ? push * 2 : push;
        }
        foreach (var f in all)
        foreach (var bike in _bikes)
        {
            if (!f.Still || f.Fixed) continue;
            var d = f.At - bike;
            float near = (d / Bike).Length();
            if (near < 1) f.At = near < 0.05f ? bike + new Vector2(0, Bike.Y) : bike + d / near;
        }

        foreach (var f in all)
        {
            if (IsOpen(state, f.At)) continue;
            f.At = f.At.Lerp(f.Home, 0.5f);
            if (!IsOpen(state, f.At)) f.At = f.Home;
        }
    }

    /// <summary>Från den ena till den andra när de slåss, efter hur rutorna ligger. Snett ritas från sidan, nästan i jämnhöjd.</summary>
    private static Vector2 Stance(Fighter from, Fighter to)
    {
        int dx = Math.Sign(to.Person.Tile.X - from.Person.Tile.X), dy = Math.Sign(to.Person.Tile.Y - from.Person.Tile.Y);
        float apart = from.Size + to.Size;
        if (dx == 0 && dy == 0) return new Vector2(from.Person.Id < to.Person.Id ? apart : -apart, 0);
        if (dy == 0) return new Vector2(dx * apart, 0);
        // Rakt ovanför varandra står de lite förskjutna, så att den nedres huvud inte döljer den övres vapen.
        if (dx == 0) return new Vector2(dy * 13, dy * (28 + apart * 0.72f));
        return new Vector2(dx * apart * 0.86f, dy * (16 + apart * 0.5f));
    }
}
