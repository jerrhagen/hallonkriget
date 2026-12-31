using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;
using Hallonkriget.Sim.Sight;

namespace Hallonkriget.Game.View;

/// <summary>
/// Ett hus och allt som hör till det på gården: bilden (utstakad tomt, bygget i BuildSite, färdigt hus med sina
/// rörliga delar i HouseLife), högarna av varor vid dörren, den som arbetar, djuren, röken och flaggan som fienden
/// hissar när hen tar det.
///
/// Nodens läge är fotavtryckets nedre vänstra hörn på marken, och bildernas mått (HouseArt) är räknade därifrån. Noden följer
/// inte marken själv, för i en backe står bitarna olika högt: huset på sin grund och allt annat på marken där det står
/// (HouseStand). Den är Y-sorterad och ritar inget själv: huset sorteras där framväggen står, och högar, folk och djur
/// var för sig efter sina fötter. Det som ligger platt ritas i lagret under.
/// </summary>
public partial class BuildingView : Node2D, Lay.ILiftsItself
{
    private const int T = WorldView.Tile;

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
    private readonly WorldView _world;
    private readonly string _faction;
    private readonly HouseArt? _art;
    private readonly HouseStand? _stand;
    private readonly float _foot, _front;
    private readonly int _seed;

    private readonly Node2D _flat;
    private readonly ChalkRing _ring;
    private MeshInstance2D? _site, _yard;
    private Node2D _house = null!;
    private HouseLife? _life;
    private Sprite2D? _wreath;
    private float _feast, _falling = -1;
    private Smoke[] _smoke = Array.Empty<Smoke>();
    private Vanes? _vanes;
    private Klippdocka? _worker;
    private Workman? _man;
    private int _manId = -1, _manSeen = -1;
    private int _busyUntil = -1;

    /// <summary>Så många tick tar det att gå de sista stegen och in genom dörren. _cameIn är när arbetaren gick in, eller långt före vyn.</summary>
    private const int ThroughDoor = 9;
    private int _cameIn = -ThroughDoor - 1;
    private readonly Fidgets _fidgets;
    private GroupFlag? _flag;
    private float _raise, _shake;
    private ChainDog? _dog;
    private Action? _onThrow;
    private readonly List<YardAnimal> _animals = new();
    private readonly Dictionary<int, GoodsPile> _in = new(), _out = new();
    private readonly List<int> _inSlots = new(), _outSlots = new();
    private readonly List<string> _wanted = new();

    private BuildingStage? _stage;
    private int _work = -1, _groundWork = -1, _takenBy = -1;
    private bool _onScreen = true, _firstSync = true;
    private int _turn;
    private bool _waitsForArt;

    public BuildingView(Building building, GameState state, GameData data, Node2D flat, WorldView world)
    {
        Building = building;
        _data = data;
        _world = world;
        _flat = flat;
        _seed = building.Id * 31 + 7;
        _fidgets = new Fidgets(_seed + 5000);
        _turn = building.Id;
        _faction = state.Players[building.Owner].Faction == Faction.Storgarden ? "storgarden" : "torpet";
        var def = building.Def;
        Name = $"{def.Id}_{building.Id}";
        YSortEnabled = true;
        Position = building.Origin.CornerOf(def.Height);
        _art = ArtOf(building, state);
        if (world.Eyes.IsOn) LookAgain();
        _foot = _art?.Foot ?? HouseArt.UsualFoot(def.Width);
        _stand = _art is null ? null : new HouseStand(_art, Position) { Shows = Shows };
        _wareGoods = Array.ConvertAll(_art?.Wares ?? Array.Empty<Ware>(), w => data.GoodIndex(w.Good));
        _wareCasts = _art?.Look.Bits.Where(b => b.Feet.Length > 0 && (b.Ware is not null || b.IsGround && b.Goods.Length > 0)).ToArray() ?? Array.Empty<HouseBit>();
        _at = Position;
        _front = _stand?.Front ?? OnGround(new Vector2(def.Width * T / 2, -_foot)).Y;
        _ring = new ChalkRing(new Vector2(def.Width, def.Height) * T, _seed, OnGround) { Position = Position, Visible = false };
        _flat.AddChild(_ring);
    }

    /// <summary>En punkt på marken på tomten, räknad från husets hörn, som den syns.</summary>
    private Vector2 OnGround(Vector2 at) => new(at.X, at.Y - Lay.Height(Position + at));

    /// <summary>Husets bilder. De ligger i en egen metod för att WorldView ska kunna börja läsa dem innan vyn finns.</summary>
    public static HouseArt? ArtOf(Building building, GameState state)
    {
        // Vilket i ordningen av gårdens hus av samma slag: rivna räknas också, så att huset aldrig byter utseende
        int number = 0;
        foreach (var b in state.Buildings)
            if (b.Id < building.Id && b.Owner == building.Owner && b.Def == building.Def) number++;
        string faction = state.Players[building.Owner].Faction == Faction.Storgarden ? "storgarden" : "torpet";
        return HouseArt.Find(building.Def.Id, faction, building.Def.Width, number);
    }

    // ---- Det gömda (Gomt/) frågar ----

    /// <summary>Husets bilder och mått, eller null när det inte är ritat.</summary>
    public HouseArt? Art => _art;

    /// <summary>Hur huset står i backen, eller null när det inte är ritat.</summary>
    public HouseStand? Stand => _stand;

    /// <summary>Hur mycket av huset som står, 0 till 1, för slagskuggan (Shadows).</summary>
    public float Risen => _stage switch
    {
        BuildingStage.Done => _falling >= 0 ? Mathf.Clamp(1 - _falling * _falling, 0, 1) : 1,
        BuildingStage.Construction or BuildingStage.Demolishing => Site?.Shade ?? 0,
        _ => 0,
    };

    /// <summary>Huset är färdigt och står kvar, med alla sina saker på tomten.</summary>
    public bool IsReady => _stage == BuildingStage.Done && _falling < 0;

    /// <summary>Det som rör sig på huset. Null medan det byggs.</summary>
    internal HouseLife? Life => _life;

    /// <summary>Djuren på gården. Deras läge är räknat från husets.</summary>
    public IReadOnlyList<YardAnimal> Animals => _animals;

    /// <summary>Den rörliga delen med namnet under punkten i bild, med så många pixlars marginal, eller null.</summary>
    public HousePart? PartAt(string name, Vector2 world, float reach = 6) => _life?.PartAt(name, world - Position, reach);

    /// <summary>Den rörliga delen med namnet, eller null. Fästet är räknat från husets läge, på plan mark.</summary>
    public HousePart? Part(string name) => _life?.Part(name);

