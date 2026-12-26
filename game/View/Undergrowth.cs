using System;
using System.Collections.Generic;
using Godot;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.View;

/// <summary>
/// Det som växer framför folk ska inte dölja dem. Den som går eller slåss bakom ett hallonsnår får revorna att böjas undan åt
/// sidorna (Thicket), säd och högt gräs läggs ner i en fåra (Straw), och av ett träd blir bara tuschen kvar, som en bild
/// ingen har hunnit måla (vaxt_skiss.gdshader). Träden framför en dörr, och framför hela det hus spelaren
/// har valt, gör likadant. Bara utseende.
/// </summary>
public sealed class Undergrowth
{
    /// <summary>Så många rutor nedanför någon kan det stå något som når upp framför hen: granarna är två och en halv ruta höga.</summary>
    private const int Reach = 2;

    /// <summary>Så länge väntar en växt innan den reser sig, så att den som kliver fram och tillbaka i ett slag inte får den att vela.</summary>
    private const float Patience = 0.35f;

    /// <summary>Dörren och trappan, i punkter på kartan.</summary>
    private const float DoorWidth = 92, DoorHeight = 118;

    /// <summary>Så långt går någon innan öppningen följer med, i punkter på kartan.</summary>
    private const float Slack = 4;

    /// <summary>Så långt framför den som går börjar det vika undan.</summary>
    private const float Ahead = 8;

    private sealed class Someone
    {
        public PersonView Who = null!;
        public float X, Heading, Below, Wait;
        public bool Behind;
    }

    private sealed class Plant
    {
        public Sprite2D? Sprite;
        public YieldingPlant? Yielding;
        public ShaderMaterial? Painted;
        public float Sketched;

        /// <summary>Så länge till står den framför en dörr eller det valda huset.</summary>
        public float Front;
        public readonly List<Someone> Behind = new();
    }

    /// <summary>Stråna som ligger kvar på marken där någon har gått i säden. Ska ligga under allt som står.</summary>
    public LaidStraw Laid { get; } = new();

    private readonly GameMap _map;
    private readonly Func<TilePoint, int, Sprite2D?> _standing;
    private readonly Dictionary<(TilePoint Tile, int Index), Plant> _plants = new();
    private readonly List<(TilePoint, int)> _over = new();
    private readonly List<Opening> _openings = new();

    /// <summary>Huset som är valt. Träden framför hela det blir tusch, och inte bara de framför dörren.</summary>
    public Building? Chosen { get; set; }

    /// <summary>standing ger det som står på en ruta, i ordning, eller null när det inte finns fler.</summary>
    public Undergrowth(GameMap map, Func<TilePoint, int, Sprite2D?> standing) => (_map, _standing) = (map, standing);

