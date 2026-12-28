using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Sim.Economy;

namespace Hallonkriget.Game.View;

/// <summary>Det som någon har tappat ligger kvar i gräset tills någon plockar upp det.</summary>
public partial class WorldView
{
    private readonly Dictionary<int, GoodsPile> _dropped = new();

    private void SyncDropped()
    {
        var dropped = _match.State.Dropped;
        if (dropped.Count == 0 && _dropped.Count == 0) return;
        foreach (var d in dropped)
        {
            if (!_dropped.TryGetValue(d.Id, out var pile))
            {
                _dropped[d.Id] = pile = new GoodsPile(_match.Data.Goods[d.Good].Id, TileCenter(d.Tile) + new Vector2(16, 14));
                _objects.AddChild(pile);
            }
            pile.SetCount(d.Count);
            if (Eyes.IsOn) pile.Visible = Eyes.Sees(d.Tile);
        }
        foreach (int id in _dropped.Keys.Where(id => !dropped.Any(d => d.Id == id)).ToList())
        {
            _dropped[id].QueueFree();
            _dropped.Remove(id);
        }
    }

    /// <summary>Det som ligger på marken under musen, eller null.</summary>
    public DroppedGood? DroppedAt(Vector2 world) => _match.State.Dropped.FirstOrDefault(d => Eyes.Sees(d.Tile) && (TileCenter(d.Tile) + new Vector2(16, 4)).DistanceTo(world) < 34);
}
