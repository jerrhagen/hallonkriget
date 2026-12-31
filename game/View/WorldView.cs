using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.Net;
using Hallonkriget.Game.Ui;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.View;

/// <summary>
/// Ritar spelet från GameState: marken och det som växer på den, murarna, byggnaderna och personerna.
/// Vyn läser bara; allt spelaren gör går som kommandon genom LocalMatch. Personerna ritas mittemellan
/// två tick. Marken målas av GroundView, och TerrainProps bestämmer vad som står på varje ruta.
/// En ruta är 128 världspixlar (1×-grafiken); kameran zoomar.
/// </summary>
public partial class WorldView : Node2D
{
    public const int Tile = 128;

    private IMatch _match = null!;
    private MarkField _field = null!;
    private TerrainProps _props = null!;
    private GroundView _ground = null!;
    private SlopeMarks _slopes = null!;
    private Node2D _flat = null!;
    private Node2D _trapLayer = null!;
    private Node2D _objects = null!;

    private Relief _relief = null!;

    /// <summary>Hur varje ruta såg ut när den ritades senast, så att bara det som ändrats ritas om.</summary>
    private ulong[] _drawn = System.Array.Empty<ulong>();

    /// <summary>Höjden i rutans fyra hörn när den ritades senast.</summary>
    private Standing _standing = null!;
    private readonly List<TilePoint> _changed = new();

    /// <summary>Hur många av tillståndets byggnader som har fått en vy: antingen ett hus eller en mur.</summary>
    private int _seenBuildings;
    private readonly List<BuildingView> _buildings = new();
    private readonly List<WallView> _walls = new();
    private readonly Dictionary<TilePoint, (bool Armed, byte Owner, Sprite2D? Sprite)> _traps = new();
    private readonly Dictionary<int, PersonView> _people = new();
    private readonly List<Runaway> _runaways = new();
    private readonly List<(Vector2 At, float Scale)> _clouds = new();
    private Underfoot _underfoot = null!;
    private readonly HashSet<int> _outside = new();
    private Undergrowth _undergrowth = null!;
    private Rect2 _view;
    private CanvasModulate _tone = null!;
    private Rain? _rain;
    private Rainbow? _rainbow;
    private Moths? _moths;
    /// <summary>Ringarna och glimtarna på vattnet, sorterade med det som står i det.</summary>
    public Afloat Afloat { get; private set; } = null!;
    private Fish? _fish;
    private LightMap _light = null!;

    /// <summary>Den mindre ytan världen ritas på när Kartans upplösning inte är Full. Annars null.</summary>
    private WorldSurface? _surface;

    /// <summary>Skuggan över det som ingen av de egna ser. Null när allt syns.</summary>
    private Unseen? _unseen;

    /// <summary>Vinden, dörrarna, byggarna på taket, stigen under fötterna och småkrypen.</summary>
    public FarmLife Life { get; private set; } = null!;

    public IReadOnlyList<BuildingView> Houses => _buildings;
    public IReadOnlyList<WallView> Walls => _walls;

    /// <summary>Ändras varje gång ett hus har kommit till eller försvunnit.</summary>
    public int HouseCount => _seenBuildings * 1000 + _buildings.Count;

    public IMatch Match => _match;

    /// <summary>Det som syns för den som tittar: kartan som den ska ritas, och vilka hus och vilket folk som får synas.</summary>
    public Eyesight Eyes { get; private set; } = null!;

    /// <summary>Var soldaterna står i det här ticket.</summary>
    public Muster Muster { get; } = new();

    /// <summary>Var soldaterna står i sina led.</summary>
    public BattleOrder Order { get; private set; } = null!;

    /// <summary>Det som flyger, puffar och låter, och det som blir liggande i gräset.</summary>
    public Effects Effects { get; private set; } = null!;

    /// <summary>Sixten och Major, som går omkring på gårdarna.</summary>
    public Mascots Mascots { get; private set; } = null!;

    /// <summary>Nedtrampat gräs och hjulspår.</summary>
    public Traces Traces { get; private set; } = null!;

    /// <summary>De vilda djuren (Vilt/).</summary>
    public Vilt.Wildlife Wild { get; private set; } = null!;

    /// <summary>Det gömda (Gomt/). Null där ingen spelar, som i provscenerna.</summary>
    public Secrets? Secrets { get; set; }

    /// <summary>Lagret där allt som står på marken sorteras efter sina fötter.</summary>
    public Node2D Objects => _objects;

    /// <summary>De valda grupperna, som får kritringar under fötterna.</summary>
    public IReadOnlyList<int> SelectedGroups { get; set; } = System.Array.Empty<int>();

    /// <summary>Den egna Sixten eller Major är vald och får också en kritring.</summary>
    public bool ScoutSelected { get; set; }

    /// <summary>Grupperna som någon annan på samma gård har valt.</summary>
    public IReadOnlyList<int> MatesPick { get; set; } = System.Array.Empty<int>();

    /// <summary>En enda vald grupp, eller -1 för ingen.</summary>
    public int SelectedGroup { set => SelectedGroups = value < 0 ? System.Array.Empty<int>() : new[] { value }; }

    /// <summary>Var fiskaren står på en strandruta, uträknat en gång: vattnet flyttar sig aldrig.</summary>
    public Dictionary<(TilePoint Tile, bool Big), (Vector2 At, int Side, Vector2 Bob)> Shores { get; } = new();

    /// <summary>Träden, buskarna och vassen på en ruta.</summary>
    public IReadOnlyList<Sprite2D> StandingOn(TilePoint tile) => _standing.On(tile);

    /// <summary>Markens fält, för den som ska veta var stranden går.</summary>
    public MarkField Field => _field;

    /// <summary>Ritas rutan som stig? Frågas av minikartan.</summary>
    public bool IsPath(int x, int y) => _field.IsPath(x, y);
    public bool IsGravel(int x, int y) => _field.IsGravel(x, y);

    /// <summary>De som står och väntar, så att två bredvid varandra inte gör samma småsak samtidigt.</summary>
    public FidgetCrowd Crowd { get; private set; } = new();

    /// <summary>Stridens egna rörelser: vilka man nyss har sett, så att de roliga är sällsynta.</summary>
    public Flourishes Flourishes { get; private set; } = new(0);

    /// <summary>Det folket märker: regnet, en strid i närheten, ett hus som togs.</summary>
    public Notices Notices { get; private set; } = null!;