    /// <summary>Varje tick: vilka växter står framför någon, eller en dörr, som syns i bilden?</summary>
    public void Tick(IEnumerable<PersonView> people, IReadOnlyList<BuildingView> houses, Rect2 view)
    {
        foreach (var plant in _plants.Values)
        foreach (var s in plant.Behind) s.Behind = false;
        foreach (var p in people)
        {
            if (!p.Visible || !view.HasPoint(p.Position)) continue;
            // Kroppen utan fötterna: strån kring stövlarna döljer ingen. Lite bredare än hen är, så att växten hinner undan
            // Vad som skymmer vad avgörs i bilden, där marken är lyft efter höjden (Lay): en buske i en sänka når inte upp
            // framför den som står på kullen bakom.
            float half = p.FootWidth * 0.4f + 14;
            var feet = Lay.Point(p.Position);
            var body = new Rect2(feet.X - half, feet.Y - p.Tall, half * 2, p.Tall * 0.72f);
            var tile = WorldView.TileAt(p.Position);
            for (int dy = 0; dy <= Reach; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                var at = new TilePoint(tile.X + dx, tile.Y + dy);
                if (!_map.Inside(at) || _map.TerrainAt(at) is var terrain && !Grows(terrain)) continue;
                for (int i = 0; _standing(at, i) is { } sprite; i++)
                    if (!Wind.IsStill(sprite.Material) && Lay.Point(sprite.Position) is var foot && foot.Y > feet.Y && Covers(sprite, foot, body, terrain == Terrain.RaspberryThicket)) Note((at, i), p);
            }
        }
        const float T = WorldView.Tile;
        // Dörren ska synas på varje hus: där går folk ut och in, och där ser man vad huset är.
        foreach (var h in houses)
        {
            if (h.Building is not { Demolished: false } b || b.Def.IsWall) continue;
            var sill = new Vector2(b.Entrance.X + 0.5f, b.Entrance.Y) * T;
            if (view.HasPoint(sill)) Uncover(new Rect2(Lay.Point(sill) - new Vector2(DoorWidth / 2, DoorHeight), DoorWidth, DoorHeight), b.Entrance.X, b.Entrance.X, b.Entrance.Y);
        }
        if (Chosen is { Demolished: false } house)
        {
            var (from, wide, high) = (house.Origin, house.Def.Width, house.Def.Height);
            var foot = Lay.Point(new Vector2(from.X, from.Y + high) * T);
            Uncover(new Rect2(foot - new Vector2(0, high * T * 0.9f), wide * T, high * T * 0.9f), from.X, from.X + wide - 1, from.Y + high);
        }
    }

    /// <summary>Träden som täcker front i bilden blir tusch. De står i raderna från below och nedåt, från rutan left till right eller precis bredvid.</summary>
    private void Uncover(Rect2 front, int left, int right, int below)
    {
        for (int y = below; y <= below + Reach; y++)
        for (int x = left - 1; x <= right + 1; x++)
        {
            var at = new TilePoint(x, y);
            if (!_map.Inside(at) || !Grows(_map.TerrainAt(at))) continue;
            for (int i = 0; _standing(at, i) is { } sprite; i++)
            {
                if (Wind.IsStill(sprite.Material) || !IsTree(sprite) || !Covers(sprite, Lay.Point(sprite.Position), front, thicket: false)) continue;
                if (!_plants.TryGetValue((at, i), out var plant)) _plants[(at, i)] = plant = new Plant();
                plant.Front = Patience;
            }
        }
    }

    /// <summary>Träden ligger i samma ark som snåren.</summary>
    private static bool IsTree(Sprite2D sprite) => !Thicket.Is(sprite) && sprite.Texture == TerrainArt.Get("gran_full_0").Texture;

    private static bool Grows(Terrain t) =>
        t is Terrain.Forest or Terrain.RaspberryThicket or Terrain.PlumTree or Terrain.Field or Terrain.Meadow or Terrain.Bog or Terrain.Water or Terrain.Stony or Terrain.Clearing;

    /// <summary>foot är var växten står i bilden.</summary>
    private static bool Covers(Sprite2D sprite, Vector2 foot, Rect2 body, bool thicket)
    {
        var size = sprite.RegionRect.Size * sprite.Scale;
        // Kronan är gles, så ramen dras in. Men revorna i ett snår böjs ut åt sidorna och får inte lägga sig över någon annan
        float side = thicket ? 0.05f : -0.14f;
        return new Rect2(foot + sprite.Offset * sprite.Scale, size).GrowIndividual(size.X * side, -size.Y * 0.10f, size.X * side, 0).Intersects(body);
    }

    private void Note((TilePoint, int) key, PersonView who)
    {
        if (!_plants.TryGetValue(key, out var plant)) _plants[key] = plant = new Plant();
        var one = plant.Behind.Find(s => s.Who == who);
        if (one is null)
        {
            plant.Behind.Add(one = new Someone { Who = who, X = who.Position.X });
            // Snåret och säden prasslar när någon går in i dem. Gräset gör det inte: då skulle det prassla jämt.
            if (who.Person.IsMoving && _map.TerrainAt(key.Item1) is Terrain.RaspberryThicket or Terrain.Field)
                Audio.GameAudio.Hear("prassel", who.Position, Audio.SoundKind.Work);
        }
        (one.Behind, one.Wait) = (true, Patience);
    }

