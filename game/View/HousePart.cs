using System;
using System.Linq;
using System.Text.Json;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// En del av ett hus som rör sig, som den står i husmatt.json: var den ligger i arket (2×-pixlar), var den sitter på
/// huset, vad den sitter fast i och hur den rör sig. Skrivs av c.part i art/kit/sheet.py; orden förklaras i art/STIL.md.
/// </summary>
public sealed record PartSpec(string Name, string Motion, string When, Rect2 Region, Rect2 Place, Vector2 Pivot)
{
    /// <summary>Utslag i grader, sekunder per slag eller varv, och hur långt delen flyttar sig.</summary>
    public float Degrees { get; private init; }
    public float Pace { get; private init; } = 2;
    public float Strength { get; private init; } = 1;
    public float Width { get; private init; }
    public Vector2 Shift { get; private init; }

    /// <summary>Biten av huset som delen sitter på (HouseStand.Up).</summary>
    public int Bit { get; private init; } = -1;

    /// <summary>Flaggan är ritad åt det här hållet från stången.</summary>
    public int Way { get; private init; } = 1;

    /// <summary>Det av samma bit som är målat framför delen, som ett farstutak: en ruta i arket med delarna. Null när inget är det.</summary>
    public HouseBit? Cover { get; private init; }

    /// <summary>Numren på de andra bitarna av huset som ligger framför delen, som en korvställning. Räknas ut av art/kit/framfor.py.</summary>
    public int[] InFront { get; private init; } = Array.Empty<int>();

    /// <summary>Delen är en vara, som korven på sin krok. Null för det som alltid är där.</summary>
    public Ware? Ware { get; private init; }

    public bool IsDoor => Motion == "dorr";
    public bool IsSoft => Motion is "hang" or "vaj" or "topp";

    internal static PartSpec Read(JsonElement e, HouseLook? look)
    {
        float N(string name, float usual) => e.TryGetProperty(name, out var v) ? v.GetSingle() : usual;
        var a = e.GetProperty("ark");
        var size = new Vector2(a[2].GetSingle(), a[3].GetSingle());
        int bit = (int)N("bit", -1);
        HouseBit? cover = null;
        if (e.TryGetProperty("lapp", out var l) && look is not null && bit >= 0 && bit < look.Bits.Length)
        {
            float L(int i) => l[i].GetSingle();
            cover = look.Bits[bit] with { Ware = null, Goods = Array.Empty<HouseBit>(), Sheet = new Rect2(L(0), L(1), L(2), L(3)), At = new Vector2(L(4), -L(5)) };
        }
        return new PartSpec(e.GetProperty("namn").GetString()!, e.GetProperty("ror").GetString()!, e.GetProperty("nar").GetString()!,
            new Rect2(a[0].GetSingle() * 2, a[1].GetSingle() * 2, size * 2), new Rect2(HouseArt.Spot(e.GetProperty("vid")), size), HouseArt.Spot(e.GetProperty("faste")))
        {
            Degrees = N("grader", 0), Pace = N("takt", N("varv", 2)), Strength = N("styrka", 1), Width = N("bredd", 0),
            Shift = new Vector2(N("dx", 0), N("dy", 0)), Way = (int)N("at_hall", 1), Bit = bit, Ware = Ware.Read(e),
            Cover = cover, InFront = e.TryGetProperty("bakom", out var f) ? f.EnumerateArray().Select(n => n.GetInt32()).ToArray() : Array.Empty<int>(),
        };
    }
}

/// <summary>
/// En rörlig del på sin plats på huset. Tyg och löv är ett nät som tyg.gdshader böjer i vinden; allt annat är en bild
/// som vrids, skjuts eller tonas här. Det som hör till arbetet tar fart när det börjar och stannar mjukt.
/// </summary>
public partial class HousePart : Node2D
{
    private const int Grid = 10;

    private readonly PartSpec _spec;
    private readonly Vector2 _home;
    private readonly float _phase;
    private readonly CanvasItem _picture;
    private float _power, _angle, _turn = 1;

    /// <summary>origin är nodens förälder i husets mått: delen räknar sitt läge därifrån.</summary>
    public HousePart(PartSpec spec, Texture2D sheet, Vector2 origin, float phase)
    {
        (_spec, _phase) = (spec, phase);
        Position = _home = spec.Pivot - origin;
        AddChild(_picture = spec.IsSoft ? Cloth(spec, sheet) : new Sprite2D
        {
            Texture = sheet, RegionEnabled = true, RegionRect = spec.Region, Centered = false, Scale = new Vector2(0.5f, 0.5f), Position = spec.Place.Position - spec.Pivot,
        });
        if (spec.When is "arbete" or "eld") _power = 0;
        else _power = 1;
        if (spec.Motion == "glod") Modulate = new Color(1, 1, 1, 0);
    }