    /// <summary>Var de som står stilla står, så att ingen står ovanpå någon annan.</summary>
    public Places Places { get; private set; } = new();

    public IEnumerable<PersonView> People => _people.Values;

    private readonly List<Landmark> _landmarks = new();
    private Payday? _payday;

    /// <summary>Vedmanglarna och det gubbarna har tappat.</summary>
    public HeroGear Gear { get; private set; } = null!;

    /// <summary>Platserna som gårdarna slåss om. Tomt i en match utan valet Platser.</summary>
    public IReadOnlyList<Landmark> Landmarks => _landmarks;

    /// <summary>Är det Algot eller Holger ute i fält?</summary>
    public bool IsHero(Person p) => p.Unit >= 0 && Match.Data.Units[p.Unit].Hero;

    /// <summary>Så högt över marken gubben står när han är uppe i jakttornet, annars noll.</summary>
    public float TowerFloor(Person hero) =>
        Match.State.TowerOf(hero) is { } tower && _landmarks.Find(l => l.Place == tower) is { } place ? place.FloorAt : 0;

    public void Attach(IMatch match)
    {
        _match = match;
        Ornaments.Begin();
        Audio.GameAudio.World = this;
        Paint.Use(match.Replay.Colors);
        foreach (var child in GetChildren()) child.QueueFree();
        Secrets = null;
        _buildings.Clear();
        _walls.Clear();
        _people.Clear();
        _traps.Clear();
        _dropped.Clear();
        _runaways.Clear();
        _springing.Clear();
        _trembling.Clear();
        _falling.Clear();
        _reaped.Clear();
        _reaping.Clear();
        _chopped.Clear();
        Shores.Clear();
        _lookAt.Clear();
        (_scanned, _placeWaits, _tickedNow) = (-1, false, false);
        _seenBuildings = 0;
        _unknown.Clear();
        Eyes = new Eyesight(match);
        Order = new BattleOrder(match.Data);
        Crowd = new FidgetCrowd();
        Flourishes = new Flourishes(match.Replay.Seed);
        Notices = new Notices(match, this);
        Places = new Places();
        // Husens bilder läses på andra trådar medan marken läggs. Den egna gården syns först, så dess hus får gå före.
        // Det som byggs hos de andra ber själv om sina när det finns tid (BuildingView.HasArt).
        foreach (bool mine in new[] { true, false })
        foreach (var b in match.State.Buildings)
        {
            if (b.Owner == match.LocalPlayer != mine) continue;
            if (b.Stage == BuildingStage.Done) BuildingView.ArtOf(b, match.State)?.PrepareDone();
            else if (mine && !b.Demolished) BuildingView.ArtOf(b, match.State)?.Prepare();
        }
        Klippdocka.Prepare(match.Data.Goods.Select(g => g.Id));
        GoodsPile.Prepare(match.Data.Goods.Select(g => g.Id));
        _ = EffectArt.Texture;
        HouseArt.PrepareSites();

        var map = Eyes.Map;
        _drawn = new ulong[map.TileCount];
        _isStale = new bool[map.TileCount];
        TerrainProps.ChooseMap(match.Replay.Map.Id, match.Replay.Seed);
        _field = new MarkField(map.Width, map.Height);
        _props = new TerrainProps(map, _field, match.Replay.Map)
        {
            GravelSite = p => _gravelling.GetValueOrDefault(p), StonesPerTile = PerTile(Terrain.Stony), ScrapPerTile = PerTile(Terrain.ScrapHeap),
            IsPlace = p => Landmark.Covers(match.State, p),
        };
        int PerTile(Terrain terrain) => match.Data.Buildings.FirstOrDefault(b => b.GathersFrom == terrain && b.Gather!.PerTile > 0)?.Gather!.PerTile ?? 0;
        AddChild(_relief = new Relief(map));
        // Klockans ljus: tonen på allt som ritas utan egen skuggare, och kartan med det som faller på marken.
        Daylight.Follow(match);
        AddChild(_tone = new CanvasModulate { Name = "Ton", Color = Daylight.Things });
        AddChild(_light = new LightMap(() => Lay.Reach(GetCanvasTransform().AffineInverse() * GetViewportRect())));
        _ground = new GroundView { Name = "Mark", Painted = ForestWall.Painted };
        AddChild(_ground);
        _ground.Attach(map, _field, _props, _relief);
        // Tuschstrecken som ger backarna form: ovanpå gräset, under tomterna och allt som står.
        AddChild(_slopes = new SlopeMarks(map) { Material = Daylight.OnSlopes });
        AddChild(Traces = new Traces(match, _field, Eyes));
        _flat = new Node2D { Name = "Tomter" };
        AddChild(_flat);
        _trapLayer = new Node2D { Name = "Rattfallor" };
        AddChild(_trapLayer);
        var marks = new GroundMarks { Eyes = Eyes };
        AddChild(marks);
        AddChild(_underfoot = new Underfoot());
        _objects = new Node2D { Name = "Objekt", YSortEnabled = true };
        AddChild(_objects);
        _objects.AddChild(_standing = new Standing(map, (p, sprites) =>
        {
            _reaped.Remove(p);
            _props.AddStanding(p, sprites);
        }));
        _ = new Shadows(this, _standing, _light);
        _landmarks.Clear();
        foreach (var place in Landmark.All(match, this, _flat))
        {
            _landmarks.Add(place);
            _objects.AddChild(place);
        }
        // Allt som läggs i lagren följer marken upp och ner för kullarna (Relief). Det som står still (Standing) ställer
        // sina bilder själv, en gång.
        _props.Surround(_objects);
        _relief.FollowChildrenOf(_objects);
        _relief.FollowChildrenOf(_flat);
        _relief.FollowChildrenOf(_trapLayer);
        _objects.AddChild(Afloat = new Afloat(Eyes));
        AddChild(Effects = new Effects(marks) { Eyes = Eyes });
        _unseen = null;
        if (Eyes.IsOn) AddChild(_unseen = new Unseen(Eyes, _relief));
        _fish = Ornaments.Lay("fisken", _objects, () => new Fish(this));
        _moths = Ornaments.Lay("nattfjarilarna", this, () => new Moths(this));
        _rain = Ornaments.Lay("regnet", this, () => new Rain());
        _rainbow = Ornaments.Lay("regnbagen", this, () => new Rainbow());
        _outside.Clear();
        _undergrowth = new Undergrowth(map, StandingAt);
        marks.AddSibling(_undergrowth.Laid);
        Life = new FarmLife(this, _objects, _flat);
        Mascots = new Mascots(match, _objects, Eyes, id => HouseOf(id)?.Stand);

        _match.Ticked += OnTicked;
        SyncMap(everything: true);
        _props.Survey();
        SyncAll(snap: true);
        Gear = new HeroGear(this, _objects);
        Gear.Sync();
        _payday = null;
        if (_landmarks.Count > 0) _payday = Ornaments.Lay("bussen", this, () => new Payday(this));
        // Djuren frågar det målade fältet var vattnet går, så marken måste vara läst.
        Wild = new Vilt.Wildlife(match, this, _field, _objects);
        _surface = null;
        Settings.Changed -= FitSurface;
        Settings.Changed += FitSurface;
        FitSurface();
    }

