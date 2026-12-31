using System.Collections.Generic;
using Godot;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.View;

/// <summary>
/// Var de som står stilla står. Simuleringen låter hur många som helst stå på samma ruta, som alla vid stugans dörr när matchen börjar.
/// Här får var och en en egen fläck så nära sin ruta det går, där ingen annan står i vägen. Dörrar hålls fria, och den som inte står i led
/// går av stigen och ut ur åkern. Den som har fått en fläck behåller den tills hen går.
///
/// Bara utseende: reglerna vet inget om fläckarna.
/// </summary>
public sealed class Places
{
    private const float T = WorldView.Tile;

    /// <summary>Så många fläckar provas, i en spiral ut från rutan, och så långt är det mellan varven.</summary>
    private const int Tries = 560;
    private const float Step = 15;

    /// <summary>Så långt går någon för att slippa stå på stigen. Är det fullt på gräset får hen stå där.</summary>
    private const float Stroll = T * 2.7f;

    private sealed class Spot
    {
        public Vector2 At, Wish;
        public float Half, Tall;
        public int Seen;
    }

    private readonly Dictionary<int, Spot> _spots = new();
    private readonly List<int> _gone = new();
    private readonly HashSet<TilePoint> _doors = new();
    private readonly List<Vector2> _pets = new();

    /// <summary>Husen med raden framför: där står rabatten, staketet och varorna.</summary>
    private readonly List<Rect2> _yards = new();
    private GameState _state = null!;
    private int _tick;

    /// <summary>Ett nytt tick. De som har gått sedan sist lämnar sina fläckar. pets är Sixten och Major, som ligger var de vill.</summary>
    public void NextTick(GameState state, IEnumerable<Vector2> pets)
    {
        _state = state;
        _tick++;
        _gone.Clear();
        foreach (var (id, s) in _spots)
            if (s.Seen < _tick - 1) _gone.Add(id);
        foreach (int id in _gone)
        {
            _spots.Remove(id);
            _seated.Remove(id);
        }
        _doors.Clear();
        _yards.Clear();
        foreach (var b in state.Buildings)
        {
            if (b.Def.IsWall || b.Stage == BuildingStage.Ruined) continue;
            _doors.Add(b.Entrance);
            _yards.Add(new Rect2(b.Origin.X * T, b.Origin.Y * T, b.Def.Width * T, (b.Def.Height + 0.9f) * T));
        }
        _pets.Clear();
        _pets.AddRange(pets);
    }

    /// <summary>
    /// Fläcken för den som vill stå på wish. half är halva bredden och tall höjden i bild. Den som är ledig (inRank är falskt) väljer
    /// gräset före stigen.
    /// </summary>
    public Vector2 Stand(int id, Vector2 wish, float half, float tall, bool inRank)
    {
        if (_spots.TryGetValue(id, out var s))
        {
            s.Seen = _tick;
            // Lägger sig hunden där får man flytta på sig.
            if (s.Wish.DistanceTo(wish) < 10 && !OnPet(s.At, half)) return s.At;
        }
        else _spots[id] = s = new Spot { Seen = _tick };
        (s.Wish, s.Half, s.Tall) = (wish, half, tall);
        s.At = Find(id, wish, half, tall, inRank);
        return s.At;
    }

    // ---- Kafferepet ----

    /// <summary>
    /// Platserna runt bordet, räknade från husets nedre vänstra hörn: på bänken och stolarna framför och vid båda kortsidorna.
    /// De bakom bordet lämnas tomma: dit skulle man få gå rakt igenom kaffepannan.
    /// </summary>
    private static readonly Vector2[] Seats =
    {
        new(62, -46), new(142, -46), new(218, -48), new(100, -46), new(28, -42), StoolSeat,
    };

    /// <summary>Den sjätte platsen har ingen stol i bilden av bordet: där ställer BuildingView en pall. StoolFoot är pallens fot därifrån.</summary>
    public static Vector2 StoolSeat => new(182, -34);
    public static Vector2 StoolFoot => new(-3, 6);

    /// <summary>Pallens mått för skuggan: bredd, djup och höjd.</summary>
    public static readonly Vector3 StoolSize = new(14, 6, 9);

    private readonly Dictionary<int, (int Table, int Seat)> _seated = new();

