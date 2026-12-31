using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Scouts;

namespace Hallonkriget.Game.View;

/// <summary>Hur Sixten eller Major är när de är framme.</summary>
public enum MascotPose { Sit, SitFront, Stare, Stand, Lie, Sleep, Crouch, Bark, Peek }

public enum MascotPace { Walk, Trot, Run }

/// <summary>
/// En plats att vara på och vad den som är där gör. At är fötterna på marken och Via rutan man går till för att
/// komma dit (dörren, när platsen är en trapp). Lift är hur högt upp, på bordet eller taket. Look är åt vilket håll:
/// -1 vänster, 1 höger. Doing och Going är raden vid musen, framme och på väg. Round är en omväg dit.
/// </summary>
public sealed record MascotPost(string Key, Vector2 At, TilePoint Via, MascotPose Pose, string Doing, int Look = 0)
{
    public float Lift { get; init; }
    public string Going { get; init; } = "";
    public MascotPace Pace { get; init; } = MascotPace.Walk;
    public TilePoint[] Round { get; init; } = System.Array.Empty<TilePoint>();

    /// <summary>Personen som följs, eller -1.</summary>
    public int Follows { get; init; } = -1;
}

/// <summary>
/// Sixten eller Major på kartan. Går till platsen som Mascots har valt och är där. Flyttar sig en bit per tick, så att
/// samma match ger samma gång, och ritas mittemellan två tick som folket. På ett ärende är det simuleringen som säger var
/// hen är (Lead), och figuren springer ikapp.
/// </summary>
public partial class Mascot : Node2D
{
    private const float Tick = 1f / GameState.TicksPerSecond;

    /// <summary>De är spelets ansikten och får vara lite större än de andra djuren, som annars är svåra att se på långt håll.</summary>
    private const float CatScale = 0.74f, DogScale = 0.66f;

    /// <summary>Den som ska längre än så här lunkar.</summary>
    private const float LongWay = WorldView.Tile * 9;

    /// <summary>Kritringen när den valda ligger högt upp: på marken låg den en bit nedanför, eller under taket.</summary>
    private readonly PerchRing _ring = new() { Visible = false };
    private readonly Klippdocka _doll;
    private readonly GameMap _map;
    private readonly Pathfinder _finder;
    private readonly List<TilePoint> _tiles = new();
    private readonly Queue<Vector2> _route = new();
    private Vector2 _from, _to, _drawn;
    private float _lift, _liftFrom;
    private TilePoint _door;
    private bool _stuck;
    private MascotPace _pace;

    public Mascot(byte player, Faction faction, string name, GameMap map, Pathfinder finder)
    {
        (Player, Faction, Called, _map, _finder) = (player, faction, name, map, finder);
        Name = $"{(IsCat ? "Sixten" : "Major")}_{player}";
        _doll = new Klippdocka(IsCat ? "sixten" : "major") { Scale = Vector2.One * (IsCat ? CatScale : DogScale) };
        _doll.SetPhase(player * 0.31f);
        AddChild(_ring);
        AddChild(_doll);
        Visible = false;
    }

    public byte Player { get; }
    public Faction Faction { get; }
    public bool IsCat => Faction == Faction.Torpet;

    /// <summary>Namnet vid musen.</summary>
    public string Called { get; set; }

    /// <summary>Svarar den som klickar: raden står vid musen i stället för det hen gör, också när spelet är pausat.</summary>
    public void Say(string line, float seconds) => (_said, _saidUntil) = (line, Time.GetTicksMsec() + (ulong)(seconds * 1000));

    /// <summary>Det hen just svarade, eller null.</summary>
    public string? Says => Time.GetTicksMsec() < _saidUntil ? _said : null;

    private string? _said;
    private ulong _saidUntil;

    public MascotPost? Post { get; private set; }

    /// <summary>Var fötterna är efter det senaste ticket.</summary>
    public Vector2 At => _to;
    public TilePoint Tile => WorldView.TileAt(_to);
    public bool IsThere => _route.Count == 0;

    /// <summary>På ett ärende i simuleringen.</summary>
    public bool IsLed => _scout is not null;
    public float Heading => _doll.Mirrored ? -1 : 1;
    private Scout? _scout;
    private int _lost;

