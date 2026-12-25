using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>Vilken sida figuren visar. Sidovyn tittar åt höger och speglas åt vänster.</summary>
public enum DollView { Side, Front, Back }

/// <summary>
/// Riggarna från art/people/folk.py, art/animals/djur.py och art/gomt/figurer.py: atlasen med delar, skeletten med sina
/// rörelser och figurerna. Läses en gång, på en egen tråd (WarmStart). Formatet står i art/people/README.md.
/// </summary>
public static class DollLibrary
{
    private static readonly string[] Rigs = { "res://art/people/folk", "res://art/animals/djur", "res://art/gomt/figurer", "res://art/vilt/vilt" };
    private static readonly string[] ViewNames = { "sida", "fram", "bak" };

    private sealed record Library(Dictionary<string, DollFigure> Figures, Dictionary<string, DollPart> Parts, List<DollSheet> Sheets);

    private static Task<Library>? _reading;
    private static Library? _library;

    private static Dictionary<string, DollFigure> Figures => (_library ??= Finish()).Figures;

    /// <summary>Börjar läsa riggen och arken vid sidan av.</summary>
    public static void Begin()
    {
        if (_reading is not null) return;
        _reading = Task.Run(Load);
        // Arken är det som tar längst tid. Heter de något annat i riggen läses de när det syns.
        foreach (var rig in Rigs) ResourceLoader.LoadThreadedRequest($"{rig}@2x.png");
    }

    /// <summary>Väntar på riggen och hämtar arken. Bilderna rörs bara på huvudtråden.</summary>
    private static Library Finish()
    {
        Begin();
        var library = _reading!.GetAwaiter().GetResult();
        foreach (var sheet in library.Sheets) sheet.Load();
        return library;
    }

    public static bool Has(string figure) => Figures.ContainsKey(figure);

    public static DollFigure Get(string figure) =>
        Figures.TryGetValue(figure, out var f) ? f : throw new KeyNotFoundException($"Figuren {figure} finns inte i någon rigg.");

    public static DollPart? Part(string name)
    {
        _ = Figures;
        return _library!.Parts.GetValueOrDefault(name);
    }

    private static Library Load()
    {
        var figures = new Dictionary<string, DollFigure>();
        var parts = new Dictionary<string, DollPart>();
        var sheets = new List<DollSheet>();
        foreach (var rig in Rigs)
        {
            // Som bytes: att göra text av sex megabyte tar lika lång tid som att tolka dem.
            using var doc = JsonDocument.Parse(FileAccess.GetFileAsBytes(rig + "_rig.json"));
            var root = doc.RootElement;
            var sheet = new DollSheet($"{rig[..rig.LastIndexOf('/')]}/{root.GetProperty("atlas").GetString()}");
            sheets.Add(sheet);
            float zoom = root.GetProperty("zoom").GetSingle();

            // En del heter ibland likadant i båda atlaserna (skuggan); inom riggen gäller den egna.
            var own = new Dictionary<string, DollPart>();
            var edges = ReadEdges(root, rig, sheets);
            foreach (var p in root.GetProperty("delar").EnumerateObject())
            {
                var v = p.Value;
                var region = new Rect2(v[0].GetSingle(), v[1].GetSingle(), v[2].GetSingle(), v[3].GetSingle());
                var part = new DollPart(sheet, region, new Rect2(-new Vector2(v[4].GetSingle(), v[5].GetSingle()) / zoom, region.Size / zoom)) { Edge = edges.GetValueOrDefault(p.Name) };
                own[p.Name] = part;
                parts.TryAdd(p.Name, part);
            }

            var skeletons = new Dictionary<string, DollSkeleton>();
            foreach (var s in root.GetProperty("skelett").EnumerateObject()) skeletons[s.Name] = ReadSkeleton(s.Value);
            foreach (var f in root.GetProperty("figurer").EnumerateObject())
                figures[f.Name] = ReadFigure(f.Name, f.Value, skeletons, own);
        }
        return new Library(figures, parts, sheets);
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

    private static DollSkeleton ReadSkeleton(JsonElement e)
    {
        var sk = new DollSkeleton();
        var slotBone = new Dictionary<string, string>();
        foreach (var p in e.GetProperty("plats").EnumerateObject()) slotBone[p.Name] = p.Value.GetString()!;
        for (int view = 0; view < 3; view++)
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
            var order = new List<DollSlot>();
            foreach (var o in e.GetProperty("ordning").GetProperty(ViewNames[view]).EnumerateArray())
            {
                string slot = o.GetString()!;
                string bone = slotBone.GetValueOrDefault(slot, slot);
                bool far = view == 0 && (slot.StartsWith("armB") || slot.StartsWith("benB"));
                order.Add(new DollSlot(slot, index.GetValueOrDefault(bone, -1), far));
            }
            sk.Views[view] = new DollBones(names, index, parents, rest, SortParentsFirst(parents), order.ToArray());
        }
        foreach (var m in e.GetProperty("rorelser").EnumerateObject()) sk.Motions[m.Name] = ReadMotion(m.Name, m.Value, sk.Views);
        return sk;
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
        };
        for (int view = 0; view < 3; view++)
        {
            if (!e.TryGetProperty(ViewNames[view], out var frames)) continue;
            var all = new DollBone[frames.GetArrayLength()][];
            int i = 0;
            var index = bones[view]!.Index;
            foreach (var frame in frames.EnumerateArray())
            {
                var pose = new DollBone[only is null ? frame.GetArrayLength() : index.Count];
                int j = 0;
                foreach (var b in frame.EnumerateArray()) pose[only is null ? j++ : index[only[j++]]] = ReadBone(b);
                all[i++] = pose;
            }
            m.Poses[view] = all;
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
        for (int view = 0; view < 3; view++)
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
                    new Vector2(c.GetProperty("x").GetSingle(), c.GetProperty("y").GetSingle()), motions));
            }
        return f;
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

/// <summary>En plats i ritordningen. Far är armen och benet på bortre sidan, som ritas mörkare.</summary>
public readonly record struct DollSlot(string Name, int Bone, bool Far);

public sealed record DollBones(string[] Names, Dictionary<string, int> Index, int[] Parents, Vector2[] Rest, int[] Order, DollSlot[] Slots);

public sealed class DollSkeleton
{
    public DollBones?[] Views { get; } = new DollBones?[3];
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
    public DollBone[]?[]?[] Poses { get; } = new DollBone[]?[]?[3];

    /// <summary>För en gest: benen den rör, per vy. Null för en hel rörelse.</summary>
    public bool[]?[] Moves { get; } = new bool[]?[3];

    /// <summary>Armarna (F, B) som ritas framför allt annat, per vy: handen som torkar pannan.</summary>
    public string[] InFront { get; } = { "", "", "" };
}

/// <summary>En figur som sitter på en annan: ryttaren på suggan, föraren på traktorn.</summary>
public sealed record DollChild(string Slot, string Bone, string Figure, Vector2 Offset, Dictionary<string, string> Motions);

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

    /// <summary>Står på två ben, som folk och tomtar. Djur och maskiner är breda.</summary>
    public bool IsPerson => Height > ShadowWidth * 1.6f;
    public Dictionary<string, DollPiece>?[] Pieces { get; } = new Dictionary<string, DollPiece>?[3];
    public List<DollChild> Children { get; } = new();
}
