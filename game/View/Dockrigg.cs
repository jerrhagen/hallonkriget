using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// Vilken sida figuren visar. Sidovyn tittar åt höger och speglas åt vänster. Ekipagen är ritade också däremellan: F22 pekar snett mot
/// oss, 22 grader nedåt i bilden, och B22 lika mycket uppåt.
/// </summary>
public enum DollView { Side, Front, Back, F10, F22, F45, F68, B10, B22, B45, B68 }

/// <summary>Vyernas namn i riggarna och åt vilket håll nosen pekar i dem.</summary>
public static class DollViews
{
    public static readonly string[] Names = { "sida", "fram", "bak", "f10", "f22", "f45", "f68", "b10", "b22", "b45", "b68" };

    /// <summary>Nosens vinkel i bild, i radianer nedåt från höger (VINKLAR i art/animals/modell.py).</summary>
    private static readonly float[] Angles = System.Array.ConvertAll(new float[] { 0, 90, -90, 10, 22, 45, 68, -10, -22, -45, -68 }, Mathf.DegToRad);

    public static int Count => Names.Length;

    public static float Angle(DollView view) => Angles[(int)view];

    public static bool IsBack(int view) => Angles[view] < 0;

    /// <summary>Vyn som är närmast vinkeln. Den som visas nu får vara lite längre bort, så att det inte växlar fram och tillbaka.</summary>
    public static DollView Nearest(float angle, DollView now)
    {
        const float holds = 0.05f;
        var best = now;
        float least = Mathf.Abs(angle - Angle(now)) - holds;
        for (int i = 0; i < Count; i++)
            if (Mathf.Abs(angle - Angles[i]) < least) (best, least) = ((DollView)i, Mathf.Abs(angle - Angles[i]));
        return best;
    }
}

/// <summary>
/// Riggarna från art/people/folk.py, art/animals/djur.py och art/gomt/figurer.py: atlasen med delar, skeletten med sina
/// rörelser och figurerna. Läses en gång, på en egen tråd (WarmStart). Formatet står i art/people/README.md.
/// </summary>
public static class DollLibrary
{
    private static readonly string[] Rigs = { "res://art/people/folk", "res://art/animals/djur", "res://art/gomt/figurer", "res://art/vilt/vilt" };
    private static readonly string[] ViewNames = DollViews.Names;

    /// <summary>
    /// Gubbens kamrater har ett eget ark, som läses först när någon av dem ska ritas. De finns bara i matcher med platser, och
    /// alla andra ska slippa bilderna i minnet.
    /// </summary>
    private const string Gang = "res://art/people/ganget";

    private static bool _gangIsRead;

    private sealed record Library(Dictionary<string, DollFigure> Figures, Dictionary<string, DollPart> Parts, List<DollSheet> Sheets)
    {
        /// <summary>Folkets kroppar, som kamraterna delar.</summary>
        public Dictionary<string, DollSkeleton> People { get; } = new();
    }

    private static Task<Library>? _reading;
    private static Library? _library;

    private static Dictionary<string, DollFigure> Figures => (_library ??= Finish()).Figures;

    /// <summary>Börjar läsa riggen och arken vid sidan av.</summary>
    public static void Begin()
    {
        if (_reading is not null) return;
        _reading = Background.Run(Load);
        // Arken är det som tar längst tid. Heter de något annat i riggen läses de när det syns.
        foreach (var rig in Rigs) Pictures.Begin($"{rig}@2x.png");
    }

    /// <summary>Väntar på riggen och hämtar arken. Bilderna rörs bara på huvudtråden.</summary>
    private static Library Finish()
    {
        Begin();
        var library = _reading!.GetAwaiter().GetResult();
        foreach (var sheet in library.Sheets) sheet.Load();
        return library;
    }

    public static bool Has(string figure) => Figures.ContainsKey(figure) || ReadGang(figure) && Figures.ContainsKey(figure);

    /// <summary>Kamraterna ska vara med i matchen: läs dem medan gården läses, så att det inte hackar när de går ut.</summary>
    public static void ReadGang() => ReadGang("t_ganget");

