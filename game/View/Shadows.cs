using System;
using System.Collections.Generic;
using Godot;
using Hallonkriget.Game.Ui;
using Hallonkriget.Sim.Buildings;

namespace Hallonkriget.Game.View;

/// <summary>
/// Slagskuggorna: husens, murarnas, trädens och folkets, ritade på ljuskartan (LightMap). Skuggan är inte målad i bilderna
/// utan räknas ur hur högt något är och var solen står (Sun.Cast), så den vrider sig och växer under dagen.
///
/// Lampornas sken läggs på samma karta (HouseLight). Fem ritanrop i allt: husen och murarna är ett nät som byggs om när
/// något byggs eller rivs, sakerna på gårdarna ett som byggs om när ett hus blir färdigt eller försvinner, träden och folket två
/// samlingar av fyrkanter (Stamps), och lamporna en. Trädens räknas bara om när kameran når nya träd eller något har fällts.
/// Medan ett träd faller ritas dess skugga för sig, i ett sjätte.
///
/// Sakerna i husens bilder (en stol, en skottkärra, ett staket) är skivor med ett djup bakåt, mätta ur bilden (ShadowBody). Den
/// mjuka fläcken under dem är målad och hör till: den är där de möter marken och ligger kvar när solen flyttar sig.
/// </summary>
public sealed class Shadows
{
    private readonly WorldView _world;
    private readonly Standing _standing;
    private readonly ShaderMaterial _solid = new() { Shader = Pictures.Shader("skuggkast") };
    private readonly ShaderMaterial _figures = new() { Shader = Pictures.Shader("skuggbild") };
    private readonly MeshInstance2D _houses, _things;
    private readonly Node2D _flags;
    private bool _flagged;
    private readonly Stamps _trees, _falling, _people, _lamps;
    private bool _fell = true;
    private int _light = -1, _built = -1, _standingBy = -1, _grown = -1;

    /// <summary>
    /// Så många bildrutor går det mellan två gånger som näten byggs om medan hus som inte syns ställs dit, och så många har gått. Det
    /// första nätet byggs direkt: en av platserna kan synas utan att något hus gör det.
    /// </summary>
    private const int WhileFilling = 10;
    private int _waited = WhileFilling;

    public Shadows(WorldView world, Standing standing, LightMap map)
    {
        (_world, _standing) = (world, standing);
        map.Ground.AddChild(_houses = new MeshInstance2D { Name = "Hus", Material = _solid, Mesh = new ArrayMesh() });
        map.Ground.AddChild(_things = new MeshInstance2D { Name = "Saker", Material = _solid, Mesh = new ArrayMesh() });
        map.Ground.AddChild(_trees = new Stamps(_figures, TerrainArt.Tall) { Name = "Trad" });
        map.Ground.AddChild(_falling = new Stamps(_figures, TerrainArt.Tall) { Name = "Faller" });
        map.Ground.AddChild(_flags = new Node2D { Name = "Vimplar", Material = _solid });
        map.Ground.AddChild(_people = new Stamps(_figures) { Name = "Folk" });
        map.Ground.AddChild(_lamps = new Stamps(new ShaderMaterial { Shader = Pictures.Shader("lampsken") }) { Name = "Lampor" });
        foreach (var solid in new[] { _houses, _things, _flags })
            RenderingServer.CanvasItemSetCustomRect(solid.GetCanvasItem(), true, new Rect2(-1e6f, -1e6f, 2e6f, 2e6f));
        WeightTrials.Follow(_trees, () => _trees.Visible = !WeightTrials.Is(WeightTrials.Trial.NoPlants));
        map.Drawing += Draw;
    }

