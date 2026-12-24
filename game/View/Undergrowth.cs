using System;
using System.Collections.Generic;
using Godot;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.View;

/// <summary>
/// Det som växer framför folk ska inte dölja dem. Hallonbuskar, säd och högt gräs trycks ner där någon går eller slåss
/// bakom dem, och reser sig sakta efteråt. Ett träd går inte att trycka ner: av det blir bara tuschen kvar, som en bild
/// ingen har hunnit måla (vaxt_skiss.gdshader). Bara utseende.
///
/// Vad som skymmer vad avgörs i bilden, där marken är lyft efter höjden (Lay): en buske i en sänka når inte upp
/// framför den som står på kullen bakom.
/// </summary>
public sealed class Undergrowth
{
    /// <summary>Så fort trycks det ner, och så sakta reser det sig, per sekund.</summary>
    private const float Down = 5, Up = 0.9f;

    /// <summary>Så många rutor nedanför någon kan det stå något som når upp framför hen: granarna är två och en halv ruta höga.</summary>
    private const int Reach = 2;

    private sealed class Plant
    {
        public Sprite2D Sprite = null!;
        public ShaderMaterial? Material;
        public Vector2 Scale;
        public float Amount;

        /// <summary>Så stor del av höjden som får stå kvar för att den som är bakom ska synas från knäna och upp.</summary>
        public float Low = 1, Wanted = 1;
        public int Side, Seen;
        public bool Tall;

        /// <summary>Bredden som en rad säd skjuvas över för att följa marken (Lay.Stand). Noll för det som står rakt.</summary>
        public float Lean;
    }

    private readonly GameMap _map;
    private readonly Func<TilePoint, int, Sprite2D?> _standing;
    private readonly Dictionary<(TilePoint Tile, int Index), Plant> _plants = new();
    private readonly List<(TilePoint, int)> _over = new();
    private int _tick;

    /// <summary>standing ger det som står på en ruta, i ordning, eller null när det inte finns fler.</summary>
    public Undergrowth(GameMap map, Func<TilePoint, int, Sprite2D?> standing) => (_map, _standing) = (map, standing);

    /// <summary>Varje tick: vilka växter står framför någon som syns i bilden?</summary>
    public void Tick(IEnumerable<PersonView> people, Rect2 view)
    {
        _tick++;
        foreach (var p in people)
        {
            if (!p.Visible || !view.HasPoint(p.Position)) continue;
            // Kroppen utan fötterna: strån kring stövlarna döljer ingen
            var feet = Lay.Point(p.Position);
            var body = new Rect2(feet.X - p.FootWidth * 0.4f, feet.Y - p.Tall, p.FootWidth * 0.8f, p.Tall * 0.72f);
            var tile = WorldView.TileAt(p.Position);
            for (int dy = 0; dy <= Reach; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                var at = new TilePoint(tile.X + dx, tile.Y + dy);
                if (!_map.Inside(at) || !Grows(_map.TerrainAt(at))) continue;
                for (int i = 0; _standing(at, i) is { } sprite; i++)
                    if (sprite.Material is not null && Lay.Point(sprite.Position) is var foot && foot.Y > feet.Y) Hide(at, i, sprite, foot, body, feet.Y, p);
            }
        }
    }

    private static bool Grows(Terrain t) => t is Terrain.Forest or Terrain.RaspberryThicket or Terrain.PlumTree or Terrain.Field or Terrain.Meadow or Terrain.Bog or Terrain.Water;

    /// <summary>foot är var växten står i bilden, body den som står bakom och feet var hens fötter är i höjdled.</summary>
    private void Hide(TilePoint tile, int index, Sprite2D sprite, Vector2 foot, Rect2 body, float feet, PersonView who)
    {
        bool known = _plants.TryGetValue((tile, index), out var plant);
        var scale = known ? plant!.Scale : sprite.Scale;
        var size = sprite.RegionRect.Size * scale;
        // Kronan och buskens kanter är glesa, så ramen dras in
        var cover = new Rect2(foot + sprite.Offset * scale, size).GrowIndividual(-size.X * 0.14f, -size.Y * 0.10f, -size.X * 0.14f, 0);
        if (!cover.Intersects(body)) return;
        if (!known) _plants[(tile, index)] = plant = new Plant { Scale = scale, Tall = size.Y > WorldView.Tile * 0.95f, Lean = _map.TerrainAt(tile) == Terrain.Field ? WorldView.Tile : 0 };
        float height = Mathf.Clamp((foot.Y - feet + who.Tall * 0.32f) / size.Y, 0.24f, 0.8f);
        plant!.Wanted = plant.Seen == _tick ? Mathf.Min(plant.Wanted, height) : height;
        plant.Side = who.Position.X < sprite.Position.X ? 1 : -1;
        plant.Seen = _tick;
    }

    public void Advance(float seconds)
    {
        if (_plants.Count == 0) return;
        foreach (var (key, plant) in _plants)
        {
            bool hides = _tick - plant.Seen <= 1;
            float amount = Mathf.MoveToward(plant.Amount, hides ? 1 : 0, seconds * (hides ? Down : Up));
            var sprite = _standing(key.Tile, key.Index);
            if (sprite is null || amount <= 0 && !hides) _over.Add(key);
            // Rutan ritas om när något på den växer: den nya bilden ska vara lika nedtryckt som den gamla
            float low = Mathf.MoveToward(plant.Low, plant.Wanted, seconds * 2);
            if (sprite is null || amount == plant.Amount && low == plant.Low && sprite == plant.Sprite) continue;
            plant.Low = low;
            (plant.Amount, plant.Sprite) = (amount, sprite);
            Bend(plant, sprite);
        }
        foreach (var key in _over) _plants.Remove(key);
        _over.Clear();
    }

    private static void Bend(Plant plant, Sprite2D sprite)
    {
        float t = Mathf.SmoothStep(0, 1, plant.Amount);
        if (plant.Tall)
        {
            // Alfa är signalen till shadern: färgen lyfts bort och tuschen stannar
            if (plant.Amount > 0 && plant.Material is null && sprite.Material is ShaderMaterial own) (plant.Material, sprite.Material) = (own, Wind.Sketched(own));
            else if (plant.Amount > 0 && plant.Material is { } known) sprite.Material = Wind.Sketched(known);
            else if (plant.Amount <= 0 && plant.Material is { } painted) sprite.Material = painted;
            sprite.SelfModulate = new Color(1, 1, 1, 1 - t);
            return;
        }
        // Viker sig bort från den som står där
        sprite.Scale = plant.Scale * new Vector2(1 + 0.06f * t, 1 - (1 - plant.Low) * t);
        sprite.Skew = 0.4f * plant.Low * plant.Side * t;
        // Den som böjs har flyttats tillbaka till den platta marken, och ska upp igen.
        Lay.Stand(sprite, plant.Lean);
    }
}