    /// <summary>Fönstren i huset, i bild. Tomt medan det byggs.</summary>
    public IEnumerable<Rect2> Windows
    {
        get
        {
            if (_life is null || _art is null) yield break;
            foreach (var shape in _art.Shapes)
            foreach (var w in shape.Windows) yield return new Rect2(_stand!.Seen(shape.Bit, w.Position) + Position, w.Size);
        }
    }

    /// <summary>Väggens nedre vänstra hörn, i världen, eller null för det som inte är ett hus.</summary>
    public Vector2? LeftCorner
    {
        get
        {
            Vector2? corner = null;
            foreach (var s in _art?.Shapes ?? Array.Empty<HouseShape>())
                if (corner is null || s.Left.X < corner.Value.X) corner = s.Left;
            return corner + Position;
        }
    }

    /// <summary>Skorstenarnas mynningar, i bild.</summary>
    public IEnumerable<Vector2> Chimneys
    {
        get
        {
            foreach (var s in _smoke.Length == 0 ? Array.Empty<HouseArt.OnBit>() : _art!.Smoke) yield return _stand!.Seen(s.Bit, s.At) + Position;
        }
    }

    /// <summary>Någon knuffar till kvarnens vingar. Svarar hur fort de går, i gånger det vanliga, eller noll när det inte är en kvarn.</summary>
    public float PushVanes() => _vanes?.Push() ?? 0;

    /// <summary>Framväggens fot, i världen.</summary>
    public float Front => Position.Y - _foot;

    /// <summary>
    /// En punkt på huset som den syns, för den som räknar på marken framför och uppåt (Effects, Sound): var på marken framför
    /// väggen, och hur högt över den.
    /// </summary>
    public (Vector2 Ground, float Height) InAir(Vector2 seen)
    {
        var ground = new Vector2(seen.X, Front + 4);
        return (ground, Lay.Point(ground).Y - seen.Y);
    }

    public bool Selected
    {
        get => _ring.Visible;
        set => _ring.Visible = value;
    }

    /// <summary>Fotavtrycket och det som sticker upp ovanför, för att veta om huset syns på skärmen.</summary>
    private Rect2 Bounds => new Rect2(_at + new Vector2(-T, -(Building.Def.Height + 1.5f) * T),
        new Vector2(Building.Def.Width + 2, Building.Def.Height + 2) * T).Grow(_dog is null ? 0 : 2 * T);

    // ---- När matchen öppnas ----

    /// <summary>
    /// Huset fanns när matchen öppnades och är inte ditställt än. En stor match har över hundra megabyte bilder av hus, och
    /// bara de som syns behöver vara lästa innan gården visas. Gårdarnas första hus väntar aldrig: det gömda letar efter dem.
    /// En tomt som just är utstakad behöver inga bilder (_waitsForArt).
    /// </summary>
    public bool Waits => _firstSync && !Building.Demolished && _art is not null && Building.Def.StartPeople.Length == 0
        && (Stage != BuildingStage.Construction || WorkDone > 0);

    /// <summary>Ska ett hus som väntar ställas dit nu? near är det som syns och lite till.</summary>
    public bool IsNear(Rect2 near) => near.Intersects(Bounds);

    /// <summary>Är bilderna till ett hus som väntar lästa? Ett bygge ber om sina första gången någon frågar.</summary>
    public bool HasArt
    {
        get
        {
            if (Stage != BuildingStage.Done) Borrow(true);
            return _art!.Ready;
        }
    }

    // ---- Varje tick ----

    /// <summary>
    /// Syns huset just nu för den som tittar (Eyesight)? När det går ur sikte står det kvar som det såg ut, utan folk, djur, rök och
    /// ljus, tills någon ser det igen. _look är huset som det såg ut sist, för det som ställs dit när en match laddas.
    /// </summary>
    private bool _seen = true;
    private HouseMemory _look;

    private void LookAgain()
    {
        _seen = _world.Eyes.Sees(Building);
        if (!_seen) _look = _world.Eyes.Of(Building);
    }

    private int _seenAt = -1;

    /// <summary>
    /// Det man kan läsa ut av huset som det är ritat nu, för provet som letar efter det man inte borde veta (Scenes/Siktprov.cs): när det
    /// syntes sist (-1: inte sedan det ställdes dit), varorna i bilden, högarna på gården, skedet och vem som har tagit det. Ett hus som
    /// väntar på att ställas dit (Waits) har inte synts, fast någon av de egna ser det i simuleringen.
    /// </summary>
    internal (int SeenAt, ulong Wares, int Heaps, BuildingStage? Stage, int TakenBy) Shown =>
        (_seenAt, _wares, _in.Concat(_out).Sum(p => (p.Key + 1) * 1000 + p.Value.Count), _stage, _takenBy);

    /// <summary>Huset kom i sikte alldeles nyss. Det som är nytt med det hände för länge sedan, och ska inte spelas upp.</summary>
    public bool WasOutOfSight { get; private set; }

    private BuildingStage Stage => _seen ? Building.Stage : _look.Stage;
    private int WorkDone => _seen ? Building.WorkDone : _look.WorkDone;
    private int GroundWork => _seen ? Building.GroundWork : _look.GroundWork;
    private byte TakenBy => _seen ? Building.TakenBy : _look.TakenBy;
    /// <summary>Huset som det såg ut sist, eller null när det syns nu.</summary>
    private HouseMemory? Memory => _seen ? null : _look;
    private bool IsTaken => _seen ? Building.IsTaken : _look.TakenBy != GameMap.NoOwner;

    private void LoseSight()
    {
        if (_stage != BuildingStage.Done) return;
        SyncWork();
        SyncAnimals();
        SyncDog();
    }

    public void Sync()
    {
        if (_world.Eyes.IsOn)
        {
            bool saw = _seen && !_firstSync;
            LookAgain();
            if (_seen) _seenAt = _world.Match.State.TickCount;
            WasOutOfSight = _seen && !saw;
            if (!_seen && !_firstSync)
            {
                if (saw) LoseSight();
                return;
            }
        }
        // Huset finns inte längre. Skedet det hade säger om det redan är nerrivet eller ska rasa (BeginCollapse).
        if (_seen && Building.Demolished) return;
        bool newStage = Stage != _stage;
        if (newStage) SetStage();
        if (_waitsForArt && (_stage == BuildingStage.Construction && WorkDone > 0 || _art!.Ready))
        {
            _waitsForArt = false;
            _house.QueueFree();
            AddChild(_house = Frame());
            _work = -1;
        }
        if (Stage is BuildingStage.Construction or BuildingStage.Demolishing)
        {
            if (_world.Eyes.IsOn && Site is not null) Site.Remembered = Memory;
            Site?.Sync();
            if (WorkDone != _work || GroundWork != _groundWork) SetProgress();
        }
        // Högarna, varorna i husets bild och djuren ses över var tredje gång, husen i tur och ordning: det är mycket att räkna och
        // ändras sällan. Högarna och varorna följs åt, så att det tillsammans alltid är rätt antal.
        bool turn = _firstSync || newStage || ++_turn % 3 == 0;
        if (turn && _seen) SyncPiles();
        if (Stage == BuildingStage.Done)
        {
            if (TakenBy != _takenBy) SetTaken();
            SyncCapture();
            SyncWork();
            if (turn) SyncWares();
            if (turn) SyncAnimals();
            SyncDog();
            // Någon håller på att bryta sig in: bilderna av hur huset rasar ska vara lästa när det gör det
            if (_seen && Building.Damage > 0) Borrow(true);
        }
        _firstSync = false;
    }