    /// <summary>Läser kamraternas ark om figuren är en av dem. Svarar om det lästes nu. Bara på huvudtråden.</summary>
    private static bool ReadGang(string figure)
    {
        if (_gangIsRead || !figure.Contains("_ganget", StringComparison.Ordinal)) return false;
        _gangIsRead = true;
        _ = Figures;
        int before = _library!.Sheets.Count;
        Read(Gang, _library);
        foreach (var sheet in _library.Sheets.GetRange(before, _library.Sheets.Count - before)) sheet.Load();
        return true;
    }

    public static DollFigure Get(string figure) =>
        Has(figure) && Figures.TryGetValue(figure, out var f) ? f : throw new KeyNotFoundException($"Figuren {figure} finns inte i någon rigg.");

    public static DollPart? Part(string name)
    {
        _ = Figures;
        return _library!.Parts.GetValueOrDefault(name);
    }

    private static Library Load()
    {
        var library = new Library(new(), new(), new());
        foreach (var rig in Rigs) Read(rig, library);
        return library;
    }

    private static void Read(string rig, Library library)
    {
        // Som bytes: att göra text av tjugo megabyte tar lika lång tid som att tolka dem. Rörelserna är nästan allt, och de tolkas
        // en i taget (ReadSkeleton): som ett enda dokument tog filen över hundra megabyte till, och de blev kvar i .NET:s förråd.
        var file = Split(FileAccess.GetFileAsBytes(rig + "_rig.json"));
        using var doc = JsonDocument.Parse(Join(file, except: "skelett"));
        var root = doc.RootElement;
        var sheet = new DollSheet($"{rig[..rig.LastIndexOf('/')]}/{root.GetProperty("atlas").GetString()}");
        library.Sheets.Add(sheet);
        float zoom = root.GetProperty("zoom").GetSingle();

        // En del heter ibland likadant i båda atlaserna (skuggan); inom riggen gäller den egna.
        var own = new Dictionary<string, DollPart>();
        var edges = ReadEdges(root, rig, library.Sheets);
        foreach (var p in root.GetProperty("delar").EnumerateObject())
        {
            var v = p.Value;
            var region = new Rect2(v[0].GetSingle(), v[1].GetSingle(), v[2].GetSingle(), v[3].GetSingle());
            var part = new DollPart(sheet, region, new Rect2(-new Vector2(v[4].GetSingle(), v[5].GetSingle()) / zoom, region.Size / zoom)) { Edge = edges.GetValueOrDefault(p.Name) };
            own[p.Name] = part;
            library.Parts.TryAdd(p.Name, part);
        }

        var skeletons = new Dictionary<string, DollSkeleton>();
        foreach (var (name, json) in Split(file.Find(p => p.Name == "skelett").Json))
        {
            var body = skeletons[name] = ReadSkeleton(json);
            if (rig == Rigs[0]) library.People[name] = body;
            // Kamraternas fil har bara de rörelser som folkets saknar för samma kropp (Rigg.grund i art/people/docka.py).
            else if (rig == Gang)
                foreach (var (motion, m) in library.People[name].Motions) body.Motions.TryAdd(motion, m);
        }
        foreach (var f in root.GetProperty("figurer").EnumerateObject())
            library.Figures[f.Name] = ReadFigure(f.Name, f.Value, skeletons, own);
    }

    /// <summary>
    /// Ett objekts namn, och var i filen vart och ett av dess värden står. Räknar bara klamrar: att läsa alla tal för att hitta var nästa
    /// rörelse börjar tog en halv sekund. Riggarnas namn är id:n, så det finns aldrig ett citattecken i en text.
    /// </summary>
    private static List<(string Name, ReadOnlyMemory<byte> Json)> Split(ReadOnlyMemory<byte> json)
    {
        var values = new List<(string, ReadOnlyMemory<byte>)>();
        var s = json.Span;
        int depth = 0, start = 0;
        string? name = null;
        for (int i = 0; i < s.Length; i++)
        {
            byte c = s[i];
            if (c == '"')
            {
                int end = i + 1 + s[(i + 1)..].IndexOf((byte)'"');
                if (depth == 1) name ??= System.Text.Encoding.UTF8.GetString(s[(i + 1)..end]);
                i = end;
            }
            else if (c is (byte)'{' or (byte)'[') depth++;
            else if (c is (byte)'}' or (byte)']') depth--;
            else if (c == ':' && depth == 1) start = i + 1;
            if (name is null || c == '"' || !(c == ',' && depth == 1 || depth == 0)) continue;
            values.Add((name, json[start..i]));
            name = null;
        }
        return values;
    }