    /// <summary>Platsen vid bordet för den som äter. Hen behåller den tills hen reser sig.</summary>
    public Vector2 Seat(int id, Building table, float half, float tall)
    {
        if (!_seated.TryGetValue(id, out var mine) || mine.Table != table.Id)
        {
            int free = 0;
            while (free < Seats.Length - 1 && _seated.ContainsValue((table.Id, free))) free++;
            _seated[id] = mine = (table.Id, free);
        }
        var at = new Vector2(table.Origin.X * T, (table.Origin.Y + table.Def.Height) * T) + Seats[mine.Seat];
        Reserve(id, at, half, tall);
        return at;
    }

    /// <summary>Till vänster om bordets mitt tittar man åt höger, och tvärtom.</summary>
    public static float TowardsTable(Building table, Vector2 at) => (table.Origin.X + table.Def.Width * 0.5f) * T - at.X;

    /// <summary>Den som har en bestämd plats, som vid bygget. De andra ställer sig utanför.</summary>
    public void Reserve(int id, Vector2 at, float half, float tall)
    {
        if (!_spots.TryGetValue(id, out var s)) _spots[id] = s = new Spot();
        (s.At, s.Wish, s.Half, s.Tall, s.Seen) = (at, at, half, tall, _tick);
    }

    private Vector2 Find(int id, Vector2 wish, float half, float tall, bool inRank)
    {
        if (inRank && Fits(id, wish, half, tall, 1)) return wish;
        // Först på gräset med luft omkring sig, sedan var som helst, och är det helt fullt lite tätare.
        for (int round = inRank ? 1 : 0; round < 3; round++)
        {
            float room = round switch { 0 => 1.35f, 1 => 1, _ => 0.55f };
            // Olika håll för olika rutor, så att folk inte står likadant vid varje hus.
            float turn = new TileRandom(Mathf.RoundToInt(wish.X), Mathf.RoundToInt(wish.Y), 74).Next() * Mathf.Tau;
            for (int i = 1; i < Tries; i++)
            {
                float angle = turn + i * 2.39996f, radius = Step * Mathf.Sqrt(i);
                if (round == 0 && radius > Stroll) break;
                var jitter = new TileRandom(id, i, 75);
                var at = wish + new Vector2(Mathf.Cos(angle) * radius + jitter.Range(-5, 5), Mathf.Sin(angle) * radius * 0.85f + jitter.Range(-4, 4));
                if (IsOpen(at, half, grass: round == 0) && Fits(id, at, half, tall, room)) return at;
            }
        }
        return wish;
    }

    private bool IsOpen(Vector2 at, float half, bool grass)
    {
        if (grass)
            foreach (var yard in _yards)
                if (yard.HasPoint(at)) return false;
        for (int side = -1; side <= 1; side++)
        {
            var tile = WorldView.TileAt(at + new Vector2(side * half * 0.7f, 0));
            if (!_state.Map.Inside(tile) || !_state.Map.IsWalkable(tile, MoveClass.Foot)) return false;
            if (_doors.Contains(tile) && Mathf.Abs(at.X - WorldView.TileCenter(tile).X) < 26 + half) return false;
            if (grass && (_state.Map.IsTrodden(tile) || _state.Map.TerrainAt(tile) is Terrain.Field or Terrain.Forest or Terrain.Road or Terrain.ScrapHeap or Terrain.RaspberryThicket)) return false;
        }
        return true;
    }

    private bool Fits(int id, Vector2 at, float half, float tall, float room)
    {
        if (OnPet(at, half)) return false;
        foreach (var (other, s) in _spots)
        {
            if (other == id) continue;
            var d = at - s.At;
            // Den som står framför får inte skymma den bakom, så höjden som räknas är den främres.
            if (Mathf.Abs(d.X) < (half + s.Half) * room && Mathf.Abs(d.Y) < (d.Y > 0 ? tall : s.Tall) * 0.82f * room) return false;
        }
        return true;
    }

    private bool OnPet(Vector2 at, float half)
    {
        foreach (var pet in _pets)
            if (Mathf.Abs(at.X - pet.X) < half + 24 && at.Y - pet.Y is > -26 and < 52) return true;
        return false;
    }

    /// <summary>Hur många par som står i varandra. För Vyprov --lista.</summary>
    public int Overlaps
    {
        get
        {
            int n = 0;
            foreach (var (id, s) in _spots)
                if (!Fits(id, s.At, s.Half, s.Tall, 0.8f)) n++;
            return n / 2;
        }
    }
}