    private void SetStage()
    {
        bool justBuilt = _stage == BuildingStage.Construction && Stage == BuildingStage.Done;
        _stage = Stage;
        Dismiss();
        Borrow(_stage is BuildingStage.Construction or BuildingStage.Demolishing);
        _life?.QueueFree();
        _life = null;
        _stool?.QueueFree();
        _stool = null;
        Light = null;
        Site = null;
        _house?.QueueFree();
        _site?.QueueFree();
        _site = null;
        _waitsForArt = false;
        foreach (var s in _smoke) s.QueueFree();
        _smoke = Array.Empty<Smoke>();
        _vanes?.QueueFree();
        _vanes = null;
        switch (_stage)
        {
            // Ett hus som rivs är ett bygge baklänges.
            case BuildingStage.Construction or BuildingStage.Demolishing:
                if (_stage == BuildingStage.Demolishing) SendEveryoneAway();
                // Den som river stakar inte ut något
                if (_stage == BuildingStage.Construction && HouseArt.Site(Building.Def.Width) is { } site)
                {
                    var size = site.GetSize() / 2;
                    _flat.AddChild(_site = Ground(Position, site, new Rect2(0, -size.Y, size), fades: false));
                }
                // Innan någon har börjat bygga syns bara tomten, så bilderna hinner läsas i bakgrunden. Ett hus som ska rivas
                // står kvar som det är så länge.
                bool falls = _stage == BuildingStage.Demolishing;
                _waitsForArt = _art is not null && (falls || WorkDone == 0) && !_art.Ready;
                _house = !_waitsForArt ? Frame() : falls ? Whole(_art!, _stand!) : new Node2D { Position = new Vector2(0, _front) };
                break;
            case BuildingStage.Done when _art is not null:
                _drawnWares = _wares = CountWares();
                _apart = Doorway.Apart(_art).Union(WorkPlaces.Before(Building.Def.Id, _art)).ToArray();
                _house = Whole(_art, _stand!, _apart);
                if (_art.Mill is { } mill) AddChild(_vanes = new Vanes(mill.Vanes, _stand!.Seen(mill.Hub.Bit, mill.Hub.At), _front) { At = Position });
                _smoke = Array.ConvertAll(_art.Smoke, at => new Smoke(_stand!.Seen(at.Bit, at.At), _front, new TileRandom(_seed, 1, 61).Next(), Fire.In(Building.Def.Id)));
                foreach (var s in _smoke) AddChild(s);
                AddChild(_life = new HouseLife(_art, _stand!, _world, Position, _faction, _seed, Building.Def.Id));
                Light = new HouseLight(_art, _stand!, _life, Position, _seed);
                _house.Material = Light.Material;
                _life.Stand(this, Light.Material);
                _life.ShowWares();
                if (Building.Def.Table > 0) AddChild(_stool = Stool());
                if (justBuilt && !_firstSync && !WasOutOfSight) Celebrate();
                break;
            case BuildingStage.Done:
                _house = new UnpaintedHouse(Building.Def.Width, -_front);
                break;
            default:
                _house = new Node2D { Position = new Vector2(0, _front) };
                break;
        }
        AddChild(_house);
        LayYard();
    }

    /// <summary>Det färdiga huset med sakerna på tomten, och foten som det står på i en backe. without är de bitar som sorteras för sig (Doorway.Apart).</summary>
    internal static MeshInstance2D Whole(HouseArt art, HouseStand stand, params int[] without)
    {
        var house = new MeshInstance2D { Texture = art.Done, Position = new Vector2(0, stand.Front), Material = HouseLight.Unlit };
        HouseStand.Give(house, Standing(art, stand, without));
        if (stand.Foot() is { } foot) house.AddChild(Foot(foot));
        return house;
    }

    private static ArrayMesh Standing(HouseArt art, HouseStand stand, int[] without) =>
        stand.Picture(art.Look, art.Look.Bits.Where((_, i) => Array.IndexOf(without, i) < 0), art.Done.GetSize());

    /// <summary>Foten under huset, bakom dess bild men i samma ordning bland det som står på kartan.</summary>
    internal static MeshInstance2D Foot(Mesh? mesh)
    {
        var foot = new MeshInstance2D { Texture = HouseStand.Stone.Texture, TextureRepeat = TextureRepeatEnum.Enabled, Material = HouseLight.Unlit, ShowBehindParent = true };
        HouseStand.Give(foot, mesh);
        return foot;
    }

    /// <summary>Något som ligger på marken på tomten: det tar samma skuggor och lampsken som gräset intill.</summary>
    internal static MeshInstance2D Ground(Vector2 corner, Texture2D texture, Rect2 place, bool fades)
    {
        var laid = new Laid { Texture = texture, Material = Daylight.OnGround, Position = corner };
        HouseStand.Give(laid, HouseStand.Laid(corner, place, fades));
        return laid;
    }

    private sealed partial class Laid : MeshInstance2D, Lay.ILiftsItself
    {
    }

    /// <summary>Den nötta marken på tomten till ett hus.</summary>
    internal static MeshInstance2D? Yard(HouseArt art, Vector2 corner) => art.Ground is { } picture ? Ground(corner, picture, art.Look.Ground, fades: true) : null;

    /// <summary>Den nötta marken på tomten. Den kommer när någon har börjat bygga, och ligger kvar tills huset är borta.</summary>
    private void LayYard()
    {
        bool shown = _stage == BuildingStage.Done || Site is not null;
        if (shown && _yard is null && _art is not null && (_yard = Yard(_art, Position)) is not null) _flat.AddChild(_yard);
    }

    private Node2D? _stool;