    /// <summary>area är det som ryms på ljuskartan, på marken.</summary>
    private void Draw(Rect2 area)
    {
        if (_light != Sun.Version)
        {
            _light = Sun.Version;
            _solid.SetShaderParameter("langd", Sun.Cast);
            _figures.SetShaderParameter("langd", Sun.Cast);
        }
        // Det som står utanför bilden kan kasta sin skugga in i den.
        var near = area.Grow(2 * WorldView.Tile);
        // När en stor match öppnas ställs husen utanför bilden dit ett i varje bildruta, i flera sekunder. Näten är stora och byggs om
        // hela, så de väntar in några åt gången. Allt som syns, och allt som händer sedan, får sin skugga direkt.
        if (!_world.FillsInFarAway || ++_waited >= WhileFilling)
        {
            _waited = 0;
            if (DrawHouses()) DrawThings();
        }
        int grown = _standing.CastVersion(near);
        if (grown != _grown)
        {
            _grown = grown;
            _trees.Begin();
            _standing.AddCasts(near, _trees);
            _trees.End();
        }
        if (_world.Falling.Count > 0 || _fell)
        {
            _falling.Begin();
            foreach (var tree in _world.Falling)
                if (near.HasPoint(tree.Position)) tree.AddCast(_falling);
            _falling.End();
            _fell = _falling.Count > 0;
            // Rakt till motorn: en nod som blir synlig ritas annars först i nästa bildruta, och skuggan blinkade när trädet gav sig.
            RenderingServer.CanvasItemSetVisible(_falling.GetCanvasItem(), _fell);
        }
        DrawFlags(near);
        _people.Begin();
        // Vårdträdet över kaffebordet
        foreach (var h in _world.Houses)
            if (h.Risen >= 1 && h.Building.Def.Id == "kafferepet") _people.Add(h.Position + new Vector2(84, -128), Vector2.One, new Color(150, 190, 4, 0));
        foreach (var h in _world.Houses) h.AddWareCasts(_people, near);
        foreach (var pile in GoodsPile.OnMap) pile.AddCast(_people, near);
        _world.Gear.AddCasts(_people, near);
        bool nobody = WeightTrials.Is(WeightTrials.Trial.NoPeople);
        foreach (var doll in Klippdocka.OnMap)
        {
            // Provet Utan folk på en platta: skuggan försvinner med den som kastar den
            if (nobody) break;
            if (!doll.OnScreen || !doll.IsVisibleInTree() || Overview.IsLeftOut(doll.GetParent() as CanvasItem)) continue;
            var at = doll.GlobalPosition;
            if (doll.Aloft > 0)
            {
                // Det som flyger: en liten fläck på marken, så långt bort som höjden gör den
                var below = at + new Vector2(0, doll.Aloft) + Sun.Cast * doll.Aloft;
                if (near.HasPoint(below)) _people.Add(below, Vector2.One, new Color(doll.Figure.ShadowWidth * doll.Scale.Y * 0.8f, 9, 3, 0));
                continue;
            }
            if (!near.HasPoint(at)) continue;
            var figure = doll.Figure;
            float size = doll.Scale.Y, height = figure.Height * size;
            bool upright = figure.IsPerson;
            _people.Add(at, Vector2.One, new Color(upright ? height * 0.5f : doll.Breadth * size * 1.25f, height, upright ? 1 : 2, doll.StepPhase));
        }
        _people.End();
        _lamps.Begin();
        if (Daylight.Darkness > 0)
            foreach (var h in _world.Houses)
                if (near.Intersects(new Rect2(h.Position - new Vector2(256, 512), new Vector2(896, 768)))) h.Light?.AddPools(_lamps);
        if (Daylight.Darkness > 0)
            foreach (var place in _world.Landmarks)
                if (near.HasPoint(place.Position + new Vector2(192, -192))) place.AddPools(_lamps);
        _lamps.End();
    }

    /// <summary>Vimplarna vid platserna: stången, och duken som den går i vinden just nu. Rakt till motorn, som det som faller.</summary>
    private void DrawFlags(Rect2 near)
    {
        if (_world.Landmarks.Count == 0) return;
        var on = _flags.GetCanvasItem();
        if (_flagged) RenderingServer.CanvasItemClear(on);
        _flagged = false;
        foreach (var place in _world.Landmarks)
        {
            if (!near.Grow(WorldView.Tile).HasPoint(place.PoleAt)) continue;
            place.Flag.AddShadow(on, place.PoleAt, place.PoleUp);
            _flagged = true;
        }
        _flagged |= _world.Gear.AddShadows(on, near);
    }

    // ---- Husen ----

    private readonly List<Vector2> _corners = new(), _heights = new();
    private readonly List<int> _indices = new();

    /// <summary>Huset som läggs till just nu, och vilket på tomten: i en backe är det högre över marken där den faller undan (HouseStand).</summary>
    private HouseStand? _stand;
    private Vector2 _corner;
    private int _on;