    /// <summary>Simuleringen har skickat ut hen (scout och det hen gör), eller null när hen är hemma igen.</summary>
    public void Lead(Scout? scout, MascotPost? doing, bool snap = false)
    {
        if (scout is null)
        {
            if (_scout is null) return;
            _scout = null;
            _route.Clear();
            _doll.Mouthful = null;
            // Hemma: nästa tanke bestämmer vad hen gör härnäst.
            Post = new MascotPost("hemma", _to, Tile, MascotPose.Stand, "Hemma igen.");
            return;
        }
        if (_scout is null)
        {
            _route.Clear();
            _stuck = false;
            _lost = 0;
        }
        _scout = scout;
        Post = doing;
        if (snap) (_from, _to, _drawn, _lift, _liftFrom) = (WorldView.TileCenter(scout.Tile), WorldView.TileCenter(scout.Tile), WorldView.TileCenter(scout.Tile), 0, 0);
        _doll.Mouthful = scout.Carrying >= 0 ? GoodName?.Invoke(scout.Carrying) : null;
    }

    /// <summary>Varans id, till bilden i munnen.</summary>
    public System.Func<int, string>? GoodName { get; init; }

    /// <summary>Ett tick efter den i simuleringen. Den som var någon annanstans när ordern kom springer dit längs stigarna.</summary>
    private void StepAfterScout()
    {
        var s = _scout!;
        _pace = s.State is ScoutState.Fleeing or ScoutState.Chasing or ScoutState.Charging ? MascotPace.Run : MascotPace.Trot;
        if (_lift > 0 && s.State != ScoutState.Busy)
        {
            _lift = Mathf.Max(0, _lift - 24);
            return;
        }
        var from = WorldView.TileCenter(s.From);
        var at = WorldView.TileCenter(s.Tile);
        var goal = s.StepProgress < s.StepTotal ? from.Lerp(at, s.StepProgress / (float)s.StepTotal) : at;
        bool settled = s.State == ScoutState.Busy;
        if (settled) goal = Post!.At;
        float far = _to.DistanceTo(goal);
        if (far > WorldView.Tile * 1.8f)
        {
            _pace = MascotPace.Run;
            if (_route.Count == 0 || --_lost <= 0)
            {
                _lost = 8;
                _route.Clear();
                var start = Walkable(Tile) ? Tile : Mascots.NearestFree(_map, Tile, 6) ?? s.Tile;
                if (_finder.FindPath(start, s.Tile, MoveClass.Foot, _tiles)) foreach (var p in _tiles.Skip(1)) _route.Enqueue(WorldView.TileCenter(p));
                if (_route.Count == 0) _route.Enqueue(goal);
            }
            float left = Hurry * Tick;
            while (_route.Count > 0 && left > 0)
            {
                float d = _to.DistanceTo(_route.Peek());
                _to = _to.MoveToward(_route.Peek(), left);
                if (d > left) break;
                left -= d;
                _route.Dequeue();
            }
            return;
        }
        _route.Clear();
        _to = _to.MoveToward(goal, settled ? 24 : Hurry * Tick);
        _door = s.Tile;
        if (settled) _lift = Mathf.MoveToward(_lift, far < 30 ? Post!.Lift : 0, 24);
    }

    /// <summary>Så fort springer den som ska ikapp simuleringen, i världspixlar per sekund.</summary>
    private const float Hurry = 520;

    /// <summary>Vad hen gör just nu, till raden vid musen.</summary>
    public string Doing => Says is { } said ? said : _stuck ? "Sitter här. Det går inte att komma fram." : IsThere || Post!.Going == "" && Post.Doing == "" ? Post!.Doing : Post!.Going != "" ? Post.Going : "På väg. Inget brådskande.";

    /// <summary>Mitt på figuren som den ritas, för den som pekar på den.</summary>
    public Vector2 Middle => Position - new Vector2(0, _lift + _doll.Figure.Height * _doll.Scale.Y * 0.5f);

