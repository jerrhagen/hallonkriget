using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.View;

/// <summary>
/// Det Algot och Holger lämnar efter sig på marken: vedslungorna (GameState.Slings) och sakerna de tappade när de gick hem
/// (GameState.LostThings). Hos en annan gård syns de när rutan syns. Det är inget pynt.
/// </summary>
public sealed class HeroGear
{
    private readonly WorldView _world;
    private readonly Node2D _objects;
    private readonly List<Slingshot> _slings = new();
    private readonly List<LostThing> _things = new();

    public HeroGear(WorldView world, Node2D objects) => (_world, _objects) = (world, objects);

    /// <summary>Efter varje tick: nya ställs ut, och de som är borta tas in.</summary>
    public void Sync()
    {
        var state = _world.Match.State;
        foreach (var s in state.Slings)
        {
            var view = _slings.Find(v => v.Stands && v.Owner == s.Owner && v.Tile == s.Tile);
            if (view is null) Lay(_slings, view = new Slingshot(_world, s.Owner, s.Tile));
            view.Seen = _world.Eyes.Sees(s.Tile);
            view.Tighten(state.TickCount, s.BuiltAt, s.LastThrowAt);
        }
        foreach (var t in state.LostThings)
        {
            var view = _things.Find(v => v.Thing == t.Thing && v.Tile == t.Tile);
            if (view is null) Lay(_things, view = new LostThing(state.Data.Heroes.Pocket[t.Thing].Id, t.Thing, t.Tile));
            (view.Seen, view.LastSeen) = (_world.Eyes.Sees(t.Tile), state.TickCount);
        }
        foreach (var v in _things)
            if (v.LastSeen != state.TickCount) v.Taken();
        // En slunga som är borta utan att någon händelse har sagt det: repriser som spolas
        foreach (var v in _slings)
            if (v.Stands && !state.Slings.Any(s => s.Owner == v.Owner && s.Tile == v.Tile)) v.Fall(1);
    }

    private void Lay<T>(List<T> list, T view) where T : Node2D
    {
        list.Add(view);
        _objects.AddChild(view);
    }

    public void Threw(GameEvent e)
    {
        var sling = _slings.Find(v => v.Stands && v.Owner == e.Player);
        sling?.Throw(e.Target >= 0 ? _world.ViewOf(e.Target) : null, WorldView.TileCenter(e.At));
    }

    public void Down(GameEvent e)
    {
        var sling = _slings.Find(v => v.Stands && v.Owner == e.Player && v.Tile == e.At);
        // Bort från den som välte den
        sling?.Fall(_world.ViewOf(e.Person) is { } by && by.Position.X > sling.Position.X ? -1 : 1);
    }

    public void Advance(float seconds, float zoom)
    {
        for (int i = _slings.Count - 1; i >= 0; i--)
        {
            if (_slings[i].Advance(seconds)) continue;
            _slings[i].QueueFree();
            _slings.RemoveAt(i);
        }
        for (int i = _things.Count - 1; i >= 0; i--)
        {
            if (_things[i].Advance(seconds, zoom)) continue;
            _things[i].QueueFree();
            _things.RemoveAt(i);
        }
    }

    public void AddCasts(Stamps casts, Rect2 near)
    {
        foreach (var s in _slings)
            if (s.Visible && s.Stands && near.HasPoint(s.Position)) casts.Add(s.Position, Vector2.One, new Color(30, 74, 1, 0));
        foreach (var t in _things)
            if (t.Visible && near.HasPoint(t.Position)) casts.Add(t.Position, Vector2.One, new Color(46, 24, 3, 0));
    }
}

/// <summary>Algots vedslunga: en klyka som spänns av sig själv och kastar ett vedträ åt gången (art/platser/saker.py).</summary>
public sealed partial class Slingshot : Node2D
{
    /// <summary>Så många tick före nästa kast är gummit draget, och så länge är det slappt efteråt.</summary>
    private const int Loose = 5;

    /// <summary>Så långt till höger om rutans mitt: han står själv på rutan när han bygger den.</summary>
    public const float BesideHim = 64;
    private const float Rises = 0.45f, Falls = 0.35f, Lies = 4, Fades = 0.8f, Top = 74;

    private readonly WorldView _world;
    private readonly Node2D _tilts = new();
    private readonly Sprite2D[] _frames = { PlaceArt.Node("slunga_vilar"), PlaceArt.Node("slunga_spand"), PlaceArt.Node("slunga_slapp") };
    private float _age, _down = -1, _way = 1;

    public byte Owner { get; }
    public TilePoint Tile { get; }
    public bool Seen { get; set; } = true;
    public bool Stands => _down < 0;

    public Slingshot(WorldView world, byte owner, TilePoint tile)
    {
        (_world, Owner, Tile) = (world, owner, tile);
        Position = WorldView.TileCenter(tile) + new Vector2(BesideHim, 6);
        AddChild(_tilts);
        foreach (var f in _frames) _tilts.AddChild(f);
        Show(0);
    }

    private void Show(int frame)
    {
        for (int i = 0; i < _frames.Length; i++) _frames[i].Visible = i == frame;
    }

    /// <summary>Vilken bild som visas: slapp just efter ett kast, sedan spänd mot nästa.</summary>
    public void Tighten(int now, int built, int thrown)
    {
        if (!Stands) return;
        if (thrown >= 0) Show(now - thrown < Loose ? 2 : 1);
        else Show(now - built < 2 * Loose ? 0 : 1);
    }

    /// <summary>Vedträet går i väg mot den som träffas, eller mot rutan där det slår ner.</summary>
    public void Throw(PersonView? victim, Vector2 at)
    {
        var to = victim?.Position ?? at;
        _way = to.X < Position.X ? -1 : 1;
        _tilts.Scale = new Vector2(_way, 1);
        Show(2);
        if (!Visible || !Seen) return;
        Audio.GameAudio.Hear("slangbella", Position, Audio.SoundKind.Combat);
        _world.Effects.Shoot(Missile.Wood, Position, Top, to, victim is null ? 0 : 26, () => _world.MissileLanded(Missile.Wood, to, victim is null ? Array.Empty<PersonView>() : new[] { victim }));
    }

    /// <summary>Den ramlar, åt höger (1) eller vänster (-1), och ligger kvar en stund.</summary>
    public void Fall(float way)
    {
        if (!Stands) return;
        (_down, _way) = (0, way);
        _tilts.Scale = Vector2.One;
        Show(0);
    }

    public bool Advance(float seconds)
    {
        Visible = Seen;
        if (Stands)
        {
            _age += seconds;
            float up = Mathf.Min(1, _age / Rises);
            _tilts.Scale = new Vector2(_way, 0.35f + 0.65f * Mathf.Sin(up * Mathf.Pi * 0.5f));
            return true;
        }
        bool fell = _down >= Falls;
        _down += seconds;
        float t = Mathf.Min(1, _down / Falls);
        _tilts.Rotation = _way * t * t * 1.42f;
        if (!fell && t >= 1 && Visible)
        {
            _world.Effects.Thud(Position + new Vector2(_way * 40, 0), 1.1f);
            Audio.GameAudio.Hear("vedtra", Position, Audio.SoundKind.Combat);
        }
        Modulate = new Color(1, 1, 1, Mathf.Clamp((Falls + Lies + Fades - _down) / Fades, 0, 1));
        return _down < Falls + Lies + Fades;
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