    private void FitSurface() => _surface = WorldSurface.Fit(_surface, this, _light, _paper, _rain, _rainbow);

    private CanvasLayer? _paper;

    /// <summary>Pappret som ligger över kartan. Ytan lägger på det själv när kartan ritas i färre punkter.</summary>
    public CanvasLayer? Paper
    {
        set
        {
            _paper = value;
            FitSurface();
        }
    }

    public override void _ExitTree()
    {
        Settings.Changed -= FitSurface;
        if (_match is not null) _match.Ticked -= OnTicked;
        Klippdocka.Tiny = false;
        if (Audio.GameAudio.World == this) Audio.GameAudio.World = null;
    }

    private void OnTicked()
    {
        _props.Finish();
        // Hann inte platsen med i en egen bildruta efter förra ticket får den göra det nu.
        if (_placeWaits) SyncPlace(snap: false);
        Eyes.Tick();
        _unseen?.Tick();
        Afloat.Tick();
        SyncAll(snap: false);
        Mascots.Tick();
        Gear.Sync();
        Ornaments.Let("bussen", _payday, 0, static (it, _) => it!.Tick());
        Wild.Tick();
        Traces.Tick();
        _placeWaits = true;
        _tickedNow = true;
    }

    /// <summary>
    /// Folket måste flytta sig i samma bildruta som ticket. Marken och husen kan vänta till nästa, så att ett
    /// tungt tick inte får allt på en gång: marken letas igenom, husen ses över, och sedan byggs en bit mark
    /// per bildruta (GroundView).
    /// </summary>
    private bool _placeWaits, _tickedNow;

    /// <summary>Ställer dit det som syns, när kameran är på plats men ingenting har ritats än. Annars är den första bilden halvfärdig.</summary>
    public void ShowFirst() => _Process(0);

    public override void _Process(double delta)
    {
        if (_match is null) return;
        _props.Finish();
        if (_placeWaits && !_tickedNow)
        {
            _placeWaits = false;
            SyncPlace(snap: false);
        }
        bool ticked = _ground.Busy = _tickedNow;
        _tickedNow = false;
        Daylight.Follow(_match, delta);
        if (_tone.Color != Daylight.Things) _tone.Color = Daylight.Things;
        float alpha = Mathf.Clamp(_match.Alpha, 0, 1);
        float seconds = Mathf.Min((float)delta, 0.25f) * _match.Speed;
        float zoom = GetCanvasTransform().X.Length();
        Klippdocka.WorldZoom = zoom * GetViewport().GetFinalTransform().X.X * WorldSurface.Share;
        Klippdocka.Tiny = Overview.Thinning(zoom) > 0;
        bool dabs = Underfoot.ShowsDabs(zoom);
        // Det som syns, räknat på marken: den som står på en kulle nedanför bildens kant lyfts in i bilden.
        var view = Lay.Reach(GetCanvasTransform().AffineInverse() * GetViewportRect());
        // Lite utanför kanten, så att den som är på väg in redan är ritad.
        var near = view.Grow(Tile);
        _standing.Show(view, Overview.Thinning(zoom));
        _standing.Fill(FillTime);
        _ground.Show(view);
        if (!ticked) _ground.Fill();
        _view = near;
        Life.Advance(seconds, view, zoom);
        var sky = (seconds, GetViewportRect().Size, view.GetCenter(), zoom);
        Ornaments.Let("regnet", _rain, sky, static (it, s) => it!.Advance(s.seconds, s.Item2, s.Item3, s.zoom));
        Ornaments.Let("regnbagen", _rainbow, sky, static (it, s) => it!.Show(s.Item2, s.Item3, s.zoom));
        _undergrowth.Advance(seconds);
        _clouds.Clear();
        _underfoot.Feet.Clear();
        _underfoot.Mates.Clear();
        foreach (var p in _people.Values)
        {
            p.Interpolate(alpha, seconds, zoom, near);
            if (!p.Visible || p.LeftOut) continue;
            if (p.Gloom > 0) _clouds.Add((Lay.Point(p.Position, p.Tall + 7), 0.32f + 0.5f * p.Gloom));
            bool selected = p.Person == SelectedPerson || p.Person.Group >= 0 && SelectedGroups.Contains(p.Person.Group);
            if (selected || (dabs && p.Person.Unit >= 0))
                _underfoot.Feet.Add((Lay.Point(p.Position), p.FootWidth, PersonView.PlayerColors[p.Person.Owner % PersonView.PlayerColors.Length], selected));
            if (MatesPick.Count > 0 && !selected && p.Person.Group >= 0 && MatesPick.Contains(p.Person.Group)) _underfoot.Mates.Add((Lay.Point(p.Position), p.FootWidth));
        }
        foreach (var m in Mascots.All)
            if (m.ShowRing(ScoutSelected && m.Player == _match.LocalPlayer, zoom)) _underfoot.Feet.Add((Lay.Point(m.Position), 30, PersonView.PlayerColors[m.Player % PersonView.PlayerColors.Length], true));
        _underfoot.Show(zoom);
        _slopes.Show(zoom, near);
        foreach (var place in _landmarks) place.Advance(seconds, zoom, near);
        Ornaments.Let("bussen", _payday, (alpha, seconds, near), static (it, s) => it!.Show(s.alpha, s.seconds, s.near));
        Gear.Advance(seconds, zoom);
        Mascots.Show(alpha, seconds, near);
        Wild.Show(alpha, seconds, near, zoom);
        for (int i = _runaways.Count - 1; i >= 0; i--)
        {
            if (_runaways[i].Advance(seconds)) continue;
            _runaways[i].QueueFree();
            _runaways.RemoveAt(i);
        }
        bool placed = false, seen = false;
        foreach (var b in _buildings)
        {
            // De som syns ställs dit på en gång när matchen öppnas, och sedan ett i varje bildruta när bilderna är lästa.
            if (b.Waits && (b.IsNear(near) || !placed && b.HasArt))
            {
                placed = true;
                seen |= b.IsNear(near);
                b.Sync();
            }
            b.Animate(seconds, view, zoom);
        }
        FillsInFarAway = placed && !seen;
        Ornaments.Let("fisken", _fish, (seconds, view, zoom), static (it, s) => it!.Advance(s.seconds, s.view, s.zoom));
        Ornaments.Let("nattfjarilarna", _moths, (seconds, view, zoom), static (it, s) => it!.Advance(s.seconds, s.view, s.zoom));
        foreach (var w in _walls) w.Advance(seconds);
        AdvanceTrees(seconds);
        _unseen?.Advance((float)delta);
        Effects.SetClouds(_clouds);
        Effects.Advance(seconds);
        Afloat.Advance(seconds);
        Effects.Marks.Advance(seconds);
    }

