using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.View;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Kartbladet: marken ritad som en skifteskarta från 1889, med laverad färg (skifteskarta.gdshader) och
/// tecken, stigar och tomtgränser i bläck. Minikartan och menyns kartbilder ligger på samma blad och ritar
/// själva det som står ovanpå. Bladet ritas bara om när marken har ändrats.
/// </summary>
public partial class MapSheet : Control
{
    public static readonly Color Sepia = new("4a3828");
    private static readonly Color Border = new("7a2f22");

    private readonly int _w, _h;
    private readonly byte[] _washA, _washB;
    private readonly ImageTexture _textureA, _textureB;
    private readonly Control _signs = new() { MouseFilter = MouseFilterEnum.Ignore }, _ink = new() { MouseFilter = MouseFilterEnum.Ignore };
    private readonly InkBatch _batch = new();
    private readonly Terrain[] _terrain;
    private readonly List<(Vector2 A, Vector2 B)> _borders = new();

    /// <summary>Höjderna som en svag skuggning över lavyren: ljust där marken vetter mot ljuset, mörkt på andra sidan.</summary>
    private readonly TextureRect _relief = new() { MouseFilter = MouseFilterEnum.Ignore, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale, TextureFilter = TextureFilterEnum.Linear };

    /// <summary>
    /// Skuggar bladet efter höjderna, en bildpunkt per ruta. heightAt svarar höjden i ett hörn i rutnätet. Ljuset
    /// står stilla på bladet (Sun.Standing), fast solen går över gården.
    /// </summary>
    public void Shade(Func<int, int, int> heightAt)
    {
        var light = new Vector2(Sun.Standing.X, Sun.Standing.Y).Normalized();
        var data = new byte[_w * _h * 4];
        bool any = false;
        for (int y = 0; y < _h; y++)
        for (int x = 0; x < _w; x++)
        {
            int a = heightAt(x, y), b = heightAt(x + 1, y), c = heightAt(x, y + 1), d = heightAt(x + 1, y + 1);
            // Marken är ljus där den sluttar ner mot det håll ljuset kommer ifrån (Sun.Standing).
            float lit = -(((b + d) - (a + c)) * light.X + ((c + d) - (a + b)) * light.Y) * 0.5f / 10;
            any |= lit != 0;
            int i = (y * _w + x) * 4;
            var tone = lit > 0 ? new Color(1, 0.98f, 0.9f) : Sepia;
            (data[i], data[i + 1], data[i + 2]) = ((byte)(tone.R * 255), (byte)(tone.G * 255), (byte)(tone.B * 255));
            data[i + 3] = (byte)(Mathf.Clamp(Mathf.Abs(lit), 0, 1) * (lit > 0 ? 110 : 96));
        }
        _relief.Size = Size;
        _relief.Texture = any ? ImageTexture.CreateFromImage(Image.CreateFromData(_w, _h, false, Image.Format.Rgba8, data)) : null;
    }

    /// <summary>Stigarnas streck, två punkter för varje.</summary>
    private readonly List<Vector2> _paths = new(), _gravel = new();

    /// <summary>En rutas storlek på bladet.</summary>
    public float Tile { get; }

    public MapSheet(int width, int height, float tile)
    {
        (_w, _h, Tile) = (width, height, tile);
        Size = CustomMinimumSize = new Vector2(width, height) * tile;
        MouseFilter = MouseFilterEnum.Ignore;
        _terrain = new Terrain[width * height];
        _washA = new byte[width * height * 4];
        _washB = new byte[width * height * 4];
        _textureA = ImageTexture.CreateFromImage(ToImage(_washA));
        _textureB = ImageTexture.CreateFromImage(ToImage(_washB));

        var material = new ShaderMaterial { Shader = Pictures.Shader("skifteskarta") };
        material.SetShaderParameter("falt_a", _textureA);
        material.SetShaderParameter("falt_b", _textureB);
        material.SetShaderParameter("brus", Pictures.Get("res://art/terrain/mark_brus.png"));
        material.SetShaderParameter("papper", Pictures.Get("res://art/ui/papper.png"));
        material.SetShaderParameter("karta", new Vector2(width, height));
        material.SetShaderParameter("storlek", Size);
        AddChild(new ColorRect { Material = material, Size = Size, MouseFilter = MouseFilterEnum.Ignore });
        AddChild(_relief);
        _signs.Draw += DrawSigns;
        _ink.Draw += DrawInk;
        foreach (var layer in new[] { _signs, _ink })
        {
            layer.Size = Size;
            AddChild(layer);
        }
    }

