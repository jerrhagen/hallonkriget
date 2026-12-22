using System;
using System.Collections.Generic;
using Godot;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.View;

/// <summary>
/// Ett hus och allt som hör till det på gården: bilden (utstakad tomt, stomme, färdigt hus), högarna av
/// varor vid dörren, den som arbetar, djuren, röken och flaggan när fienden har tagit det.
///
/// Nodens läge är fotavtryckets nedre vänstra hörn, så att bildernas mått (HouseArt) går att använda
/// rakt av. Noden är Y-sorterad och ritar inget själv: huset sorteras där framväggen står, och högar,
/// folk och djur var för sig efter sina fötter. Det som ligger platt ritas i lagret under.
/// </summary>
public partial class BuildingView : Node2D
{
    private const int T = WorldView.Tile;

    /// <summary>Så mycket av bygget är stomme; resten av tiden kläs den.</summary>
    private const float FrameShare = 0.5f;

    /// <summary>Djuren vid varje djurhus och hur många som går ute när allt är som det ska.</summary>
    private static readonly Dictionary<string, (string Figure, int Count)> Herds = new()
    {
        ["honshuset"] = ("hona", 4),
        ["gashagen"] = ("gas", 4),
        ["grisstian"] = ("gris", 3),
        ["ladugarden"] = ("ko", 3),
        ["farhagen"] = ("far", 4),
    };

    public Building Building { get; }
    private readonly GameData _data;
    private readonly Func<int, Person?> _person;
    private readonly string _faction;
    private readonly HouseArt? _art;
    private readonly float _foot;
    private readonly int _seed;

    private readonly Node2D _flat;
    private readonly ChalkRing _ring;
    private Sprite2D? _site;
    private Node2D _house = null!;
    private ShaderMaterial? _building;
    private Smoke[] _smoke = Array.Empty<Smoke>();
    private Klippdocka? _worker;
    private Node2D? _flag;
    private readonly List<YardAnimal> _animals = new();
    private readonly Dictionary<int, GoodsPile> _in = new(), _out = new();
    private readonly List<int> _inSlots = new(), _outSlots = new();
    private readonly List<string> _wanted = new();

    private BuildingStage? _stage;
    private int _work = -1, _takenBy = -1;
    private bool _onScreen = true, _firstSync = true;

    public BuildingView(Building building, GameState state, GameData data, Node2D flat, Func<int, Person?> person)
    {
        Building = building;
        _data = data;
        _person = person;
        _flat = flat;
        _seed = building.Id * 31 + 7;
        _faction = state.Players[building.Owner].Faction == Faction.Storgarden ? "storgarden" : "torpet";
        var def = building.Def;
        Name = $"{def.Id}_{building.Id}";
        YSortEnabled = true;
        Position = new Vector2(building.Origin.X * T, (building.Origin.Y + def.Height) * T);
        _art = HouseArt.Find(def.Id, _faction, def.Width);
        _foot = _art?.Foot ?? HouseArt.UsualFoot(def.Width);
        _ring = new ChalkRing(new Vector2(def.Width, def.Height) * T, _seed) { Position = Position, Visible = false };
        _flat.AddChild(_ring);
    }

    public bool Selected
    {
        get => _ring.Visible;
        set => _ring.Visible = value;
    }

    /// <summary>Fotavtrycket och det som sticker upp ovanför, för att veta om huset syns på skärmen.</summary>
    private Rect2 Bounds => new(Position + new Vector2(-T, -(Building.Def.Height + 1.5f) * T),
        new Vector2(Building.Def.Width + 2, Building.Def.Height + 2) * T);

    // ---- Varje tick ----

    public void Sync()
    {
        if (Building.Stage != _stage) SetStage();
        if (Building.Stage == BuildingStage.Construction && Building.WorkDone != _work) SetProgress();
        SyncPiles();
        if (Building.Stage == BuildingStage.Done)
        {
            if (Building.TakenBy != _takenBy) SetTaken();
            SyncWork();
            SyncAnimals();
        }
        _firstSync = false;
    }