    public void Advance(float seconds)
    {
        Laid.Advance(seconds);
        if (_plants.Count == 0) return;
        foreach (var (key, plant) in _plants)
            if (!Advance(plant, key.Tile, key.Index, seconds)) _over.Add(key);
        foreach (var key in _over) _plants.Remove(key);
        _over.Clear();
    }

    /// <summary>Falskt när växten står som förut, eller är borta.</summary>
    private bool Advance(Plant plant, TilePoint tile, int index, float seconds)
    {
        if (_standing(tile, index) is not { } sprite) return false;
        if (sprite != plant.Sprite) Meet(plant, sprite, inRow: index < TerrainProps.RowsPerTile && _map.TerrainAt(tile) == Terrain.Field);
        _openings.Clear();
        for (int i = plant.Behind.Count - 1; i >= 0; i--)
        {
            var s = plant.Behind[i];
            bool here = GodotObject.IsInstanceValid(s.Who) && s.Who.Visible;
            if (!s.Behind) s.Wait -= seconds;
            if (!here || s.Wait <= 0)
            {
                plant.Behind.RemoveAt(i);
                continue;
            }
            // Öppningen följer den som går, men inte den som bara vaggar i ett slag
            float x = s.Who.Position.X, ahead = x - s.X;
            if (Mathf.Abs(ahead) > Slack)
            {
                s.X = x - Mathf.Sign(ahead) * Slack;
                s.Heading = Mathf.Sign(ahead);
            }
            else if (!s.Who.Person.IsMoving) s.Heading = 0;
            // Den som kommer uppifrån är strax närmare, och då måste det som växer ligga lägre
            float below = Lay.Point(sprite.Position).Y - Lay.Point(s.Who.Position).Y, sinks = below < s.Below - 0.01f ? Ahead : 0;
            s.Below = below;
            _openings.Add(new Opening(s.X + s.Heading * Ahead, s.Who.FootWidth * 0.5f + 5, below - sinks + s.Who.Tall * 0.32f, s.Heading));
        }
        if (plant.Yielding is not { } yielding) return Sketch(plant, sprite, seconds);
        if (yielding.Move(seconds, _openings)) return true;
        yielding.Close();
        return false;
    }

    /// <summary>Växten är ny här, eller så har rutan ritats om och den har fått en ny bild.</summary>
    private void Meet(Plant plant, Sprite2D sprite, bool inRow)
    {
        var before = plant.Yielding;
        (plant.Sprite, plant.Painted) = (sprite, null);
        plant.Yielding = Thicket.Is(sprite) ? new Thicket(sprite)
            : IsTree(sprite) ? null
            : new Straw(sprite, tuft: !inRow, Laid);
        if (before is not null) plant.Yielding?.Inherit(before);
    }

    private bool Sketch(Plant plant, Sprite2D sprite, float seconds)
    {
        bool hides = _openings.Count > 0 || plant.Front > 0;
        plant.Front -= seconds;
        plant.Sketched = Mathf.MoveToward(plant.Sketched, hides ? 1 : 0, seconds * (hides ? 4 : 1.2f));
        // Alfa är signalen till shadern: färgen lyfts bort och tuschen stannar
        if (plant.Painted is null && sprite.Material is ShaderMaterial own) (plant.Painted, sprite.Material) = (own, Wind.Sketched(own, sprite is TintedSprite { Tone.A: > 1 }));
        sprite.SelfModulate = new Color(1, 1, 1, 1 - Mathf.SmoothStep(0, 1, plant.Sketched));
        if (plant.Sketched > 0 || hides) return true;
        sprite.Material = plant.Painted;
        return false;
    }
}