    /// <summary>
    /// Målar om bladet. isPath säger vilka rutor som är stig, isGravel vilka av dem som är grusade och ownerAt vems tomt rutan hör till; det är
    /// gränsen mellan två ägare som ritas.
    /// </summary>
    public void Paint(Func<TilePoint, Terrain> terrainAt, Func<int, int, bool>? isPath, Func<TilePoint, byte> ownerAt, Func<int, int, bool>? isGravel = null)
    {
        bool changed = false;
        Array.Clear(_washA);
        Array.Clear(_washB);
        for (int y = 0; y < _h; y++)
        for (int x = 0; x < _w; x++)
        {
            int i = y * _w + x;
            var t = terrainAt(new TilePoint(x, y));
            changed |= t != _terrain[i];
            _terrain[i] = t;
            var (wash, channel) = t switch
            {
                Terrain.Forest => (_washA, 0),
                Terrain.Meadow => (_washA, 1),
                Terrain.Water => (_washA, 2),
                Terrain.Bog => (_washA, 3),
                Terrain.Stony or Terrain.Cliff => (_washB, 0),
                Terrain.RaspberryThicket => (_washB, 1),
                Terrain.Field => (_washB, 2),
                Terrain.Road => (_washB, 3),
                _ => (null, 0),
            };
            if (wash is not null) wash[i * 4 + channel] = 255;
        }
        if (changed)
        {
            _textureA.Update(ToImage(_washA));
            _textureB.Update(ToImage(_washB));
            _signs.QueueRedraw();
        }
        FindPaths(isPath, _paths);
        FindPaths(isGravel, _gravel);
        FindBorders(ownerAt);
        _ink.QueueRedraw();
    }

    private Image ToImage(byte[] wash) => Image.CreateFromData(_w, _h, false, Image.Format.Rgba8, wash);

    private void FindPaths(Func<int, int, bool>? isPath, List<Vector2> paths)
    {
        paths.Clear();
        if (isPath is null) return;
        bool Path(int x, int y) => x >= 0 && y >= 0 && x < _w && y < _h && isPath(x, y);
        // Mitten av rutan, lite vid sidan om: en penna går inte efter rutnätet.
        Vector2 Spot(int x, int y)
        {
            var r = new TileRandom(x, y, 70);
            return new Vector2(x + r.Range(0.25f, 0.75f), y + r.Range(0.25f, 0.75f)) * Tile;
        }
        for (int y = 0; y < _h; y++)
        for (int x = 0; x < _w; x++)
        {
            if (!Path(x, y)) continue;
            bool east = Path(x + 1, y), south = Path(x, y + 1);
            if (east) paths.AddRange(new[] { Spot(x, y), Spot(x + 1, y) });
            if (south) paths.AddRange(new[] { Spot(x, y), Spot(x, y + 1) });
            if (!east && !south && Path(x + 1, y + 1)) paths.AddRange(new[] { Spot(x, y), Spot(x + 1, y + 1) });
            if (!south && !Path(x - 1, y) && Path(x - 1, y + 1)) paths.AddRange(new[] { Spot(x, y), Spot(x - 1, y + 1) });
        }
    }

    /// <summary>Raka sträckor där rutorna på var sin sida har olika ägare. Mark utan ägare har ingen gräns.</summary>
    private void FindBorders(Func<TilePoint, byte> ownerAt)
    {
        _borders.Clear();
        bool Apart(TilePoint a, TilePoint b) => ownerAt(a) is var p && ownerAt(b) is var q && p != q && p != GameMap.NoOwner && q != GameMap.NoOwner;
        for (int x = 1; x < _w; x++) Along(_h, i => Apart(new TilePoint(x - 1, i), new TilePoint(x, i)), i => new Vector2(x, i));
        for (int y = 1; y < _h; y++) Along(_w, i => Apart(new TilePoint(i, y - 1), new TilePoint(i, y)), i => new Vector2(i, y));

        void Along(int length, Func<int, bool> border, Func<int, Vector2> at)
        {
            int from = -1;
            for (int i = 0; i <= length; i++)
            {
                bool here = i < length && border(i);
                if (here && from < 0) from = i;
                if (here || from < 0) continue;
                _borders.Add((at(from) * Tile, at(i) * Tile));
                from = -1;
            }
        }
    }

    // ---- Bläcket ----