    public PartSpec Spec => _spec;

    // ---- Det som ligger framför ----

    /// <summary>Så många bitar av huset kan ligga framför en del (bakom.gdshaderinc).</summary>
    private const int MostInFront = 4;

    private ShaderMaterial? _behind;
    private Vector2 _holder;

    /// <summary>
    /// Delen göms där något på huset ligger framför den (PartSpec.Cover och InFront). holder är var nodens förälder sitter, från
    /// husets nedre vänstra hörn. bits: också bakom husets andra bitar. Bygget ställer dit dem efter delen, så där behövs det inte.
    /// </summary>
    public void Behind(HouseArt art, HouseStand stand, Vector2 holder, bool bits = true)
    {
        var front = bits ? _spec.InFront.Take(MostInFront).Select(i => art.Look.Bits[i]).ToArray() : Array.Empty<HouseBit>();
        if (_spec.Cover is null && front.Length == 0) return;
        _holder = holder;
        _behind = _picture.Material as ShaderMaterial ?? new ShaderMaterial { Shader = Pictures.Shader("del") };
        _picture.Material = _behind;
        if (_spec.Cover is { } cover)
        {
            _behind.SetShaderParameter("bakom_delar", art.PartSheet);
            _behind.SetShaderParameter("bakom_delar_matt", art.PartSheet.GetSize());
            _behind.SetShaderParameter("lapp_vid", Box(cover));
            _behind.SetShaderParameter("lapp_ark", cover.Sheet.Position);
            _behind.SetShaderParameter("lapp_lyft", Lifts(cover));
        }
        if (front.Length > 0)
        {
            Array.Resize(ref front, MostInFront);
            _behind.SetShaderParameter("bakom_hus", art.Done);
            _behind.SetShaderParameter("bakom_hus_matt", art.Done.GetSize());
            _behind.SetShaderParameter("bakom_antal", Math.Min(_spec.InFront.Length, MostInFront));
            _behind.SetShaderParameter("bit_vid", Array.ConvertAll(front, b => b is null ? Vector4.Zero : Box(b)));
            _behind.SetShaderParameter("bit_ark", Array.ConvertAll(front, b => b?.Sheet.Position ?? Vector2.Zero));
            _behind.SetShaderParameter("bit_lyft", Array.ConvertAll(front, b => b is null ? Vector2.Zero : Lifts(b)));
        }
        TellPlace();

        static Vector4 Box(HouseBit b) => new(b.At.X, b.At.Y, b.Sheet.Size.X, b.Sheet.Size.Y);
        Vector2 Lifts(HouseBit b) => new(stand.Up(b, b.At), stand.Up(b, b.At + new Vector2(b.Sheet.Size.X, 0)));
    }

    /// <summary>Dörren i ett hus som byggs: taket framför den gäller först när det sitter där. steps är hur långt bygget har kommit (BuildSite).</summary>
    public void BehindWhatStands(HouseArt art, float[] steps)
    {
        if (_behind is null || _spec.Cover is null || art.Timemap is not { } time) return;
        var bit = art.Look.Bits[_spec.Bit];
        _behind.SetShaderParameter("bakom_byggs", true);
        _behind.SetShaderParameter("bakom_tid", time);
        _behind.SetShaderParameter("bakom_tid_ark", new Vector4(bit.TimeSheet.Position.X, bit.TimeSheet.Position.Y, bit.TimeSheet.Size.X, bit.TimeSheet.Size.Y));
        _behind.SetShaderParameter("bakom_tid_vid", bit.TimeAt);
        _behind.SetShaderParameter("bakom_skeden", steps);
    }

    /// <summary>Skuggaren får veta var delen är, så att det som ligger framför står still när delen rör sig.</summary>
    private void TellPlace()
    {
        if (_behind is null) return;
        var at = Transform * (_picture is Node2D picture ? picture.Transform : Transform2D.Identity);
        _behind.SetShaderParameter("bakom_x", at.X);
        _behind.SetShaderParameter("bakom_y", at.Y);
        _behind.SetShaderParameter("bakom_o", at.Origin + _holder);
    }

    /// <summary>Husets färg har gått ur det, eller tillbaka.</summary>
    public Color Tone { set => _picture.SelfModulate = value; }