    /// <summary>Objektet igen, utan ett av värdena.</summary>
    private static ReadOnlyMemory<byte> Join(List<(string Name, ReadOnlyMemory<byte> Json)> values, string except)
    {
        var json = new System.Buffers.ArrayBufferWriter<byte>();
        using var writer = new Utf8JsonWriter(json);
        writer.WriteStartObject();
        foreach (var (name, value) in values)
        {
            if (name == except) continue;
            writer.WritePropertyName(name);
            writer.WriteRawValue(value.Span, skipInputValidation: true);
        }
        writer.WriteEndObject();
        writer.Flush();
        return json.WrittenMemory;
    }

    /// <summary>Delarnas mörka kanter, för vyn på håll: egna bilder i en egen liten atlas (se kanter i docka.py).</summary>
    private static Dictionary<string, DollPart> ReadEdges(JsonElement root, string rig, List<DollSheet> sheets)
    {
        var edges = new Dictionary<string, DollPart>();
        if (!root.TryGetProperty("kant", out var kant)) return edges;
        var sheet = new DollSheet($"{rig[..rig.LastIndexOf('/')]}/{kant.GetProperty("atlas").GetString()}");
        sheets.Add(sheet);
        float zoom = kant.GetProperty("zoom").GetSingle();
        foreach (var p in kant.GetProperty("delar").EnumerateObject())
        {
            var v = p.Value;
            var region = new Rect2(v[0].GetSingle(), v[1].GetSingle(), v[2].GetSingle(), v[3].GetSingle());
            edges[p.Name] = new DollPart(sheet, region, new Rect2(-new Vector2(v[4].GetSingle(), v[5].GetSingle()) / zoom, region.Size / zoom));
        }
        return edges;
    }

    private static DollSkeleton ReadSkeleton(ReadOnlyMemory<byte> json)
    {
        var values = Split(json);
        using var doc = JsonDocument.Parse(Join(values, except: "rorelser"));
        var e = doc.RootElement;
        var sk = new DollSkeleton();
        var slotBone = new Dictionary<string, string>();
        foreach (var p in e.GetProperty("plats").EnumerateObject()) slotBone[p.Name] = p.Value.GetString()!;
        for (int view = 0; view < DollViews.Count; view++)
        {
            if (!e.GetProperty("ben").TryGetProperty(ViewNames[view], out var bones)) continue;
            int n = bones.GetArrayLength();
            var index = new Dictionary<string, int>();
            var parents = new int[n];
            var rest = new Vector2[n];
            var names = new string[n];
            for (int i = 0; i < n; i++)
            {
                names[i] = bones[i][0].GetString()!;
                index[names[i]] = i;
                rest[i] = new Vector2(bones[i][2].GetSingle(), bones[i][3].GetSingle());
            }
            for (int i = 0; i < n; i++)
            {
                var parent = bones[i][1].GetString()!;
                parents[i] = parent == "" ? -1 : index[parent];
            }
            var whole = sk.Views[view] = new DollBones(names, index, parents, rest, SortParentsFirst(parents), ReadSlots(e.GetProperty("ordning").GetProperty(ViewNames[view]), slotBone, index, view == 0));
            if (!e.TryGetProperty("speglat", out var mirrored) || !mirrored.TryGetProperty(ViewNames[view], out var other)) continue;
            var moved = (Vector2[])rest.Clone();
            foreach (var b in other.GetProperty("ben").EnumerateObject()) moved[index[b.Name]] = new Vector2(b.Value[0].GetSingle(), b.Value[1].GetSingle());
            sk.Mirrors[view] = whole with { Rest = moved, Slots = ReadSlots(other.GetProperty("ordning"), slotBone, index, view == 0) };
        }
        foreach (var (name, value) in Split(values.Find(v => v.Name == "rorelser").Json))
        {
            using var one = JsonDocument.Parse(value);
            var motion = sk.Motions[name] = ReadMotion(name, one.RootElement, sk.Views);
            if (!one.RootElement.TryGetProperty("ordning", out var own)) continue;
            for (int view = 0; view < DollViews.Count; view++)
                if (own.TryGetProperty(ViewNames[view], out var order)) motion.Slots[view] = ReadSlots(order, slotBone, sk.Views[view]!.Index, view == 0);
        }
        return sk;
    }

