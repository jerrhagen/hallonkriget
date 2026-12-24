using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Sim.Buildings;

namespace Hallonkriget.Game.View;

/// <summary>
/// Djuren vid husen märker att någon petar på dem. Alla låter och hoppar till. Hönan värper efter tio klick, och den som
/// låter ägget ligga får se vad som kommer ur det. Till påsk är äggen målade. Gåsen tål tre klick och jagar sedan muspekaren.
/// </summary>
public sealed class YardSecret : Secret
{
    private const int ToLay = 10, ToChase = 3, MostEggs = 8, MostChicks = 6;

    /// <summary>Så många sekunder ligger ägget innan det kläcks, och så länge jagar gåsen.</summary>
    private const float Hatches = 80, Chases = 8;

    private sealed class Egg
    {
        public required Sprite2D Sprite;
        public required BuildingView House;
        public required bool Painted;
        public float Age;
    }

    private sealed class Chick
    {
        public required SecretDoll Doll;
        public required BuildingView House;
        public float Wait, Clock;
        public Vector2 Goal;
    }

    private readonly Dictionary<YardAnimal, (int Pokes, float Forgets)> _poked = new();
    private readonly List<Egg> _eggs = new();
    private readonly List<Chick> _chicks = new();
    private readonly List<(Sprite2D Sprite, float Left)> _shells = new();
    private (BuildingView House, YardAnimal Goose, float Left)? _hunt;
    private (BuildingView House, YardAnimal Hen, float Left)? _laying;
    private TileRandom _random;
    private int _painted;
    private bool _alwaysPainted;

    public YardSecret(Secrets all) : base(all) => _random = all.Dice(2);

    public override string Name => "honan";

    private (BuildingView House, YardAnimal Animal)? Under(Vector2 at)
    {
        (BuildingView, YardAnimal)? best = null;
        float reach = Mathf.Max(20, 11 / All.Zoom);
        foreach (var h in World.Houses)
        {
            if (h.Animals.Count == 0 || h.Position.DistanceTo(at) > 5 * T) continue;
            foreach (var a in h.Animals)
                if ((h.Position + a.At - new Vector2(0, a.Tall * 0.5f)).DistanceTo(at) is var d && d < reach + a.Tall * 0.25f) (best, reach) = ((h, a), d - a.Tall * 0.25f);
        }
        return best;
    }

    public override void Click(Vector2 at)
    {
        foreach (var c in _chicks)
            if (c.Doll.Middle.DistanceTo(at) < 16)
            {
                Secrets.Sound("hona", at, 8, 2.1f);
                c.Doll.Doll.PlayOnce("ata");
                return;
            }
        if (Under(at) is { } hit) Poke(hit.House, hit.Animal, at);
    }

    private void Poke(BuildingView house, YardAnimal animal, Vector2 at)
    {
        animal.Poke(at - house.Position);
        string kind = animal.Figure.Split('_')[0];
        Secrets.Sound(kind == "sugga" ? "gris" : kind, at);
        int pokes = _poked.GetValueOrDefault(animal).Pokes + 1;
        if (kind == "hona" && pokes >= ToLay)
        {
            pokes = 0;
            _laying = (house, animal, 2.4f);
            animal.Stay("sova", 3.2f);
        }
        if (kind == "gas" && pokes >= ToChase)
        {
            pokes = 0;
            if (_hunt is null)
            {
                animal.Bit += Hiss;
                _hunt = (house, animal, Chases);
            }
        }
        _poked[animal] = (pokes, 20);
    }

    private void Hiss()
    {
        if (_hunt is not { } hunt) return;
        var at = hunt.House.Position + hunt.Goose.At;
        float side = All.Mouse.X >= at.X ? 1 : -1;
        World.Effects.Sound("vas", at + new Vector2(side * 25, 0), hunt.Goose.Tall * 0.75f, side);
        Secrets.Sound("vas", at);
    }

    public override void Show(float seconds)
    {
        if (seconds <= 0) return;
        foreach (var animal in _poked.Keys.ToList())
            if (_poked[animal] is var (pokes, left) && (left -= seconds) > 0 && GodotObject.IsInstanceValid(animal)) _poked[animal] = (pokes, left);
            else _poked.Remove(animal);

        if (_hunt is { } hunt)
        {
            bool here = GodotObject.IsInstanceValid(hunt.Goose) && hunt.House.Animals.Contains(hunt.Goose);
            float left = hunt.Left - seconds;
            if (here) hunt.Goose.Prey = left > 0 ? All.Mouse - hunt.House.Position : null;
            if (here && left <= 0) hunt.Goose.Bit -= Hiss;
            _hunt = here && left > 0 ? hunt with { Left = left } : null;
        }
        if (_laying is { } laying)
        {
            bool here = GodotObject.IsInstanceValid(laying.Hen) && laying.House.Animals.Contains(laying.Hen);
            float left = laying.Left - seconds;
            _laying = here && left > 0 ? laying with { Left = left } : null;
            if (here && left <= 0) Lay(laying.House, laying.Hen);
        }
        for (int i = _eggs.Count - 1; i >= 0; i--) if (!Brood(_eggs[i], seconds)) _eggs.RemoveAt(i);
        for (int i = _chicks.Count - 1; i >= 0; i--) if (!Follow(_chicks[i], i, seconds)) _chicks.RemoveAt(i);
        for (int i = _shells.Count - 1; i >= 0; i--)
        {
            var (sprite, left) = _shells[i];
            left -= seconds;
            sprite.Modulate = new Color(1, 1, 1, Mathf.Clamp(left / 3, 0, 1));
            _shells[i] = (sprite, left);
            if (left > 0) continue;
            sprite.QueueFree();
            _shells.RemoveAt(i);
        }
    }