    /// <summary>Redan i gång när spelet börjar visas.</summary>
    public void StartAtOnce() => _power = 1;

    /// <summary>Vänd åt andra hållet kring sitt fäste, som fågelskrämman på sin påle. Bara tyg och löv, som inte räknas om här.</summary>
    public bool Turned
    {
        get => Scale.X < 0;
        set
        {
            Scale = new Vector2(value ? -1 : 1, 1);
            TellPlace();
        }
    }

    /// <summary>Någon har petat på vindflöjeln: den snurrar några varv innan den hittar vinden igen.</summary>
    public void Whirl() => _whirl = Mathf.Min(_whirl + 3.2f, 8);

    private float _whirl;

    private float? _hand;
    private bool _fed;

    /// <summary>
    /// Någon håller i delen, och den går så många varv som handen har gått (Workman). power är hur fast greppet är, 0 till 1. Null: den är
    /// släppt och stannar mjukt.
    /// </summary>
    public void InHand(float? rounds, float power)
    {
        _hand = rounds;
        if (rounds is not null) _power = power;
        _hangsFrom?.InHand(rounds, power);
    }

    private HousePart? _hangsFrom;

    /// <summary>
    /// Delen hänger i en annan, som brunnens stång i vippans ände. Den följer med precis dit änden går, och den som håller i den ena för
    /// båda. Gick de efter var sin klocka lossnade stången.
    /// </summary>
    public void HangFrom(HousePart other) => _hangsFrom = other;

    /// <summary>Det som matas in i sågen: så många pixlar fram, och lika mycket av andra änden är borta.</summary>
    public void Feed(float pixels)
    {
        _fed = true;
        Position = _home + new Vector2(pixels, 0);
        ((Sprite2D)_picture).RegionRect = _spec.Region with { Size = new Vector2(Mathf.Max(2, _spec.Region.Size.X - pixels * 2), _spec.Region.Size.Y) };
        TellPlace();
    }

    /// <summary>En punkt på delen, i husets mått där delen är stilla, dit den har flyttat sig nu. Räknat från nodens förälder.</summary>
    public Vector2 Carried(Vector2 at) => Transform * (at - _spec.Pivot);

    /// <summary>on: det som delen hör till är i gång. clock är husets egen klocka, så att vippan och hinken går i takt. open är hur öppen dörren är.</summary>
    public void Advance(float seconds, float clock, bool on, float open, float wind)
    {
        if (_spec.IsSoft || _fed) return;
        if (_behind is null)
        {
            Move(seconds, clock, on, open, wind);
            return;
        }
        var before = Transform;
        Move(seconds, clock, on, open, wind);
        if (Transform != before) TellPlace();
    }