    private void DrawInk()
    {
        // I ett svep, som tecknen: motorns egna mjuka streck blir tre ritade ting var, och det blev tretton tusen i varje bildruta.
        Strokes(_paths, new Color(Sepia, 0.6f), 0.35f);
        Strokes(_gravel, new Color(Sepia, 0.85f), 0.9f);
        foreach (var (a, b) in _borders) _batch.Dashes(a, b, new Color(Border, 0.7f), 0.6f, 3.2f);
        _batch.Show(_ink);
        _ink.DrawRect(new Rect2(Vector2.Zero, Size), new Color(Sepia, 0.9f), false, 1);
    }

    private void Strokes(List<Vector2> pairs, Color color, float width)
    {
        for (int i = 0; i + 1 < pairs.Count; i += 2) _batch.Line(pairs[i], pairs[i + 1], color, width);
    }

    /// <summary>
    /// Kartans tecken: små granar, tuvor, prickar och streck, ett per bit av bladet. De är lika stora hur
    /// stor kartan än är, så på en stor karta står de glesare i terrängen.
    /// </summary>
    private void DrawSigns()
    {
        const float step = 6.4f;
        var ink = new Color(Sepia, 0.6f);
        int row = 0;
        for (float y = step * 0.6f; y < Size.Y; y += step * 0.8f, row++)
        for (float x = step * (row % 2 == 0 ? 0.4f : 0.9f); x < Size.X; x += step)
        {
            var r = new TileRandom((int)(x * 10), (int)(y * 10), 71);
            var at = new Vector2(x + r.Range(-1.4f, 1.4f), y + r.Range(-1.2f, 1.2f));
            var sort = At(at);
            // Skrot och plommon täcker någon enstaka ruta och får sina tecken för sig.
            if (sort is not (Terrain.Forest or Terrain.Meadow or Terrain.Bog or Terrain.Stony or Terrain.RaspberryThicket or Terrain.Field)) continue;
            // Tecknet ska rymmas i sin terräng.
            if (At(at + new Vector2(2.6f, 0)) != sort || At(at - new Vector2(2.6f, 0)) != sort || At(at - new Vector2(0, 3)) != sort || At(at + new Vector2(0, 2)) != sort) continue;
            switch (sort)
            {
                case Terrain.Forest:
                    Spruce(at, r.Range(0.85f, 1.15f));
                    break;
                case Terrain.Meadow when r.Chance(0.5f):
                    foreach (float d in new[] { -1.3f, 0, 1.3f }) Stroke(at + new Vector2(d * 0.4f, 1), at + new Vector2(d, -1.2f - (d == 0 ? 0.5f : 0)), ink, 0.6f);
                    break;
                case Terrain.Bog when r.Chance(0.75f):
                    Stroke(at + new Vector2(-2.4f, 0), at + new Vector2(2.4f, 0), ink, 0.7f);
                    Stroke(at + new Vector2(-1.1f, 1.5f), at + new Vector2(1.3f, 1.5f), ink, 0.7f);
                    break;
                case Terrain.Stony:
                    _batch.Ring(at, r.Range(0.9f, 1.5f), 8, ink, 0.6f);
                    break;
                case Terrain.RaspberryThicket:
                    _batch.Disc(at, 0.7f, new Color("98363a"));
                    break;
                case Terrain.Field:
                    foreach (float d in new[] { -1.4f, 0.6f }) Stroke(at + new Vector2(-2.6f, d), at + new Vector2(2.6f, d), new Color(Sepia, 0.35f), 0.6f);
                    break;
            }
        }
        for (int y = 0; y < _h; y++)
        for (int x = 0; x < _w; x++)
        {
            var t = _terrain[y * _w + x];
            if (t is not (Terrain.ScrapHeap or Terrain.PlumTree) || (x > 0 && _terrain[y * _w + x - 1] == t) || (y > 0 && _terrain[(y - 1) * _w + x] == t)) continue;
            // Ett tecken mitt i högen eller dungen.
            int right = x, down = y;
            while (right + 1 < _w && _terrain[y * _w + right + 1] == t) right++;
            while (down + 1 < _h && _terrain[(down + 1) * _w + x] == t) down++;
            var at = new Vector2(x + right + 1, y + down + 1) / 2 * Tile;
            if (t == Terrain.PlumTree)
            {
                Stroke(at + new Vector2(0, 0.5f), at + new Vector2(0, 3.2f), ink, 0.8f);
                _batch.Disc(at - new Vector2(0, 1), 2.3f, new Color("9aa86a"));
                _batch.Ring(at - new Vector2(0, 1), 2.3f, 12, ink, 0.7f);
                continue;
            }
            var rust = new Color("8a4f2c");
            foreach (float a in new[] { 0.3f, 1.35f, 2.4f }) Stroke(at - Vector2.FromAngle(a) * 2.4f, at + Vector2.FromAngle(a) * 2.4f, rust, 0.8f);
        }
        _batch.Show(_signs);
    }

