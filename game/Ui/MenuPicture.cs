using System;
using System.Collections.Generic;
using Godot;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Map;
using static Hallonkriget.Game.View.WorldView;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Bilden bakom huvudmenyn: hallonsnåret på tomtgränsen, Torpet till vänster och Storgården till höger. Den
/// är byggd av samma mark, hus och klippdockor som spelet, men utan simulering: några går sin väg fram och
/// tillbaka, resten står där de står.
/// </summary>
public partial class MenuPicture : Node2D
{
    private const int Width = 30, Height = 15;

    /// <summary>Bildens högra nedre hörn på skärmen. Den är större än fönstret, och en filmkamera kan visa resten (Filmning.cs).</summary>
    public Vector2 End => Position + new Vector2(Width, Height) * Tile * Scale;

    /// <summary>Så många rutor på höjden syns, och vilken ruta som är uppe till vänster.</summary>
    private const float TilesHigh = 8.2f;
    private static readonly Vector2 Corner = new(2.4f, 1.9f);

    private readonly GameMap _map = new(Width, Height);
    private readonly HashSet<TilePoint> _doors = new();
    private readonly List<(string Id, string Faction, int X, int Y, int Size)> _houses = new();
    private readonly List<YardAnimal> _animals = new();
    private readonly List<Smoke> _smoke = new();
    private readonly List<(HousePart Part, Vector2 At)> _parts = new();
    private readonly List<Stroller> _strollers = new();
    private readonly List<Klippdocka> _standing = new();
    private Node2D _yards = null!, _objects = null!;

    public override void _Ready()
    {
        LayOut();
        TerrainProps.ChooseMap("", 0);
        var field = new MarkField(Width, Height);
        field.Read(_map, p => _map.OccupantAt(p) != 0, p => _doors.Contains(new TilePoint(p.X, p.Y + 1)));
        var props = new TerrainProps(_map, field);
        var ground = new GroundView { Name = "Mark" };
        AddChild(ground);
        // Menyns gård står alltid i samma dagsljus
        Daylight.Follow(null);
        Wind.Follow(null);
        LightMap.Clear();
        ground.Attach(_map, field, props);
        ground.Rebuild(_map.AllTiles());
        ground.Show(new Rect2(0, 0, Width * Tile, Height * Tile));

        AddChild(_yards = new Node2D { Name = "Tomter" });
        _objects = new Node2D { Name = "Objekt", YSortEnabled = true };
        AddChild(_objects);
        var sprites = new List<Sprite2D>();
        foreach (var p in _map.AllTiles()) props.AddStanding(p, sprites);
        foreach (var s in sprites) _objects.AddChild(WeightTrials.AsPlant(s));
        foreach (var (id, faction, x, y, size) in _houses) AddHouse(id, faction, x, y, size);
        AddPeople();
        AddPaper();

        GetViewport().SizeChanged += Fit;
        Fit();
        Settings.Changed += FitSurface;
        FitSurface();
    }

    public override void _ExitTree()
    {
        GetViewport().SizeChanged -= Fit;
        Settings.Changed -= FitSurface;
    }

    private WorldSurface? _surface;
    private CanvasLayer? _paper;

    private void FitSurface() => _surface = WorldSurface.Fit(_surface, this, null, _paper);

    /// <summary>Bilden fyller höjden. Ett brett fönster ser mer av Storgården.</summary>
    private void Fit()
    {
        var size = GetViewportRect().Size;
        float scale = Mathf.Max(size.Y / TilesHigh, size.X / (Width - Corner.X)) / Tile;
        Scale = new Vector2(scale, scale);
        Position = -Corner * Tile * scale;
    }