    /// <summary>Matchen öppnas, och i den här bildrutan ställdes det bara dit ett hus som inte syns. Då har skuggorna inte bråttom (Shadows).</summary>
    public bool FillsInFarAway { get; private set; }

    /// <summary>Markerar den valda byggnaden, eller ingen med -1.</summary>
    public void SetSelected(int buildingId)
    {
        foreach (var b in _buildings) b.Selected = b.Building.Id == buildingId;
        _undergrowth.Chosen = buildingId < 0 ? null : _match.State.Buildings[buildingId];
        foreach (var w in _walls) w.Selected = w.Building.Id == buildingId;
    }

    /// <summary>Världskoordinat för mitten av en ruta.</summary>
    public static Vector2 TileCenter(TilePoint p) => new((p.X + 0.5f) * Tile, (p.Y + 0.5f) * Tile);

    public static TilePoint TileAt(Vector2 world) => new(Mathf.FloorToInt(world.X / Tile), Mathf.FloorToInt(world.Y / Tile));

    /// <summary>
    /// Vem som är på vilken ruta det här ticket: den första i varje ruta, och för var och en nästa i samma ruta, som platser i State.People
    /// (minus ett är ingen). Den som går vill veta vilka som går bredvid, och att fråga alla på kartan om det kostade kvadraten på hur många de är.
    /// </summary>
    private int[] _firstOn = System.Array.Empty<int>(), _nextOn = System.Array.Empty<int>();

    private void FindWhoIsWhere(GameState state)
    {
        int tiles = state.Map.Width * state.Map.Height, people = state.People.Count;
        if (_firstOn.Length != tiles) _firstOn = new int[tiles];
        if (_nextOn.Length < people) _nextOn = new int[people * 2];
        System.Array.Fill(_firstOn, -1);
        // Bakifrån, så att de kommer i samma ordning som i listan
        for (int i = people - 1; i >= 0; i--)
        {
            int tile = state.People[i].Tile.Y * state.Map.Width + state.People[i].Tile.X;
            (_nextOn[i], _firstOn[tile]) = (_firstOn[tile], i);
        }
    }

    /// <summary>Alla som är på rutan, i samma ordning som i State.People, som de stod när ticket hade gått.</summary>
    public OnTile PeopleOn(TilePoint tile) => new(_match.State.People, _nextOn, _firstOn[tile.Y * _match.State.Map.Width + tile.X]);

    /// <summary>För foreach. Den ligger på stacken: var och en på gården frågar i varje tick, och ett objekt var blir skräp att städa.</summary>
    public struct OnTile
    {
        private readonly IReadOnlyList<Person> _people;
        private readonly int[] _next;
        private int _at, _coming;

        public OnTile(IReadOnlyList<Person> people, int[] next, int first) => (_people, _next, _at, _coming) = (people, next, -1, first);

        public readonly OnTile GetEnumerator() => this;
        public readonly Person Current => _people[_at];

        public bool MoveNext()
        {
            if (_coming < 0) return false;
            (_at, _coming) = (_coming, _next[_coming]);
            return true;
        }
    }

    private void SyncAll(bool snap)
    {
        var state = _match.State;
        FindWhoIsWhere(state);
        if (snap) SyncMap(everything: true);
        Order.Update(state, PersonById, ViewOf, _runaways.Where(r => r.Waits).Select(r => r.Position));

        Crowd.NextTick(state.TickCount);
        Flourishes.NextTick(state);
        Notices.NextTick();
        Places.NextTick(state, Mascots?.All.Where(m => m.Visible).Select(m => m.Position) ?? Enumerable.Empty<Vector2>());
        foreach (var person in state.People)
        {
            if (!_people.TryGetValue(person.Id, out var view))
            {
                view = new PersonView(person, this, _match.Data);
                _people[person.Id] = view;
                _objects.AddChild(view);
                view.Sync(snap: true);
                if (view.Visible) _outside.Add(person.Id);
                continue;
            }
            view.Sync(snap);
            // Dörren: någon gick in, kom ut eller lämnade något på tröskeln
            bool outside = !person.Inside, was = _outside.Contains(person.Id);
            if (outside != was)
            {
                if (outside) _outside.Add(person.Id);
                else _outside.Remove(person.Id);
            }
            if (!snap && person.Unit < 0 && (outside != was || view.DroppedOff)) Life.AtDoor(view, was && !outside, outside && !was);
        }
        Life.Tick();
        _undergrowth.Tick(_people.Values, _buildings, _view);
        // Efter att alla har flyttat sig men innan de som är borta plockas bort: den slagne ska gå att träffa.
        if (!snap) ShowEvents(state);
        SyncTraps();
        SyncDropped();

        // Soldater som gett upp och djur som sprungit hem finns inte längre i tillståndet.
        if (_people.Count > state.People.Count)
        {
            var alive = new HashSet<int>();
            foreach (var p in state.People) alive.Add(p.Id);
            foreach (var id in _people.Keys.Where(id => !alive.Contains(id)).ToList())
            {
                _people[id].QueueFree();
                _people.Remove(id);
            }
        }

        if (snap) SyncPlace(snap);
    }

