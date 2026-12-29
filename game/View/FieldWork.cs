using System.Collections.Generic;
using Godot;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.View;

/// <summary>
/// Arbetet ute på en ruta, som det syns: var hen ställer sig, åt vilket håll, vilken rörelse, och vad som
/// händer varje gång yxan, lien eller handen är framme. Simuleringen säger bara att någon arbetar på
/// rutan och hur länge till; allt annat följer av rutans koordinat, så det ser likadant ut varje gång.
///
/// Arbetet är delat i stopp. Mellan två stopp går figuren på vanligt sätt, så att fötterna aldrig glider.
/// </summary>
public sealed class FieldWork
{
    private const float T = WorldView.Tile;

    /// <summary>Så många tick före slutet drar fiskaren upp det som nappade.</summary>
    private const int CatchTicks = 15;

    /// <summary>Så länge stannar hen minst på varje ställe.</summary>
    private const int StopTicks = 24;

    /// <summary>En plats att arbeta på. Side är 1 åt höger och -1 åt vänster, Aim det som arbetet görs med: stammen, stenen eller flötet.</summary>
    private readonly record struct Stop(Vector2 At, int Side, string Motion, Vector2 Aim);

    private readonly Person _person;
    private readonly WorldView _world;
    private readonly GameMap _map;
    private readonly TilePoint _tile;
    private readonly List<Stop> _stops = new();
    private readonly bool _big;
    private int _ticks;
    private int _slot = -1, _now, _hits;
    private bool _caught, _ripe;

    public FieldWork(Person person, WorldView world, bool big)
    {
        (_person, _world, _big) = (person, world, big);
        _map = world.Match.State.Map;
        _tile = person.TargetTile;
        FindStops();
        if (_stops.Count == 0) _stops.Add(new Stop(WorldView.TileCenter(_tile), 1, "", WorldView.TileCenter(_tile)));
        if (!HasSomethingInTheWay(_map.TerrainAt(_tile))) return;
        // Börjar på den plats som ligger närmast det håll hen kommer från
        var from = WorldView.TileCenter(person.From);
        for (int i = 1; i < _stops.Count; i++)
            if (_stops[i].At.DistanceTo(from) < _stops[_now].At.DistanceTo(from)) _now = i;
    }

    /// <summary>
    /// Står det något på rutan som hen arbetar vid? Då går hen på det sista steget direkt till sin plats. Annars gick hen till rutans mitt,
    /// rakt in i hallonbusken, och kom ut ur den på framsidan.
    /// </summary>
    public static bool HasSomethingInTheWay(Terrain terrain) =>
        terrain is Terrain.Forest or Terrain.Stony or Terrain.RaspberryThicket or Terrain.PlumTree or Terrain.ScrapHeap;

    /// <summary>Framme: arbetet tar så här lång tid.</summary>
    private void Begin(int ticks)
    {
        _ticks = Mathf.Max(1, ticks);
        // Med kort om tid stannar hen på färre ställen, jämnt fördelade, så att det blir mer arbete än spring.
        int all = _stops.Count, most = Mathf.Min(all, Mathf.Max(1, _ticks / StopTicks));
        bool anywhere = HasSomethingInTheWay(_map.TerrainAt(_tile));
        var order = new List<Stop>();
        for (int i = 0; i < most; i++)
            order.Add(anywhere ? _stops[(_now + i * all / most) % all] : _stops[most < all ? (int)((i + 0.5f) * all / most) : i]);
        _stops.Clear();
        _stops.AddRange(order);
        _now = 0;
    }

    public TilePoint Tile => _tile;
    public Vector2 At => _stops[_now].At;
    public int Side => _stops[_now].Side;

    /// <summary>Rörelsens namn, eller "" för yrkets vanliga.</summary>
    public string Motion => _stops[_now].Motion;

    /// <summary>Fisken hänger på kroken. Den gör det tills hen går.</summary>
    public bool Caught => _caught;

    /// <summary>Hur långt framför fötterna något når, i världspixlar: verktygen är större på Storgården.</summary>
    private float Reach(float small, float big) => _big ? big : small;

    private Vector2 In(float x, float y) => new((_tile.X + x) * T, (_tile.Y + y) * T);

