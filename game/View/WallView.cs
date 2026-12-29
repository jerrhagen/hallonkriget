using System.Collections.Generic;
using Godot;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.View;

/// <summary>
/// En ruta gärdsgård eller staket: en mittbit och en arm åt varje håll där grannrutan också är mur.
/// Skadad ritas med luckor och nedfallna stenar, sönderslagen som en ruin i gräset. Stenarna rasar en och en när muren
/// får stryk, och under bygget läggs den varv för varv.
/// </summary>
public partial class WallView : Node2D
{
    private static readonly (string Part, int Dx, int Dy)[] Order = { ("n", 0, -1), ("mitt", 0, 0), ("o", 1, 0), ("v", -1, 0), ("s", 0, 1) };

    public Building Building { get; }
    private readonly GameState _state;
    private readonly string _kind;
    private readonly int _variant;
    private readonly EffectSprite _rubble;
    private int _look = -1, _damage, _holdUntil;
    private BuildingStage _stage;
    private float _shake;
    private bool _selected;

    /// <summary>Kritstrecket runt rutan när muren är vald, räknat från rutans mitt.</summary>
    private readonly Vector2[] _ring;

    private readonly WorldView _world;

    /// <summary>Hur mycket som är byggt av den, som det syns för den som tittar (Eyesight).</summary>
    private int _work;

    public WallView(Building building, GameState state, WorldView world)
    {
        Building = building;
        _world = world;
        _state = state;
        _kind = building.Def.Id == "staket" ? "staket" : "mur";
        _variant = new TileRandom(building.Origin.X, building.Origin.Y, 9).Next() < 0.5f ? 0 : 1;
        var look = world.Eyes.Of(building);
        (_damage, _stage, _work) = (look.Damage, look.Stage, look.WorkDone);
        _rubble = EffectArt.Pick(_kind == "staket" ? "brador" : "stenar", _variant * 0.6f);
        Name = $"{building.Def.Id}_{building.Id}";
        Position = WorldView.TileCenter(building.Origin);
        _ring = ChalkRing.Line(new Rect2(-WorldView.Tile / 2f, -WorldView.Tile / 2f, WorldView.Tile, WorldView.Tile), building.Id);
    }

    /// <summary>Hur hög muren står, i världspixlar, för slagskuggan (Shadows).</summary>
    public float Height => (_stage switch { BuildingStage.Ruined => 0, BuildingStage.Done => Broken switch { 0 => 1, 1 => 0.75f, 2 => 0.45f, _ => 0.25f }, _ => Built }) * (_kind == "staket" ? 34 : 26);

    /// <summary>Bitarna som muren består av, på marken: från rutans mitt ut till varje granne som också är mur.</summary>
    public IEnumerable<(Vector2 From, Vector2 To)> Runs
    {
        get
        {
            var at = WorldView.TileCenter(Building.Origin);
            yield return (at - new Vector2(12, 0), at + new Vector2(12, 0));
            for (int i = 0; i < Order.Length; i++)
                if (Order[i].Part != "mitt" && _look >= 0 && (_look & 1 << i) != 0) yield return (at, at + new Vector2(Order[i].Dx, Order[i].Dy) * WorldView.Tile / 2);
        }
    }

    public bool Selected
    {
        get => _selected;
        set
        {
            if (_selected == value) return;
            _selected = value;
            QueueRedraw();
        }
    }

    /// <summary>Hur illa det är, 0 till 3: först rasar mitten, sedan ena sidan med det som ligger i gräset, sedan allt.</summary>
    private int Broken => _damage <= 0 ? 0 : Mathf.Clamp(1 + _damage * 3 / Mathf.Max(1, Building.Def.Wall), 1, 3);

    /// <summary>Skottet är på väg: vänta med att visa skadan tills det har landat, eller till det här ticket.</summary>
    public void Hold(int tick) => _holdUntil = tick;

    /// <summary>Vedträet slog ner, eller traktorn körde på. Skadan är den muren hade när slaget räknades.</summary>
    public void Land(int damage, BuildingStage stage)
    {
        (_damage, _stage, _shake) = (damage, stage, 0.35f);
        if (damage >= Building.Damage) _holdUntil = 0;
        Sync();
    }

    public void Advance(float seconds)
    {
        if (_shake <= 0) return;
        _shake = Mathf.Max(0, _shake - seconds);
        Position = WorldView.TileCenter(Building.Origin) + new Vector2(Mathf.Sin(_shake * 70) * 9 * _shake, 0);
    }

    /// <summary>Allt utseendet beror på i ett tal, så att bilden bara ritas om när något har ändrats.</summary>
    public void Sync()
    {
        // En mur som revs medan den byggdes rasar från så långt som den hade kommit (WorldView.ClearDemolished), inte som en hel
        if (Building.Demolished && _stage == BuildingStage.Construction) return;
        var now = _world.Eyes.Of(Building);
        if (_state.TickCount >= _holdUntil) (_damage, _stage) = (now.Damage, now.Stage);
        _work = now.WorkDone;
        int broken = _stage == BuildingStage.Ruined ? 4 : _stage == BuildingStage.Done ? Broken : 0;
        if (broken > _broken && _look >= 0 && !_world.Eyes.IsNews(Building.Origin)) Tumble(_world, 3 + 4 * (broken - _broken));
        _broken = broken;
        int look = (int)_stage * 256 + broken * 32 + (_stage == BuildingStage.Construction ? (int)(Built * 14) * 8192 : 0);
        for (int i = 0; i < Order.Length; i++)
            if (Order[i].Part == "mitt" || Joins(Order[i].Dx, Order[i].Dy)) look |= 1 << i;
        if (look == _look) return;
        _look = look;
        QueueRedraw();
    }

