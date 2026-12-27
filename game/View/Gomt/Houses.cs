using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.View;

/// <summary>
/// Fågelskrämman vänder sig, men bara när ingen ser det: en stund efter ett klick, när musen har gått därifrån, och ibland
/// medan åkern är utanför bilden.
/// </summary>
public sealed class ScarecrowSecret : Secret
{
    private const string Part = "skramma";

    private readonly Dictionary<BuildingView, (bool Seen, float Away)> _fields = new();
    private (HousePart Part, float Wait)? _clicked;
    private TileRandom _random;

    public ScarecrowSecret(Secrets all) : base(all) => _random = all.Dice(4);

    public override string Name => "skramman";

    public static HousePart? At(WorldView world, string part, Vector2 at)
    {
        foreach (var h in world.Houses)
            if (h.Building.Stage == BuildingStage.Done && h.PartAt(part, Lay.Point(at)) is { } found) return found;
        return null;
    }

    public override void Click(Vector2 at)
    {
        if (At(World, Part, at) is { } part) _clicked = (part, 0.7f);
    }

    public override void Show(float seconds)
    {
        if (_clicked is { } c)
        {
            bool there = GodotObject.IsInstanceValid(c.Part);
            if (!there) _clicked = null;
            else if (Lay.Point(All.Mouse).DistanceTo(c.Part.GlobalPosition - new Vector2(0, 45)) > 95 && (c.Wait -= seconds) <= 0)
            {
                c.Part.Turned = !c.Part.Turned;
                _clicked = null;
            }
            else _clicked = c;
        }
        foreach (var h in World.Houses)
        {
            if (h.Building.Def.Id != "akern" || h.Building.Stage != BuildingStage.Done) continue;
            bool seen = All.View.Intersects(new Rect2(h.Position - new Vector2(T, 3 * T), new Vector2(4 * T, 4 * T)));
            var (was, away) = _fields.GetValueOrDefault(h, (true, 0));
            away = seen ? 0 : away + seconds;
            if (!seen && away > 15 && away - seconds <= 15 && _random.Chance(0.4f) && Pole(h) is { } part) part.Turned = !part.Turned;
            _fields[h] = (seen || was, away);
        }
    }

    /// <summary>Skrämman på åkern, var den än står i bilden.</summary>
    private static HousePart? Pole(BuildingView h) => h.Part(Part);

    public override void Force()
    {
        foreach (var h in World.Houses) if (h.Building.Def.Id == "akern" && Pole(h) is { } part) part.Turned = !part.Turned;
    }
}

/// <summary>Tuppen på hönshusets tak: ett klick och den snurrar, gal och får hönsen att titta upp.</summary>
public sealed class WeathercockSecret : Secret
{
    private const string Part = "flojel";

    public WeathercockSecret(Secrets all) : base(all) { }

    public override string Name => "tuppen";

    public override void Click(Vector2 at)
    {
        if (ScarecrowSecret.At(World, Part, at) is not { } cock) return;
        cock.Whirl();
        Secrets.Sound("tupp", at, 3);
        // Delen sitter där den syns, och ljudets streck räknar från marken framför huset
        if (World.Houses.FirstOrDefault(h => h.Part(Part) == cock) is { } house && house.InAir(cock.GlobalPosition) is var (ground, height)) World.Effects.Sound("vas", ground, height, 1);
        foreach (var h in World.Houses.Where(h => h.Position.DistanceTo(at) < 4 * T))
        foreach (var a in h.Animals)
            if (a.Figure.StartsWith("hon")) a.Poke(at - h.Position);
    }

    public override void Force()
    {
        foreach (var h in World.Houses) h.Part(Part)?.Whirl();
    }
}

/// <summary>Brunnen svarar som brunnar gör, med det sista man sade. Den fjärde gången svarar någon.</summary>
public sealed class WellSecret : Secret
{
    /// <summary>Sekunder mellan ropen och så länge ett syns, och hur fort det stiger.</summary>
    private const float Between = 0.85f, Lasts = 1.9f, Rises = 26;
    private const int Echoes = 4, Answers = 4;

