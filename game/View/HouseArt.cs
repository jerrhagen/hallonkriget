using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// Ett hus bilder och mått. Bilden är 2× (256 px per ruta), dess underkant är fotavtryckets underkant.
/// Måtten kommer ur art/husmatt.py och är i världspixlar från fotavtryckets nedre vänstra hörn, med y
/// uppåt som minus, så att de går att använda rakt av som lägen i BuildingView.
/// </summary>
public sealed class HouseArt
{
    private readonly string _name;
    private readonly bool _hasFrame, _isMill;
    private readonly Vector2 _hub;
    private readonly Dictionary<string, Texture2D> _loaded = new();
    private readonly HashSet<string> _asked = new();

    private HouseArt(string name, bool hasFrame, Vector2? hub)
    {
        (_name, _hasFrame, _isMill, _hub) = (name, hasFrame, hub is not null && Exists(name + "_vingar"), hub ?? default);
    }

    public float Foot { get; private init; }
    public Vector2[] Smoke { get; private init; } = Array.Empty<Vector2>();
    public Rect2? Pen { get; private init; }
    public Vector2? Work { get; private init; }

    /// <summary>Det färdiga huset.</summary>
    public Texture2D Done => Picture("");

    /// <summary>Stommen, medan huset byggs.</summary>
    public Texture2D? Frame => _hasFrame ? Picture("_stomme") : null;

    /// <summary>Kvarnen utan vingar, vingarna och axeln de snurrar kring. Done har vingarna på, för bygget och menyn.</summary>
    public (Texture2D House, Texture2D Vanes, Vector2 Hub)? Mill => _isMill ? (Picture("_hus"), Picture("_vingar"), _hub) : null;

    private IEnumerable<string> Pictures()
    {
        yield return "";
        if (_hasFrame) yield return "_stomme";
        if (_isMill) yield return "_hus";
        if (_isMill) yield return "_vingar";
    }

    /// <summary>Börjar läsa bilderna i bakgrunden. Ett hus är några megabyte, och det märks om de läses mitt i en bildruta.</summary>
    public void Prepare()
    {
        foreach (var p in Pictures())
            if (!_loaded.ContainsKey(p) && _asked.Add(p)) ResourceLoader.LoadThreadedRequest(PathOf(_name + p));
    }

    /// <summary>Är allt som Prepare bad om läst?</summary>
    public bool Ready
    {
        get
        {
            foreach (var p in _asked)
                if (!_loaded.ContainsKey(p) && ResourceLoader.LoadThreadedGetStatus(PathOf(_name + p)) == ResourceLoader.ThreadLoadStatus.InProgress) return false;
            return true;
        }
    }

    private Texture2D Picture(string part)
    {
        if (_loaded.TryGetValue(part, out var known)) return known;
        string path = PathOf(_name + part);
        return _loaded[part] = _asked.Contains(part) ? (Texture2D)ResourceLoader.LoadThreadedGet(path) : GD.Load<Texture2D>(path);
    }

    private static readonly Dictionary<string, HouseArt?> Cache = new();
    private static JsonDocument? _measures;

    /// <summary>Var framväggens fot brukar stå, när huset saknar mått: se art/STIL.md.</summary>
    public static float UsualFoot(int tiles) => tiles switch { 1 => 42, 2 => 60, _ => 90 };

    /// <summary>Husets bild i lägrets färger, eller null när den inte är ritad än.</summary>
    public static HouseArt? Find(string id, string faction, int tiles)
    {
        string name = $"{id}_{faction}";
        if (Cache.TryGetValue(name, out var known)) return known;
        return Cache[name] = Load(name, tiles);
    }

    /// <summary>De utstakade tomterna visas i samma ögonblick som någon ställer ut ett hus, så de läses när matchen börjar.</summary>
    public static void PrepareSites()
    {
        for (int tiles = 1; tiles <= 3; tiles++) Sites[tiles - 1] = Site(tiles);
    }

    private static readonly Texture2D?[] Sites = new Texture2D?[3];

    public static Texture2D? Site(int tiles) => Exists($"byggplats_{tiles}x{tiles}") ? GD.Load<Texture2D>(PathOf($"byggplats_{tiles}x{tiles}")) : null;

    private static string PathOf(string name) => $"res://art/buildings/{name}.png";
    private static bool Exists(string name) => ResourceLoader.Exists(PathOf(name));

    private static HouseArt? Load(string name, int tiles)
    {
        if (!Exists(name)) return null;
        float foot = UsualFoot(tiles);
        var smoke = Array.Empty<Vector2>();
        Rect2? pen = null;
        Vector2? work = null, hub = null;
        _measures ??= JsonDocument.Parse(FileAccess.FileExists("res://art/buildings/husmatt.json")
            ? FileAccess.GetFileAsString("res://art/buildings/husmatt.json") : "{}");
        if (_measures.RootElement.TryGetProperty(name, out var m))
        {
            if (m.TryGetProperty("fot", out var f)) foot = f.GetSingle();
            if (m.TryGetProperty("rok", out var r)) smoke = r.EnumerateArray().Select(Spot).ToArray();
            if (m.TryGetProperty("hage", out var p)) pen = Area(p);
            if (m.TryGetProperty("arbete", out var w)) work = Spot(w);
            if (m.TryGetProperty("nav", out var n)) hub = Spot(n);
        }
        return new HouseArt(name, Exists(name + "_stomme"), hub) { Foot = foot, Smoke = smoke, Pen = pen, Work = work };
    }

    private static Vector2 Spot(JsonElement e) => new(e[0].GetSingle(), -e[1].GetSingle());

    /// <summary>[x0, y0, x1, y1] med y uppåt blir en rektangel med y nedåt.</summary>
    private static Rect2 Area(JsonElement e) =>
        new(e[0].GetSingle(), -e[3].GetSingle(), e[2].GetSingle() - e[0].GetSingle(), e[3].GetSingle() - e[1].GetSingle());
}