    private void SetStage()
    {
        _stage = Building.Stage;
        _house?.QueueFree();
        _site?.QueueFree();
        _site = null;
        _building = null;
        foreach (var s in _smoke) s.QueueFree();
        _smoke = Array.Empty<Smoke>();
        switch (_stage)
        {
            case BuildingStage.Construction:
                if (HouseArt.Site(Building.Def.Width) is { } site)
                {
                    _site = Picture(site, 0);
                    _site.Position = Position;
                    _flat.AddChild(_site);
                }
                if (_art?.Frame is { } frame)
                {
                    var size = frame.GetSize() / 2;
                    _building = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/husbygge.gdshader") };
                    _building.SetShaderParameter("fardig", _art.Done);
                    _building.SetShaderParameter("fot", _foot / size.Y);
                    _building.SetShaderParameter("storlek", size);
                    _house = Picture(frame, _foot);
                    _house.Material = _building;
                }
                else _house = new UnpaintedHouse(Building.Def.Width, _foot);
                break;
            case BuildingStage.Done when _art is not null:
                _house = Picture(_art.Done, _foot);
                _smoke = Array.ConvertAll(_art.Smoke, at => new Smoke(at, -_foot, new TileRandom(_seed, 1, 61).Next()));
                foreach (var s in _smoke) AddChild(s);
                break;
            case BuildingStage.Done:
                _house = new UnpaintedHouse(Building.Def.Width, _foot);
                break;
            default:
                _house = new Node2D { Position = new Vector2(0, -_foot) };
                break;
        }
        AddChild(_house);
    }

    /// <summary>En av husets bilder. Den sorteras där framväggen står, foot pixlar upp från bildens underkant.</summary>
    private static Sprite2D Picture(Texture2D texture, float foot) => new()
    {
        Texture = texture,
        Centered = false,
        Scale = new Vector2(0.5f, 0.5f),
        Position = new Vector2(0, -foot),
        Offset = new Vector2(0, foot * 2 - texture.GetHeight()),
    };

    /// <summary>Tomten är utstakad tills någon börjar bygga, stommen reser sig och kläs sedan nerifrån.</summary>
    private void SetProgress()
    {
        _work = Building.WorkDone;
        float done = Building.Def.BuildTicks == 0 ? 1 : _work / (float)Building.Def.BuildTicks;
        _house.Visible = _work > 0;
        if (_site is not null && _building is not null) _site.Modulate = new Color(1, 1, 1, Mathf.Clamp(1.4f - done * 12, 0, 1));
        if (_house is UnpaintedHouse plain) plain.SetProgress(done);
        if (_building is null) return;
        float floor = _foot / (_art!.Done.GetHeight() / 2f);
        _building.SetShaderParameter("stomme", Mathf.Lerp(floor, 1.05f, Mathf.Min(1, done / FrameShare)));
        _building.SetShaderParameter("hus", done <= FrameShare ? 0 : Mathf.Lerp(floor, 1.1f, (done - FrameShare) / (1 - FrameShare)));
    }

    private void SetTaken()
    {
        _takenBy = Building.TakenBy;
        _flag?.QueueFree();
        _flag = null;
        // Tomt och släckt: färgen har gått ur huset, och fiendens flagga står vid dörren.
        _house.SelfModulate = Building.IsTaken ? new Color(0.72f, 0.71f, 0.74f) : Colors.White;
        if (!Building.IsTaken) return;
        _flag = new TakenFlag(PersonView.PlayerColors[Building.TakenBy % PersonView.PlayerColors.Length]) { Position = new Vector2(DoorX - 30, -_foot + 10) };
        AddChild(_flag);
    }

    private float DoorX => (Building.Def.Width / 2 + 0.5f) * T;

    // ---- Varorna ----

    /// <summary>Var högarna ligger, närmast dörren först: inlagret till vänster, utlagret till höger om dörren.</summary>
    private static Vector2[] InPlaces(int tiles) => tiles switch
    {
        1 => new Vector2[] { new(24, -4), new(22, -28), new(66, -30) },
        2 => new Vector2[] { new(100, -6), new(38, -6), new(70, -30), new(12, -32), new(126, -32) },
        _ => new Vector2[] { new(122, -8), new(58, -8), new(90, -34), new(26, -36), new(150, -40), new(6, -10) },
    };