    /// <summary>Marken, husen och murarna.</summary>
    private void SyncPlace(bool snap)
    {
        var state = _match.State;
        if (!snap) SyncMap(everything: false);
        // Husen som ingen av de egna har sett får vänta tills någon gör det
        for (int i = _unknown.Count - 1; i >= 0; i--)
            if (Eyes.Of(_unknown[i]).IsKnown)
            {
                PutUp(_unknown[i]);
                _unknown.RemoveAt(i);
            }
        while (_seenBuildings < state.Buildings.Count)
        {
            var building = state.Buildings[_seenBuildings++];
            if (Eyes.IsOn && !Eyes.Of(building).IsKnown) _unknown.Add(building);
            else PutUp(building);
        }
        StandUpAgain();
        foreach (var b in _buildings)
            if (!b.Waits) b.Sync();
        foreach (var w in _walls) w.Sync();
        ClearDemolished(snap);
    }

    /// <summary>Husen som finns men inte är kända för den som tittar (Eyesight).</summary>
    private readonly List<Building> _unknown = new();

    /// <summary>Ställer upp ett hus eller en mur i bild.</summary>
    private void PutUp(Building building)
    {
        // Det som hann rivas innan någon såg det, eller som är sett och borta, har inget att visa
        if (Eyes.IsOn && Eyes.Of(building).Gone) return;
        if (building.Def.IsWall)
        {
            var wall = new WallView(building, _match.State, this);
            _walls.Add(wall);
            _objects.AddChild(wall);
            return;
        }
        var view = new BuildingView(building, _match.State, _match.Data, _flat, this);
        _buildings.Add(view);
        _objects.AddChild(view);
    }

    /// <summary>
    /// Det rivna är borta. Dammet ligger kvar en stund. Det som är rivet utan att någon har sett det står kvar i bild, och försvinner
    /// utan damm när någon kommer dit.
    /// </summary>
    private void ClearDemolished(bool snap)
    {
        void Dust(Building b, bool splinters = true)
        {
            for (int x = 0; x < b.Def.Width; x++) Effects.Thud(TileCenter(new TilePoint(b.Origin.X + x, b.Origin.Y + b.Def.Height - 1)), 1.3f, splinters && x == 0);
        }
        for (int i = _buildings.Count - 1; i >= 0; i--)
        {
            if (!_buildings[i].Building.Demolished || !Eyes.Sees(_buildings[i].Building)) continue;
            var gone = _buildings[i];
            _buildings.RemoveAt(i);
            if (snap || gone.WasOutOfSight) gone.Remove();
            else
            {
                // En tomt där ingen har börjat bygga städas bara undan
                if (gone.IsBegun) Dust(gone.Building, gone.Stands);
                Life.Gone(gone);
            }
        }
        for (int i = _walls.Count - 1; i >= 0; i--)
        {
            if (!_walls[i].Building.Demolished || !Eyes.Sees(_walls[i].Building)) continue;
            bool saw = !snap && !Eyes.IsNews(_walls[i].Building.Origin);
            if (saw && _walls[i].Laid is > 0 and var laid)
            {
                Dust(_walls[i].Building);
                _walls[i].Tumble(this, Mathf.CeilToInt(9 * laid));
            }
            _walls[i].QueueFree();
            _walls.RemoveAt(i);
        }
    }

    // ---- Händelserna ----

    /// <summary>
    /// Det som hände i ticket, ur simuleringens egen lista. Den som står inomhus eller inte har någon bild
    /// hoppas över.
    /// </summary>
    private void ShowEvents(GameState state)
    {
        for (int i = 0; i < state.Events.Count; i++)
        {
            var e = state.Events[i];
            switch (e.Kind)
            {
                case GameEventKind.Strike:
                    ViewOf(e.Person)?.Strike(e, Hit(e));
                    break;
                case GameEventKind.Shot:
                    // Ett vedlass kan träffa flera: de står efter varandra i listan med samma skytt.
                    var hit = Hit(e);
                    while (i + 1 < state.Events.Count && state.Events[i + 1] is { Kind: GameEventKind.Shot } next && next.Person == e.Person) hit.AddRange(Hit(state.Events[++i]));
                    ViewOf(e.Person)?.Strike(e, hit);
                    break;
                case GameEventKind.HouseStrike when ViewOf(e.Target) is { } target:
                    HouseOf(e.Building)?.Strike(target);
                    break;
                case GameEventKind.Trap when ViewOf(e.Target) is { } caught:
                    caught.Caught();
                    _caughtAt[e.At] = caught;
                    break;
                // Djuren tas bort när de ger upp. Här får man se dem springa hem.
                case GameEventKind.GaveUp when e.Unit >= 0 && _match.Data.Units[e.Unit] is { Recruits: 0, Household: false } && ViewOf(e.Person) is { Visible: true } animal:
                    RunHome(animal.Figure, animal.Position, e.Player, 190);
                    break;
                case GameEventKind.Shock when ViewOf(e.Target) is { } shocked && ViewOf(e.Person) is { } runner:
                    shocked.Shocked(runner);
                    break;
                case GameEventKind.Crash:
                    ViewOf(e.Person)?.Crashed();
                    break;
                case GameEventKind.PlaceTaken:
                    ViewOf(e.Person)?.Hoisted();
                    Audio.GameAudio.Hear("vimpel", TileCenter(e.At), own: e.Player == _match.LocalPlayer);
                    break;
                case GameEventKind.AbilityUsed:
                    ViewOf(e.Person)?.Use(_match.Data.Heroes.Abilities[e.Trick]);
                    break;
                case GameEventKind.PocketUsed:
                    ViewOf(e.Person)?.Use(_match.Data.Heroes.Pocket[e.Trick]);
                    break;
                case GameEventKind.SlingThrew:
                    Gear.Threw(e);
                    break;
                case GameEventKind.SlingDown:
                    Gear.Down(e);
                    break;
                case GameEventKind.PlacePaid:
                    _payday?.Paid(e);
                    break;
                case GameEventKind.NoCoffee:
                    ViewOf(e.Person)?.WentWithout();
                    break;
                case GameEventKind.Served when ViewOf(e.Target) is { } guest:
                    guest.GotServed(e.Good);
                    ViewOf(e.Person)?.Serve(guest);
                    break;
                case GameEventKind.Frightened:
                    ViewOf(e.Person)?.Startle();
                    if (e.Good >= 0) Effects.Puff(TileCenter(e.At), 4, 0.6f, exhaust: false);
                    break;
                case GameEventKind.Barked or GameEventKind.Bit or GameEventKind.ChasedOff:
                    Mascots.Show(e, this);
                    if (e.Kind == GameEventKind.Bit) ViewOf(e.Target)?.Struck(null);
                    break;
            }
        }
    }