    private void Spruce(Vector2 at, float size)
    {
        var ink = new Color("33452f", 0.85f);
        Stroke(at + new Vector2(0, 2.4f) * size, at - new Vector2(0, 3) * size, ink, 0.7f);
        foreach (var (y, w) in new[] { (-1.3f, 1.2f), (0.6f, 2f) })
        {
            Stroke(at + new Vector2(0, y - 1) * size, at + new Vector2(-w, y + 0.5f) * size, ink, 0.7f);
            Stroke(at + new Vector2(0, y - 1) * size, at + new Vector2(w, y + 0.5f) * size, ink, 0.7f);
        }
    }

    private void Stroke(Vector2 a, Vector2 b, Color color, float width) => _batch.Line(a, b, color, width);

    private Terrain? At(Vector2 p)
    {
        int x = Mathf.FloorToInt(p.X / Tile), y = Mathf.FloorToInt(p.Y / Tile);
        return x < 0 || y < 0 || x >= _w || y >= _h ? null : _terrain[y * _w + x];
    }

    // ---- Det som sätts på kartan ----

    /// <summary>Ett knappnålshuvud: ett av de egna husen.</summary>
    public static void Pin(InkBatch ink, Vector2 at, Color color, float radius = 2)
    {
        ink.Disc(at + new Vector2(0.6f, 0.8f), radius + 0.3f, new Color(Sepia, 0.35f));
        ink.Disc(at, radius + 0.3f, Style.Ink);
        ink.Disc(at, radius, color);
        ink.Disc(at - Vector2.One * radius * 0.35f, radius * 0.28f, new Color(Style.PaperLight, 0.85f));
    }

    /// <summary>En gård i menyn: ett litet hus med färgad vägg, som på en turistkarta.</summary>
    public static void House(CanvasItem on, Vector2 at, Color wall)
    {
        var body = new Rect2(at + new Vector2(-6.5f, -2), new Vector2(13, 8.5f));
        var roof = new[] { at + new Vector2(-9, -1.5f), at + new Vector2(-5, -8.5f), at + new Vector2(5.5f, -8.5f), at + new Vector2(9, -1.5f) };
        on.DrawRect(new Rect2(at + new Vector2(2.5f, -12), new Vector2(3, 5)), Style.Ink);
        on.DrawRect(body, wall);
        on.DrawRect(body, Style.Ink, false, 1.3f, true);
        on.DrawColoredPolygon(roof, new Color("6d5a48"));
        on.DrawPolyline(new[] { roof[0], roof[1], roof[2], roof[3], roof[0] }, Style.Ink, 1.3f, true);
        on.DrawRect(new Rect2(at + new Vector2(-1.5f, 1.5f), new Vector2(3.4f, 5)), Style.PaperLight);
        on.DrawRect(new Rect2(at + new Vector2(-5.2f, 0.6f), new Vector2(2.2f, 2.4f)), Style.PaperLight);
        on.DrawRect(new Rect2(at + new Vector2(3.4f, 0.6f), new Vector2(2.2f, 2.4f)), Style.PaperLight);
    }

    /// <summary>En armé i menyn: ett led under en vimpel. sideways: de står vända åt höger eller vänster.</summary>
    public static void Army(CanvasItem on, Vector2 at, Color coat, bool sideways)
    {
        for (int row = -2; row <= 2; row++)
            for (int line = -1; line <= 0; line++)
            {
                var step = new Vector2(line * 5f + 2.5f, row * 4.4f);
                var man = at + (sideways ? step : new Vector2(step.Y, step.X));
                on.DrawCircle(man, 2.1f, Style.Ink);
                on.DrawCircle(man, 1.4f, coat);
            }
        var foot = at + (sideways ? new Vector2(0, -10) : new Vector2(0, -4));
        on.DrawLine(foot, foot - new Vector2(0, 11), Style.Ink, 1.3f, true);
        var flag = new[] { foot - new Vector2(0, 11), foot + new Vector2(8, -8), foot - new Vector2(0, 5) };
        on.DrawColoredPolygon(flag, coat);
        on.DrawPolyline(new[] { flag[0], flag[1], flag[2] }, Style.Ink, 1.1f, true);
    }