    /// <summary>Ritordningen i en vy, från det som är längst bort.</summary>
    private static DollSlot[] ReadSlots(JsonElement slots, Dictionary<string, string> slotBone, Dictionary<string, int> index, bool side)
    {
        var order = new List<DollSlot>();
        foreach (var o in slots.EnumerateArray())
        {
            string slot = o.GetString()!;
            string bone = slotBone.GetValueOrDefault(slot, slot);
            bool far = side && (slot.StartsWith("armB") || slot.StartsWith("benB"));
            order.Add(new DollSlot(slot, index.GetValueOrDefault(bone, -1), far));
        }
        return order.ToArray();
    }

    /// <summary>Ordningen att räkna benen i: föräldern alltid före barnet.</summary>
    private static int[] SortParentsFirst(int[] parents)
    {
        var order = new List<int>();
        var done = new bool[parents.Length];
        while (order.Count < parents.Length)
            for (int i = 0; i < parents.Length; i++)
            {
                if (done[i] || (parents[i] >= 0 && !done[parents[i]])) continue;
                done[i] = true;
                order.Add(i);
            }
        return order.ToArray();
    }

    private static DollMotion ReadMotion(string name, JsonElement e, DollBones?[] bones)
    {
        // En gest rör bara några ben. De andra lämnas åt rörelsen den läggs ovanpå.
        string[]? only = e.TryGetProperty("ben", out var some) ? System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(some.EnumerateArray(), b => b.GetString()!)) : null;
        var m = new DollMotion
        {
            Name = name,
            Frames = e.GetProperty("bilder").GetInt32(),
            Length = e.TryGetProperty("langd", out var l) ? l.GetSingle() : 0,
            Loop = !e.TryGetProperty("om", out var o) || o.GetBoolean(),
            Mood = e.TryGetProperty("humor", out var h) ? h.GetString()! : "",
            Tool = e.TryGetProperty("verktyg", out var t) ? t.GetString() : null,
            Other = e.TryGetProperty("andra", out var an) ? an.GetString() : null,
            ToolUntil = e.TryGetProperty("verktyg_till", out var tt) ? tt.GetInt32() : int.MaxValue,
            Drops = e.TryGetProperty("tappar", out var d) ? d.GetInt32() : int.MaxValue,
            Hit = e.TryGetProperty("slag", out var s) ? s.GetInt32() : -1,
            Beat = Audio.GameAudio.BeatOf(name),
            Fps = e.TryGetProperty("fart", out var f) ? f.GetSingle() : 12,
            Turns = e.TryGetProperty("varv", out var turns) ? System.Array.ConvertAll(System.Linq.Enumerable.ToArray(turns.EnumerateArray()), k => k.GetInt32()) : null,
            Pivot = e.TryGetProperty("stang", out var pole) ? pole.GetSingle() : 0,
            Cues = e.TryGetProperty("tecken", out var cues) ? System.Array.ConvertAll(System.Linq.Enumerable.ToArray(cues.EnumerateArray()), c => (c[0].GetInt32(), c[1].GetString()!)) : System.Array.Empty<(int, string)>(),
        };
        for (int view = 0; view < DollViews.Count; view++)
        {
            if (!e.TryGetProperty(ViewNames[view], out var frames)) continue;
            int i = 0, bonesEach = bones[view]!.Index.Count;
            var index = bones[view]!.Index;
            var all = new DollBone[frames.GetArrayLength() * bonesEach];
            foreach (var frame in frames.EnumerateArray())
            {
                int j = 0;
                foreach (var b in frame.EnumerateArray()) all[i + (only is null ? j++ : index[only[j++]])] = ReadBone(b);
                i += bonesEach;
            }
            m.Poses[view] = new DollPoses(all, bonesEach);
            if (only is not null)
            {
                m.Moves[view] = new bool[index.Count];
                foreach (var b in only) m.Moves[view]![index[b]] = true;
            }
            if (e.TryGetProperty("framfor", out var front) && front.TryGetProperty(ViewNames[view], out var arms)) m.InFront[view] = arms.GetString()!;
        }
        return m;
    }

    /// <summary>0, [vridning], [vridning, dx, dy] eller [vridning, dx, dy, skala x, skala y].</summary>
    private static DollBone ReadBone(JsonElement b)
    {
        if (b.ValueKind == JsonValueKind.Number) return new DollBone(0, Vector2.Zero, Vector2.One);
        int n = b.GetArrayLength();
        return new DollBone(Mathf.DegToRad(b[0].GetSingle()),
            n > 2 ? new Vector2(b[1].GetSingle(), b[2].GetSingle()) : Vector2.Zero,
            n > 4 ? new Vector2(b[3].GetSingle(), b[4].GetSingle()) : Vector2.One);
    }

    private static DollFigure ReadFigure(string name, JsonElement e, Dictionary<string, DollSkeleton> skeletons, Dictionary<string, DollPart> parts)
    {
        var f = new DollFigure
        {
            Name = name,
            Skeleton = skeletons[e.GetProperty("skelett").GetString()!],
            Height = e.GetProperty("hojd").GetSingle(),
            Hold = e.GetProperty("hall").GetString()!,
            Work = e.GetProperty("arbete").GetString()!,
            Strike = e.GetProperty("slag").GetString()!,
            Gait = e.TryGetProperty("gang", out var g) ? g.GetString()! : "",
            AlwaysFrame = e.TryGetProperty("mes", out var mes) && mes.GetBoolean(),
            Shadow = parts["skugga"],
            ShadowWidth = e.GetProperty("skugga").GetSingle(),
            ShadowX = e.GetProperty("skugga_x").GetSingle(),
            StraightShadow = e.TryGetProperty("skugga_rakt", out var straight) ? new Vector3(straight[0].GetSingle(), straight[1].GetSingle(), straight[2].GetSingle()) : null,
        };
        for (int view = 0; view < DollViews.Count; view++)
        {
            if (!e.GetProperty("delar").TryGetProperty(ViewNames[view], out var slots)) continue;
            var d = new Dictionary<string, DollPiece>();
            foreach (var s in slots.EnumerateObject())
                d[s.Name] = new DollPiece(parts[s.Value[0].GetString()!], s.Value[1].GetSingle(), new Vector2(s.Value[2].GetSingle(), s.Value[3].GetSingle()));
            f.Pieces[view] = d;
        }
        if (e.TryGetProperty("barn", out var children))
            foreach (var c in children.EnumerateArray())
            {
                var motions = new Dictionary<string, string>();
                foreach (var m in c.GetProperty("rorelser").EnumerateObject()) motions[m.Name] = m.Value.GetString()!;
                f.Children.Add(new DollChild(c.GetProperty("plats").GetString()!, c.GetProperty("ben").GetString()!, c.GetProperty("figur").GetString()!,
                    new Vector2(c.GetProperty("x").GetSingle(), c.GetProperty("y").GetSingle()), motions, ChildViews(c)));
            }
        if (e.TryGetProperty("skugga_snett", out var slanted))
            for (int view = 0; view < DollViews.Count; view++)
                if (slanted.TryGetProperty(ViewNames[view], out var s))
                    f.SlantedShadows[view] = new DollShadow(new Vector2(s[0].GetSingle(), s[1].GetSingle()), Mathf.DegToRad(s[2].GetSingle()), new Vector2(s[3].GetSingle(), s[4].GetSingle()));
        return f;
    }

    /// <summary>Vyn som ryttaren visas i, för var och en av ekipagets. Folket är bara ritat från sidan, framifrån och bakifrån.</summary>
    private static DollView[] ChildViews(JsonElement child)
    {
        var views = new DollView[DollViews.Count];
        for (int view = 0; view < views.Length; view++)
            views[view] = child.TryGetProperty("vyer", out var map) && map.TryGetProperty(ViewNames[view], out var name) ? (DollView)System.Array.IndexOf(ViewNames, name.GetString()) : (DollView)view;
        return views;
    }
}