    private List<PersonView> Hit(GameEvent e) => ViewOf(e.Target) is { } v ? new List<PersonView> { v } : new List<PersonView>();

    public Person? PersonById(int id) => _people.TryGetValue(id, out var view) ? view.Person : null;
    public PersonView? ViewOf(int id) => _people.GetValueOrDefault(id);
    public WallView? WallOf(int building) => _walls.Find(w => w.Building.Id == building);
    public BuildingView? HouseOf(int building) => _buildings.Find(b => b.Building.Id == building);

    // ---- Efterspelet i striden ----

    /// <summary>Djuret springer mot sitt hus, eller mot stugan, och försvinner på vägen.</summary>
    public void RunHome(string figure, Vector2 from, byte owner, float speed)
    {
        string? house = figure.StartsWith("hon") ? "honshuset" : figure.StartsWith("gas") ? "gashagen" : "grisstian";
        Building? home = null;
        foreach (var b in _match.State.Buildings)
        {
            if (b.Owner != owner || b.Stage != BuildingStage.Done || b.IsTaken) continue;
            if (b.Def.Id == house) home = b;
            else if (b.Def.StartPeople.Length > 0) home ??= b;
        }
        AddRunaway(new Runaway(figure, from, home is null ? null : TileCenter(home.Entrance), speed, 7, PersonView.PlayerColors[owner % PersonView.PlayerColors.Length]));
    }

    /// <summary>Maskinen som föraren har gått ifrån.</summary>
    public void LeaveStanding(string figure, Vector2 at, Klippdocka stood)
    {
        AddRunaway(new Runaway(figure, at, null, 0, 14) { Stands = stood });
        Effects.Puff(at, 40, 0.8f, exhaust: true);
    }

    /// <summary>Cykeln som ställs på stödet medan cyklisten slåss.</summary>
    public Runaway Park(string figure, Vector2 at, Klippdocka stood)
    {
        var bike = new Runaway(figure, at, null, 0, 14) { Stands = stood, Waits = true };
        AddRunaway(bike);
        return bike;
    }

    public void PickUp(Runaway bike)
    {
        _runaways.Remove(bike);
        bike.QueueFree();
    }

    private void AddRunaway(Runaway r)
    {
        _runaways.Add(r);
        _objects.AddChild(r);
    }

    /// <summary>Ett skott har kommit fram, till någon (ett vedlass till flera) eller i gräset.</summary>
    public void MissileLanded(Missile kind, Vector2 at, IReadOnlyList<PersonView> victims)
    {
        PersonView? victim = null;
        foreach (var v in victims)
        {
            if (!IsInstanceValid(v)) continue;
            victim ??= v;
            v.Struck(null);
        }
        switch (kind)
        {
            case Missile.Egg:
                Audio.GameAudio.Hear("agg", at, Audio.SoundKind.Combat);
                Effects.Marks.Add(EffectArt.Pick("skvatt", at.X % 2 < 1 ? 0 : 0.6f), at + new Vector2(0, victim is null ? 0 : 7), 9);
                break;
            case Missile.Wood:
                Audio.GameAudio.Hear("vedtra", at, Audio.SoundKind.Combat);
                Effects.Thud(at);
                Effects.Marks.Add(EffectArt.Pick("vedspill", at.X % 2 < 1 ? 0 : 0.6f), at + new Vector2(0, 8), 14);
                break;
            case Missile.Kart when victim is not null:
                Audio.GameAudio.Hear("traff", at, Audio.SoundKind.Combat, quieter: 5);
                break;
            case Missile.Kart:
                Effects.Puff(at, 2, 0.35f, exhaust: false);
                break;
        }
    }

    /// <summary>Den synliga person som står närmast punkten, inom räckhåll: en halv ruta om inget annat sägs.</summary>
    public Person? PersonAt(Vector2 world, float reach = Tile * 0.45f)
    {
        Person? best = null;
        float bestDistance = reach;
        foreach (var view in _people.Values)
        {
            if (!view.Visible) continue;
            float d = (view.Position - new Vector2(0, view.Tall * 0.45f)).DistanceTo(world);
            if (d < bestDistance) (bestDistance, best) = (d, view.Person);
        }
        return best;
    }

    /// <summary>Den närmaste av dem som räknas, för ett finger som inte prickar (MapTools.Fingers.cs), och hur långt bort hen är.</summary>
    public (Person Person, float Away)? PersonNear(Vector2 world, float reach, System.Func<Person, bool> counts)
    {
        (Person, float)? best = null;
        foreach (var view in _people.Values)
        {
            if (!view.Visible || !counts(view.Person)) continue;
            float d = (view.Position - new Vector2(0, view.Tall * 0.45f)).DistanceTo(world);
            if (d < reach) (reach, best) = (d, (view.Person, d));
        }
        return best;
    }

    /// <summary>Mitt på personen i kartans punkter, där PersonAt hittar hen, eller null när hen är inomhus.</summary>
    public Vector2? PersonPoint(Person p) => ViewOf(p.Id) is { Visible: true } view ? Lay.Point(view.Position - new Vector2(0, view.Tall * 0.45f)) : null;

    /// <summary>
    /// Hur mycket gruppernas tecken har tagit över på långt håll, 0 till 1 (Ui/GroupTokens.cs). Då bleknar vimplarna, för tecknet säger
    /// samma sak. Utan gränssnitt finns inga tecken, och då är det noll.
    /// </summary>
    public float TokenShare { get; set; }

    /// <summary>Den som är vald i panelen och har en kritring under sig, eller null.</summary>
    public Person? SelectedPerson { get; set; }

    /// <summary>Personen som bild i panelen: samma figur som går på kartan.</summary>
    public Ui.DollIcon Portrait(Person p, float size) => new(_people.TryGetValue(p.Id, out var view) ? view.Figure : "t_barare", size);

    /// <summary>Gruppen har blivit vald eller hört ordern: ledaren svarar på sitt sätt, och på en order doppar vimpeln.</summary>
    public void Answer(Hallonkriget.Sim.Military.Group g, Audio.VoiceMood mood)
    {
        if (g.IsEmpty || !_people.TryGetValue(g.Members[0], out var leader)) return;
        if (mood != Audio.VoiceMood.Picked) leader.Dip();
        Answer(leader.Person, mood);
    }