    /// <summary>En ny plats. Samma plats igen byter bara det som har ändrats. snap ställer hen där med en gång.</summary>
    public void GoTo(MascotPost post, bool snap)
    {
        bool same = Post is { } old && old.Key == post.Key && old.At.DistanceTo(post.At) < 4;
        var before = Post;
        Post = post;
        if (snap)
        {
            _route.Clear();
            (_from, _to, _drawn, _door, _stuck) = (post.At, post.At, post.At, post.Via, false);
            _lift = _liftFrom = post.Lift;
            Pose();
            return;
        }
        if (same) return;
        Plan(before);
    }

    /// <summary>Räknar ut vägen: ut genom dörren man står vid, runt omvägen och fram till platsen.</summary>
    private void Plan(MascotPost? before)
    {
        _route.Clear();
        _stuck = false;
        var start = Tile;
        if (!Walkable(start))
        {
            start = _door;
            if (!Walkable(start) && Mascots.NearestFree(_map, start, 6) is { } free) start = free;
            _route.Enqueue(WorldView.TileCenter(start));
        }
        foreach (var stop in Post!.Round.Append(Post.Via))
        {
            if (!_finder.FindPath(start, stop, MoveClass.Foot, _tiles))
            {
                if (stop != Post.Via) continue;
                _route.Clear();
                _stuck = true;
                return;
            }
            foreach (var p in _tiles.Skip(1)) _route.Enqueue(WorldView.TileCenter(p));
            start = stop;
        }
        // Den sista rutans mitt är en omväg när platsen är på samma ruta.
        if (_route.Count > 0 && WorldView.TileAt(Post.At) == Post.Via)
        {
            var stops = _route.ToList();
            stops.RemoveAt(stops.Count - 1);
            _route.Clear();
            foreach (var p in stops) _route.Enqueue(p);
        }
        _route.Enqueue(Post.At);
        _door = Post.Via;
        float way = 0;
        var at = _to;
        foreach (var p in _route)
        {
            way += at.DistanceTo(p);
            at = p;
        }
        _pace = Post.Pace == MascotPace.Walk && Post.Round.Length == 0 && way > LongWay ? MascotPace.Trot : Post.Pace;
    }

    private bool Walkable(TilePoint p) => _map.Inside(p) && _map.IsWalkable(p, MoveClass.Foot);

    /// <summary>Det sista stycket fram till det hen smyger sig på.</summary>
    private const float StalkFrom = WorldView.Tile * 1.7f;

    /// <summary>Sixten smyger den sista biten till en plats där han ska huka.</summary>
    private bool Stalks => IsCat && _scout is null && Post?.Pose == MascotPose.Crouch && !_stuck && _to.DistanceTo(Post.At) < StalkFrom;

    private float Speed => Stalks ? 40 : (IsCat, _pace) switch
    {
        (true, MascotPace.Walk) => 72,
        (true, MascotPace.Trot) => 155,
        (true, _) => 300,
        (_, MascotPace.Walk) => 92,
        (_, MascotPace.Trot) => 190,
        _ => 335,
    };

    /// <summary>Åt vilket håll hen går: mot vägen en bit fram, så att svängen börjar strax före hörnet.</summary>
    private Vector2 _way;

    private Vector2 Ahead()
    {
        var moved = _to - _from;
        // Simuleringen leder: bara det steg som togs är känt
        if (_route.Count == 0) return _way == Vector2.Zero ? moved : _way.Lerp(moved, 0.6f);
        float left = Mathf.Max(28, (_scout is null ? Speed : Hurry) * 0.24f);
        var at = _to;
        foreach (var p in _route)
        {
            float d = at.DistanceTo(p);
            at = at.MoveToward(p, left);
            if ((left -= d) <= 0) break;
        }
        return at - _from;
    }

    /// <summary>Ett steg på vägen. Anropas en gång per tick.</summary>
    public void Step()
    {
        Move();
        _way = _from == _to ? Vector2.Zero : Ahead();
    }