    /// <summary>Pallen vid bordets sjätte plats, som inte har någon stol i husets bild. Den står bakom den som sitter på den.</summary>
    private Node2D Stool()
    {
        var stool = new Node2D { Position = OnGround(Places.StoolSeat) - new Vector2(0, 0.3f) };
        var picture = LifeArt.Node(LifeArt.Get("mjolkpall"));
        picture.Position = Places.StoolFoot;
        stool.AddChild(picture);
        return stool;
    }

    /// <summary>Huset medan det byggs eller rivs.</summary>
    private Node2D Frame() => _art?.HasFrame != true ? new UnpaintedHouse(Building.Def.Width, -_front) : Site = new BuildSite(Building, _data, _world, _art, _stand!, _flat, remembered: Memory);

    private bool _borrows;

    /// <summary>Lånar stommen så länge huset byggs eller faller (HouseArt.Borrow).</summary>
    private void Borrow(bool wants)
    {
        if (_art is null || wants == _borrows) return;
        _borrows = wants;
        if (wants) _art.Borrow();
        else _art.Return();
    }

    public override void _ExitTree() => Borrow(false);

    /// <summary>Fönstren och lyktan när det är mörkt. Null medan huset byggs.</summary>
    public HouseLight? Light { get; private set; }

    /// <summary>Bygget, medan det pågår.</summary>
    public BuildSite? Site { get; private set; }

    /// <summary>Taklagskransen sitter på nocken en stund när huset är klart.</summary>
    private void Celebrate()
    {
        _world.Life.Finished(Building);
        if (_art!.Shapes.Length == 0) return;
        AddChild(_wreath = LifeArt.Node(LifeArt.Get("krans")));
        var top = _stand!.Seen(_art.Shapes[0].Bit, _art.Shapes[0].Ridge);
        _wreath.Position = new Vector2(top.X, _front + 0.8f);
        _wreath.Offset += new Vector2(0, (top.Y + 2 - _wreath.Position.Y) / _wreath.Scale.Y);
        _feast = 9;
    }

    public void OpenDoor()
    {
        if (_life is null) return;
        // Hönsen vid dörren skingras när den går upp
        if (_life.OpenDoor())
            foreach (var a in _animals)
                if (a.Figure.StartsWith("hon")) a.Hurry();
    }

    /// <summary>Marken vid dörren i världen och hur högt upp tröskeln är, om huset har en dörr som går att öppna.</summary>
    public (Vector2 At, float Up)? DoorSill => _life?.Door;

    /// <summary>Tomten är utstakad tills någon börjar bygga. Pinnarna och snöret tas bort när grunden ligger.</summary>
    private void SetProgress()
    {
        (_work, _groundWork) = (WorkDone, GroundWork);
        float done = Building.Def.BuildTicks == 0 ? 1 : _work / (float)Building.Def.BuildTicks;
        // Jorden syns så fort första spadtaget är taget: antingen jämnas marken först, eller så börjar bygget direkt.
        _house.Visible = _work > 0 || GroundWork < Building.GroundWorkTotal;
        if (_site is not null && Site is not null) _site.Modulate = new Color(1, 1, 1, Mathf.Clamp(1.3f - done * 14, 0, 1));
        if (_yard is not null) _yard.Modulate = new Color(1, 1, 1, Site is null ? 1 : _house.Visible ? Mathf.SmoothStep(0, 0.35f, Site.Begun) : 0);
        if (_house is UnpaintedHouse plain) plain.SetProgress(done);
    }

    // ---- När huset inte finns längre ----

    /// <summary>Är något gjort på tomten, om så bara ett spadtag? Annars finns det bara pinnar och snöre att städa undan, och kanske lite virke.</summary>
    public bool IsBegun => _stage != BuildingStage.Construction || _house.Visible && !_waitsForArt;

    /// <summary>Står det något som kan falla?</summary>
    public bool Stands => _stage != BuildingStage.Construction || IsBegun && Site?.Stands != false;

    /// <summary>
    /// Någon bröt sig igenom huset, eller bygget revs: det står kvar i bild medan det rasar, från så långt som det hade kommit. Svarar false
    /// när det redan var nerrivet.
    /// </summary>
    public bool BeginCollapse()
    {
        if (_stage == BuildingStage.Construction) return BeginTidying();
        if (_firstSync || _stage == BuildingStage.Demolishing || _art?.HasFrame != true || !_onScreen) return false;
        Borrow(true);
        SendEveryoneAway();
        _life?.QueueFree();
        _life = null;
        _stool?.QueueFree();
        _stool = null;
        Light = null;
        foreach (var s in _smoke) s.QueueFree();
        _smoke = Array.Empty<Smoke>();
        _vanes?.QueueFree();
        _vanes = null;
        foreach (var p in _in.Values) p.QueueFree();
        foreach (var p in _out.Values) p.QueueFree();
        _in.Clear();
        _out.Clear();
        _house.QueueFree();
        _site?.QueueFree();
        _site = null;
        AddChild(_house = Site = new BuildSite(Building, _data, _world, _art, _stand!, _flat, collapses: true));
        _falling = 0;
        Audio.GameAudio.Hear("brak", Audio.MatchListener.Center(Building), own: true);
        return true;
    }

    /// <summary>Så länge tar raset. Är det mindre som står går det fortare.</summary>
    private float _fallTime = 1.6f;

    /// <summary>Hur mycket som syntes av snöret och den nötta marken när bygget revs.</summary>
    private float _siteShown, _yardShown;

    /// <summary>Bygget revs innan det var klart. Det som är byggt faller, och är inget byggt bleknar tomten bort.</summary>
    private bool BeginTidying()
    {
        if (_firstSync || !_onScreen) return false;
        (_falling, _siteShown, _yardShown) = (0, _site?.Modulate.A ?? 0, _yard?.Modulate.A ?? 0);
        if (!IsBegun || Site is null)
        {
            _fallTime = 0.6f;
            return true;
        }
        _fallTime = 1.6f * Mathf.Clamp(Mathf.Sqrt(Site.Shade), 0.5f, 1);
        if (Stands) Audio.GameAudio.Hear("brak", Audio.MatchListener.Center(Building), own: true);
        Site.Undo();
        return true;
    }

    /// <summary>Raset, högst en och en halv sekund. Svarar false när det är över.</summary>
    public bool Collapse(float seconds)
    {
        _falling += seconds / _fallTime;
        float left = Mathf.Clamp(1 - _falling * _falling, 0, 1);
        if (_stage == BuildingStage.Construction)
        {
            foreach (var p in _in.Values) p.Modulate = new Color(1, 1, 1, left);
            if (_site is not null) _site.Modulate = new Color(1, 1, 1, _siteShown * left);
            if (_yard is not null) _yard.Modulate = new Color(1, 1, 1, _yardShown * Mathf.Min(1, 3 * left));
            if (!IsBegun || Site is null) return _falling < 1;
        }
        Site!.CollapseTo(left);
        Site.Advance(seconds);
        return _falling < 1;
    }