    private void LayOut()
    {
        void Area(Terrain t, int x0, int y0, int x1, int y1)
        {
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++) _map.SetTerrain(new TilePoint(x, y), t);
        }
        foreach (var p in _map.AllTiles()) _map.SetOwner(p, (byte)(p.X < 13 ? 0 : 1));
        Area(Terrain.Forest, 0, 0, Width - 1, 1);
        Area(Terrain.Forest, 0, 2, 4, 4);
        Area(Terrain.Forest, 19, 2, Width - 1, 4);
        Area(Terrain.RaspberryThicket, 12, 6, 13, 8);
        Area(Terrain.RaspberryThicket, 13, 3, 13, 3);
        Area(Terrain.Meadow, 15, 9, 24, 13);
        Area(Terrain.Water, 11, 11, 14, 14);
        Area(Terrain.Field, 9, 8, 11, 9);
        for (int y = 8; y <= 9; y++)
        for (int x = 9; x <= 11; x++) _map.SetCrop(new TilePoint(x, y), CropStage.Ripe, 0);

        House("stugan", "torpet", 6, 3, 3);
        House("honshuset", "torpet", 10, 4, 2);
        House("vedboden", "torpet", 9, 5, 1);
        House("kafferepet", "torpet", 6, 8, 2);
        House("mangardsbyggnaden", "storgarden", 14, 3, 3);
        House("brunnen", "storgarden", 16, 8, 1);

