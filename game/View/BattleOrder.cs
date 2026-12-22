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
/// Var soldaterna ritas inom och strax intill sin ruta. Simuleringen håller reda på rutor, och flera
/// soldater kan stå på samma. Här blir det uppställning av det, bara utifrån tillståndet:
///
/// - En grupp ritas i sina rader och kolumner (Group.SlotTile), men tätare än en ruta per man, med ledaren
///   ett steg framför.
/// - Soldater som slår på varandra ställs i två led mot varandra. Leden följer rutorna de står på: fronten
///   går mitt emellan de två sidornas rutor, och männen står i den ordning de har i sidled.
/// </summary>
public sealed class BattleOrder
{
    private const float T = WorldView.Tile;

    /// <summary>Så långt från sin ruta får någon ritas.</summary>
    private const float Reach = T * 1.6f;

    /// <summary>En plats i ett led: fötterna i världen, och åt vilket håll fienden är.</summary>
    public readonly record struct Place(Vector2 At, Vector2 Face);

    /// <summary>Hur ledet stod förra ticket, så att det inte vänder sig fram och tillbaka.</summary>
    private readonly record struct Stand(bool Vertical, int Direction, float Side);

    private sealed record Fighter(Person Person, Person Foe, Body Body);

    /// <summary>Hur mycket plats en figur tar: i sidled och på djupet i ett led som står åt sidan (Wide, Deep) och i ett som står uppåt eller nedåt.</summary>
    private readonly record struct Body(float Wide, float Deep, float WideUp, float DeepUp);

    private readonly GameData _data;
    private readonly Dictionary<int, Place> _places = new();
    private readonly Dictionary<int, Stand> _before = new(), _stands = new();
    private readonly Dictionary<TilePoint, List<int>> _mates = new();
    private readonly List<Fighter> _fighters = new();

    public BattleOrder(GameData data) => _data = data;

    public Place? InLine(int person) => _places.TryGetValue(person, out var p) ? p : null;

    private Body BodyOf(Person p) => _data.Units[p.Unit].Id switch
    {
        "honschocktruppen" => new Body(22, 14, 28, 10),
        "gasskvadronen" => new Body(26, 20, 36, 12),
        "flaskkavalleriet" => new Body(46, 42, 74, 20),
        "traktorn" => new Body(60, 54, 96, 26),
        "vedkatapulten" => new Body(56, 44, 100, 24),
        _ => new Body(34, 25, 46, 17),
    };

    /// <summary>Hur tätt en grupp ritas, som del av en ruta per plats.</summary>
    private static float Tightness(UnitDef u) => u.Id switch
    {
        "honschocktruppen" => 0.36f,
        "gasskvadronen" => 0.44f,
        "flaskkavalleriet" => 0.8f,
        _ => 0.56f,
    };

    /// <summary>drawn är var personen ritades senast (fötterna), eller null för en ny.</summary>
    public void Update(GameState state, Func<int, Person?> person, Func<int, Vector2?> drawn)
    {
        _places.Clear();
        _stands.Clear();
        _fighters.Clear();
        foreach (var list in _mates.Values) list.Clear();
        foreach (var p in state.People)
        {
            if (p.Role != PersonRole.Soldier || p.Inside || p.Job != PersonJob.Soldiering || p.StepProgress < p.StepTotal) continue;
            if (p.Foe >= 0 && person(p.Foe) is { Role: PersonRole.Soldier, Job: PersonJob.Soldiering } foe && Distance(p.Tile, foe.Tile) <= 1)
            {
                _fighters.Add(new Fighter(p, foe, BodyOf(p)));
                continue;
            }
            if (!_mates.TryGetValue(p.Tile, out var mates)) _mates[p.Tile] = mates = new List<int>();
            mates.Add(p.Id);
        }
        if (_fighters.Count > 0) LineUp(state, drawn);
        _before.Clear();
        foreach (var (id, stand) in _stands) _before[id] = stand;
    }