    /// <summary>Den som arbetar håller i husets delar och går före dem. Kommer någon hit igen börjar hen om vid dörren.</summary>
    private void Dismiss()
    {
        if (_man is null) return;
        _man.Present = false;
        _man.QueueFree();
        (_man, _worker) = (null, null);
    }

    /// <summary>Rivningen har börjat: arbetaren, djuren, hunden och flaggan hör inte till huset längre.</summary>
    private void SendEveryoneAway()
    {
        Dismiss();
        foreach (var a in _animals) a.QueueFree();
        _animals.Clear();
        _dog?.QueueFree();
        _dog = null;
        _prey = null;
        _flag?.QueueFree();
        _flag = null;
    }

    /// <summary>Huset är rivet. Tomten och kritringen ligger i lagret under och tas bort för sig.</summary>
    public void Remove()
    {
        _site?.QueueFree();
        _yard?.QueueFree();
        _ring.QueueFree();
        QueueFree();
    }

    private void SetTaken()
    {
        _takenBy = TakenBy;
        // Tomt och släckt: färgen har gått ur huset, luckorna slår igen och det hänger ett lakan i fönstret.
        var tone = IsTaken ? TakenTone : Colors.White;
        if (_life is not null) _life.Taken = IsTaken;
        _house.SelfModulate = tone;
        if (_vanes is not null) _vanes.Tone = tone;
        if (_stool is not null) _stool.Modulate = tone;
    }

    /// <summary>
    /// Den som håller på att ta huset hissar sin flagga vid dörren, i samma takt som simuleringen räknar.
    /// Uppe i toppen är huset taget. När ägaren tar tillbaka det går den ner igen.
    /// </summary>
    private void SyncCapture()
    {
        float share = _seen ? Building.CaptureTicks / (float)Mathf.Max(1, _world.Match.State.TicksToTake(Building)) : 0;
        _raise = IsTaken ? 1 - share : share;
        if (_raise <= 0 || _flag is not null) return;
        int by = IsTaken ? TakenBy : Building.CaptureBy;
        if (by >= _world.Match.State.Players.Count) return;
        _flag = new GroupFlag(_world.Match.State.Players[by].Faction, PersonView.PlayerColors[by % PersonView.PlayerColors.Length], Building.Id * 0.3f)
        {
            Position = OnGround(new Vector2(DoorX + 34, -_foot + 14)), Scale = new Vector2(1.45f, 1.45f), Raised = _firstSync ? _raise : 0,
        };
        AddChild(_flag);
    }

    private void RaiseFlag(float seconds)
    {
        if (_flag is null) return;
        _flag.Raised = Mathf.MoveToward(_flag.Raised, _raise, seconds * (_raise > 0 ? 0.12f : 0.7f));
        _flag.Advance(seconds);
        if (_raise > 0 || _flag.Raised > 0) return;
        _flag.QueueFree();
        _flag = null;
    }

    internal static readonly Color TakenTone = new(0.72f, 0.71f, 0.74f);

    /// <summary>Något tungt slog i huset: det skakar, och brädor lossnar.</summary>
    public void Shake()
    {
        _shake = 0.35f;
        if (Building.Def.FixedUnit >= 0) return;
        _world.Life.Burst(_art is { StoneWalls: true } ? "sten" : "brada", Position + new Vector2(Building.Def.Width * T * 0.5f, -_foot + 10), 52, 4);
    }

    private float DoorX => (Building.Def.Width / 2 + 0.5f) * T;

    // ---- Varorna i husets bild ----

    private int[] _apart = Array.Empty<int>();

    /// <summary>
    /// Vilka av HouseArt.Wares som finns framme nu, en bit för var och en, och vilka som är ritade. Sedan vilka varor det är, och receptet som
    /// arbetaren har på gång.
    /// </summary>
    private ulong _wares, _drawnWares;
    private readonly int[] _wareGoods;

    /// <summary>Det på tomten som har egen skugga så länge varan finns: en enda vara, eller en hög där bara det som finns ligger framme.</summary>
    private readonly HouseBit[] _wareCasts;
    private readonly Vector2 _at;
    private int _making = -1;

    /// <summary>Finns varan, så att den ska synas där den är målad? Bara i ett färdigt hus: rivs det är allt utburet på gården.</summary>
    private bool IsHere(Ware ware, int good)
    {
        // Den som ser huset för första gången på håll vet inte vad som finns i det (Eyesight). Går det ur sikte blir bilden kvar som den var
        if (!_seen || Building.Stage != BuildingStage.Done) return false;
        return ware.Side switch
        {
            "arbete" => _making >= 0 && !Building.IsTaken && IsMaking(good),
            "in" => Building.InputCount(good) >= ware.Count,
            _ => Building.OutputCount(good) >= ware.Count,
        };
    }

    private bool IsMaking(int good)
    {
        foreach (var made in Building.Def.Recipes[_making].Out)
            if (made.Good == good) return true;
        return false;
    }

    private ulong CountWares()
    {
        ulong here = 0;
        for (int i = 0; i < _art!.Wares.Length; i++)
            if (IsHere(_art.Wares[i], _wareGoods[i])) here |= 1UL << i;
        return here;
    }

    /// <summary>Syns varan i bilden just nu? Allt som ritar huset frågar samma sak, så att väggen runt dörren och huset är överens.</summary>
    private bool Shows(Ware ware) => _stage == BuildingStage.Done && (_wares >> Array.IndexOf(_art!.Wares, ware) & 1) != 0;

    /// <summary>Ser efter vad som har kommit och gått.</summary>
    private void SyncWares()
    {
        // Mellan två omgångar är receptet slut i ett tick, och det halvfärdiga ska inte blinka för det
        _making = Building.CurrentRecipe >= 0 ? Building.CurrentRecipe : _world.Match.State.TickCount < _busyUntil ? _making : -1;
        if (_art is { Wares.Length: > 0 }) _wares = CountWares();
    }

    /// <summary>
    /// Bilden av huset görs om när något har kommit eller gått, och bara medan huset syns: i en stor match flyttas varor i hundratals hus,
    /// och de flesta är utanför bilden.
    /// </summary>
    private void DrawWares()
    {
        if (_drawnWares == _wares || !IsReady || _life is null) return;
        _drawnWares = _wares;
        HouseStand.Give((MeshInstance2D)_house, Standing(_art!, _stand!, _apart));
        _life.ShowWares();
    }