    private void Move(float seconds, float clock, bool on, float open, float wind)
    {
        if (_hand is null) _power = Mathf.MoveToward(_power, on ? 1 : 0, seconds * 0.8f);
        float beat = _hand ?? clock / Mathf.Max(0.05f, _spec.Pace), wave = Mathf.Sin(beat * Mathf.Tau);
        float half = 0.5f - 0.5f * Mathf.Cos(beat * Mathf.Tau);          // 0 till 1 och tillbaka
        switch (_spec.Motion)
        {
            case "snurr" or "vev" when _hand is { } rounds:
                Rotation = _angle = rounds * Mathf.Tau;
                break;
            case "snurr" or "vev":
                if (_power <= 0) return;
                Rotation = _angle = Mathf.PosMod(_angle + seconds * _power * Mathf.Tau / _spec.Pace, Mathf.Tau);
                break;
            case "vindsnurr":
                Rotation = _angle = Mathf.PosMod(_angle + seconds * wind * wind * 1.6f * Mathf.Tau / _spec.Pace, Mathf.Tau);
                break;
            case "pendel":
                Rotation = Mathf.DegToRad(_spec.Degrees) * (_spec.When is "arbete" or "eld" ? wave * _power
                    : -0.8f * wind * Wind.Heading.X + (0.05f + 0.6f * wind) * Mathf.Sin(Wind.Time * 2.1f + _phase * 6));
                break;
            case "gung":
                Rotation = Mathf.DegToRad(_spec.Degrees) * half * _power;
                break;
            case "folj":
                Position = _hangsFrom?.Carried(_spec.Pivot) ?? _home + _spec.Shift * half * _power;
                Rotation = Mathf.DegToRad(_spec.Degrees) * half * _power;
                break;
            case "skjut":
                // Sakta fram och fort tillbaka
                float t = beat - Mathf.Floor(beat);
                Position = _home + _spec.Shift * _power * (t < 0.72f ? t / 0.72f : (1 - t) / 0.28f);
                break;
            case "gradda":
                float inne = Mathf.SmoothStep(0.25f, 0.6f, half);
                Position = _home + new Vector2(_spec.Shift.X * inne, -7 * inne) * _power;
                Rotation = -0.42f * inne * _power;
                break;
            case "blas":
                Scale = new Vector2(1, 1 - 0.30f * half * _power);
                break;
            case "kast":
                // Armen vinschas ner, hålls en stund och smäller upp
                float k = beat - Mathf.Floor(beat);
                float pull = k < 0.6f ? Mathf.SmoothStep(0, 1, k / 0.6f) : k < 0.74f ? 1 : -0.22f * Mathf.Exp(-(k - 0.74f) * 16) * Mathf.Cos((k - 0.74f) * 60);
                Rotation = -Mathf.DegToRad(_spec.Degrees) * pull * _power;
                break;
            case "glod":
                float flicker = 0.78f + 0.14f * Mathf.Sin(clock * 9.1f + _phase * 9) + 0.08f * Mathf.Sin(clock * 23.7f);
                Modulate = new Color(1, 1, 1, _power * flicker);
                break;
            case "flojel":
                // Tuppen söker vinden och är ritad med näbben åt höger: den svänger mest när en by kommer eller går, och när det är stilla
                // står den där den blev stående
                if (_whirl > 0)
                {
                    _whirl -= seconds;
                    _angle += seconds * Mathf.Min(_whirl, 3) * 6.5f;
                    _turn = Mathf.Cos(_angle);
                    Scale = new Vector2(_turn, 1);
                    break;
                }
                float aim = -Wind.Side * Mathf.Cos(0.35f + 0.75f * Mathf.Sin(Wind.Time * 0.5f + _phase) * Mathf.Min(1, 4 * wind) * (1.25f - wind));
                _turn = Mathf.MoveToward(_turn, aim, seconds * 1.4f);
                Scale = new Vector2(_turn, 1);
                break;
            case "dorr":
                // Gångjärnet står still och den fria kanten svänger ut mot gården
                float side = Mathf.Sign(_spec.Width);
                Transform = new Transform2D(new Vector2(1 - 0.72f * open, 0.24f * open * side), new Vector2(0, 1), _home);
                _picture.Modulate = Colors.White.Darkened(0.28f * open);
                break;
        }
    }

    private static MeshInstance2D Cloth(PartSpec spec, Texture2D sheet)
    {
        bool flag = spec.Motion == "vaj";
        var material = new ShaderMaterial { Shader = Pictures.Shader("tyg") };
        var mesh = Net(spec, sheet, flag && spec.Way < 0);
        material.SetShaderParameter("slag", spec.Motion switch { "hang" => 0, "vaj" => 1, _ => 2 });
        material.SetShaderParameter("storlek", spec.Place.Size);
        material.SetShaderParameter("styrka", spec.Strength);
        return new MeshInstance2D { Mesh = mesh, Texture = sheet, Material = material };
    }

    /// <summary>Delens bild som ett rutnät kring fästet. Flaggan vänds åt det håll det blåser.</summary>
    private static ArrayMesh Net(PartSpec spec, Texture2D sheet, bool turned)
    {
        const int side = Grid + 1;
        var (vertices, uvs, indices) = (new Vector2[side * side], new Vector2[side * side], new int[Grid * Grid * 6]);
        var full = sheet.GetSize();
        for (int y = 0; y < side; y++)
        for (int x = 0; x < side; x++)
        {
            var at = new Vector2(x, y) / Grid;
            var p = spec.Place.Position + at * spec.Place.Size - spec.Pivot;
            vertices[y * side + x] = turned ? new Vector2(-p.X, p.Y) : p;
            uvs[y * side + x] = (spec.Region.Position + at * spec.Region.Size) / full;
        }
        int i = 0;
        for (int y = 0; y < Grid; y++)
        for (int x = 0; x < Grid; x++)
        {
            int a = y * side + x;
            foreach (int k in new[] { a, a + 1, a + side + 1, a, a + side + 1, a + side }) indices[i++] = k;
        }
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = vertices;
        arrays[(int)Mesh.ArrayType.TexUV] = uvs;
        arrays[(int)Mesh.ArrayType.Index] = indices;
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh;
    }
}