    private static int Distance(TilePoint a, TilePoint b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));

    // ---- I formation ----

    /// <summary>Förskjutningen från rutans mitt för en soldat som inte står i ett led mot en fiende.</summary>
    public Vector2 Offset(GameState state, Person p, Group? group)
    {
        if (_mates.TryGetValue(p.Tile, out var mates) && mates.Count > 1 && mates.IndexOf(p.Id) is >= 0 and var place) return Crowd(p, place, mates.Count);
        if (group is null || group.Members.Count < 2) return Vector2.Zero;
        int slot = group.Members.IndexOf(p.Id);
        if (slot < 0) return Vector2.Zero;
        int cols = Math.Max(1, Math.Min(group.Columns, group.Members.Count));
        int row = slot / cols, side = slot % cols - (cols - 1) / 2;
        var (fx, fy) = Group.Directions[group.Facing];
        var forward = new Vector2(fx, fy) * T;
        var right = new Vector2(-fy, fx) * T;
        float middle = (cols - 1) / 2f - (cols - 1) / 2;
        // Snett är det längre mellan rutorna, så där får de gå ihop mer för att stå lika tätt.
        float loose = 1 - Tightness(_data.Units[group.Unit]) * (fx != 0 && fy != 0 ? 0.72f : 1);
        var offset = (-right * (side - middle) + forward * row) * loose;
        if (offset.Length() > T * 1.25f) offset = offset.Normalized() * T * 1.25f;
        if (slot == 0) offset += forward.Normalized() * 26;
        // Ingen ritas inne i ett hus eller ute i sjön.
        var at = WorldView.TileAt(WorldView.TileCenter(p.Tile) + offset);
        return state.Map.Inside(at) && state.Map.IsWalkable(at, MoveClass.Foot) ? offset : Vector2.Zero;
    }

    /// <summary>Flera på samma ruta: tre i bredd, raderna lite förskjutna.</summary>
    private static Vector2 Crowd(Person p, int place, int count)
    {
        int row = place / 3, inRow = Math.Min(3, count - row * 3), rows = (count + 2) / 3;
        return new Vector2((place % 3 - (inRow - 1) / 2f) * 36 + row % 2 * 12, (row - (rows - 1) / 2f) * 24 + place % 3 * 5);
    }

    // ---- Led mot led ----

    private void LineUp(GameState state, Func<int, Vector2?> drawn)
    {
        // Alla som står intill varandra hör till samma sammanstötning.
        var group = new int[_fighters.Count];
        Array.Fill(group, -1);
        var clash = new List<Fighter>();
        var queue = new Queue<int>();
        for (int i = 0; i < group.Length; i++)
        {
            if (group[i] >= 0) continue;
            clash.Clear();
            queue.Enqueue(i);
            group[i] = i;
            while (queue.Count > 0)
            {
                var f = _fighters[queue.Dequeue()];
                clash.Add(f);
                for (int j = 0; j < group.Length; j++)
                {
                    if (group[j] >= 0 || Distance(f.Person.Tile, _fighters[j].Person.Tile) > 1) continue;
                    group[j] = i;
                    queue.Enqueue(j);
                }
            }
            Clash(state, clash, drawn);
        }
    }

    private void Clash(GameState state, List<Fighter> all, Func<int, Vector2?> drawn)
    {
        int first = int.MaxValue;
        foreach (var f in all) first = Math.Min(first, f.Person.Owner);
        List<Fighter> ours = all.FindAll(f => f.Person.Owner == first), theirs = all.FindAll(f => f.Person.Owner != first);

        // Fienden är inte framme än, eller slåss med någon annan: luta sig mot hen från den egna rutan.
        if (theirs.Count == 0)
        {
            foreach (var f in ours)
            {
                var to = WorldView.TileCenter(f.Foe.Tile) - WorldView.TileCenter(f.Person.Tile);
                var spread = new Vector2(f.Person.Id % 3 - 1, f.Person.Id / 3 % 3 - 1) * new Vector2(14, 22);
                _places[f.Person.Id] = new Place(WorldView.TileCenter(f.Person.Tile) + to * 0.25f + spread, to);
            }
            return;
        }

        var (vertical, direction) = Direction(state, ours, theirs);
        foreach (var f in all) _stands[f.Person.Id] = new Stand(vertical, direction, 0);

        float Side(Vector2 v) => vertical ? v.X : v.Y;
        float Along(Vector2 v) => (vertical ? v.Y : v.X) * direction;
        Vector2 World(float side, float along) => vertical ? new Vector2(side, along * direction) : new Vector2(along * direction, side);

        float min = float.MaxValue, max = float.MinValue, middle = 0;
        foreach (var f in all)
        {
            float s = Side(WorldView.TileCenter(f.Person.Tile));
            (min, max, middle) = (Math.Min(min, s), Math.Max(max, s), middle + s / all.Count);
        }

        // Fronten vid en punkt i sidled: mitt emellan de två sidornas rutor där omkring.
        float Front(float side)
        {
            float a = Near(ours, side), b = Near(theirs, side);
            if (float.IsNaN(a) && float.IsNaN(b)) return (Near(ours, side, 20) + Near(theirs, side, 20)) / 2;
            return float.IsNaN(a) ? b - T / 2 : float.IsNaN(b) ? a + T / 2 : (a + b) / 2;
        }

        float Near(List<Fighter> men, float side, float within = 2)
        {
            float sum = 0, weight = 0;
            foreach (var f in men)
            {
                var at = WorldView.TileCenter(f.Person.Tile);
                float w = Math.Max(0, 1 - Math.Abs(side - Side(at)) / (within * T));
                (sum, weight) = (sum + w * Along(at), weight + w);
            }
            return weight < 0.05f ? float.NaN : sum / weight;
        }

        void Rank(List<Fighter> men, int sign)
        {
            // De som har kommit runt fienden står kvar på baksidan.
            var others = sign > 0 ? theirs : ours;
            var behind = men.FindAll(f =>
            {
                var at = WorldView.TileCenter(f.Person.Tile);
                float line = Near(others, Side(at));
                return !float.IsNaN(line) && (Along(at) - line) * sign > T * 0.9f;
            });
            var front = behind.Count == 0 || behind.Count == men.Count ? men : men.FindAll(f => !behind.Contains(f));
            Files(front, sign, 0);
            if (front != men) Files(behind, -sign, 34 * Math.Max(1, (others.Count + 3) / 4));
        }

        // sign är +1 för den sida som står före fronten och -1 för den som står efter. extra: längre från fronten.
        void Files(List<Fighter> men, int sign, float extra)
        {
            float Key(Fighter f) => _before.TryGetValue(f.Person.Id, out var b) && b.Vertical == vertical ? b.Side : Side(drawn(f.Person.Id) ?? WorldView.TileCenter(f.Person.Tile));
            men.Sort((a, b) => Key(a).CompareTo(Key(b)) is not 0 and var c ? c : a.Person.Id.CompareTo(b.Person.Id));
            float width = 0;
            foreach (var f in men) width += vertical ? f.Body.WideUp : f.Body.Wide;
            int ranks = Math.Clamp(Mathf.CeilToInt(width / (max - min + T * 1.25f)), 1, 4);
            var wide = new float[(men.Count + ranks - 1) / ranks];
            for (int i = 0; i < men.Count; i++) wide[i / ranks] = Math.Max(wide[i / ranks], vertical ? men[i].Body.WideUp : men[i].Body.Wide);
            float total = 0;
            foreach (float w in wide) total += w;
            float left = middle - total / 2;
            for (int i = 0; i < men.Count; i++)
            {
                var f = men[i];
                int file = i / ranks, rank = i % ranks;
                if (rank == 0 && file > 0) left += wide[file - 1];
                float side = left + wide[file] / 2;
                float deep = vertical ? f.Body.DeepUp : f.Body.Deep;
                float along = Front(side) - sign * (deep + rank * (vertical ? 26 : 42) + extra);
                // Bakre ledet tittar fram mellan axlarna på det främre.
                float at = side + rank % 2 * wide[file] * 0.45f;
                // Slagen ritas från sidan: står leden ovanför varandra tar de ett halvt steg åt var sitt håll.
                if (vertical) at -= sign * direction * 11;
                var home = WorldView.TileCenter(f.Person.Tile);
                var place = World(at, along);
                if (place.DistanceTo(home) > Reach) place = home + (place - home).Normalized() * Reach;
                var tile = WorldView.TileAt(place);
                if (!state.Map.Inside(tile) || !state.Map.IsWalkable(tile, MoveClass.Foot)) place = home;
                _places[f.Person.Id] = new Place(place, vertical ? new Vector2(sign * direction, 0) : new Vector2(sign * direction, 0));
                _stands[f.Person.Id] = new Stand(vertical, direction, side);
            }
        }

        Rank(ours, 1);
        Rank(theirs, -1);
    }

    /// <summary>Åt vilket håll den första sidan slår: i sidled eller uppåt och nedåt, och +1 åt höger eller nedåt.</summary>
    private (bool Vertical, int Direction) Direction(GameState state, List<Fighter> ours, List<Fighter> theirs)
    {
        Vector2 a = Vector2.Zero, b = Vector2.Zero;
        foreach (var f in ours) a += new Vector2(f.Person.Tile.X, f.Person.Tile.Y) / ours.Count;
        foreach (var f in theirs) b += new Vector2(f.Person.Tile.X, f.Person.Tile.Y) / theirs.Count;
        var d = b - a;
        int votes = 0, vertical = 0, direction = 0;
        foreach (var f in ours)
        {
            if (!_before.TryGetValue(f.Person.Id, out var s)) continue;
            votes++;
            vertical += s.Vertical ? 1 : -1;
            direction += s.Direction;
        }
        if (votes == 0 && d.Length() < 0.5f && ours[0].Person.Group >= 0)
        {
            var (x, y) = Group.Directions[state.Groups[ours[0].Person.Group].Facing];
            d = new Vector2(x, y);
        }
        // Åt sidan är det vanliga, för slagen är ritade så. Leden vänder sig bara när läget tydligt har ändrats.
        bool up = Math.Abs(d.Y) > Math.Abs(d.X) * (votes == 0 ? 1.4f : vertical > 0 ? 0.7f : 2.2f);
        float along = up ? d.Y : d.X;
        bool same = votes > 0 && vertical > 0 == up;
        if (same && Math.Abs(along) < 0.8f && direction != 0) return (up, Math.Sign(direction));
        return (up, along < 0 ? -1 : 1);
    }
}