    /// <summary>Lägger skuggan av de varor som står på marken för sig på ljuskartan. Det som ligger i eller på huset har husets.</summary>
    public void AddWareCasts(Stamps to, Rect2 near)
    {
        // Frågas för varje hus i varje bildruta, och de flesta har inget sådant. Skuggorna räknas ut när varorna har ändrats
        if (_wareCasts.Length == 0 || _wares == 0 || _stage != BuildingStage.Done || !near.HasPoint(_at)) return;
        if (_castWares != _wares) MeasureWareCasts();
        foreach (var (at, own) in _casts) to.Add(at, Vector2.One, own);
    }

    /// <summary>Skuggorna av det som ligger framme nu, och vilka varor de räknades ur.</summary>
    private readonly List<(Vector2 At, Color Own)> _casts = new();
    private ulong _castWares;

    private void MeasureWareCasts()
    {
        _castWares = _wares;
        _casts.Clear();
        foreach (var b in _wareCasts)
        {
            Rect2? all = b.Ware is { } own && Shows(own) ? b.Place : null;
            foreach (var g in b.Goods)
                if (Shows(g.Ware!)) all = all?.Merge(g.Place) ?? g.Place;
            if (all is not { } seen) continue;
            float foot = (b.Feet[0].Y + b.Feet[^1].Y) / 2;
            float up = (foot - seen.Position.Y) * 0.8f;
            // Skuggaren räknar med att en hög är hälften så djup som bred. En stock är lång och smal, så den blir flera i rad
            int row = Mathf.Clamp(Mathf.RoundToInt(seen.Size.X / Mathf.Max(24, 2 * up)), 1, 5);
            float each = seen.Size.X / row;
            for (int i = 0; i < row; i++)
                _casts.Add((_at + new Vector2(seen.Position.X + (i + 0.5f) * each, foot), new Color(row == 1 ? each : each * 1.5f, up, 3, 0)));
        }
    }

    // ---- Högarna ----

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
        bool site = Stage == BuildingStage.Construction;
        // Bodens och stugans förråd ligger inne, utom när huset rivs och allt är utburet på gården.
        bool shows = site || (Stage == BuildingStage.Done && !def.IsStorage) || Stage == BuildingStage.Demolishing;
        // Ett hus som inte lämnar ut något har hela gården till det som kommer in.
        bool onlyIn = site || def.Recipes.Length == 0;
        for (int g = 0; g < _data.Goods.Count; g++)
        {
            int input = !shows ? 0 : site ? LeftOnSite(g) : Building.InputCount(g);
            int output = !shows || site ? 0 : Building.OutputCount(g);
            // Levande varor går omkring i stället (SyncAnimals).
            if (IsAnimal(g)) input = output = 0;
            // Det som redan ligger i husets bild ligger inte en gång till på marken
            if (Building.Stage == BuildingStage.Done && _art is not null)
            {
                string id = _data.Goods[g].Id;
                if (input > 0) input = Mathf.Max(0, input - _art.Room(id, "in"));
                if (output > 0) output = Mathf.Max(0, output - _art.Room(id, "ut"));
            }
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
            int used = Building.Def.BuildTicks == 0 ? c.Count : (int)((long)c.Count * WorkDone / Building.Def.BuildTicks);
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
        var places = Stage == BuildingStage.Done && WorkPlaces.Heap(Building.Def.Id, output) is { } own ? own : output ? OutPlaces(tiles) : InPlaces(tiles);
        if (wholeYard) places = Interleave(places, OutPlaces(tiles));
        int slot = slots.IndexOf(-1);
        if (slot < 0)
        {
            slot = slots.Count;
            slots.Add(-1);
        }
        slots[slot] = good;
        if (slot >= places.Length) return;
        pile = new GoodsPile(_data.Goods[good].Id, OnGround(places[slot])) { Lifted = Lay.Height(Position + places[slot]) };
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
        // Mellan två omgångar är receptet slut i ett tick. Hen lägger inte ifrån sig verktyget för det
        bool going = _seen && (Building.CurrentRecipe >= 0 || Building.Training >= 0);
        int now = _world.Match.State.TickCount;
        if (going) _busyUntil = now + BetweenRounds;
        bool busy = going || _seen && now < _busyUntil && !_firstSync;
        var person = Building.WorkerId >= 0 ? _world.PersonById(Building.WorkerId) : null;
        bool here = _seen && person is { Inside: true, Job: PersonJob.AtWork } && !IsTaken && _world.ViewOf(person.Id) is not { Late: true };
        // Den som just gick in syns vid arbetet först när hen har hunnit in genom dörren, och den som vänder i den syns inte alls
        if (!here) _cameIn = now;
        bool shown = here && now - _cameIn > ThroughDoor;
        if (shown && _worker is null)
        {
            string figure = (_faction == "storgarden" ? "s_" : "t_") + person!.Profession;
            if (!DollLibrary.Has(figure)) figure = figure[..2] + "barare";
            _man = new Workman(figure, _life is null ? Array.Empty<Bench>() : WorkPlaces.At(Building.Def.Id), WorkPlace(), _firstSync ? null : DoorPlace(), -_foot, _life, _seed, Position) { Lifted = Raised(WorkPlace()) };
            _worker = _man.Doll;
            _man.Struck += (kind, hit) => _life?.Spray(kind, hit);
            _worker.SetPhase(new TileRandom(_seed, 2, 61).Next());
            _worker.SetManner(1, 0, new TileRandom(_seed, 4, 61).Range(0.85f, 1.15f));
            _worker.Hit += () => _onThrow?.Invoke();
            _worker.Beat += () => { if (_worker is { Visible: true }) Audio.GameAudio.Beat(Building.WorkerId, _worker.Motion, Position + _man!.At, _worker.Tempo); };
            AddChild(_man);
            Lay.Follow(_man, Position);
            _man.Furnish(this, prop => Lay.Follow(prop, Position));
        }
        if (_worker is not null && _man is not null)
        {
            if (shown && !_man.Present) _man.ComeFrom(DoorPlace());
            if (_man.Present != shown) _man.Present = shown;
            if (shown) (_manId, _manSeen) = (person!.Id, now);
            _man.Sync(busy, now, Progress());
            // Mellan två omgångar väntar arbetaren på varor och ser sig om efter bäraren.
            if (shown && !busy && _worker.Idle)
                _fidgets.Tick(_worker, _world.Match.State.TickCount, _world.Notices.IsRaining ? Mind.Rain : Mind.Waiting, Position + _man.At, _world.Crowd);
            else _fidgets.Leave(_worker);
        }

        if (_life is not null) _life.Manned = shown && _man is not { HasOwnTool: false };

        if (_vanes is not null)
        {
            _vanes.Turning = busy && here;
            if (_firstSync && _vanes.Turning) _vanes.StartAtOnce(new TileRandom(_seed, 3, 61).Next() * Mathf.Tau);
        }

        // Hemma eldas det alltid, i de andra husen när någon arbetar eller sitter vid bordet.
        // Samlarna har receptet i gång medan de är ute, så deras skorstenar ryker också då.
        bool fire = _seen && !IsTaken && (Smoke.Everywhere || Building.Def.StartPeople.Length > 0 || (busy && (Building.HasWorker || Building.Def.Worker is null))
            || (Building.Def.Table > 0 && Building.InputTotal > 0));
        foreach (var s in _smoke)
            if (s.Burning != fire) s.Set(fire, already: _firstSync);
        // Samlarna är ute och arbetar. Då står det stilla hemma, utom elden.
        (_working, _fire, _table) = (busy && (here || Building.Def.Worker is null) && !IsTaken, fire, Building.Def.Table > 0 && Building.InputTotal > 0 && _seen && !IsTaken);
        if (_firstSync) _life?.StartAtOnce(_working, _fire);
    }