    private void FindStops()
    {
        switch (_map.TerrainAt(_tile))
        {
            case Terrain.Forest:
                for (int slot = 0; slot < GameMap.TreesPerTile && _slot < 0; slot++)
                    if (_map.TreeAt(_tile, slot) == TreeStage.Grown) _slot = slot;
                if (_slot >= 0) Beside(TerrainProps.TreeSpot(_tile, _slot).Foot, Reach(29, 41), "falla");
                break;
            case Terrain.Stony when TerrainProps.Stone(_tile) is var (foot, half):
                Beside(foot + new Vector2(0, 5), half * 0.72f + Reach(24, 30), "bryta");
                var first = _stops[0];
                _stops.Add(first with { At = InFront(first.Aim, foot.X - first.At.X, 4), Side = -first.Side });
                break;
            case Terrain.Meadow:
                foreach (float x in new[] { 0.10f, 0.36f, 0.62f }) _stops.Add(new Stop(In(x, 0.38f), 1, "meja", In(x, 0.38f)));
                foreach (float x in new[] { 0.90f, 0.64f, 0.38f }) _stops.Add(new Stop(In(x, 0.80f), -1, "meja", In(x, 0.80f)));
                break;
            case Terrain.RaspberryThicket:
                foreach (var (foot, scale, _) in TerrainProps.Bushes(_tile)) Picking(foot + new Vector2(0, 5), 34 * scale + 10);
                // Där grannbusken står för tätt syns hen inte. Då räcker det med buskens andra ställen.
                if (_stops.Exists(s => !Hidden(s))) _stops.RemoveAll(Hidden);
                break;
            case Terrain.PlumTree:
                var trunk = TerrainProps.PlumFoot(_tile);
                Beside(trunk + new Vector2(0, 3), Reach(20, 27), "skaka");
                _stops.Add(new Stop(InFront(trunk, -40, 14), -1, "plocka", trunk));
                _stops.Add(new Stop(InFront(trunk, 34, 18), 1, "plocka", trunk));
                break;
            case Terrain.ScrapHeap:
                Beside(TerrainProps.Heap(_tile) + new Vector2(0, 5), Reach(52, 56), "magnet");
                break;
            case Terrain.Field:
                TendField();
                break;
            default:
                Shore();
                break;
        }
    }

    /// <summary>
    /// Platsen aside åt höger om något och near framför det, som det ser ut i bilden. Lutar marken i sidled räcker det inte
    /// att stå lite närmare: den som står högre upp i backen hamnar bakom trädet hen hugger på.
    /// </summary>
    private static Vector2 InFront(Vector2 what, float aside, float near)
    {
        var at = what + new Vector2(aside, near);
        float wanted = Lay.Point(what).Y + near;
        for (int i = 0; i < 6; i++) at.Y += wanted - Lay.Point(at).Y;
        return at;
    }

    /// <summary>Vid en hallonbuske, på den sida och så långt fram att ingen annan buske står framför hen.</summary>
    private void Picking(Vector2 bush, float distance)
    {
        int near = bush.X >= WorldView.TileCenter(_tile).X ? 1 : -1;
        var (best, least) = (default(Stop), float.MaxValue);
        foreach (int side in new[] { near, -near })
        foreach (float aside in new[] { 1, 0.75f, 0.5f })
        foreach (int front in new[] { 4, 10, 17, 24, 32 })
        {
            var at = InFront(bush, -side * distance * aside, front);
            float cost = BehindBushes(at) + front * 0.004f + (1 - aside) * 0.2f + (side == near ? 0 : 0.02f);
            if (cost < least) (best, least) = (new Stop(at, side, "plocka", bush), cost);
        }
        _stops.Add(best);
    }

    private bool Hidden(Stop stop) => BehindBushes(stop.At) > 0.12f;

    /// <summary>Hur stor del av kroppen som har en hallonbuske framför sig när hen står på at. Kvistar kring stövlarna räknas inte.</summary>
    private float BehindBushes(Vector2 at)
    {
        var feet = Lay.Point(at);
        float half = Reach(15, 17), tall = Reach(50, 64), most = 0;
        var body = new Rect2(feet.X - half, feet.Y - tall, half * 2, tall * 0.8f);
        for (int dy = 0; dy <= 1; dy++)
        for (int dx = -1; dx <= 1; dx++)
        {
            var q = new TilePoint(_tile.X + dx, _tile.Y + dy);
            if (!_map.Inside(q) || _map.TerrainAt(q) != Terrain.RaspberryThicket) continue;
            foreach (var (foot, scale, pick) in TerrainProps.Bushes(q))
            {
                var (seen, bush) = (Lay.Point(foot), TerrainArt.Pick("hallon", pick));
                if (seen.Y <= feet.Y) continue;
                most = Mathf.Max(most, new Rect2(seen - bush.Foot * scale, bush.Size * scale).Intersection(body).Area / body.Area);
            }
        }
        return most;
    }