    private static Vector2[] OutPlaces(int tiles) => tiles switch
    {
        1 => new Vector2[] { new(104, -4), new(108, -28) },
        2 => new Vector2[] { new(236, -5), new(240, -31), new(190, -3), new(214, -52) },
        _ => new Vector2[] { new(262, -8), new(326, -8), new(294, -34), new(358, -36), new(240, -42), new(380, -10) },
    };

    private void SyncPiles()
    {
        var def = Building.Def;
        bool site = Building.Stage == BuildingStage.Construction;
        // Bodens och stugans förråd ligger inne.
        bool shows = site || (Building.Stage == BuildingStage.Done && !def.IsStorage);
        // Ett hus som inte lämnar ut något har hela gården till det som kommer in.
        bool onlyIn = site || def.Recipes.Length == 0;
        for (int g = 0; g < _data.Goods.Count; g++)
        {
            int input = !shows ? 0 : site ? LeftOnSite(g) : Building.InputCount(g);
            int output = !shows || site ? 0 : Building.OutputCount(g);
            // Levande varor går omkring i stället (SyncAnimals).
            if (IsAnimal(g)) input = output = 0;
            SetPile(_in, _inSlots, g, input, onlyIn, false);
            SetPile(_out, _outSlots, g, output, false, true);
        }
    }

    private bool IsAnimal(int good) => DollLibrary.Has(_data.Goods[good].Id);

    /// <summary>Materialet som har kommit till bygget och inte är inbyggt än.</summary>
    private int LeftOnSite(int good)
    {
        foreach (var c in Building.Def.Cost)
        {
            if (c.Good != good) continue;
            int used = Building.Def.BuildTicks == 0 ? c.Count : (int)((long)c.Count * Building.WorkDone / Building.Def.BuildTicks);
            return Mathf.Max(0, c.Count - Building.MaterialNeeded(good) - used);
        }
        return 0;
    }

    /// <summary>Varje vara behåller sin plats så länge den ligger kvar, så att högarna inte hoppar.</summary>
    private void SetPile(Dictionary<int, GoodsPile> piles, List<int> slots, int good, int count, bool wholeYard, bool output)
    {
        if (piles.TryGetValue(good, out var pile))
        {
            pile.SetCount(count);
            if (count > 0) return;
            pile.QueueFree();
            piles.Remove(good);
            slots[slots.IndexOf(good)] = -1;
            return;
        }
        if (count <= 0) return;
        int tiles = Building.Def.Width;
        var places = output ? OutPlaces(tiles) : InPlaces(tiles);
        if (wholeYard) places = Interleave(places, OutPlaces(tiles));
        int slot = slots.IndexOf(-1);
        if (slot < 0)
        {
            slot = slots.Count;
            slots.Add(-1);
        }
        slots[slot] = good;
        if (slot >= places.Length) return;
        pile = new GoodsPile(_data.Goods[good].Id, places[slot]);
        pile.SetCount(count);
        piles[good] = pile;
        AddChild(pile);
    }

    private static Vector2[] Interleave(Vector2[] a, Vector2[] b)
    {
        var all = new List<Vector2>();
        for (int i = 0; i < Mathf.Max(a.Length, b.Length); i++)
        {
            if (i < a.Length) all.Add(a[i]);
            if (i < b.Length) all.Add(b[i]);
        }
        return all.ToArray();
    }

    // ---- Arbetet ----