    /// <summary>Husen och murarna. Svarar om något av dem har ändrats sedan sist.</summary>
    private bool DrawHouses()
    {
        var hash = new HashCode();
        foreach (var h in _world.Houses) hash.Add((h.Building.Id, (int)h.Building.Stage, (int)(h.Risen * 24), h.IsReady));
        foreach (var w in _world.Walls) hash.Add((w.Building.Id, w.Height));
        int built = hash.ToHashCode();
        if (built == _built) return false;
        _built = built;
        _corners.Clear();
        _heights.Clear();
        _indices.Clear();
        foreach (var h in _world.Houses)
        {
            float risen = h.Risen;
            if (risen <= 0) continue;
            if (h.Art is { Shapes.Length: > 0 } art)
                foreach (var shape in art.Shapes)
                {
                    (_stand, _corner, _on) = (h.Stand, h.Position, art.Look.HouseOf(shape.Bit));
                    AddShape(shape, h.Position, risen);
                }
            else
                foreach (var (left, right, front, depth, height) in Plainly(h.Building.Def.Id))
                {
                    (_stand, _corner, _on) = (h.Stand, h.Position, 0);
                    AddBox(h.Position + new Vector2(left, -front), right - left, depth, height * risen);
                }
            // Bakugnen, silon och klockstapeln växer med huset
            if (h.Art is { } own)
                foreach (var body in own.Bodies)
                {
                    if (!own.Look.Bits[body.Bit].IsHouse) continue;
                    (_stand, _corner, _on) = (h.Stand, h.Position, own.Look.HouseOf(body.Bit));
                    AddBody(body, h.Position, risen);
                }
        }
        foreach (var place in _world.Landmarks)
        {
            foreach (var shape in place.Art.Shapes)
            {
                (_stand, _corner, _on) = (place.Stand, place.Position, place.Art.Look.HouseOf(shape.Bit));
                AddShape(shape, place.Position, 1);
            }
            foreach (var body in place.Art.Bodies)
            {
                if (!place.Art.Look.Bits[body.Bit].IsHouse) continue;
                (_stand, _corner, _on) = (place.Stand, place.Position, place.Art.Look.HouseOf(body.Bit));
                AddBody(body, place.Position, 1);
            }
            foreach (var line in place.Art.Hanging)
            {
                (_stand, _corner, _on) = (place.Stand, place.Position, place.Art.Look.HouseOf(line.Bit));
                AddHanging(line, place.Position);
            }
        }
        _stand = null;
        foreach (var w in _world.Walls)
            foreach (var (from, to) in w.Runs) AddFence(from, to, w.Height);
        LightMap.Reshape((ArrayMesh)_houses.Mesh, _corners.ToArray(), _heights.ToArray(), _indices.ToArray());
        return true;
    }

    /// <summary>Sakerna på gårdarna. Deras skuggor kommer när huset är färdigt och är borta när det börjar rivas, så nätet byggs sällan om.</summary>
    private void DrawThings()
    {
        var hash = new HashCode();
        foreach (var h in _world.Houses)
            if (h.IsReady) hash.Add(h.Building.Id);
        int now = hash.ToHashCode();
        if (now == _standingBy) return;
        _standingBy = now;
        _corners.Clear();
        _heights.Clear();
        _indices.Clear();
        _stand = null;
        foreach (var h in _world.Houses)
            if (h.IsReady && h.Art is { } art)
                foreach (var body in art.Bodies)
                    if (!art.Look.Bits[body.Bit].IsHouse) AddBody(body, h.Position, 1);
        // Pallen vid kafferepet finns inte i husets bild (BuildingView.Stool)
        foreach (var h in _world.Houses)
            if (h.IsReady && h.Building.Def.Table > 0)
                AddBox(h.Position + Places.StoolSeat + Places.StoolFoot - new Vector2(Places.StoolSize.X / 2, 0), Places.StoolSize.X, Places.StoolSize.Y, Places.StoolSize.Z);
        foreach (var place in _world.Landmarks)
            foreach (var body in place.Art.Bodies)
                if (!place.Art.Look.Bits[body.Bit].IsHouse) AddBody(body, place.Position, 1);
        LightMap.Reshape((ArrayMesh)_things.Mesh, _corners.ToArray(), _heights.ToArray(), _indices.ToArray());
    }

