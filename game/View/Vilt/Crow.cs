using System;
using System.Collections.Generic;
using Godot;
using Hallonkriget.Sim.Map;
using static Hallonkriget.Game.View.WorldView;

namespace Hallonkriget.Game.View.Vilt;

/// <summary>
/// Kråkorna på åkern. En flock går i fårorna och letar mask där det nyss är plöjt, sått eller skördat. När bonden kommer lyfter
/// de, en efter en, och slår sig ner på en annan åker eller försvinner över skogen tills det är lugnt.
/// </summary>
internal sealed class Crow
{
    private const float Lifts = 2.8f, Lands = 4.2f;

    private readonly Wildlife _land;
    private readonly int _id;
    private readonly List<Animal> _birds = new();
    private readonly List<TilePoint> _fields = new();
    private bool _down;
    private int _next;

    private Crow(Wildlife land, int id)
    {
        (_land, _id, _next) = (land, id, id % 7 * 11);
        int count = 3 + (int)(land.Random(id, 3).Next() * 3);
        for (int i = 0; i < count; i++)
        {
            var bird = new Animal(this, id * 10 + i, i);
            _birds.Add(bird);
            land.Add(bird);
        }
    }

    public static void Settle(Wildlife land)
    {
        int flocks = Math.Clamp(land.Map.TileCount / 4500, 1, 3);
        for (int i = 0; i < flocks; i++) _ = new Crow(land, 300 + i);
    }

    /// <summary>Öppen jord, där en kråka både syns och hittar något.</summary>
    private bool IsBare(TilePoint p) =>
        _land.Map.Inside(p) && _land.Map.TerrainAt(p) == Terrain.Field && _land.Map.OccupantAt(p) == 0 && _land.Map.CropAt(p) is CropStage.Plowed or CropStage.Sown or CropStage.Stubble;

    private void Plan(int now)
    {
        if (now < _next) return;
        _next = now + 5;
        if (_down)
        {
            // En kråka räcker: ser den någon lyfter alla
            foreach (var b in _birds)
            {
                // Den som är på väg ner ser efter var den ska landa
                var at = b.IsFlying ? b.To : b.At;
                if (IsOpen(TileAt(at)) && _land.Nearest(at, Lifts, out _) is null) continue;
                var from = _land.Nearest(at, Lifts + 1, out _) ?? at + new Vector2(0, 60);
                Rise(from, now);
                return;
            }
            // Efter en stund drar de vidare av sig själva
            if (now % (70 * Wildlife.Second) < 5 && _land.Random(_id, now / 5).Next() < 0.5f) Rise(_birds[0].At + new Vector2(60, 0), now);
            return;
        }
        if (Place(now, null) is { } p) Settle(p, now);
        else _next = now + 6 * Wildlife.Second;
    }

    /// <summary>Får en kråka gå här? På öppen jord, och annars i gräset.</summary>
    private bool IsOpen(TilePoint p) => IsBare(p) || _land.Grass(p) && _land.Dry(TileCenter(p));

    /// <summary>
    /// En åker som är tom på folk, eller null. Finns det flera väljer de den som är långt från where. Går det folk på alla åkrar
    /// väntar de i gräset en bit bort.
    /// </summary>
    private TilePoint? Place(int now, Vector2? where)
    {
        _fields.Clear();
        foreach (var p in _land.Map.AllTiles())
            if (IsBare(p)) _fields.Add(p);
        if (_fields.Count < 3) return null;
        var r = _land.Random(_id, 7000 + now);
        for (int i = 0; i < 16; i++)
        {
            var p = _fields[(int)(r.Next() * _fields.Count)];
            if (i >= 10)
            {
                p = new TilePoint(p.X + (int)r.Range(-9, 9), p.Y + (int)r.Range(-7, 7));
                if (!IsOpen(p)) continue;
            }
            if (where is { } w && w.DistanceTo(TileCenter(p)) < 7 * Tile) continue;
            if (_land.Calm(TileCenter(p), Lands)) return p;
        }
        return null;
    }

    private void Settle(TilePoint p, int now)
    {
        _down = true;
        var r = _land.Random(_id, 9000 + now);
        foreach (var b in _birds)
        {
            var at = TileCenter(p);
            for (int i = 0; i < 6; i++)
            {
                var near = TileCenter(p) + new Vector2(r.Range(-1.5f, 1.5f), r.Range(-1.1f, 1.1f)) * Tile;
                if (!IsOpen(TileAt(near)) || _birds.Exists(o => o != b && o.To.DistanceTo(near) < 34)) continue;
                at = near;
                break;
            }
            b.FlyTo(at, now, stays: true);
        }
    }