    /// <summary>På den sida av något där hen syns bäst, eller annars på den sida hen kom ifrån.</summary>
    private void Beside(Vector2 what, float distance, string motion)
    {
        int Hidden(int side)
        {
            var at = Lay.Point(InFront(what, -side * distance, 4));
            int trees = 0;
            for (int dy = 0; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                var q = new TilePoint(_tile.X + dx, _tile.Y + dy);
                if (!_map.Inside(q) || _map.TerrainAt(q) != Terrain.Forest) continue;
                for (int slot = 0; slot < GameMap.TreesPerTile; slot++)
                {
                    var (foot, scale) = TerrainProps.TreeSpot(q, slot);
                    var stage = _map.TreeAt(q, slot);
                    if (stage is TreeStage.Stump or TreeStage.Seedling || Lay.Point(foot).Y <= at.Y) continue;
                    if (Mathf.Abs(foot.X - at.X) < (stage == TreeStage.Grown ? 52 : 26) * scale) trees++;
                }
            }
            return trees;
        }
        int near = what.X >= WorldView.TileCenter(_tile).X ? 1 : -1;
        int side = Hidden(-near) < Hidden(near) ? -near : near;
        _stops.Add(new Stop(InFront(what, -side * distance, 4), side, motion, what));
    }

    private void TendField()
    {
        _ripe = _map.CropAt(_tile) == CropStage.Ripe;
        bool potato = _map.CropKindAt(_tile) == 1;
        if (!_ripe)
        {
            // Grödan som ska i jorden är husets recept; rutan vet bara vad som växte sist.
            potato = _person.Target >= 0 && _world.Match.State.Buildings[_person.Target].CurrentRecipe == 1;
            string sow = potato ? "satta" : "sa";
            foreach (float x in new[] { 0.12f, 0.40f, 0.68f }) _stops.Add(new Stop(In(x, 0.36f), 1, sow, In(x, 0.36f)));
            foreach (float x in new[] { 0.88f, 0.60f, 0.32f }) _stops.Add(new Stop(In(x, 0.80f), -1, sow, In(x, 0.80f)));
            return;
        }
        // En rad i taget, nerifrån, från vänster till höger framför raden.
        string reap = potato ? "hacka_jord" : "skorda";
        for (int row = 2; row >= 0; row--)
            foreach (float x in new[] { -0.04f, 0.28f, 0.60f }) _stops.Add(new Stop(In(x, (row + 0.85f) / 3) + new Vector2(0, 6), 1, reap, new Vector2(x, row)));
    }

    /// <summary>
    /// Vid strandkanten, där linan når ut i vattnet. Stranden följer det målade vattnet och inte rutorna, så
    /// platsen letas upp: så nära rutans mitt som det går, helst inte i vassen.
    /// </summary>
    private void Shore()
    {
        if (_world.Shores.TryGetValue((_tile, _big), out var known))
        {
            _stops.Add(new Stop(known.At, known.Side, "fiska", known.Bob));
            return;
        }
        float reach = Reach(45, 58) / T;
        Stop? best = null;
        float bestScore = float.MaxValue;
        foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
        {
            var water = new TilePoint(_tile.X + dx, _tile.Y + dy);
            if (!_map.Inside(water) || _map.TerrainAt(water) != Terrain.Water) continue;
            for (float t = 0; t < 1.3f && t < bestScore; t += 0.1f)
            for (float along = -0.9f; along < 0.95f; along += 0.2f)
            for (int side = -1; side <= 1; side += 2)
            {
                if (t + Mathf.Abs(along) * 0.5f >= bestScore) continue;
                var feet = new Vector2(_tile.X + 0.5f + dx * t + dy * along, _tile.Y + 0.5f + dy * t + dx * along);
                var bob = feet + new Vector2(side * reach, 0);
                if (_world.Field.Sample(bob, Ground.Water) < 0.56f || _world.Field.Sample(feet, Ground.Water) > 0.52f) continue;
                float score = t + Mathf.Abs(along) * 0.5f + (Reedy(feet) ? 1.2f : 0) + (Reedy(bob) ? 1 : 0);
                if (score >= bestScore) continue;
                (bestScore, best) = (score, new Stop(feet * T, side, "fiska", bob * T));
            }
        }
        if (best is not { } stop) return;
        var clear = new Vector2(0, ClearOfReeds(stop));
        stop = stop with { At = stop.At + clear, Aim = stop.Aim + clear };
        _stops.Add(stop);
        _world.Shores[(_tile, _big)] = (stop.At, stop.Side, stop.Aim);

        // Vassen står i vattenbrynet (TerrainProps.Reeds) och skymmer det som är strax ovanför den.
        bool Reedy(Vector2 p)
        {
            for (float down = 0; down < 0.5f; down += 0.12f)
            {
                var q = p + new Vector2(0, down);
                if (_world.Field.Sample(q, Ground.Water) is > 0.42f and < 0.62f && _world.Field.Noise(q, 11).X > 0.49f) return true;
            }
            return false;
        }
    }