    private void Move()
    {
        _from = _to;
        _liftFrom = _lift;
        if (Post is null) return;
        if (_scout is not null)
        {
            StepAfterScout();
            return;
        }
        if (_route.Count > 0 && _lift > 0)
        {
            // Ner från bordet först.
            _lift = Mathf.Max(0, _lift - 24);
            return;
        }
        float left = Speed * Tick;
        while (_route.Count > 0 && left > 0)
        {
            var next = _route.Peek();
            // Någon har byggt i vägen.
            var tile = WorldView.TileAt(next);
            if (_route.Count > 1 && !Walkable(tile))
            {
                Plan(Post);
                break;
            }
            float d = _to.DistanceTo(next);
            if (d > left)
            {
                _to = _to.MoveToward(next, left);
                break;
            }
            _to = next;
            left -= d;
            _route.Dequeue();
        }
        if (_route.Count == 0) _lift = Mathf.MoveToward(_lift, _stuck ? 0 : Post.Lift, 24);
    }

    /// <summary>Ritar mittemellan två tick. seen är falskt när ingen ser den (Eyesight).</summary>
    public void Show(float alpha, float seconds, Rect2 near, bool seen = true)
    {
        if (Post is null) return;
        var at = _from.Lerp(_to, alpha);
        float moved = at.DistanceTo(_drawn);
        _drawn = at;
        Position = at;
        _doll.Position = new Vector2(0, -Mathf.Lerp(_liftFrom, _lift, alpha));
        Visible = _doll.OnScreen = seen && near.HasPoint(at);
        if (_from != _to)
        {
            Figure(IsCat ? "sixten" : "major");
            _doll.Play(Stalks ? "smyg" : _pace switch { MascotPace.Run => "spring", MascotPace.Trot => "lunka", _ => "ga" });
            _doll.Face(_way);
        }
        else if (IsThere || IsLed) Pose();
        _doll.Advance(seconds, moved / _doll.Scale.X);
    }

    /// <summary>Svarar ja när ringen ska ritas på marken som soldaternas. Uppe på något ritas den här i stället, under tassarna.</summary>
    public bool ShowRing(bool chosen, float zoom)
    {
        bool high = _doll.Position.Y < 0;
        _ring.Visible = chosen && high;
        if (_ring.Visible) _ring.Put(_doll.Position, Underfoot.Thick(zoom));
        return chosen && !high && Visible;
    }

    private void Pose()
    {
        var (figure, motion) = (IsCat, _stuck ? MascotPose.Sit : Post!.Pose) switch
        {
            (true, MascotPose.Sit) => ("sixten_sitter", "vila"),
            (true, MascotPose.SitFront) => ("sixten_fram", "vila"),
            (true, MascotPose.Stare) => ("sixten_sitter", "stirra"),
            (true, MascotPose.Lie or MascotPose.Sleep) => ("sixten_sover", "vila"),
            (true, MascotPose.Crouch) => ("sixten", "huka"),
            (true, MascotPose.Peek) => ("sixten_kikar", "vila"),
            (true, _) => ("sixten", "vila"),
            (_, MascotPose.Lie) => ("major_ligger", "vila"),
            (_, MascotPose.Sleep) => ("major_ligger", "sova"),
            (_, MascotPose.Bark) => ("major", "skalla"),
            (_, MascotPose.Stand) => ("major", "vila"),
            _ => ("major", "sitta"),
        };
        Figure(figure);
        _doll.Play(motion);
        // Majors varning: det första skallet hörs över hela gården, resten bara för den som tittar dit.
        bool barks = motion == "skalla";
        if (barks) Audio.GameAudio.Hear("hund", Position, own: !_barks && Audio.GameAudio.World?.Match.LocalPlayer == Player);
        _barks = barks;
        if (Post!.Look != 0) _doll.Face(new Vector2(Post.Look, 0));
    }

    private bool _barks;

    private void Figure(string name) => _doll.SetFigure(name);
}

/// <summary>Ringen kring den som ligger på en vedtrave, ett bord eller ett tak.</summary>
public sealed partial class PerchRing : Node2D
{
    private float _thick;

    public PerchRing() => (Name, Material) = ("Ring", Daylight.Untouched);

    public void Put(Vector2 at, float thick)
    {
        Position = at;
        if (thick == _thick) return;
        _thick = thick;
        QueueRedraw();
    }

    public override void _Draw() => Underfoot.Circle(this, Vector2.Zero, 30, _thick);
}