    /// <summary>Det som inte är ett hus med väggar och tak: vänster, höger, framkant, djup och höjd i världspixlar från fotavtryckets hörn.</summary>
    private static (float Left, float Right, float Front, float Depth, float Height)[] Plainly(string id) => id switch
    {
        "brunnen" => new (float, float, float, float, float)[] { (40, 108, 26, 36, 24), (24, 32, 68, 6, 72) },
        "kafferepet" => new (float, float, float, float, float)[] { (38, 196, 66, 58, 24) },
        "maskinhallen" => new (float, float, float, float, float)[] { (44, 306, 82, 118, 78), (80, 270, 82, 118, 118), (124, 226, 82, 118, 138) },
        "mjolkpallen" => new (float, float, float, float, float)[] { (12, 98, 33, 46, 46) },
        "vedtraven" => new (float, float, float, float, float)[] { (24, 106, 22, 48, 108) },
        _ => Array.Empty<(float, float, float, float, float)>(),
    };

    /// <summary>
    /// Ett hus. Bilden är ritad så att marken bakom framväggen ligger på samma plats som på kartan, och höjder rakt upp, så
    /// husets hörn på marken och dess höjder går att läsa rakt ur måtten (HouseShape).
    /// </summary>
    private void AddShape(HouseShape s, Vector2 at, float risen)
    {
        // Skuggan börjar på marken under huset, också när det står högre upp
        var ground = new Vector2(0, s.Lift);
        Vector2 a = at + s.Left + ground, b = at + s.Right + ground, c = b + s.Back, d = a + s.Back;
        float left = (s.Lift + s.Left.Y - s.EaveLeft.Y) * risen, right = (s.Lift + s.Right.Y - s.EaveRight.Y) * risen;
        float foot = s.Lift + (s.Left.Y + s.Right.Y) / 2;
        switch (s.Form)
        {
            case "langsida":
            {
                // Nocken går från vänster till höger mitt över huset
                float top = (foot + s.Back.Y / 2 - s.Ridge.Y) * risen;
                Vector2 e = a + s.Back / 2, f = b + s.Back / 2;
                Face((a, 0), (b, 0), (b, right), (a, left));
                Face((d, 0), (c, 0), (c, right), (d, left));
                Face((a, 0), (d, 0), (d, left), (a, left));
                Face((b, 0), (c, 0), (c, right), (b, right));
                Face((a, left), (b, right), (f, top), (e, top));
                Face((d, left), (c, right), (f, top), (e, top));
                Side((a, left), (d, left), (e, top));
                Side((b, right), (c, right), (f, top));
                break;
            }
            case "gavel":
            {
                float top = (foot + s.Back.Y / 2 - s.Ridge.Y) * risen;
                Vector2 e = (a + b) / 2, f = e + s.Back;
                Face((a, 0), (b, 0), (b, right), (a, left));
                Face((d, 0), (c, 0), (c, right), (d, left));
                Face((a, 0), (d, 0), (d, left), (a, left));
                Face((b, 0), (c, 0), (c, right), (b, right));
                Face((a, left), (d, left), (f, top), (e, top));
                Face((b, right), (c, right), (f, top), (e, top));
                Side((a, left), (b, right), (e, top));
                Side((d, left), (c, right), (f, top));
                break;
            }
            default:
            {
                // Ett enda fall: högst bak (pulpet) eller högst åt ena sidan (halvtak)
                float back = s.Form == "pulpet" ? (foot + s.Back.Y - s.Ridge.Y) * risen : 0;
                float backLeft = Mathf.Max(back, left), backRight = Mathf.Max(back, right);
                Face((a, 0), (b, 0), (b, right), (a, left));
                Face((d, 0), (c, 0), (c, backRight), (d, backLeft));
                Face((a, 0), (d, 0), (d, backLeft), (a, left));
                Face((b, 0), (c, 0), (c, backRight), (b, right));
                Face((a, left), (b, right), (c, backRight), (d, backLeft));
                break;
            }
        }
        if (s.Chimney is not { } pipe || risen < 1) return;
        // Skorstenen står på nocken
        var on = a + s.Back / 2 + new Vector2(pipe.X - s.Left.X - s.Back.X / 2, 0);
        AddBox(new Vector2(on.X - 8, on.Y + 6), 16, 12, on.Y - at.Y - pipe.Y);
    }