    private void Lay(BuildingView house, YardAnimal hen)
    {
        var at = house.Position + hen.At;
        hen.Poke(hen.At + new Vector2(40, 0));
        hen.Hurry();
        Secrets.Sound("hona", at);
        World.Effects.Puff(at, 3, 0.5f, exhaust: false);
        if (_eggs.Count >= MostEggs) return;
        bool painted = _alwaysPainted || All.Today.IsEaster;
        var sprite = SecretArt.Node(painted ? $"agg_malat_{_painted++ % 4}" : "agg");
        sprite.Position = at + new Vector2(-10, 3);
        World.Objects.AddChild(sprite);
        _eggs.Add(new Egg { Sprite = sprite, House = house, Painted = painted });
    }

    /// <summary>Ägget ligger. Mot slutet rör det sig, och sedan är det ingen som ligger i det längre.</summary>
    private bool Brood(Egg egg, float seconds)
    {
        egg.Age += seconds;
        if (!GodotObject.IsInstanceValid(egg.House))
        {
            egg.Sprite.QueueFree();
            return false;
        }
        float left = Hatches - egg.Age;
        egg.Sprite.Rotation = left < 6 && egg.Age * 1.3f % 1 < 0.5f ? 0.22f * Mathf.Sin(egg.Age * 26) : 0;
        if (left > 0) return true;
        var at = egg.Sprite.Position;
        egg.Sprite.QueueFree();
        var shell = SecretArt.Node("skal");
        shell.Position = at;
        World.Objects.AddChild(shell);
        _shells.Add((shell, 30));
        if (_chicks.Count >= MostChicks) return false;
        var doll = new SecretDoll("kyckling", 0.56f) { Position = at };
        World.Objects.AddChild(doll);
        _chicks.Add(new Chick { Doll = doll, House = egg.House, Goal = at, Wait = 1.5f });
        Secrets.Sound("hona", at, 8, 2.1f);
        return false;
    }

    /// <summary>Kycklingen går efter en höna på gården, lite på sned, och springer när den har kommit efter.</summary>
    private bool Follow(Chick c, int place, float seconds)
    {
        if (!GodotObject.IsInstanceValid(c.House))
        {
            c.Doll.QueueFree();
            return false;
        }
        var mother = c.House.Animals.FirstOrDefault(a => a.Figure.StartsWith("hon"));
        c.Doll.Visible = c.House.Visible;
        c.Clock += seconds;
        var at = c.Doll.Position;
        if (mother is not null)
        {
            var hen = c.House.Position + mother.At;
            if (hen.DistanceTo(c.Goal) > 34) c.Goal = hen + new Vector2(place % 2 == 0 ? -20 : 21, 5 + place * 6);
        }
        float far = at.DistanceTo(c.Goal);
        if ((c.Wait -= seconds) > 0 || far < 2)
        {
            if (far < 2 && c.Wait <= 0) c.Wait = _random.Range(0.3f, 1.4f);
            c.Doll.MoveTo(at, seconds, null, c.Clock % 9 < 4 ? "ata" : "vila");
            return true;
        }
        c.Doll.Doll.Face(new Vector2(c.Goal.X - at.X, 0));
        c.Doll.MoveTo(at.MoveToward(c.Goal, (far > 60 ? 74 : 38) * seconds), seconds, "ga");
        return true;
    }

    public override string? HintAt(Vector2 at)
    {
        foreach (var e in _eggs) if ((e.Sprite.Position - new Vector2(0, 5)).DistanceTo(at) < 13) return e.Painted ? "agg_malat" : "agg";
        foreach (var c in _chicks) if (c.Doll.Middle.DistanceTo(at) < 14) return "kyckling";
        return null;
    }

    /// <summary>En höna i bild värper, ett ägg är just på väg att kläckas, och en gås får syn på musen.</summary>
    public override void Force()
    {
        _alwaysPainted = All.Today.IsEaster;
        foreach (var h in World.Houses.Where(h => All.View.HasPoint(h.Position)))
        {
            if (h.Building.Stage != BuildingStage.Done) continue;
            if (h.Animals.FirstOrDefault(a => a.Figure.StartsWith("hon")) is { } hen)
            {
                for (int i = 0; i < 4; i++)
                {
                    Lay(h, h.Animals[i % h.Animals.Count]);
                    if (i < 3) _eggs[^1].Age = Hatches - 4 - i * 2.5f;
                }
                for (int i = 0; i < ToLay; i++) Poke(h, hen, h.Position + hen.At);
            }
            if (h.Animals.FirstOrDefault(a => a.Figure.StartsWith("gas")) is { } goose)
                for (int i = 0; i < ToChase; i++) Poke(h, goose, h.Position + goose.At);
        }
    }
}