        Path((7, 6), (8, 6), (9, 6), (10, 6), (11, 6), (8, 7), (8, 8), (8, 9), (8, 10), (7, 10));
        Path((15, 6), (15, 7), (16, 7), (17, 7), (18, 7), (19, 7), (20, 7), (21, 7), (22, 7), (16, 9), (15, 8), (15, 9));
    }

    private void House(string id, string faction, int x, int y, int size)
    {
        _houses.Add((id, faction, x, y, size));
        for (int j = 0; j < size; j++)
        for (int i = 0; i < size; i++) _map.SetOccupant(new TilePoint(x + i, y + j), _houses.Count);
        _doors.Add(new TilePoint(x + size / 2, y + size));
    }

    private void Path(params (int X, int Y)[] tiles)
    {
        foreach (var (x, y) in tiles)
            if (_map.CanLayPath(new TilePoint(x, y))) _map.SetPath(new TilePoint(x, y), PathState.Trodden);
    }

    private void AddHouse(string id, string faction, int x, int y, int size)
    {
        if (HouseArt.Find(id, faction, size) is not { } art) return;
        // Som BuildingView: noden är fotavtryckets nedre vänstra hörn och huset sorteras efter väggens fot.
        var corner = new Vector2(x, y + size) * Tile;
        var stand = new HouseStand(art, corner) { Shows = art.OnPicture };
        var house = BuildingView.Whole(art, stand);
        house.Position += corner;
        _objects.AddChild(house);
        if (BuildingView.Yard(art, corner) is { } yard) _yards.AddChild(yard);
        // Flaggan, tvätten och de andra rörliga delarna hör till huset men ligger i ett eget ark
        var front = new Node2D { Position = corner - new Vector2(0, art.Foot - 0.3f) };
        _objects.AddChild(front);
        foreach (var spec in art.Parts)
        {
            var part = new HousePart(spec, art.PartSheet, new Vector2(0, -art.Foot + 0.3f), 0.31f * _parts.Count);
            part.Behind(art, stand, new Vector2(0, -art.Foot + 0.3f));
            _parts.Add((part, corner));
            front.AddChild(part);
        }
        if (id is not ("stugan" or "mangardsbyggnaden")) return;
        foreach (var at in art.Smoke)
        {
            var smoke = new Smoke(corner + at.At, corner.Y - art.Foot, 0.3f * _smoke.Count, Fire.Hearth);
            _smoke.Add(smoke);
            _objects.AddChild(smoke);
            smoke.Set(true, already: true);
        }
    }

    private void AddPeople()
    {
        Walk("t_barare", 0, "ved", (9.5f, 6.4f), (7.6f, 6.4f), (7.5f, 6.1f));
        Walk("t_barare_3", 0.4f, "agg", (11.4f, 6.2f), (11.3f, 6.5f), (8.6f, 6.6f), (8.5f, 9.4f));
        Walk("s_ladugardspiga", 0.1f, null, (15.5f, 6.2f), (15.5f, 7.4f), (22.5f, 7.5f));
        Stand("t_bonde", 10.2f, 7.85f, "", 0.1f, left: false);
        Stand("t_gubben", 7.75f, 7.75f, "fika", 0.3f, left: true);
        Stand("sixten", 11.75f, 7.1f, "", 0.6f, left: false);
        Stand("major", 14.35f, 7.3f, "sitta", 0.4f, left: true);
        for (int i = 0; i < 4; i++)
        {
            var hen = new YardAnimal(i == 2 ? "hona_brun" : "hona", new Rect2(9.8f * Tile, 6.05f * Tile, 1.9f * Tile, 0.9f * Tile), 0, 7 + i);
            _animals.Add(hen);
            _objects.AddChild(hen);
        }
    }

    private void Stand(string figure, float x, float y, string motion, float phase, bool left)
    {
        var doll = new Klippdocka(figure) { Plain = true, Position = new Vector2(x, y) * Tile, Scale = Vector2.One * PersonView.ScaleOf(figure) };
        doll.Face(new Vector2(left ? -1 : 1, 0));
        doll.SetPhase(phase);
        if (motion != "") doll.Play(motion);
        _standing.Add(doll);
        _objects.AddChild(WeightTrials.AsPerson(doll));
    }

    private void Walk(string figure, float start, string? good, params (float X, float Y)[] way)
    {
        var points = new Vector2[way.Length];
        for (int i = 0; i < way.Length; i++) points[i] = new Vector2(way[i].X, way[i].Y) * Tile;
        var s = new Stroller(new Klippdocka(figure) { Plain = true, Scale = Vector2.One * PersonView.ScaleOf(figure) }, points, good, start);
        _strollers.Add(s);
        _objects.AddChild(WeightTrials.AsPerson(s.Doll));
    }

    /// <summary>Samma papper över bilden som i spelet.</summary>
    private void AddPaper()
    {
        var layer = _paper = new CanvasLayer { Name = "Papper", Layer = 1 };
        AddChild(layer);
        var material = new ShaderMaterial { Shader = Pictures.Shader("papper") };
        material.SetShaderParameter("paper_texture", Pictures.Get("res://art/ui/papper.png"));
        var rect = new ColorRect { Material = material, MouseFilter = Control.MouseFilterEnum.Ignore };
        rect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        layer.AddChild(WeightTrials.AsPaper(rect));
    }

    public override void _Process(double delta)
    {
        float seconds = Math.Min((float)delta, 0.1f);
        Wind.Advance(seconds);
        foreach (var (part, at) in _parts) part.Advance(seconds, Wind.Time, on: false, open: 0, Wind.At(at));
        foreach (var doll in _standing) doll.Advance(seconds, 0);
        foreach (var s in _strollers) s.Advance(seconds);
        foreach (var hen in _animals) hen.Advance(seconds);
        foreach (var smoke in _smoke) smoke.Advance(seconds);
    }

    /// <summary>Någon som går en väg fram med en vara och tillbaka utan, med en stund vid var ände.</summary>
    private sealed class Stroller
    {
        private const float Speed = 52, Pause = 4;

        public Klippdocka Doll { get; }
        private readonly Vector2[] _way;
        private readonly string? _good;
        private int _next = 1, _step = 1;
        private float _pause;

        public Stroller(Klippdocka doll, Vector2[] way, string? good, float start)
        {
            (Doll, _way, _good) = (doll, way, good);
            Doll.Position = way[0].Lerp(way[1], start);
            Doll.SetPhase(start);
            Doll.SetGood(good);
        }

        public void Advance(float seconds)
        {
            if (_pause > 0)
            {
                _pause -= seconds;
                Doll.Rest();
                Doll.Advance(seconds, 0);
                return;
            }
            var to = _way[_next] - Doll.Position;
            float reach = Speed * seconds;
            if (to.Length() <= reach)
            {
                Doll.Position = _way[_next];
                if (_next + _step < 0 || _next + _step >= _way.Length)
                {
                    _step = -_step;
                    _pause = Pause;
                    Doll.SetGood(_step > 0 ? _good : null);
                }
                _next += _step;
                return;
            }
            Doll.Position += to.Normalized() * reach;
            Doll.Face(to);
            Doll.Walk();
            Doll.Advance(seconds, reach / Doll.Scale.X);
        }
    }
}
