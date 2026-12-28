using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.View;

/// <summary>
/// Det Algot och Holger lämnar efter sig på marken: vedmanglarna (GameState.Slings) och sakerna de tappade när de gick hem
/// (GameState.LostThings). Hos en annan gård syns de när rutan syns. Det är inget pynt.
/// </summary>
public sealed class HeroGear
{
    private readonly WorldView _world;
    private readonly Node2D _objects;
    private readonly List<Mangle> _mangles = new();
    private readonly List<LostThing> _things = new();

    public HeroGear(WorldView world, Node2D objects) => (_world, _objects) = (world, objects);

    /// <summary>Efter varje tick: nya ställs ut, och de som är borta tas in.</summary>
    public void Sync()
    {
        var state = _world.Match.State;
        foreach (var s in state.Slings)
        {
            var view = _mangles.Find(v => v.Stands && v.Owner == s.Owner && v.Tile == s.Tile);
            if (view is null) Lay(_mangles, view = new Mangle(_world, s));
            view.Seen = _world.Eyes.Sees(s.Tile);
            view.Sync(state.TickCount, s.LastThrowAt);
        }
        foreach (var t in state.LostThings)
        {
            var view = _things.Find(v => v.Thing == t.Thing && v.Tile == t.Tile);
            if (view is null) Lay(_things, view = new LostThing(state.Data.Heroes.Pocket[t.Thing].Id, t.Thing, t.Tile));
            (view.Seen, view.LastSeen) = (_world.Eyes.Sees(t.Tile), state.TickCount);
        }
        foreach (var v in _things)
            if (v.LastSeen != state.TickCount) v.Taken();
        // En mangel som är borta utan att någon händelse har sagt det: repriser som spolas
        foreach (var v in _mangles)
            if (v.Stands && !state.Slings.Any(s => s.Owner == v.Owner && s.Tile == v.Tile)) v.Fall(1);
    }

    private void Lay<T>(List<T> list, T view) where T : Node2D
    {
        list.Add(view);
        _objects.AddChild(view);
    }

    public void Threw(GameEvent e)
    {
        var mangle = _mangles.Find(v => v.Stands && v.Owner == e.Player);
        mangle?.Throw(e.Target >= 0 ? _world.ViewOf(e.Target) : null, WorldView.TileCenter(e.At));
    }

    /// <summary>Någon välte den, eller så är stenen nere och tiden ute.</summary>
    public void Down(GameEvent e)
    {
        if (_mangles.Find(v => v.Stands && v.Owner == e.Player && v.Tile == e.At) is not { } mangle) return;
        if (e.Person < 0) mangle.Stop();
        // Bort från den som välte den
        else mangle.Fall(_world.ViewOf(e.Person) is { } by && by.Position.X > mangle.Position.X ? -1 : 1);
    }

    public void Advance(float seconds, float zoom)
    {
        for (int i = _mangles.Count - 1; i >= 0; i--)
        {
            if (_mangles[i].Advance(seconds)) continue;
            _mangles[i].QueueFree();
            _mangles.RemoveAt(i);
        }
        for (int i = _things.Count - 1; i >= 0; i--)
        {
            if (_things[i].Advance(seconds, zoom)) continue;
            _things[i].QueueFree();
            _things.RemoveAt(i);
        }
    }

    /// <summary>Manglarnas skuggor på ljuskartan. Svarar om det blev någon.</summary>
    public bool AddShadows(Rid on, Rect2 near)
    {
        bool any = false;
        foreach (var m in _mangles)
            if (m.Visible && near.HasPoint(m.Position)) any |= m.AddShadow(on);
        return any;
    }

    public void AddCasts(Stamps casts, Rect2 near)
    {
        foreach (var t in _things)
            if (t.Visible && near.HasPoint(t.Position)) casts.Add(t.Position, Vector2.One, new Color(46, 24, 3, 0));
    }
}

/// <summary>
/// Saken ur fickan, där han tappade den. Samma bild som på knappen, så att den känns igen, och den blir större när kartan ses på långt
/// håll. Den ligger still och ser likadan ut hela dygnet.
/// </summary>
public sealed partial class LostThing : Node2D
{
    private const float Size = 52, Least = 26;

    private readonly Sprite2D _picture;
    private bool _taken;
    private float _shows;

    public int Thing { get; }
    public TilePoint Tile { get; }
    public bool Seen { get; set; } = true;
    public int LastSeen { get; set; }

    public LostThing(string id, int thing, TilePoint tile)
    {
        (Thing, Tile) = (thing, tile);
        Position = WorldView.TileCenter(tile);
        var picture = Pictures.Get($"res://art/ui/knep_{id}.png");
        AddChild(_picture = new Sprite2D { Texture = picture, Centered = false, Offset = new Vector2(-picture.GetWidth() / 2f, -picture.GetHeight() * 0.94f), Material = Daylight.Untouched, TextureFilter = TextureFilterEnum.LinearWithMipmaps });
    }

    public void Taken() => _taken = true;

    public bool Advance(float seconds, float zoom)
    {
        Visible = Seen;
        _shows = Mathf.MoveToward(_shows, _taken ? 0 : 1, seconds * 4);
        float size = Mathf.Max(Size, Least / Mathf.Max(0.05f, zoom));
        _picture.Scale = Vector2.One * (size / _picture.Texture.GetWidth() * (0.6f + 0.4f * _shows));
        _picture.Modulate = new Color(1, 1, 1, _shows);
        return !_taken || _shows > 0;
    }
}