    private readonly Dictionary<int, int> _calls = new();
    private readonly List<(Sprite2D Word, float Age, float Size)> _words = new();
    private readonly List<(float In, int Word, Vector2 At, float Size)> _coming = new();
    private bool _onlyHeard;

    public WellSecret(Secrets all) : base(all) { }

    public override string Name => "brunnen";

    public override void Click(Vector2 at)
    {
        foreach (var h in World.Houses)
            if (h.Building.Def.Id == "brunnen" && h.Building.Stage == BuildingStage.Done && new Rect2(h.Position - new Vector2(0, 1.4f * T), new Vector2(T, 1.4f * T)).HasPoint(at) && _coming.Count == 0) Call(h);
    }

    private void Call(BuildingView well)
    {
        int id = well.Building.Id, call = _calls[id] = _calls.GetValueOrDefault(id) + 1;
        var mouth = well.Position + new Vector2(T * 0.45f, -T * 0.55f);
        _coming.Add((0, 0, mouth, 1));
        // Tre gånger ekar det. Sedan svarar någon där nere, en gång var, och sedan ekar det igen.
        if (call > 3 && call <= 3 + Answers) _coming.Add((1.9f, Echoes + call - 4, mouth, 0.9f));
        else for (int i = 1; i < Echoes; i++) _coming.Add((i * Between, i, mouth, 1 - i * 0.17f));
        Secrets.Sound("plask", mouth, 9, 0.7f);
    }

    public override void Show(float seconds)
    {
        // Ropet går också i paus: det är den som spelar som ropar.
        float real = (float)World.GetProcessDeltaTime();
        for (int i = _coming.Count - 1; i >= 0; i--)
        {
            var (wait, word, at, size) = _coming[i];
            if ((wait -= real) > 0)
            {
                _coming[i] = (wait, word, at, size);
                continue;
            }
            _coming.RemoveAt(i);
            if (word > 0) Secrets.Sound("plask", at, 14 + word * 3, 0.6f);
            var sprite = SecretArt.Node($"rop_{word}");
            // Lagret ovanför gården följer inte marken: ropet lyfts dit huset står i bilden.
            sprite.Position = Lay.Point(at);
            size *= sprite.Scale.X * Mathf.Clamp(0.95f / All.Zoom, 1.1f, 2.1f);
            // Med fingrar ligger husets sida och rådgivarens bubbla ofta intill. Då hörs ropet bara, och ekot efter det.
            var over = new Rect2(sprite.Position + sprite.Offset * size, sprite.RegionRect.Size * size).GrowSide(Side.Top, Rises * Lasts);
            _onlyHeard = Tablet.IsOn && (word > 0 && _onlyHeard || !All.IsFree(All.OnScreen(over)));
            if (_onlyHeard)
            {
                sprite.Free();
                continue;
            }
            All.Sky.AddChild(sprite);
            _words.Add((sprite, 0, size));
        }
        for (int i = _words.Count - 1; i >= 0; i--)
        {
            var (word, age, size) = _words[i];
            age += real;
            word.Position -= new Vector2(0, Rises * real);
            word.Scale = Vector2.One * size * (0.7f + 0.3f * Mathf.Min(1, age * 5));
            word.Modulate = new Color(1, 1, 1, Mathf.Clamp((Lasts - age) * 1.6f, 0, 1));
            _words[i] = (word, age, size);
            if (age < Lasts) continue;
            word.QueueFree();
            _words.RemoveAt(i);
        }
    }

    public override void Force()
    {
        if (World.Houses.FirstOrDefault(h => h.Building.Def.Id == "brunnen") is not { } well) return;
        if (_calls.Count == 0) _calls[well.Building.Id] = 2;
        Call(well);
    }
}