/// <summary>Ett ark med delar. Riggen läses på en egen tråd, och bilden hämtas efteråt på huvudtråden.</summary>
public sealed class DollSheet
{
    private readonly string _path;

    public DollSheet(string path) => _path = path;

    public Texture2D Texture { get; private set; } = null!;

    public void Load() => Texture = Pictures.Get(_path);
}

/// <summary>En bit av atlasen. Target är var den ritas kring sin vridpunkt, i världspixlar.</summary>
public sealed record DollPart(DollSheet Sheet, Rect2 Region, Rect2 Target)
{
    public Texture2D Texture => Sheet.Texture;

    /// <summary>Delens siluett, lite bredare än delen. Ritas bakom hela figuren när den är liten på skärmen.</summary>
    public DollPart? Edge { get; init; }
}

public readonly record struct DollPiece(DollPart Part, float Scale, Vector2 Offset);

public readonly record struct DollBone(float Rotation, Vector2 Offset, Vector2 Scale);

/// <summary>
/// En rörelses bildrutor i en vy, efter varandra i en enda lista. Med en lista per bildruta blev det tvåhundratusen ting för
/// skräpsamlaren att gå igenom.
/// </summary>
public sealed class DollPoses
{
    private readonly DollBone[] _all;
    private readonly int _bones;