    /// <summary>Var någon alldeles nyss arbetade vid huset, i världen, när hen lämnar det. Null för alla andra.</summary>
    public Vector2? BenchOf(int person) =>
        _man is not null && _manId == person && _world.Match.State.TickCount - _manSeen <= 3 && Building.Def.Id != "vedtraven" ? Position + _man.At : null;

    /// <summary>Det arbetaren utanför huset syns göra, eller null när ingen syns där.</summary>
    public string? WorkerMotion => _worker is { Visible: true } && Building.CurrentRecipe >= 0 ? _worker.Motion : null;

    /// <summary>Där arbetaren utanför huset står, i världen.</summary>
    public Vector2 WorkerAt => _man is null ? Position : Position + _man.At;

    private bool _working, _fire, _table;

    private const int BetweenRounds = 6;

    /// <summary>Hur långt omgången har kommit, 0 till 1.</summary>
    private float Progress()
    {
        if (Building.CurrentRecipe < 0) return 1;
        int whole = Building.Def.Recipes[Building.CurrentRecipe].Ticks;
        return Mathf.Clamp(1 - Building.CycleTicksLeft / (float)Mathf.Max(1, whole), 0, 1);
    }

    /// <summary>Marken framför dörren, där den som ska arbeta kommer ut.</summary>
    private Vector2 DoorPlace() => _life?.Door is { } door ? new Vector2(door.At.X - Position.X, -_foot + 6) : WorkPlace();

    /// <summary>Vid dörren, på den sida där inte utlagret ligger.</summary>
    private Vector2 WorkPlace() => _art?.Work ?? Building.Def.Width switch
    {
        1 => new Vector2(58, -14),
        2 => new Vector2(158, -18),
        _ => new Vector2(164, -22),
    };

    /// <summary>Så mycket högre än marken framför står den som arbetar uppe på huset. Noll för den som står på marken.</summary>
    private float Raised(Vector2 at) => at.Y < -_foot && _stand is not null ? _stand.Under(new Vector2(at.X, -_foot + 1)) : 0;