    /// <summary>Den man klickade på svarar.</summary>
    public void Answer(Person p, Audio.VoiceMood mood) => Audio.GameAudio.Answer(p, PositionOf(p) ?? TileCenter(p.Tile), mood);

    /// <summary>Var personens fötter ritas just nu, eller null när hen är inomhus.</summary>

    public Vector2? PositionOf(int person) => _people.TryGetValue(person, out var view) && view.Visible ? view.Position : null;

    public Vector2? PositionOf(Person p) => _people.TryGetValue(p.Id, out var view) && view.Visible ? view.Position : null;

    /// <summary>
    /// Letar upp rutorna som ändrats sedan sist och ritar om dem. Kartans Version räcker inte som
    /// signal: den ökar inte när ett träd fälls eller en sten tas ur en ruta. Har den inte ökat är det bara
    /// det som växer som kan ha ändrats, och då räcker det att gå igenom en fjärdedel av raderna i taget.
    /// </summary>
    private void SyncMap(bool everything)
    {
        var map = Eyes.Map;
        _changed.Clear();
        everything |= map.Version != _scanned;
        _scanned = map.Version;
        _turn = (_turn + 1) % ScanTurns;
        for (int y = everything ? 0 : _turn; y < map.Height; y += everything ? 1 : ScanTurns)
        for (int x = 0; x < map.Width; x++) Look(new TilePoint(x, y));
        foreach (var p in _lookAt) Look(p);
        _lookAt.Clear();
        // Rutorna som väntar på grus, och de som nyss gjorde det. Beställningen ändrar inte kartans Version.
        (_gravelled, _gravelling) = (_gravelling, _gravelled);
        _gravelling.Clear();
        foreach (var s in _match.State.GravelSites)
            if (Eyes.Sees(s.Tile) || !_match.State.AreEnemies(s.Owner, _match.LocalPlayer)) _gravelling[s.Tile] = Life.IsSpreading(s.Tile) ? 3 : s.Stone > 0 ? 2 : 1;
        foreach (var p in _gravelled.Keys) Look(p);
        foreach (var p in _gravelling.Keys) Look(p);

        void Look(TilePoint p)
        {
            // Plus ett, så att en ruta som aldrig ritats alltid räknas som ändrad.
            ulong look = 1 + (ulong)map.TerrainAt(p) + ((ulong)map.PathAt(p) << 8) + ((ulong)_gravelling.GetValueOrDefault(p) << 12) + ((ulong)map.OwnerAt(p) << 16)
                + ((ulong)map.TakenAt(p) << 24) + ((ulong)map.OccupantAt(p) << 32) + ((ulong)map.GrowthLook(p) << 48);
            int i = map.Index(p);
            if (_drawn[i] == look) return;
            if (_drawn[i] != 0 && !Eyes.IsNews(p)) FellTrees(p, _drawn[i] - 1);
            _drawn[i] = look;
            _changed.Add(p);
        }
        if (_changed.Count == 0) return;

        _field.Read(map, HasHouse, IsUnderDoor);
        _ground.Rebuild(_changed);
        _slopes.Rebuild(_changed);
        // Det som står på en ruta beror också på grannarna: vassen på vattnet, bråten på husen.
        _stale.Clear();
        foreach (var p in _changed)
        for (int dy = -1; dy <= 1; dy++)
        for (int dx = -1; dx <= 1; dx++)
        {
            var q = new TilePoint(p.X + dx, p.Y + dy);
            if (!map.Inside(q) || _isStale[map.Index(q)]) continue;
            _isStale[map.Index(q)] = true;
            _stale.Add(map.Index(q));
        }
        _stale.Sort();
        // När matchen öppnas är det hela kartan. Då ställs bara det som syns dit nu, och resten efterhand.
        bool all = _stale.Count > map.TileCount / 2;
        foreach (int i in _stale)
        {
            _isStale[i] = false;
            if (all) _standing.SetLater(map.PointOf(i));
            else _standing.Set(map.PointOf(i));
        }
    }

    /// <summary>Rutorna vars stående saker ska ställas om, i ordning, och vilka som redan är med.</summary>
    private readonly List<int> _stale = new();
    private bool[] _isStale = System.Array.Empty<bool>();

    /// <summary>Så många millisekunder av en bildruta får gå till det som står utanför bilden, tills allt är på plats.</summary>
    private const float FillTime = 1.5f;

    /// <summary>Stigrutorna som väntar på grus: 1 beställd, 2 stenen ligger där, 3 den krattas ut (WayWork).</summary>
    private Dictionary<TilePoint, int> _gravelling = new(), _gravelled = new();

    // ---- Träd som skakar och faller, och säd som skördas ----

    private readonly List<(Sprite2D Sprite, float Size, float Age)> _trembling = new();
    private readonly List<FallingTree> _falling = new();

    /// <summary>Träden som faller eller ligger kvar just nu, för skuggorna.</summary>
    internal IReadOnlyList<FallingTree> Falling => _falling;

    /// <summary>Åt vilket håll det höggs på rutan senast; dit faller trädet.</summary>
    private readonly Dictionary<TilePoint, int> _chopped = new();

    /// <summary>Rader som är tagna på en ruta som skördas just nu: raden som är på gång och hur långt den är tagen.</summary>
    private readonly Dictionary<TilePoint, (int Row, float Cut)> _reaped = new(), _reaping = new();

    private Sprite2D? StandingAt(TilePoint p, int index) => _standing.At(p, index);

    /// <summary>Det som står på rutan (trädet på platsen index, eller blocket) darrar av ett slag från sidan.</summary>
    public void Tremble(TilePoint p, int index, float size, int side)
    {
        _chopped[p] = side;
        if (StandingAt(p, index) is not { } sprite) return;
        _trembling.RemoveAll(t => t.Sprite == sprite);
        _trembling.Add((sprite, size * side, 0));
    }

    private void AdvanceTrees(float seconds)
    {
        for (int i = _trembling.Count - 1; i >= 0; i--)
        {
            var (sprite, size, age) = _trembling[i];
            age += seconds;
            bool over = !IsInstanceValid(sprite) || age > 0.7f;
            if (IsInstanceValid(sprite))
            {
                sprite.Rotation = over ? 0 : Mathf.Sin(age * 24) * size * Mathf.Exp(-age * 6);
                // Den som vrids har flyttats tillbaka till den platta marken, och ska upp igen.
                Lay.Stand(sprite);
            }
            if (over) _trembling.RemoveAt(i);
            else _trembling[i] = (sprite, size, age);
        }
        for (int i = _falling.Count - 1; i >= 0; i--)
        {
            if (_falling[i].Advance(seconds)) continue;
            _falling[i].QueueFree();
            _falling.RemoveAt(i);
        }
    }