    public DollPoses(DollBone[] all, int bones) => (_all, _bones) = (all, bones);

    public System.ReadOnlySpan<DollBone> this[int frame] => new(_all, frame * _bones, _bones);
}

/// <summary>En plats i ritordningen. Far är armen och benet på bortre sidan, som ritas mörkare.</summary>
public readonly record struct DollSlot(string Name, int Bone, bool Far);

public sealed record DollBones(string[] Names, Dictionary<string, int> Index, int[] Parents, Vector2[] Rest, int[] Order, DollSlot[] Slots);

public sealed class DollSkeleton
{
    public DollBones?[] Views { get; } = new DollBones?[DollViews.Count];

    /// <summary>Samma ben när bilden är spegelvänd, där något sitter annorlunda då: folket på ett ekipage byter inte sida (lagg_till_modell i vyer.py).</summary>
    public DollBones?[] Mirrors { get; } = new DollBones?[DollViews.Count];

    public DollBones Bones(int view, bool mirrored) => (mirrored ? Mirrors[view] : null) ?? Views[view]!;
    public Dictionary<string, DollMotion> Motions { get; } = new();
}

public sealed class DollMotion
{
    public string Name { get; init; } = "";
    public int Frames { get; init; }

    /// <summary>Så många världspixlar går figuren på ett varv. Noll: rörelsen går på klockan.</summary>
    public float Length { get; init; }
    public bool Loop { get; init; }

    /// <summary>Ansiktet (och luvan) under rörelsen: "", "ledsen" eller "arg".</summary>
    public string Mood { get; init; } = "";

    /// <summary>En annan del i handen än figurens egen, "" för tom hand, null för den egna.</summary>
    public string? Tool { get; init; }
    public int ToolUntil { get; init; }

    /// <summary>Det som hålls i den andra handen under rörelsen, som såskäppan. Null för figurens eget.</summary>
    public string? Other { get; init; }

    /// <summary>Från den bildrutan är handen tom: det som hölls är kastat.</summary>
    public int Drops { get; init; }

    /// <summary>Bildrutan där rörelsen hörs, eller -1 (GameAudio.Strokes.cs).</summary>
    public int Beat { get; init; } = -1;