    /// <summary>
    /// Så långt fram eller bakåt ska hen flytta sig för att flötet säkert ska ligga framför en vassrugg eller bakom den. En rugg sorteras vid
    /// sin mitt, men stråna är målade i flera led (_vass i art/terrain/smasaker.py): ett flöte mitt i den låg ovanpå strån som går ner i
    /// vattnet framför det.
    /// </summary>
    private float ClearOfReeds(Stop stop)
    {
        const float Rows = 4, Float = 5, Most = 12;
        var reeds = new List<(float Y, float Front)>();
        var tile = WorldView.TileAt(stop.Aim);
        for (int y = tile.Y - 1; y <= tile.Y + 1; y++)
        for (int x = tile.X - 1; x <= tile.X + 1; x++)
        {
            if (!_map.Inside(new TilePoint(x, y))) continue;
            foreach (var s in _world.StandingOn(new TilePoint(x, y)))
                if (Wind.IsReed(s.Material) && Mathf.Abs(s.Position.X - stop.Aim.X) < s.RegionRect.Size.X * s.Scale.X / 2 + Float)
                    reeds.Add((Lay.Point(s.Position).Y, Rows * s.Scale.Y * 2 + 1));
        }
        // Helst framåt: då syns både flötet och den som fiskar.
        for (int way = 1; way >= -1; way -= 2)
            for (float step = 0; step <= Most; step++)
            {
                var clear = new Vector2(0, step * way);
                float depth = Lay.Point(stop.At + clear).Y;
                if (reeds.Exists(r => depth > r.Y - 1 && depth < r.Y + r.Front)) continue;
                if (step == 0 || _world.Field.Sample((stop.Aim + clear) / T, Ground.Water) > 0.55f && _world.Field.Sample((stop.At + clear) / T, Ground.Water) < 0.53f) return clear.Y;
            }
        return 0;
    }

    // ---- Medan arbetet pågår ----

    /// <summary>Varje tick. Svarar med en rörelse som ska spelas en gång, eller null.</summary>
    public string? Tick(int tick)
    {
        if (_ticks == 0) Begin(_person.Timer);
        float done = 1 - _person.Timer / (float)_ticks;
        _now = Mathf.Clamp((int)(done * _stops.Count), 0, _stops.Count - 1);
        if (_ripe) _world.Reap(_tile, Mathf.Max(0, 2 - (int)(done * 3)), (int)(done * 9) % 3 * 0.32f);
        if (Motion != "fiska") return null;
        if (!_caught && (tick + _person.Id * 5) % 17 == 0) _world.Afloat.Ring(_stops[_now].Aim, 1, _person, _stops[_now].At);
        if (_caught || _person.Timer > CatchTicks) return null;
        _caught = true;
        _world.Afloat.Ring(_stops[_now].Aim, 1.5f, _person, _stops[_now].At);
        return "napp";
    }

    /// <summary>Rörelsen är framme vid sitt slag.</summary>
    public void Hit()
    {
        if (_ticks == 0) return;
        var stop = _stops[_now];
        var tip = stop.At + new Vector2(stop.Side * Reach(28, 38), 2);
        _hits++;
        switch (stop.Motion)
        {
            case "falla":
                _world.Effects.Chips(stop.Aim - new Vector2(stop.Side * 3, -4), Reach(15, 26), -stop.Side, 3);
                _world.Tremble(_tile, _slot, 0.022f, stop.Side);
                break;
            case "bryta":
                _world.Effects.Puff(tip, 4, 0.4f, exhaust: false);
                _world.Tremble(_tile, 0, 0.03f, stop.Side);
                break;
            case "meja" or "skorda":
                _world.Effects.Straws(tip, stop.Side, 4, dry: stop.Motion == "skorda");
                break;
            case "sa":
                _world.Effects.Seeds(stop.At + new Vector2(stop.Side * Reach(16, 24), 1), Reach(18, 34), stop.Side);
                break;
            case "satta" or "hacka_jord":
                _world.Effects.Puff(tip, 2, 0.32f, exhaust: false);
                break;
            case "magnet":
                _world.Effects.Puff(stop.Aim - new Vector2(stop.Side * 14, 0), 2, 0.3f, exhaust: false);
                _world.Tremble(_tile, 0, 0.02f, stop.Side);
                break;
            case "skaka":
                _world.Tremble(_tile, 0, 0.012f, stop.Side);
                if (_hits % 2 == 0) _world.Effects.Drop(stop.Aim + new Vector2((_hits * 37 % 90) - 45, 6 + _hits * 5 % 12), 74);
                break;
        }
    }
}
