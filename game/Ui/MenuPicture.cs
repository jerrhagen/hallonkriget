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

    /// <summary>Så många rutor på höjden syns, och vilken ruta som är uppe till vänster.</summary>
    private const float TilesHigh = 9.6f;
    private static readonly Vector2 Corner = new(2.2f, 2.1f);

    private readonly GameMap _map = new(Width, Height);
    private readonly HashSet<TilePoint> _doors = new();
    private readonly List<(string Art, int X, int Y, int Size)> _houses = new();
    private readonly List<Stroller> _strollers = new();
    private readonly List<Klippdocka> _standing = new();
    private Node2D _objects = null!;

    public override void _Ready()
    {
        LayOut();
        var field = new MarkField(Width, Height);
        field.Read(_map, p => _map.OccupantAt(p) != 0, p => _doors.Contains(new TilePoint(p.X, p.Y + 1)) && _map.OccupantAt(p) != 0);
        var props = new TerrainProps(_map, field);
        var ground = new GroundView { Name = "Mark" };
        AddChild(ground);
        ground.Attach(_map, field, props);
        ground.Rebuild(_map.AllTiles());

        _objects = new Node2D { Name = "Objekt", YSortEnabled = true };
        AddChild(_objects);
        var sprites = new List<Sprite2D>();
        foreach (var p in _map.AllTiles()) props.AddStanding(p, sprites);
        foreach (var s in sprites) _objects.AddChild(s);
        foreach (var (art, x, y, size) in _houses) AddHouse(art, x, y, size);
        AddPeople();
        AddPaper();

        GetViewport().SizeChanged += Fit;
        Fit();
    }

    public override void _ExitTree() => GetViewport().SizeChanged -= Fit;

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
        foreach (var p in _map.AllTiles()) _map.SetOwner(p, (byte)(p.X < 14 ? 0 : 1));
        Area(Terrain.Forest, 0, 0, Width - 1, 1);
        Area(Terrain.Forest, 0, 2, 5, 3);
        Area(Terrain.Forest, 22, 2, Width - 1, 4);
        Area(Terrain.RaspberryThicket, 13, 5, 14, 7);
        Area(Terrain.RaspberryThicket, 13, 9, 14, 9);
        Area(Terrain.Meadow, 17, 9, 24, 12);
        Area(Terrain.Water, 12, 12, 15, 14);
        Area(Terrain.Field, 9, 9, 11, 10);
        for (int y = 9; y <= 10; y++)
        for (int x = 9; x <= 11; x++) _map.SetCrop(new TilePoint(x, y), CropStage.Ripe, 0);

        House("stugan_torpet", 7, 3, 3);
        House("honshuset_torpet", 10, 4, 2);
        House("vedboden_torpet", 6, 6, 1);
        House("kafferepet_torpet", 6, 9, 2);
        House("mangardsbyggnaden_storgarden", 16, 3, 3);
        House("brunnen_storgarden", 18, 9, 1);

        Path((8, 6), (8, 7), (5, 7), (6, 7), (7, 7), (9, 7), (10, 7), (11, 7), (11, 6), (7, 8));
        Path((17, 6), (17, 7), (16, 7), (18, 7), (19, 7), (20, 7), (21, 7), (22, 7), (23, 7), (24, 7));
    }

    private void House(string art, int x, int y, int size)
    {
        _houses.Add((art, x, y, size));
        for (int j = 0; j < size; j++)
        for (int i = 0; i < size; i++) _map.SetOccupant(new TilePoint(x + i, y + j), _houses.Count);
        _doors.Add(new TilePoint(x + size / 2, y + size));
    }

    private void Path(params (int X, int Y)[] tiles)
    {
        foreach (var (x, y) in tiles)
            if (_map.CanLayPath(new TilePoint(x, y))) _map.SetPath(new TilePoint(x, y), PathState.Trodden);
    }

    private void AddHouse(string art, int x, int y, int size)
    {
        var texture = GD.Load<Texture2D>($"res://art/buildings/{art}.png");
        _objects.AddChild(new Sprite2D
        {
            Texture = texture, Centered = false, Scale = new Vector2(0.5f, 0.5f),
            Offset = new Vector2(-texture.GetWidth() / 2f, -texture.GetHeight()),
            Position = new Vector2(x + size / 2f, y + size) * Tile,
        });
    }

    private void AddPeople()
    {
        Walk("t_barare", 0, "ved", (6.5f, 7.5f), (8.5f, 7.5f), (8.5f, 6.3f));
        Walk("t_barare_3", 0.5f, "agg", (11.5f, 6.4f), (11.4f, 7.5f), (7.6f, 7.6f), (7.5f, 8.7f));
        Walk("s_ladugardspiga", 0.2f, null, (17.5f, 6.4f), (17.5f, 7.5f), (24.5f, 7.6f));
        Stand("t_bonde", 10.2f, 8.75f, "", 0.1f, left: false);
        Stand("t_gubben", 8.6f, 8.65f, "fika", 0.3f, left: true);
        Stand("sixten", 12.55f, 8.1f, "", 0.6f, left: false);
        Stand("major", 15.7f, 7.55f, "sitta", 0.4f, left: true);
        Stand("hona", 10.3f, 6.75f, "ata", 0.1f, left: false);
        Stand("hona_brun", 12.3f, 6.45f, "ata", 0.55f, left: true);
        Stand("hona", 9.55f, 6.4f, "", 0.8f, left: true);
    }

    private void Stand(string figure, float x, float y, string motion, float phase, bool left)
    {
        var doll = new Klippdocka(figure) { Position = new Vector2(x, y) * Tile };
        doll.Face(new Vector2(left ? -1 : 1, 0));
        doll.SetPhase(phase);
        if (motion != "") doll.Play(motion);
        _standing.Add(doll);
        _objects.AddChild(doll);
    }

    private void Walk(string figure, float start, string? good, params (float X, float Y)[] way)
    {
        var points = new Vector2[way.Length];
        for (int i = 0; i < way.Length; i++) points[i] = new Vector2(way[i].X, way[i].Y) * Tile;
        var s = new Stroller(new Klippdocka(figure), points, good, start);
        _strollers.Add(s);
        _objects.AddChild(s.Doll);
    }

    /// <summary>Samma papper över bilden som i spelet.</summary>
    private void AddPaper()
    {
        var layer = new CanvasLayer { Name = "Papper", Layer = 1 };
        AddChild(layer);
        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/papper.gdshader") };
        material.SetShaderParameter("paper_texture", GD.Load<Texture2D>("res://art/ui/papper.png"));
        var rect = new ColorRect { Material = material, MouseFilter = Control.MouseFilterEnum.Ignore };
        rect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        layer.AddChild(rect);
    }

    public override void _Process(double delta)
    {
        float seconds = Math.Min((float)delta, 0.1f);
        foreach (var doll in _standing) doll.Advance(seconds, 0);
        foreach (var s in _strollers) s.Advance(seconds);
    }

    /// <summary>Någon som går en väg fram med en vara och tillbaka utan, med en stund vid var ände.</summary>
    private sealed class Stroller
    {
        private const float Speed = 74, Pause = 4;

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
            Doll.Advance(seconds, reach);
        }
    }
}