    /// <summary>Bildrutan där slaget träffar eller skottet går, eller -1.</summary>
    public int Hit { get; init; }
    public float Fps { get; init; }

    /// <summary>Så många åttondels varv hen är vriden i var bildruta: den som snurrar runt i slaget. Null för alla andra.</summary>
    public int[]? Turns { get; init; }

    /// <summary>Snurrar runt något som står så långt framför hen (skaftet i marken) i stället för på fläcken.</summary>
    public float Pivot { get; init; }

    /// <summary>Det som ska höras eller synas i en viss bildruta: mössan landar, tänderna fastnar i marken (PersonView.Konster.cs).</summary>
    public (int Frame, string Name)[] Cues { get; init; } = System.Array.Empty<(int, string)>();
    public DollPoses?[] Poses { get; } = new DollPoses?[DollViews.Count];

    /// <summary>För en gest: benen den rör, per vy. Null för en hel rörelse.</summary>
    public bool[]?[] Moves { get; } = new bool[]?[DollViews.Count];

    /// <summary>Armarna (F, B) som ritas framför allt annat, per vy: handen som torkar pannan.</summary>
    public string[] InFront { get; } = System.Array.ConvertAll(DollViews.Names, _ => "");

    /// <summary>Ritordningen per vy när rörelsen behöver en annan än skelettets, annars null.</summary>
    public DollSlot[]?[] Slots { get; } = new DollSlot[]?[DollViews.Count];
}

/// <summary>En figur som sitter på en annan: ryttaren på suggan, föraren på traktorn.</summary>
public sealed record DollChild(string Slot, string Bone, string Figure, Vector2 Offset, Dictionary<string, string> Motions, DollView[] Views);

/// <summary>Skuggan på marken i en vy snett ifrån: en vriden oval.</summary>
public readonly record struct DollShadow(Vector2 Size, float Turn, Vector2 At)
{
    /// <summary>Hur bred den är i bild.</summary>
    public float Breadth => new Vector2(Size.X * Mathf.Cos(Turn), Size.Y * Mathf.Sin(Turn)).Length();
}

public sealed class DollFigure
{
    public string Name { get; init; } = "";
    public DollSkeleton Skeleton { get; init; } = null!;
    public float Height { get; init; }

    /// <summary>Hur figuren håller sitt verktyg: rörelserna ga_ och vila_ med det namnet.</summary>
    public string Hold { get; init; } = "";
    public string Work { get; init; } = "";
    public string Strike { get; init; } = "";
    public string Gait { get; init; } = "";

    /// <summary>Har bärmesen på ryggen också när den är tom.</summary>
    public bool AlwaysFrame { get; init; }
    public DollPart Shadow { get; init; } = null!;
    public float ShadowWidth { get; init; }
    public float ShadowX { get; init; }

    /// <summary>Skuggan framifrån och bakifrån när den är en annan än från sidan: bredd, höjd och mitt i höjdled. Null för folket.</summary>
    public Vector3? StraightShadow { get; init; }

    /// <summary>Skuggorna i vyerna som är ritade ur en modell. Null från sidan.</summary>
    public DollShadow?[] SlantedShadows { get; } = new DollShadow?[DollViews.Count];

    /// <summary>Ritad i så många vinklar att den vrids genom en sväng: ekipagen (art/animals/snett.py).</summary>
    public bool AllRound => Pieces[(int)DollView.F22] is not null;

    /// <summary>Ritad från sidan, framifrån, bakifrån och snett däremellan: folket vänder sig ett åttondels varv i taget.</summary>
    public bool EightWays => Pieces[(int)DollView.F45] is not null && !AllRound;

    /// <summary>Står på två ben, som folk och tomtar. Djur och maskiner är breda.</summary>
    public bool IsPerson => Height > ShadowWidth * 1.6f;
    public Dictionary<string, DollPiece>?[] Pieces { get; } = new Dictionary<string, DollPiece>?[DollViews.Count];
    public List<DollChild> Children { get; } = new();
}