    /// <summary>Ett litet kryss med blyerts: ett av grannens hus.</summary>
    public static void Cross(InkBatch ink, Vector2 at, Color color, float radius = 1.9f)
    {
        ink.Line(at - Vector2.One * radius, at + new Vector2(radius, radius * 0.8f), color, 0.55f);
        ink.Line(at + new Vector2(-radius * 0.9f, radius), at + new Vector2(radius, -radius), color, 0.55f);
    }
}

/// <summary>
/// En karta i litet format i menyn: samma blad som minikartan, med ett litet hus för varje gård i samma
/// färger som på minikartan, och för hand vilket som är ens eget och var snåret är.
/// </summary>
public partial class MapThumb : Control
{
    /// <summary>Mitt i armén på ett slagfält, i rutor. Lägrens arméer står på samma ställe.</summary>
    private static Vector2 MiddleOf(MapDef map, int start)
    {
        var sum = Vector2.Zero;
        int n = 0;
        foreach (var troop in map.Troops)
        {
            if (troop.Start != start) continue;
            sum += new Vector2(troop.At.X + 0.5f, troop.At.Y + 0.5f) * troop.Count;
            n += troop.Count;
        }
        return n > 0 ? sum / n : new Vector2(map.Starts[start].X, map.Starts[start].Y);
    }

    /// <summary>own är startplatsen som är spelarens egen. colors är nålarnas färger i lobbyn, där en plats som ingen har är blek.</summary>
    public MapThumb(MapDef map, Vector2 room, int own = 0, IReadOnlyList<Color>? colors = null)
    {
        MouseFilter = MouseFilterEnum.Ignore;
        float tile = Mathf.Min(room.X / map.Width, room.Y / map.Height);
        CustomMinimumSize = new Vector2(map.Width, map.Height) * tile;
        SizeFlagsHorizontal = SizeFlags.ShrinkCenter;

        var terrain = new Terrain[map.Width * map.Height];
        foreach (var a in map.Areas)
        for (int y = a.Y0; y <= a.Y1; y++)
            Array.Fill(terrain, a.Terrain, y * map.Width + a.X0, a.X1 - a.X0 + 1);
        var owner = new byte[terrain.Length];
        Array.Fill(owner, GameMap.NoOwner);
        for (int i = 0; i < map.Territories.Length; i++)
        for (int y = map.Territories[i].Y0; y <= map.Territories[i].Y1; y++)
            Array.Fill(owner, (byte)i, y * map.Width + map.Territories[i].X0, map.Territories[i].X1 - map.Territories[i].X0 + 1);

        var sheet = new MapSheet(map.Width, map.Height, tile);
        sheet.Paint(p => terrain[p.Y * map.Width + p.X], null, p => owner[p.Y * map.Width + p.X]);
        if (map.Heights.Length > 0) sheet.Shade((x, y) => map.Heights[y * (map.Width + 1) + x]);
        AddChild(sheet);
        var signs = new Control { MouseFilter = MouseFilterEnum.Ignore };
        signs.Draw += () =>
        {
            var hand = signs.GetThemeFont("font", Style.Hand);
            void Write(string what, Vector2 at)
            {
                // Orden ska hålla sig på bladet.
                float wide = hand.GetStringSize(what, HorizontalAlignment.Left, -1, NameSize).X;
                at.X = Mathf.Clamp(at.X - wide / 2, 3, sheet.Size.X - wide - 3);
                signs.DrawStringOutline(hand, at, what, HorizontalAlignment.Left, -1, NameSize, 5, new Color(Style.Paper, 0.85f));
                signs.DrawString(hand, at, what, HorizontalAlignment.Left, -1, NameSize, Style.Ink);
            }
            if (map.Thicket is { } t) Write("snåret", new Vector2((t.X0 + t.X1 + 1) / 2f * tile, (t.Y1 + 1) * tile + 13));
            for (int i = 0; i < map.Starts.Length; i++)
            {
                var color = colors is null ? Minimap.ColorOf(i, own, map.Starts.Length) : i < colors.Count ? colors[i] : new Color(Style.PaperLight, 0.9f);
                var at = new Vector2(map.Starts[i].X + 1.5f, map.Starts[i].Y + 1.5f) * tile;
                if (map.IsBattlefield) MapSheet.Army(signs, at = MiddleOf(map, i) * tile, color, map.Troops.First(t => t.Start == i).Facing is 2 or 6);
                else MapSheet.House(signs, at, color);
                if (i == own) Write("du", at + new Vector2(0, 21));
            }
        };
        AddChild(signs);
    }

    private const int NameSize = 18;
}