/// <summary>
/// Tvätten på linan vid stugan: ett klick och den lossnar, ett plagg i taget, och far över gården med vinden. Kalsongerna fastnar
/// i det högsta som finns åt det hållet, en grantopp eller en skorsten, och hänger där resten av matchen. Efter en stund har någon
/// hängt upp resten igen.
/// </summary>
public sealed class LaundrySecret : Secret
{
    private const string Part = "tvatt";
    private const int Drawers = 2;

    private sealed class Garment
    {
        public required Sprite2D Sprite;
        public Vector2 From, To;
        public float Wait, Age, Time, Arc, Spin, Lies;

        /// <summary>Det kalsongerna sitter fast i, så länge det finns: granens ruta eller huset med skorstenen.</summary>
        public Perch? Perch;
    }

    private sealed record Perch(Vector2 Top, TilePoint? Tree, BuildingView? House);

    private readonly List<Garment> _garments = new();
    private readonly List<(HousePart Line, float Left)> _lines = new();
    private TileRandom _random;

    public LaundrySecret(Secrets all) : base(all) => _random = all.Dice(7);

    public override string Name => "tvatten";

    public override void Click(Vector2 at)
    {
        if (ScarecrowSecret.At(World, Part, at) is { Visible: true } line) Blow(line);
    }

    private void Blow(HousePart line)
    {
        line.Visible = false;
        _lines.Add((line, 55));
        // Delens fäste är linans mitt, i bild. Plaggen hänger på rad under den.
        var middle = Lay.Ground(line.GlobalPosition);
        bool hung = _garments.Exists(g => g.Perch is not null);
        Secrets.Sound("lie", middle);
        for (int i = 0; i < 4; i++)
        {
            if (i == Drawers && hung) continue;
            var sprite = SecretArt.Node($"plagg_{i}");
            var from = middle + new Vector2(-33 + i * 22, 16);
            var perch = i == Drawers ? FindPerch(from) : null;
            var to = perch is not null ? Lay.Ground(perch.Top) : from + new Vector2(_random.Range(3.5f, 7.5f), _random.Range(0.2f, 2.4f)) * T;
            sprite.Position = Lay.Point(from);
            All.Sky.AddChild(sprite);
            _garments.Add(new Garment
            {
                Sprite = sprite, From = from, To = to, Wait = i * 0.35f, Time = Mathf.Max(1.8f, from.DistanceTo(to) / 210), Arc = _random.Range(70, 170), Spin = _random.Range(-5, 5), Lies = perch is null ? 34 : float.PositiveInfinity,
                Perch = perch,
            });
        }
    }

    /// <summary>Närmaste grantopp eller skorsten i lä av linan, inte rakt ovanför den.</summary>
    private Perch? FindPerch(Vector2 from)
    {
        var perch = TreeNear(from + new Vector2(6 * T, 1.5f * T));
        foreach (var h in World.Houses)
        foreach (var top in h.Chimneys)
            if (top.X > from.X + 0.7f * T && top.DistanceTo(from) < 9 * T && (perch is null || top.DistanceTo(from) < perch.Top.DistanceTo(from))) perch = new Perch(top + new Vector2(6, 2), null, h);
        return perch;
    }