    private void Rise(Vector2 from, int now)
    {
        if (_birds.Count > 0) Audio.GameAudio.Hear("kraka", _birds[0].At);
        _birds.Sort((a, b) => a.At.DistanceSquaredTo(from).CompareTo(b.At.DistanceSquaredTo(from)));
        for (int i = 0; i < _birds.Count; i++) _birds[i].Wait = i * 2 + (_birds[i].Number * 7 & 3);
        if (Place(now, from) is { } other)
        {
            Settle(other, now);
            return;
        }
        // Bort över skogen, från den som kom
        _down = false;
        _next = now + 16 * Wildlife.Second;
        var r = _land.Random(_id, 11000 + now);
        var away = (_birds[0].At - from).Normalized();
        if (away == Vector2.Zero) away = Vector2.Right;
        if (Mathf.Abs(away.X) < 0.5f) away = new Vector2(r.Next() < 0.5f ? -0.8f : 0.8f, away.Y).Normalized();
        foreach (var b in _birds) b.FlyTo(b.At + away.Rotated(r.Range(-0.25f, 0.25f)) * r.Range(15, 19) * Tile, now, stays: false);
    }

    private sealed class Animal : WildAnimal
    {
        private readonly Crow _flock;
        private Vector2 _from;
        private int _start, _length;
        private bool _stays, _flies;
        private float _bulge, _high;

        public bool IsFlying => _flies;

        public int Number { get; }
        public Vector2 To { get; private set; }

        /// <summary>Tick innan den lyfter: de nyper inte av i samma ögonblick.</summary>
        public int Wait { get; set; }

        public Animal(Crow flock, int id, int number) : base(flock._land, id, "kraka", 0.42f) => (_flock, Number, Seen) = (flock, number, 0);

        public override string Doing => !_flies ? base.Doing : _high == 0 && Land.Now < _start + 6 ? "lyfter" : "flyger";

        public void FlyTo(Vector2 to, int now, bool stays)
        {
            var r = Land.Random(Id, 13000 + now);
            // Hur högt den är när den svänger: den som redan flyger, eller kommer in från ett annat håll, börjar inte på marken
            _high = Seen < 0.02f ? 1 : _flies ? Mathf.Clamp(Height / 150, 0, 1) : 0;
            if (Seen < 0.02f)
            {
                // De kommer in från ett håll, högt upp
                float turn = Land.Random(_flock._id, now).Next() * Mathf.Tau + r.Range(-0.2f, 0.2f);
                At = to + new Vector2(Mathf.Cos(turn), Mathf.Sin(turn) * 0.6f) * r.Range(14, 17) * Tile;
            }
            (_from, To, _stays, _flies) = (At, to, stays, true);
            _start = now + Wait;
            Wait = 0;
            _length = Math.Max(24, (int)(_from.DistanceTo(to) / 34));
            _bulge = r.Range(-0.16f, 0.16f) * _from.DistanceTo(to);
        }

        protected override void Tick(int now)
        {
            if (Number == 0) _flock.Plan(now);
            Moves = false;
            if (!_flies)
            {
                Peck(now);
                return;
            }
            if (now < _start)
            {
                if (_high == 0) Motion = "vila";
                return;
            }
            float t = (float)(now - _start) / _length;
            bool fresh = Seen < 0.02f;
            if (t >= 1)
            {
                (_flies, At, Height, Pitch, Figure) = (false, To, 0, 0, "kraka");
                if (!_stays) Seen = 0;
                return;
            }
            var before = At;
            float height = Height;
            // Upp brant och ner flackt. Den som ska bort stannar i luften
            float rise = Mathf.Min(1, _high + t * _length / 13), fall = _stays ? Mathf.Min(1, (1 - t) * _length / 20) : 1;
            Height = 150 * Mathf.SmoothStep(0, 1, rise) * Mathf.SmoothStep(0, 1, fall) * (0.75f + 0.25f * Mathf.Sin(t * 5 + Id));
            float along = _stays ? Mathf.SmoothStep(0, 1, t) * 0.5f + t * 0.5f : t * (0.35f + 0.65f * Mathf.Min(1, t * 3));
            var way = To - _from;
            At = _from + way * along + way.Orthogonal().Normalized() * _bulge * Mathf.Sin(along * Mathf.Pi);
            // In och ut ur synhåll högt över marken
            Seen = _stays ? Mathf.Min(1, fresh ? 0.03f : Seen + 0.10f) : Mathf.Clamp((1 - t) * 5, 0, 1);
            var moved = At - before;
            if (moved.LengthSquared() > 1) Facing = moved;
            float climb = Height - height;
            Pitch = Mathf.Clamp(Mathf.Atan2(climb, Mathf.Max(8, moved.Length())), -0.5f, 0.7f) * 0.7f;
            Figure = "kraka_flyger";
            Motion = climb < -1.5f && fall < 0.9f || (now + Id * 9) % 34 > 27 && climb < 3 ? "segla" : "flyga";
        }

        /// <summary>Går några steg i fåran, hackar och ser sig om.</summary>
        private void Peck(int now)
        {
            if (Seen < 0.02f) return;
            int beat = (now + Id * 17) % 46;
            if (beat == 0)
            {
                var r = Land.Random(Id, 15000 + now);
                var to = At + new Vector2(r.Range(-46, 46), r.Range(-16, 16));
                if (_flock.IsOpen(TileAt(to)) && to.DistanceTo(_from) > 0) To = to;
            }
            if (beat < 14 && At.DistanceTo(To) > 1)
            {
                Go(To, 3.6f);
                Motion = "ga";
                Moves = true;
            }
            else Motion = beat < 34 ? "ata" : "vila";
        }
    }
}