    /// <summary>
    /// Djuren på gården. Ett djurhus har en egen flock: hela när arbetet är i gång, ett djur när det
    /// står still. Till det kommer de levande varor som är färdiga eller har kommit hit, som gässen i logen.
    /// </summary>
    private void SyncAnimals()
    {
        _wanted.Clear();
        if (_seen && !IsTaken)
        {
            if (Herds.TryGetValue(Building.Def.Id, out var herd))
            {
                int count = !Building.HasWorker ? 1 : Building.CurrentRecipe >= 0 ? herd.Count : 2;
                for (int i = 0; i < count; i++) _wanted.Add(OnFarm(herd.Figure, i));
            }
            if (!Building.Def.IsStorage)
                for (int g = 0; g < _data.Goods.Count; g++)
                {
                    int count = Building.InputCount(g) + Building.OutputCount(g);
                    if (count == 0 || !IsAnimal(g)) continue;
                    for (int i = 0; i < Mathf.Min(count, GoodsPile.Most); i++) _wanted.Add(OnFarm(_data.Goods[g].Id, i));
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
            var animal = new YardAnimal(figure, AnimalArea(), -_foot, _seed + _animals.Count * 13, _animals, Paddock()) { Team = PersonView.PlayerColors[Building.Owner % PersonView.PlayerColors.Length] };
            _animals.Add(animal);
            AddChild(animal);
            Lay.Follow(animal, Position);
        }
    }

    // ---- Vedtraven och hundkojan slår ----

    private void SyncDog()
    {
        bool home = Building.Def.FixedUnit >= 0 && Building.Def.Worker is null && Building.AwayUntil == 0 && _seen && !IsTaken;
        if (home && _dog is null)
        {
            // På den nötta fläcken vid sidan om korven. Bildens kedja (art/buildings/hundkojan.py) ligger från stolpen och hit, och slutar i en ring.
            AddChild(_dog = new ChainDog("vakthund", new Vector2(84, -31), new Vector2(70, -23)));
            Lay.Follow(_dog, Position);
            _dog.Bitten += () =>
            {
                if (_prey is not null && GodotObject.IsInstanceValid(_prey)) _prey.Struck(null);
                _world.Effects.Sound("skall", Position + _dog.Position + new Vector2(_dog.Heading * 24, 0), 24, _dog.Heading);
                Audio.GameAudio.Hear("hund", Position + _dog.Position, Audio.SoundKind.Combat);
            };
        }
        if (!home && _dog is not null)
        {
            _dog.QueueFree();
            _dog = null;
            _prey = null;
        }
        if (_dog is null) return;
        var unit = _data.Units[Building.Def.FixedUnit];
        _dog.Slump = Building.Damage * 100 >= unit.Mood * 65 ? 26 : 0;
        if (_prey is not null && (!GodotObject.IsInstanceValid(_prey) || !CanReach(_prey, unit))) _prey = null;
        _dog.Prey = _prey is null ? null : _prey.Position - Position;

        // Skallet som skrämmer höns och pysslingar, en gång i sekunden.
        var state = _world.Match.State;
        if (unit.Scare is not { } scare || (state.TickCount + Building.Id) % 10 != 0) return;
        foreach (var v in _world.People)
        {
            if (v.Person.Owner == Building.Owner || !v.Visible || v.Person.Job is PersonJob.ToHome or PersonJob.Resting || Away(v) > scare.Radius) continue;
            _world.Effects.Sound("skall", Position + _dog.Position + new Vector2(_dog.Heading * 24, 0), 26, _dog.Heading);
            Audio.GameAudio.Hear("hund", Position + _dog.Position);
            return;
        }
    }

    private PersonView? _prey;

    /// <summary>Var hunden är just nu, i världen, eller null när ingen hund är hemma.</summary>
    public Vector2? DogAt => _dog is null ? null : Position + _dog.Position;

    private int Away(PersonView v) => Mathf.Max(Mathf.Abs(v.Person.Tile.X - Building.Origin.X), Mathf.Abs(v.Person.Tile.Y - Building.Origin.Y));

    private bool CanReach(PersonView v, UnitDef unit) =>
        v.Visible && v.Person.Job is not (PersonJob.ToHome or PersonJob.Resting) && Away(v) <= (unit.IsRanged ? unit.Range : unit.Reach);

    /// <summary>
    /// Vedkastaren kastade på målet, eller hunden bet.
    /// </summary>
    public void Strike(PersonView target)
    {
        if (_dog is not null)
        {
            _prey = target;
            _dog.Prey = target.Position - Position;
            _dog.Bite();
            return;
        }
        if (_worker is not { Visible: true }) return;
        var at = target.Position;
        _worker.Face(new Vector2(at.X - Position.X - WorkPlace().X, 0));
        _worker.Strike();
        _onThrow = () =>
        {
            // Handen är uppe på traven; höjden räknas från marken framför.
            var ground = new Vector2(Position.X + WorkPlace().X, Position.Y - _foot + 8);
            float height = ground.Y - (Position.Y + WorkPlace().Y) + Raised(WorkPlace()) + 34;
            var to = GodotObject.IsInstanceValid(target) ? target.Position : at;
            _world.Effects.Shoot(Missile.Wood, ground, height, to, 14, () => _world.MissileLanded(Missile.Wood, to, new[] { target }));
        };
    }

    /// <summary>
    /// Djur nummer i på den här gården. Gässen är samma fåglar som i lägrets armé (camps i units.json): grå och bruna
    /// lantgäss på Torpet, vita med sidenband på Storgården.
    /// </summary>
    private string OnFarm(string figure, int i) => figure switch
    {
        "hona" when i % 3 == 2 => "hona_brun",
        "gris" when i % 3 == 2 => "gris_flackig",
        "gas" when _faction == "torpet" => i % 2 == 0 ? "gas_gra" : "gas_brun",
        "gas" => "gas_parad",
        _ => figure,
    };

    private Yard? _paddock;

    private Yard? Paddock() => _paddock ??= _art is null ? null : new Yard(_art.Look, AnimalArea(), Building.Def.Width * T, WorkPlaces.Clear(Building.Def.Id).Concat(PileRoom()).Concat(_stand?.StairRoom() ?? Array.Empty<Rect2>()));

    /// <summary>Där varorna ligger när det finns några. Djuren ska inte gå in i kärvarna och äggen.</summary>
    private IEnumerable<Rect2> PileRoom()
    {
        foreach (bool output in new[] { false, true })
        {
            var places = WorkPlaces.Heap(Building.Def.Id, output) ?? (output ? OutPlaces(Building.Def.Width) : InPlaces(Building.Def.Width));
            int kinds = Building.Def.Recipes.SelectMany(r => (output ? r.Out : r.In).Select(a => a.Good)).Distinct().Count();
            foreach (var at in places.Take(kinds)) yield return new Rect2(at.X - 20, at.Y - 14, 40, 17);
        }
    }

    /// <summary>I hagen när huset har en, annars på gårdsplanen framför.</summary>
    private Rect2 AnimalArea()
    {
        if (_art?.Pen is { } pen) return pen;
        return new Rect2(14, -_foot + 16, Building.Def.Width * T - 28, _foot - 12);
    }

    // ---- Varje bildruta ----

    /// <summary>Hur nära kameran stod när det lilla vid huset sist gallrades. Närmare än så är inget utelämnat.</summary>
    private float _thinned = Overview.Fades;

    /// <summary>Det lilla vid huset, som inte ritas när kameran står längst ut. En ny hög eller höna kommer när som helst, så där ses de över jämt.</summary>
    private void Thin(float zoom)
    {
        if (zoom >= Overview.Fades && _thinned >= Overview.Fades) return;
        _thinned = zoom;
        int id = Building.Id * 13;
        if (_man is not null) Overview.Leave(_man, Overview.Draws(zoom, id++));
        if (_dog is not null) Overview.Leave(_dog, Overview.Draws(zoom, id++));
        foreach (var a in _animals) Overview.Leave(a, Overview.Draws(zoom, id++));
        foreach (var s in _smoke) Overview.Leave(s, Overview.Draws(zoom, id++));
        foreach (var pile in _in.Values) Overview.Leave(pile, Overview.Draws(zoom, id++));
        foreach (var pile in _out.Values) Overview.Leave(pile, Overview.Draws(zoom, id++));
        _life?.Thin(zoom, id);
    }

    public void Animate(float seconds, Rect2 view, float zoom = 1)
    {
        bool was = _onScreen;
        _onScreen = view.Intersects(Bounds);
        // Det har kunnat bli natt sedan huset syntes senast
        if (_onScreen && !was) Light?.Settle();
        // Frågas för varje hus i varje bildruta, så vad motorn fick veta sist står här
        if (_onScreen != was) Visible = _onScreen;
        if (!_onScreen) return;
        Thin(zoom);
        Site?.Advance(seconds);
        if (_stage is not (BuildingStage.Done or BuildingStage.Demolishing)) return;
        DrawWares();
        _life?.Advance(seconds, _working, _fire, _table);
        Light?.Advance(seconds, !_seen || Building.IsTaken);
        if (_wreath is not null && (_feast -= seconds) < 1)
        {
            _wreath.Modulate = new Color(1, 1, 1, Mathf.Max(0, _feast));
            if (_feast <= 0)
            {
                _wreath.QueueFree();
                _wreath = null;
            }
        }
        RaiseFlag(seconds);
        if (_shake > 0)
        {
            _shake = Mathf.Max(0, _shake - seconds);
            _house.Position = new Vector2(Mathf.Sin(_shake * 70) * 8 * _shake, _house.Position.Y);
            // Dörren och det andra som rör sig sitter på huset
            if (_life is not null) _life.Shaken = _house.Position.X;
        }
        _dog?.Advance(seconds);
        if (_man is { Present: true })
        {
            if (_animals.Count > 0) (_animals[0].Post, _man.HasAnimal) = (_man.Tends, _animals[0].IsPosted);
            _man.Advance(seconds);
            _man.Grasp(this);
        }
        foreach (var a in _animals) a.Advance(seconds);
        foreach (var s in _smoke) s.Advance(seconds);
        _vanes?.Advance(seconds);
    }
}