    private int _broken;

    /// <summary>Hur mycket av muren som är lagt, 0 till 1.</summary>
    private float Built => Building.Def.BuildTicks == 0 ? 0 : _work / (float)Building.Def.BuildTicks;

    /// <summary>Hur mycket som finns att riva: allt av en färdig mur, och det som är lagt av en som byggs.</summary>
    public float Laid => _stage == BuildingStage.Construction ? Built : 1;

    /// <summary>Stenar eller spjälor rasar ur muren.</summary>
    public void Tumble(WorldView world, int count = 9)
    {
        var at = WorldView.TileCenter(Building.Origin) + new Vector2(0, 14);
        world.Life.Burst(_kind == "staket" ? "brada" : "sten", at, 30, count);
        world.Effects.Thud(at, 0.9f, splinters: _kind == "staket");
    }

    private bool Joins(int dx, int dy)
    {
        var p = new TilePoint(Building.Origin.X + dx, Building.Origin.Y + dy);
        var map = _world.Eyes.Map;
        if (!map.Inside(p) || map.OccupantAt(p) is not (> 0 and var id)) return false;
        var other = _state.Buildings[id - 1];
        return other.Def.IsWall && _world.Eyes.Of(other).Stage == BuildingStage.Done;
    }

    public override void _Draw()
    {
        if (_selected) ChalkRing.Stroke(this, _ring);
        switch (_stage)
        {
            case BuildingStage.Ruined:
                Piece($"{_kind}_ruin_{_variant}");
                break;
            case BuildingStage.Done:
                int broken = Broken;
                // Mitten går först, sedan den ena sidan och till sist den andra.
                for (int i = 0; i < Order.Length; i++)
                    if ((_look & 1 << i) != 0 && Follow(Order[i].Part)) Piece($"{_kind}_{Order[i].Part}_{(broken > (Order[i].Part switch { "mitt" => 0, "o" or "n" => 1, _ => 2 }) ? "skadad" : "hel")}_{_variant}");
                if (broken < 2) break;
                DrawSetTransform(new Vector2(broken == 2 ? 8 : -4, 24));
                EffectArt.Draw(this, _rubble, Colors.White);
                break;
            default:
                Piece($"{_kind}_bygge");
                // Varv för varv nerifrån
                for (int i = 0; i < Order.Length; i++)
                    if ((_look & 1 << i) != 0 && Follow(Order[i].Part)) Piece($"{_kind}_{Order[i].Part}_hel_{_variant}", Mathf.Clamp(Built * 1.05f, 0, 1));
                break;
        }
    }

    // Ytan som alla bitarna är ritade på (H och CY i art/terrain/murar.py), räknad från rutans mitt. I arket är det tomma bortskuret.
    private const float Top = -116, Tall = 196;

    /// <summary>
    /// Armen följer marken ut till rutans kant, där grannens arm tar vid: i sidled skjuvas den efter lutningen, och
    /// i höjdled sträcks eller kortas den, eftersom en backe upp från betraktaren syns kortare (Relief).
    /// </summary>
    private bool Follow(string part)
    {
        const float half = WorldView.Tile / 2f;
        var at = WorldView.TileCenter(Building.Origin);
        float here = Lay.Height(at);
        var t = Transform2D.Identity;
        switch (part)
        {
            case "o": t.X = new Vector2(1, (here - Lay.Height(at + new Vector2(half, 0))) / half); break;
            case "v": t.X = new Vector2(1, (Lay.Height(at - new Vector2(half, 0)) - here) / half); break;
            case "n": t.Y = new Vector2(0, 1 + (Lay.Height(at - new Vector2(0, half)) - here) / half); break;
            case "s": t.Y = new Vector2(0, 1 - (Lay.Height(at + new Vector2(0, half)) - here) / half); break;
        }
        DrawSetTransformMatrix(t);
        return true;
    }

    /// <summary>En bit av muren. share är hur stor del av den som syns, räknat nerifrån.</summary>
    private void Piece(string name, float share = 1)
    {
        if (share <= 0.02f) return;
        var s = TerrainArt.Get(name);
        float hidden = Mathf.Max(0, Top + Tall * (1 - share) + s.Foot.Y), left = s.Size.Y - hidden;
        if (left <= 0) return;
        DrawTextureRectRegion(s.Texture, new Rect2(-s.Foot + new Vector2(0, hidden), new Vector2(s.Size.X, left)),
            new Rect2(s.Region.Position + new Vector2(0, hidden * 2), new Vector2(s.Region.Size.X, left * 2)));
    }
}