    /// <summary>En fullvuxen gran nära platsen, och var dess topp är i bild.</summary>
    private Perch? TreeNear(Vector2 at)
    {
        var center = WorldView.TileAt(at);
        for (int r = 0; r <= 5; r++)
        for (int dy = -r; dy <= r; dy++)
        for (int dx = -r; dx <= r; dx++)
        {
            var p = new TilePoint(center.X + dx, center.Y + dy);
            if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) != r || !Map.Inside(p) || Map.TerrainAt(p) != Terrain.Forest) continue;
            // Det nedre trädet på rutan: det som inte har något framför sig.
            for (int slot = GameMap.TreesPerTile - 1; slot >= 0; slot--)
                if (Map.TreeAt(p, slot) == TreeStage.Grown)
                {
                    var (foot, scale) = TerrainProps.TreeSpot(p, slot);
                    return new Perch(Lay.Point(foot) - new Vector2(0, TerrainArt.Pick("gran_full", 0).Foot.Y * scale * 0.80f), p, null);
                }
        }
        return null;
    }

    public override void Show(float seconds)
    {
        for (int i = _lines.Count - 1; i >= 0; i--)
        {
            var (line, left) = _lines[i];
            left -= seconds;
            _lines[i] = (line, left);
            if (left > 0 && GodotObject.IsInstanceValid(line)) continue;
            if (GodotObject.IsInstanceValid(line)) line.Visible = true;
            _lines.RemoveAt(i);
        }
        for (int i = _garments.Count - 1; i >= 0; i--)
        {
            var g = _garments[i];
            if ((g.Wait -= seconds) > 0) continue;
            g.Age += seconds;
            float t = Mathf.Min(1, g.Age / g.Time);
            if (t < 1)
            {
                // Lyfter fort, tumlar i byarna och singlar ner
                float sway = Mathf.Sin(g.Age * 3.1f) * 18 * (1 - t);
                g.Sprite.Position = Lay.Point(g.From.Lerp(g.To, Mathf.Pow(t, 1.25f)), 4 * g.Arc * t * (1 - t) + sway);
                g.Sprite.Rotation = g.Spin * t * (1.6f - t) + 0.4f * Mathf.Sin(g.Age * 5);
                continue;
            }
            float over = g.Age - g.Time;
            if (g.Perch is { } perch)
            {
                g.Sprite.Rotation = 0.12f + 0.16f * Mathf.Sin(Wind.Time * 1.9f) * Wind.At(g.To);
                // Fälls granen följer de med ner och är någon annans bekymmer.
                if (perch.Tree is { } tree ? Map.TerrainAt(tree) == Terrain.Forest : GodotObject.IsInstanceValid(perch.House) && !perch.House!.Building.Demolished) continue;
            }
            g.Sprite.Modulate = new Color(1, 1, 1, Mathf.Clamp(g.Lies - over, 0, 1));
            if (g.Perch is null && over < g.Lies) continue;
            g.Sprite.QueueFree();
            _garments.RemoveAt(i);
        }
    }

    public override string? HintAt(Vector2 at) => _garments.Exists(g => g.Perch is not null && g.Age > g.Time && g.To.DistanceTo(at) < 24) ? "kalsonger" : null;

    public override void Force()
    {
        foreach (var h in World.Houses) if (h.Part(Part) is { Visible: true } line) Blow(line);
    }
}

/// <summary>Kvarnen går att knuffa på. Den som knuffar länge får mjölnarens åsikt, i form av mjöl.</summary>
public sealed class MillSecret : Secret
{
    public MillSecret(Secrets all) : base(all) { }

    public override string Name => "kvarnen";

    public override void Click(Vector2 at)
    {
        foreach (var h in World.Houses)
        {
            var d = h.Building.Def;
            if (d.Id != "kvarnen" || h.Building.Stage != BuildingStage.Done || !new Rect2(h.Position - new Vector2(0, (d.Height + 1.2f) * T), new Vector2(d.Width, d.Height + 1.2f) * T).HasPoint(at)) continue;
            float speed = h.PushVanes();
            Secrets.Sound("kvarn", at, 4, Mathf.Min(1.5f, 0.9f + speed * 0.07f));
            if (speed < 7 || h.DoorSill is not { } door) return;
            for (int i = 0; i < 9; i++) World.Effects.Dust(door.At + new Vector2(-14 + i * 4, 4), Mathf.Max(0, door.Up) + 14 + i % 3 * 12, 1.5f);
        }
    }

    public override void Force()
    {
        foreach (var h in World.Houses) if (h.Building.Def.Id == "kvarnen") for (int i = 0; i < 5; i++) Click(h.Position + new Vector2(T, -T));
    }
}
