using Godot;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.View;

/// <summary>
/// En ruta gärdsgård eller staket: en mittbit och en arm åt varje håll där grannrutan också är mur.
/// Skadad ritas med luckor och nedfallna stenar, sönderslagen som en ruin i gräset.
/// </summary>
public partial class WallView : Node2D
{
    private static readonly (string Part, int Dx, int Dy)[] Order = { ("n", 0, -1), ("mitt", 0, 0), ("o", 1, 0), ("v", -1, 0), ("s", 0, 1) };

    public Building Building { get; }
    private readonly GameState _state;
    private readonly string _kind;
    private readonly int _variant;
    private int _look = -1;
    private bool _selected;

    /// <summary>Kritstrecket runt rutan när muren är vald, räknat från rutans mitt.</summary>
    private readonly Vector2[] _ring;

    public WallView(Building building, GameState state)
    {
        Building = building;
        _state = state;
        _kind = building.Def.Id == "staket" ? "staket" : "mur";
        _variant = new TileRandom(building.Origin.X, building.Origin.Y, 9).Next() < 0.5f ? 0 : 1;
        Name = $"{building.Def.Id}_{building.Id}";
        Position = WorldView.TileCenter(building.Origin);
        _ring = ChalkRing.Line(new Rect2(-WorldView.Tile / 2f, -WorldView.Tile / 2f, WorldView.Tile, WorldView.Tile), building.Id);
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

    private bool Damaged => Building.Damage * 3 >= Building.Def.Wall;

    /// <summary>Allt utseendet beror på i ett tal, så att bilden bara ritas om när något har ändrats.</summary>
    public void Sync()
    {
        int look = (int)Building.Stage * 64 + (Damaged ? 32 : 0);
        for (int i = 0; i < Order.Length; i++)
            if (Order[i].Part == "mitt" || Joins(Order[i].Dx, Order[i].Dy)) look |= 1 << i;
        if (look == _look) return;
        _look = look;
        QueueRedraw();
    }

    private bool Joins(int dx, int dy)
    {
        var p = new TilePoint(Building.Origin.X + dx, Building.Origin.Y + dy);
        if (!_state.Map.Inside(p) || _state.Map.OccupantAt(p) is not (> 0 and var id)) return false;
        var other = _state.Buildings[id - 1];
        return other.Def.IsWall && other.Stage == BuildingStage.Done;
    }

    public override void _Draw()
    {
        if (_selected) ChalkRing.Stroke(this, _ring);
        switch (Building.Stage)
        {
            case BuildingStage.Ruined:
                Piece($"{_kind}_ruin_{_variant}");
                break;
            case BuildingStage.Done:
                string state = Damaged ? "skadad" : "hel";
                for (int i = 0; i < Order.Length; i++)
                    if ((_look & 1 << i) != 0) Piece($"{_kind}_{Order[i].Part}_{state}_{_variant}");
                break;
            default:
                Piece($"{_kind}_bygge");
                break;
        }
    }

    private void Piece(string name)
    {
        var s = TerrainArt.Get(name);
        DrawTextureRectRegion(s.Texture, new Rect2(-s.Foot, s.Size), s.Region);
    }
}