    /// <summary>En låda med framkantens vänstra hörn i at.</summary>
    private void AddBox(Vector2 at, float width, float depth, float height)
    {
        var back = new Vector2(depth * 0.36f, -depth);
        Vector2 a = at, b = at + new Vector2(width, 0), c = b + back, d = a + back;
        Face((a, 0), (b, 0), (b, height), (a, height));
        Face((d, 0), (c, 0), (c, height), (d, height));
        Face((a, 0), (d, 0), (d, height), (a, height));
        Face((b, 0), (c, 0), (c, height), (b, height));
        Face((a, height), (b, height), (c, height), (d, height));
    }

    /// <summary>De tolv trianglarna i en skiva: hörnen 0 till 3 är dess botten, framifrån och runt, och 4 till 7 dess ovansida.</summary>
    private static readonly int[] BodyFaces = { 0, 1, 2, 0, 2, 3, 4, 5, 6, 4, 6, 7, 0, 1, 5, 0, 5, 4, 1, 2, 6, 1, 6, 5, 2, 3, 7, 2, 7, 6, 3, 0, 4, 3, 4, 7 };

    private void AddBody(ShadowBody body, Vector2 at, float risen)
    {
        int first = _corners.Count;
        Corner(at + body.LowLeft, body.Low);
        Corner(at + body.LowRight, body.Low);
        Corner(at + body.LowRight + body.Back, body.Low);
        Corner(at + body.LowLeft + body.Back, body.Low);
        Corner(at + body.HighLeft, body.High);
        Corner(at + body.HighRight, body.High);
        Corner(at + body.HighRight + body.Back, body.High);
        Corner(at + body.HighLeft + body.Back, body.High);
        foreach (int i in BodyFaces) _indices.Add(first + i);

        void Corner(Vector2 on, float up)
        {
            up *= risen;
            _corners.Add(on);
            _heights.Add(new Vector2(up > 0 && _stand is not null ? Mathf.Max(0, up + _stand.Under(on - _corner, _on)) : up, 0));
        }
    }

    /// <summary>En lina i luften, som ett plant band, eller en lykta, som en rund skiva: skuggan är lika bred var solen än står.</summary>
    private void AddHanging(ShadowString s, Vector2 at)
    {
        const int Around = 10;
        int first = _corners.Count;
        if (s.From != s.To)
        {
            var across = (s.To - s.From).Orthogonal().Normalized() * s.Width / 2;
            Face((at + s.From - across, Over(s.From, s.FromUp)), (at + s.To - across, Over(s.To, s.ToUp)), (at + s.To + across, Over(s.To, s.ToUp)), (at + s.From + across, Over(s.From, s.FromUp)));
            return;
        }
        for (int i = 0; i < Around; i++)
        {
            _corners.Add(at + s.From + Vector2.FromAngle(i * Mathf.Tau / Around) * s.Width / 2);
            _heights.Add(new Vector2(Over(s.From, s.FromUp), 0));
            if (i > 1) _indices.AddRange(new[] { first, first + i - 1, first + i });
        }

        float Over(Vector2 on, float up) => _stand is null ? up : Mathf.Max(0, up + _stand.Under(at + on - _corner, _on));
    }

    /// <summary>En mur eller gärdsgård mellan två punkter, några pixlar tjock så att den syns också när solen lyser längs den.</summary>
    private void AddFence(Vector2 from, Vector2 to, float height)
    {
        var across = (to - from).Orthogonal().Normalized() * 5;
        Face((from - across, 0), (to - across, 0), (to - across, height), (from - across, height));
        Face((from + across, 0), (to + across, 0), (to + across, height), (from + across, height));
        Face((from - across, height), (to - across, height), (to + across, height), (from + across, height));
    }

    private void Face((Vector2 At, float Up) a, (Vector2 At, float Up) b, (Vector2 At, float Up) c, (Vector2 At, float Up) d)
    {
        int i = _corners.Count;
        foreach (var (at, up) in new[] { a, b, c, d })
        {
            _corners.Add(at);
            _heights.Add(new Vector2(up > 0 && _stand is not null ? Mathf.Max(0, up + _stand.Under(at - _corner, _on)) : up, 0));
        }
        _indices.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
    }

    private void Side((Vector2 At, float Up) a, (Vector2 At, float Up) b, (Vector2 At, float Up) c) => Face(a, b, c, c);
}