    /// <summary>
    /// Den som arbetar inne i huset syns utanför: i arbete när ett recept pågår, stilla när det fattas
    /// något. Är hen ute på kartan ritas hen av PersonView och inte här.
    /// </summary>
    private void SyncWork()
    {
        bool busy = Building.CurrentRecipe >= 0 || Building.Training >= 0;
        var person = Building.WorkerId >= 0 ? _person(Building.WorkerId) : null;
        bool here = person is { Inside: true, Job: PersonJob.AtWork } && !Building.IsTaken;
        if (here && _worker is null)
        {
            string figure = (_faction == "storgarden" ? "s_" : "t_") + person!.Profession;
            if (!DollLibrary.Has(figure)) figure = figure[..2] + "barare";
            // Hållaren sorteras framför huset också när arbetaren står uppe på något, som vedkastaren.
            var at = WorkPlace();
            var holder = new Node2D { Position = new Vector2(at.X, Mathf.Max(at.Y, -_foot + 1)) };
            _worker = new Klippdocka(figure) { Scale = Vector2.One * PersonView.FigureScale, Position = at - new Vector2(at.X, holder.Position.Y) };
            _worker.SetPhase(new TileRandom(_seed, 2, 61).Next());
            holder.AddChild(_worker);
            AddChild(holder);
        }
        if (_worker is not null)
        {
            _worker.Visible = here;
            if (busy) _worker.Work();
            else _worker.Rest();
        }

        // Hemma eldas det alltid, i de andra husen när någon arbetar eller sitter vid bordet.
        // Samlarna har receptet i gång medan de är ute, så deras skorstenar ryker också då.
        bool fire = !Building.IsTaken && (Building.Def.StartPeople.Length > 0 || (busy && (Building.HasWorker || Building.Def.Worker is null))
            || (Building.Def.Table > 0 && Building.InputTotal > 0));
        foreach (var s in _smoke)
            if (s.Burning != fire) s.Set(fire, already: _firstSync);
    }

    /// <summary>Vid dörren, på den sida där inte utlagret ligger.</summary>
    private Vector2 WorkPlace() => _art?.Work ?? Building.Def.Width switch
    {
        1 => new Vector2(58, -14),
        2 => new Vector2(158, -18),
        _ => new Vector2(164, -22),
    };

    /// <summary>
    /// Djuren på gården. Ett djurhus har en egen flock: hela när arbetet är i gång, ett djur när det
    /// står still. Till det kommer de levande varor som är färdiga eller har kommit hit, som gässen i logen.
    /// </summary>
    private void SyncAnimals()
    {
        _wanted.Clear();
        if (!Building.IsTaken)
        {
            if (Herds.TryGetValue(Building.Def.Id, out var herd))
            {
                int count = !Building.HasWorker ? 1 : Building.CurrentRecipe >= 0 ? herd.Count : 2;
                for (int i = 0; i < count; i++) _wanted.Add(i % 3 == 2 ? Other(herd.Figure) : herd.Figure);
            }
            if (Building.Def.FixedUnit >= 0 && Building.Def.Worker is null && Building.AwayUntil == 0) _wanted.Add("vakthund");
            if (!Building.Def.IsStorage)
                for (int g = 0; g < _data.Goods.Count; g++)
                {
                    int count = Building.InputCount(g) + Building.OutputCount(g);
                    if (count == 0 || !IsAnimal(g)) continue;
                    for (int i = 0; i < Mathf.Min(count, GoodsPile.Most); i++) _wanted.Add(_data.Goods[g].Id);
                }
        }

        for (int i = _animals.Count - 1; i >= 0; i--)
        {
            if (_wanted.Remove(_animals[i].Figure)) continue;
            _animals[i].QueueFree();
            _animals.RemoveAt(i);
        }
        foreach (var figure in _wanted)
        {
            var animal = new YardAnimal(figure, AnimalArea(), -_foot, _seed + _animals.Count * 13);
            _animals.Add(animal);
            AddChild(animal);
        }
    }

    private static string Other(string figure) => figure switch { "hona" => "hona_brun", "gris" => "gris_flackig", _ => figure };

    /// <summary>I hagen när huset har en, annars på gårdsplanen framför.</summary>
    private Rect2 AnimalArea()
    {
        if (_art?.Pen is { } pen) return pen;
        return new Rect2(14, -_foot + 16, Building.Def.Width * T - 28, _foot - 12);
    }

    // ---- Varje bildruta ----

    public void Animate(float seconds, Rect2 view)
    {
        _onScreen = view.Intersects(Bounds);
        if (Visible != _onScreen) Visible = _onScreen;
        if (!_onScreen || _stage != BuildingStage.Done) return;
        if (_worker is { Visible: true }) _worker.Advance(seconds, 0);
        foreach (var a in _animals) a.Advance(seconds);
        foreach (var s in _smoke) s.Advance(seconds);
    }
}