    /// <summary>Granarna som var fullvuxna på rutan och är stubbar nu faller. before är rutans signatur innan (SyncMap).</summary>
    private void FellTrees(TilePoint p, ulong before)
    {
        if ((Terrain)(before & 0xff) != Terrain.Forest) return;
        var map = Eyes.Map;
        bool forest = map.TerrainAt(p) == Terrain.Forest;
        for (int slot = 0; slot < GameMap.TreesPerTile; slot++)
        {
            if ((TreeStage)(before >> (48 + slot * 2) & 3) != TreeStage.Grown || (forest && map.TreeAt(p, slot) == TreeStage.Grown)) continue;
            if (StandingAt(p, slot) is not { } sprite) continue;
            var falling = new FallingTree(sprite, _chopped.GetValueOrDefault(p, slot % 2 == 0 ? 1 : -1), this);
            _falling.Add(falling);
            _objects.AddChild(falling);
        }
        _chopped.Remove(p);
    }

    /// <summary>Den som skördar rutan är på raden row (0–2) och har tagit den fram till cut (0–1). Raderna nedanför är redan tagna.</summary>
    public void Reap(TilePoint p, int row, float cut) => _reaping[p] = (row, cut);

    /// <summary>Tar bort det som är skördat ur bilden, och reser det igen där skörden avbröts.</summary>
    private void StandUpAgain()
    {
        foreach (var (p, now) in _reaping)
            if (!_reaped.TryGetValue(p, out var before) || before != now) Cut(p, now.Row, now.Cut);
        foreach (var p in _reaped.Keys)
            if (!_reaping.ContainsKey(p)) Cut(p, 3, 0);
        _reaped.Clear();
        foreach (var (p, now) in _reaping) _reaped[p] = now;
        _reaping.Clear();

        void Cut(TilePoint p, int row, float cut)
        {
            if (Eyes.Map.TerrainAt(p) != Terrain.Field) return;
            for (int i = 0; i < 3; i++)
            {
                if (StandingAt(p, i) is not { } sprite) return;
                sprite.Visible = i <= row;
                if (i != row && row < 3) continue;
                // Raden kortas från vänster: samma bild, men den börjar längre in i arket.
                float all = sprite.HasMeta("bredd") ? (float)sprite.GetMeta("bredd") : sprite.RegionRect.Size.X, left = all * cut, had = all - sprite.RegionRect.Size.X;
                sprite.SetMeta("bredd", all);
                sprite.RegionRect = new Rect2(sprite.RegionRect.Position + new Vector2(left - had, 0), new Vector2(all - left, sprite.RegionRect.Size.Y));
                sprite.Offset += new Vector2(left - had, 0);
            }
        }
    }

    private readonly List<TilePoint> _lookAt = new();

    /// <summary>Någon har arbetat klart på rutan: den har troligen ändrats och ska ritas om med en gång.</summary>
    public void LookAt(TilePoint tile) => _lookAt.Add(tile);

    private const int ScanTurns = 4;
    private int _scanned = -1, _turn;

    private bool HasHouse(TilePoint p) =>
        Eyes.Map.OccupantAt(p) is > 0 and var id && !_match.State.Buildings[id - 1].Def.IsWall;

    /// <summary>Är rutan den nedre husrutan ovanför en stig till dörren? Då går stigen ända fram till väggen.</summary>
    private bool IsUnderDoor(TilePoint p)
    {
        var map = Eyes.Map;
        if (!HasHouse(p)) return false;
        var below = new TilePoint(p.X, p.Y + 1);
        return map.Inside(below) && map.IsTrodden(below)
            && _match.State.Buildings[map.OccupantAt(p) - 1].Entrance == below;
    }

    /// <summary>
    /// Spelarens egna råttfällor. En planerad fälla ritas blek tills den är gillrad. Fiendens syns inte
    /// förrän någon har klivit i dem. En gillrad fälla som är borta ur tillståndet har slagit igen.
    /// </summary>
    private void SyncTraps()
    {
        var gone = new HashSet<TilePoint>(_traps.Keys);
        foreach (var trap in _match.State.Traps)
        {
            gone.Remove(trap.Tile);
            if (_traps.TryGetValue(trap.Tile, out var seen))
            {
                if (seen.Armed == trap.Armed) continue;
                seen.Sprite?.QueueFree();
            }
            Sprite2D? sprite = null;
            if (trap.Owner == _match.LocalPlayer)
            {
                sprite = TerrainArt.Stand(TerrainArt.Get(trap.Armed ? "rattfalla_gillrad" : "rattfalla_planerad"), TileCenter(trap.Tile));
                if (!trap.Armed) sprite.Modulate = new Color(1, 1, 1, 0.55f);
                _trapLayer.AddChild(sprite);
            }
            _traps[trap.Tile] = (trap.Armed, trap.Owner, sprite);
        }
        foreach (var tile in gone)
        {
            var (armed, _, sprite) = _traps[tile];
            _traps.Remove(tile);
            if (armed && _caughtAt.Remove(tile, out var caught)) _springing.Add((tile, sprite, caught, _match.State.TickCount + 14));
            else sprite?.QueueFree();
        }

        // Simuleringen räknar steget in på rutan; fällan syns slå igen först när foten är framme.
        for (int i = _springing.Count - 1; i >= 0; i--)
        {
            var (tile, sprite, caught, until) = _springing[i];
            var at = TileCenter(tile);
            bool there = caught is null || !IsInstanceValid(caught) || caught.Reached(at);
            if (!there && _match.State.TickCount < until) continue;
            _springing.RemoveAt(i);
            sprite?.QueueFree();
            Effects.Marks.Add(EffectArt.Get("falla"), at, 16);
            Audio.GameAudio.Hear("fallan", at);
            Effects.Smack(at, 12);
            Effects.Puff(at, 2, 0.6f, exhaust: false);
            if (caught is not null && IsInstanceValid(caught)) caught.Hop();
        }
    }

    private readonly List<(TilePoint Tile, Sprite2D? Sprite, PersonView? Caught, int Until)> _springing = new();

    /// <summary>Den som klev i fällan på rutan i det här ticket.</summary>
    private readonly Dictionary<TilePoint, PersonView> _caughtAt = new();
}
