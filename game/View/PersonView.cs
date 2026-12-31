using System;
using System.Collections.Generic;
using Godot;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.View;

/// <summary>
/// En person, ett djur eller en maskin i spelet: väljer figur efter läger, yrke och enhet, och rörelse
/// efter vad simuleringen säger att hen gör. Positionen räknas fram vid varje tick och ritas mittemellan
/// två tick, så att rörelsen blir mjuk fast simuleringen går i tio steg per sekund.
/// </summary>
public partial class PersonView : Node2D
{
    /// <summary>Spelarnas färger på gruppledarens vimpel.</summary>
    public static readonly Color[] PlayerColors = { new("c8452f"), new("4f77a5"), new("d9a93a"), new("6c7d3a") };

    /// <summary>
    /// Klippdockorna är ritade större än husen. Med den här skalan är en dräng så hög som en dörr (52–60
    /// världspixlar) och en pyssling ungefär hälften, vanten oräknad. Djur och maskiner följer med.
    /// </summary>
    public const float FigureScale = 0.42f;

    /// <summary>Fåglarna är lite större än så, som de målade hönsen vid hönshuset, för att synas alls.</summary>
    public static float ScaleOf(string figure) =>
        figure.StartsWith("hon") ? 0.56f : figure.StartsWith("gas") ? 0.50f : FigureScale;

    /// <summary>Bärarna har fyra utseenden per läger.</summary>
    private const int CarrierLooks = 4;

    /// <summary>Under så här många procent av sitt humör får en soldat ett litet moln över sig. Det växer, och hen slokar mer och mer.</summary>
    private const int GloomBelow = 65;

    public Person Person { get; }
    private readonly GameData _data;
    private readonly WorldView _world;
    private readonly Klippdocka _doll;
    private float _size = 1;
    private Vector2 _dollAt;
    private readonly Vector2 _spread;
    private GroupFlag? _flag;
    private Vector2 _offset, _lastSim;
    private Vector2 _from, _to, _drawn, _jolt;
    private float _pace, _lift;
    private int _carrying = -2, _carryingCount;
    private int _unit = -1, _hopUntil, _strikes, _hits, _loadedAt;
    private bool _shuffling, _noCoffee, _caught, _sits, _swung, _settled;
    private int _stoodSince;

    /// <summary>Står och tittar på något som inte händer varje dag (Secrets.Sight).</summary>
    private bool _gapes;
    private TilePoint _stoodAt;
    private int _quitUntil;
    private Action? _onHit;
    private FieldWork? _work;
    private readonly Fidgets _fidgets;
    private string _figureKey = "";

    /// <summary>Det som har hjul rullar på ett eget sätt och lämnar spår. Null för alla andra.</summary>
    private Wagon? _wagon;
    private Traces.Rut? _rut;

    public PersonView(Person person, WorldView world, GameData data)
    {
        Person = person;
        _world = world;
        _data = data;
        Name = $"person_{person.Id}";
        // Två på samma ruta ska inte stå i varandra. Samma person hamnar alltid på samma ställe.
        _spread = new Vector2(person.Id % 5 - 2, (person.Id / 5 + person.Id * 2) % 5 - 2);
        _spread *= new Vector2(8, 6);
        _offset = _spread;
        _doll = new Klippdocka("t_barare");
        _doll.SetPhase(person.Id * 0.377f);
        // Ingen går precis som någon annan.
        var manner = new TileRandom(person.Id, 5, 72);
        _doll.SetManner(manner.Range(0.93f, 1.07f), manner.Range(-2.5f, 4), manner.Range(0.8f, 1.2f));
        _fidgets = new Fidgets(person.Id);
        _doll.Hit += TakeEffect;
        _doll.Dropped += DropTool;
        _doll.Took += TakeTool;
        _doll.Cue += Cued;
        _doll.Beat += () => { if (Visible) Audio.GameAudio.Beat(Person.Id, _doll.Motion, Position, _doll.Tempo); };
        _doll.Worked += () => { if (_doll.OnScreen && Visible) _work?.Hit(); };
        AddChild(_doll);
    }

    private GameState State => _world.Match.State;

    /// <summary>För liten för att ritas: kameran står längst ut (Overview.Draws).</summary>
    public bool LeftOut { get; private set; }

    private bool _visible = true, _near = true, _moved;
    private Vector2 _position;

    /// <summary>
    /// Är hen ute på kartan? Motorns egen Visible är falsk också för den som är långt utanför bilden: då slipper den sortera och
    /// gå igenom hen. Det och Position frågas flera gånger per person i varje bildruta, och ett anrop till motorn är dyrt mot ett fält.
    /// </summary>
    public new bool Visible
    {
        get => _visible;
        private set
        {
            if (_visible == value) return;
            _visible = value;
            base.Visible = value && _near;
        }
    }

    /// <summary>Var fötterna ritas. Motorn får veta det när hen syns.</summary>
    public new Vector2 Position
    {
        get => _position;
        private set
        {
            if (_position == value) return;
            _position = value;
            if (_near) base.Position = value;
            else _moved = true;
        }
    }

    /// <summary>Så långt utanför bilden att motorn inte vet var hen är.</summary>
    public bool IsFar => !_near;

    /// <summary>Kan någon del av hen synas i bild?</summary>
    private bool Near
    {
        set
        {
            if (_near == value) return;
            _near = value;
            if (value && _moved) base.Position = _position;
            _moved = false;
            base.Visible = _visible && value;
        }
    }

    /// <summary>Så långt utanför bilden kan fötterna vara när flaggan, som växer på håll, eller maskinen ändå når in.</summary>
    private const float Reach = 260;

    /// <summary>Hur surt molnet över huvudet är: 0 är inget moln alls, 1 är den som just har gett upp.</summary>
    public float Gloom { get; private set; }

    /// <summary>Är i färd med att slänga räfsan och ge upp. I simuleringen är hen redan på väg hem.</summary>
    private bool Quitting => _quitUntil > State.TickCount;

    /// <summary>Den ritade figurens höjd i världen.</summary>
    public float Tall => _doll.Figure.Height * _size * (_sits ? 0.82f : 1);

    public float FootWidth => _doll.Breadth * _size * 0.62f + 6;
    public string Figure => _doll.Figure.Name;
    public string Motion => _doll.Motion;
    public float Heading => _doll.Mirrored ? -1 : 1;

    /// <summary>En punkt framför figuren, så många pixlar bort. Framför en ko som kommer rakt mot oss är nedåt i bilden, och det syns kortare.</summary>
    private Vector2 Ahead(float far) => _doll.Nose * far;

    private void UpdateFigure(GameState state)
    {
        string prefix = state.Players[Person.Owner].Faction == Faction.Storgarden ? "s_" : "t_";
        string key = $"{prefix}{(int)Person.Role}{Person.Unit}";
        if (key == _figureKey || Quitting) return;
        if (_unit >= 0 && Person.Unit < 0 && _quitUntil == 0 && Visible && _doll.OnScreen && (GivesUpOnFoot(_data.Units[_unit]) || Cycles(_data.Units[_unit])))
        {
            Quit(state);
            return;
        }
        _quitUntil = 0;
        _figureKey = key;
        if (_unit >= 0 && Person.Unit < 0) LeaveGear(_data.Units[_unit]);
        LiftWheels();
        (_wagon, _ride, _couched, _planted) = (null, Ride.Up, false, null);
        string figure = FigureFor(prefix);
        _doll.SetFigure(figure);
        _size = ScaleOf(figure);
        _doll.Transform = new Transform2D(0, Vector2.One * _size, 0, _dollAt);
        _doll.Team = PlayerColors[Person.Owner % PlayerColors.Length];
        _unit = Person.Unit;
        var (x, y) = Group.Directions[Person.Facing];
        GetWheels(StandsAt(Person) + _offset, new Vector2(x, y));
    }

    /// <summary>Röken ur avgasröret eller pannan. Ligger bakom ekipaget, så att den aldrig skymmer föraren.</summary>
    private Smoke? _exhaust;

    /// <summary>
    /// Det ryker ur röret så länge det finns något att elda med, så mycket som rörelsen säger. Röken blir kvar i luften där den släpptes, också
    /// när föraren har gett upp och gått därifrån.
    /// </summary>
    private void Fume(float seconds)
    {
        if (!_near)
        {
            _exhaust?.Forget();
            _fumed = true;
            return;
        }
        float strength = 0;
        var pipe = _unit >= 0 && Person.Fuel > 0 ? _doll.Joint("rok", out strength) : null;
        if (_exhaust is null)
        {
            if (pipe is null || Fire.On(_data.Units[_unit].Id) is not { } fire) return;
            AddChild(_exhaust = new Smoke(fire, new TileRandom(Person.Id, 1, 61).Next()));
            MoveChild(_exhaust, 0);
        }
        var mouth = pipe is { } at ? _doll.Transform * at : _mouth;
        _mouth = mouth;
        _exhaust.Carry(mouth, Lay.Point(Position) + mouth, strength, seconds);
        // Den som nyss kom in i bilden har rykt hela tiden, men den som just har fått bränsle börjar med en puff
        _exhaust.Set(pipe is not null, already: _fumed);
        _fumed = false;
        if (!_exhaust.Gone) return;
        _exhaust.QueueFree();
        _exhaust = null;
    }

    private Vector2 _mouth;
    private bool _fumed = true;

    /// <summary>Det som har hjul får sina hjul, och ett nytt spår att lämna.</summary>
    private void GetWheels(Vector2 at, Vector2 way)
    {
        if (_unit < 0 || Wagon.Of(_data.Units[_unit].Id) is not { } axles) return;
        (_wagon, _rut) = (new Wagon(axles, _size), _world.Traces.Open(axles.Narrow, axles.One));
        _wagon.Place(at, way);
    }

    /// <summary>Hjulen rullar inte mer. Spåret går ända fram till där de syntes sist.</summary>
    private void LiftWheels()
    {
        if (_wagon is not null)
        {
            var (one, other, ahead) = _wagon.BackWheels(_wagon.Now);
            if (_rut!.Down) _rut.Roll(one, other, ahead);
            _rut.Lift(done: true);
        }
        _rut = null;
    }

    public override void _ExitTree()
    {
        _rut?.Forget();
        _bike?.Leave();
    }

    /// <summary>Ett tick på hjul: ekipaget rullar vidare, och spåren läggs dit hjulen står i bild när ticket börjar.</summary>
    private void Roll(Vector2 sim, Vector2 wanted)
    {
        bool skidded = _wagon!.Skids;
        _wagon.Backs = RamsNext ? BacksOff : 0;
        // Cyklisten kliver av i stället för att trängas
        _wagon.Tick(Person, wanted, !_wagon.IsBike && _world.Order.InClash(Person.Id) is not null);
        _offset = _wagon.Now.At - sim;
        _shuffling = _wagon.Rolls;
        _doll.Face(_wagon.Was.Way);
        if (Person.Inside || _wagon.Skids && skidded || !_world.Eyes.Sees(Person.Tile))
        {
            _rut!.Lift();
            return;
        }
        var (one, other, ahead) = _wagon.BackWheels(_wagon.Was);
        _rut!.Roll(one, other, ahead);
        if (_wagon.Skids) _rut.Lift();
    }

    /// <summary>När simuleringen slog sist.</summary>
    private int _struckAt = -100;

    /// <summary>Så långt backar traktorn när den tar sats (pixlar), och så många tick före stöten sätter den fart framåt.</summary>
    private const float BacksOff = 54;
    private const int Charges = 8;

    /// <summary>
    /// Traktorn tar sats till vart tredje slag: den backar, lägger i ettan och kör på. Däremellan står den och trycker på med
    /// kofångaren medan bakhjulen slirar. Står någon bakom den trycker den bara på.
    /// </summary>
    private bool RamsNext => _unit >= 0 && _data.Units[_unit].Id == "traktorn" && Person.Foe >= 0 && _strikes % 3 == 0 && _strikes > 0
        && Person.StrikeTimer > Charges && _wagon!.Post is { } post && _world.Order.IsFree(Person.Id, post, post - _wagon.Now.Way * (BacksOff + 34));

    private static bool GivesUpOnFoot(UnitDef u) => u.Recruits == 1 && !u.Vehicle;

    /// <summary>
    /// Har fått nog: slänger det hen har i handen, stampar till och slår ut med armarna, och går sedan. Hen står kvar i bild så länge och
    /// kommer ikapp sedan, som den som äter.
    /// </summary>
    private void Quit(GameState state)
    {
        var bike = Cycles(_data.Units[_unit]) ? LeaveBike(state) : null;
        _quitUntil = state.TickCount + (bike ?? 17);
        _swung = false;
        _onHit = null;
        Late = true;
        _doll.StopGesture();
        _doll.Slump = 0;
        if (bike is null) _doll.PlayOnce("slanga");
    }

    /// <summary>Räfsan ligger där den slängdes.</summary>
    private void DropTool()
    {
        if (_ride == Ride.On && _mounts) PutToolBack();
        if (!Quitting || _unit < 0) return;
        LeaveGear(_data.Units[_unit], Position + new Vector2(Heading * 24, 5));
        _unit = -1;
    }

    /// <summary>
    /// Vänder sig. Det på hjul vänder sig genom att rulla, och på fläcken bara när det måste. Den som tar emot måste: regeln gäller bara
    /// framifrån, så nosen ska peka dit gruppen är vänd.
    /// </summary>
    private void Face(Vector2 way)
    {
        if (_wagon is null) _doll.Face(way);
        else _wagon.Look(way, now: !_wagon.IsBike && (Person.Foe >= 0 || Person.FoeBuilding >= 0 || _stance == FullSteam));
    }

    /// <summary>Mot den hen ska slå eller skjuta på.</summary>
    private void FaceTarget(Vector2 way)
    {
        if (_wagon is null) _doll.FaceTarget(way);
        else _wagon.Look(way, now: !_wagon.IsBike);
    }

    private string FigureFor(string prefix)
    {
        int look = Person.Id % CarrierLooks;
        string carrier = look == 0 ? $"{prefix}barare" : $"{prefix}barare_{look + 1}";
        if (Person.Unit >= 0)
            return UnitArt.FigureOf(_data.Units[Person.Unit], prefix == "s_" ? Faction.Storgarden : Faction.Torpet, Person.Id);
        string figure = Person.Role switch
        {
            PersonRole.Laborer => prefix + "hantlangare",
            PersonRole.Recruit => prefix + "rekryt",
            PersonRole.Worker => prefix + Person.Profession,
            _ => carrier,
        };
        return DollLibrary.Has(figure) ? figure : carrier;
    }

    /// <summary>Var någon står enligt simuleringen just nu, på väg mellan två rutor eller mitt på en, i världskoordinater (fötterna).</summary>
    public static Vector2 StandsAt(Person p)
    {
        var to = WorldView.TileCenter(p.Tile);
        return p.StepTotal <= 0 || p.StepProgress >= p.StepTotal ? to : WorldView.TileCenter(p.From).Lerp(to, p.StepProgress / (float)p.StepTotal);
    }

    private static bool IsHammering(Person p) =>
        p.Job is (PersonJob.Building or PersonJob.Repairing) && p.StepProgress >= p.StepTotal;

    /// <summary>Var personen ritas, räknat från platsen i simuleringen. Soldaternas platser räknas ut av BattleOrder.</summary>
    private Vector2 WantedOffset(GameState state, Vector2 sim)
    {
        // Den som klev i en råttfälla gjorde det mitt på rutan.
        if (_caught || _hopUntil > state.TickCount) return Vector2.Zero;
        if (_hoists is { } place)
        {
            _world.Places.Reserve(Person.Id, AtLine(place), Half, Height);
            return AtLine(place) - sim;
        }
        if (StandsBack) return OutOfItsWay * new Vector2(_mangleSide, 1);
        if (_work is not null)
        {
            if (Person.Job == PersonJob.Gathering) return _work.At - sim;
            // Det sista steget dit går direkt till platsen, och inte över rutans mitt
            float done = Person.StepTotal <= 0 ? 1 : Mathf.Min(1, Person.StepProgress / (float)Person.StepTotal);
            return (_world.Life.Offset(Person, sim, _to) ?? _spread).Lerp(_work.At - WorldView.TileCenter(Person.Tile), done);
        }
        // Stigen och bygget bestämmer var hen går (FarmLife)
        if (_world.Life.Offset(Person, sim, _to) is { } led)
        {
            if (Person.Inside) return led;
            if (Person.IsMoving) return led + InCompany();
            _world.Places.Reserve(Person.Id, _world.Life.Goal(Person.Id) ?? sim + led, _world.Life.Swings(Person.Id) ? Half + 30 : Half, Height);
            return led;
        }
        if (Person.Job == PersonJob.Eating) return _world.Places.Seat(Person.Id, state.Buildings[Person.Target], Half, Height) - sim;
        if (Person.Role == PersonRole.Soldier && Person.Job == PersonJob.Soldiering)
        {
            // Rasten tar man där man är, också mitt på vägen.
            bool stands = Person.StepProgress >= Person.StepTotal && (!Person.IsMoving || GroupOf(state) is { } own && own.StillUntil > state.TickCount);
            if (Hen && Person.StepProgress >= Person.StepTotal && Person.Foe >= 0 && _world.ViewOf(Person.Foe) is { } prey) return Flutter(prey) - sim;
            if (HoldsGround)
            {
                _world.Places.Reserve(Person.Id, sim + _offset, Half, Height);
                return _offset;
            }
            if (_world.Order.InClash(Person.Id) is { } at) return at - sim;
            if (_world.Order.Pull(Person.Id, sim) is { } pull) return pull;
            // Djuren står inte i givakt.
            bool animal = _data.Units[Person.Unit].Recruits == 0 && !_data.Units[Person.Unit].Household;
            var lean = Person.FoeBuilding >= 0 && Person.Foe < 0 && !_data.Units[Person.Unit].IsRanged
                ? (WorldView.TileCenter(state.Buildings[Person.FoeBuilding].Origin) - WorldView.TileCenter(Person.Tile)) * 0.42f : Vector2.Zero;
            var group = GroupOf(state);
            if (group is { Order: GroupOrder.AttackBuilding } && Person.StepProgress >= Person.StepTotal)
            {
                // Framme vid huset: de trängs runt dörren i stället för att stå i givakt på gården.
                var door = WorldView.TileCenter(state.Buildings[group.Target].Entrance) - new Vector2(0, WorldView.Tile * 0.3f);
                var to = door - sim;
                if (to.Length() < WorldView.Tile * 2.6f) return OnOwnSpot(to * 0.42f + _spread * 0.8f);
            }
            var offset = _world.Order.Offset(state, Person, group, stands) + _spread * (animal ? 0.9f : 0.25f) + lean;
            return stands ? OnOwnSpot(offset) : offset;

            Vector2 OnOwnSpot(Vector2 wish)
            {
                if (_wagon is null) return _world.Places.Stand(Person.Id, sim + wish, Half, Height, inRank: true) - sim;
                // Hjulspåren ska ligga lika hos alla, och hunden kan ligga olika: det på hjul står där det ska, och andra flyttar på sig
                _world.Places.Reserve(Person.Id, sim + wish, Half, Height);
                return wish;
            }
        }
        if (IsHammering(Person))
        {
            int before = 0;
            foreach (var p in _world.PeopleOn(Person.Tile))
                if (p.Id < Person.Id && !p.Inside && IsHammering(p)) before++;
            // De som sätter en gärdsgård står på var sin sida om den. Den ena slår, den andra räcker sten.
            var at = new Vector2((before % 2 == 0 ? -1 : 1) * (32 + before / 2 * 38), before / 2 * 14);
            _world.Places.Reserve(Person.Id, sim + at, Half, Height);
            return at;
        }
        if (Person.Inside || Person.IsMoving) return _spread;
        if (Person.Job is not (PersonJob.Idle or PersonJob.Resting))
        {
            _world.Places.Reserve(Person.Id, sim + _spread, Half, Height);
            return _spread;
        }
        // Den lediga kan ha hittat på något eget, som att dansa runt majstången.
        if (Pastime(state) is { } pastime)
        {
            _world.Places.Reserve(Person.Id, pastime.At, Half, Height);
            return pastime.At - sim;
        }
        // Den som just har blivit ledig får ofta något nytt att göra med en gång, och går inte åt sidan för det.
        return Stood(state) < Second ? _offset : _world.Places.Stand(Person.Id, sim + _spread, Half, Height, inRank: false) - sim;
    }

    /// <summary>
    /// De som ger sig av från samma ställe i samma stund går i samma takt hela vägen. De går två och två efter varandra i stället för i
    /// varandra. Följet drar ihop sig på slutet, så att ingen försvinner in genom dörren långt ifrån den. Läggs till linjen som hen går
    /// (PathWalk), och är noll för den som går ensam.
    /// </summary>
    private Vector2 InCompany()
    {
        if (Person.StepProgress >= Person.StepTotal || Person.From == Person.Tile) return Vector2.Zero;
        int before = 0, all = 0;
        foreach (var p in _world.PeopleOn(Person.Tile))
        {
            if (p.From != Person.From || p.Inside || p.Role == PersonRole.Soldier || Math.Abs(p.StepProgress - Person.StepProgress) * 5 > Person.StepTotal) continue;
            all++;
            if (p.Id < Person.Id) before++;
        }
        if (all < 2) return Vector2.Zero;
        var ahead = (WorldView.TileCenter(Person.Tile) - WorldView.TileCenter(Person.From)).Normalized();
        float left = Mathf.Clamp(Person.StepsLeft / 3f, 0, 1);
        return new Vector2(-ahead.Y, ahead.X) * (before % 2 == 0 ? -12 : 12) - ahead * Mathf.Min(before, 5) * 30 * left;
    }

    private const int Second = GameState.TicksPerSecond;

    /// <summary>Det den som är ledig har för sig på egen hand, eller null.</summary>
    private Pastime? Pastime(GameState state) =>
        Person.Job == PersonJob.Idle && Person.Carrying < 0 && Stood(state) > 2 * Second ? _world.Secrets?.PastimeOf(Person.Id) : null;

    /// <summary>Halva bredden och höjden i bild, för den som står bredvid.</summary>
    private float Half => Mathf.Max(15, _doll.Breadth * _size * 0.46f);
    private float Height => _doll.Figure.Height * _size;

    /// <summary>Hur länge hen har stått på rutan.</summary>
    private int Stood(GameState state) => state.TickCount - _stoodSince;

    /// <summary>Var femte ledig bärare och hantlangare sätter sig i gräset efter en stund, om det inte är något fel på humöret.</summary>
    private bool SitsInGrass(GameState state) => Person.Job == PersonJob.Idle && Person.Role is PersonRole.Carrier or PersonRole.Laborer && Person.Carrying < 0 && Stood(state) > 12 * Second && _doll.Can("sitta")
        && new TileRandom(Person.Id, Person.Tile.X + Person.Tile.Y * 131, 77).Chance(0.2f) && !_shuffling && Gloom <= 0
        && Person.Mood > _data.Mood.EatAt && !state.Map.IsTrodden(WorldView.TileAt(_to));

    /// <summary>Den som stannar för att vänta tittar åt sitt håll, inte dit hen råkade gå.</summary>
    private void LookAround()
    {
        var r = new TileRandom(Person.Id, Person.Tile.X + Person.Tile.Y * 131, 76);
        float x = r.Next();
        Face(x < 0.42f ? new Vector2(0, 1) : x < 0.48f ? new Vector2(0, -1) : new Vector2(x < 0.74f ? 1 : -1, 0));
    }

    private bool Birds => Person.Unit >= 0 && _data.Units[Person.Unit] is { Recruits: 0, Household: false };

    private bool Hen => Person.Unit >= 0 && _data.Units[Person.Unit] is { Recruits: 0, Household: false, Timid: true };

    /// <summary>
    /// Så mycket flyttar ett slag på den som får det. Det som har hjul står där det står, och ett tungt djur rör sig knappt.
    /// </summary>
    private float Sway => _wagon is not null ? 0 : Heavy ? 0.25f : 1;

    /// <summary>Rosa och suggorna: de står stadigt, och de andra får ställa sig efter dem.</summary>
    private bool Heavy => Person.Unit >= 0 && _data.Units[Person.Unit].Vehicle && _wagon is null && !Afoot;

    /// <summary>
    /// Var den som är tung står i en strid. BattleOrder ställer de andra runt den, och flyttar den bara om den har kommit fel. Null för
    /// den som inte är framme än, och för alla som är lätta på foten.
    /// </summary>
    public Vector2? Planted => _wagon is not null ? _wagon.Post : _planted;

    private Vector2? _planted;

    /// <summary>
    /// Hönsen står inte i led. De springer runt den de har siktat in sig på, på samma avstånd hela vägen: ett stycke åt ena hållet efter
    /// varje nyp, och sedan står de där och burrar upp sig till nästa. De som har ägg kvar gör likadant runt sin egen fläck.
    /// </summary>
    private Vector2 Flutter(PersonView prey)
    {
        var home = _world.Order.InClash(Person.Id) ?? WorldView.TileCenter(Person.Tile);
        var r = new TileRandom(Person.Id, _strikes, 73);
        if (home.DistanceTo(prey._to) > WorldView.Tile * 1.6f)
            return home + new Vector2(r.Range(-1, 1) * 50, r.Range(-1, 1) * 34);
        float goal = (home - prey._to).Angle() + r.Range(-1.3f, 1.3f);
        const float flat = 0.7f;
        var from = (_to - prey._to) / new Vector2(1, flat);
        float radius = 30 + Person.Id % 3 * 6;
        // Är hen redan inpå går vägen runt, annars rakt fram till ringen
        float angle = from.Length() is var far && far > radius * 0.6f && far < radius * 1.7f
            ? from.Angle() + Mathf.Clamp(Mathf.AngleDifference(from.Angle(), goal), -0.38f, 0.38f) : goal;
        return prey._to + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * flat) * radius;
    }

    /// <summary>Går mot sin plats. Den som redan står bra bryr sig inte om några pixlar hit eller dit.</summary>
    private void Shuffle(Vector2 wanted, bool stepping)
    {
        float off = _offset.DistanceTo(wanted);
        _shuffling = stepping || off > (_shuffling || Person.CombatTicks > 0 ? 0.5f : 8);
        // Den som satt kvar vid bordet skyndar sig ikapp.
        // Den som ger sig av från sin fläck, eller kommer ut genom en dörr, är snart ute på stigen. Den som bara byter fläck går dit i lugn takt.
        if (_shuffling) _offset = _offset.MoveToward(wanted, Birds && Person.Foe >= 0 ? 15 : Late ? 14 : Person.Role == PersonRole.Soldier ? Mathf.Clamp(off * 0.35f, 8, 16)
            : stepping ? Mathf.Clamp(off * 0.35f, 5, 16) : 6);
    }

    private (Vector2 At, float Up)? _sill;
    private float _inside;
    private Vector2 _door;
    private List<Vector2>? _trail;

    /// <summary>Ett tick framåt längs vägen från dörren, lite fortare än simuleringen, tills hen är ikapp.</summary>
    private Vector2 AlongTrail(Vector2 at)
    {
        float left = 0;
        for (int i = 0; i < _trail!.Count; i++) left += (i == 0 ? at : _trail[i - 1]).DistanceTo(_trail[i]);
        float step = Mathf.Clamp(left * 0.2f, 17, 24);
        while (_trail.Count > 0)
        {
            float next = at.DistanceTo(_trail[0]);
            if (next > step) return at.MoveToward(_trail[0], step);
            step -= next;
            at = _trail[0];
            _trail.RemoveAt(0);
        }
        return at;
    }

    /// <summary>Så långt från tröskeln slutar farstutrappan. Uppe på den är man lika högt som dörren.</summary>
    internal const float Stairs = 26;

    /// <summary>Kom ut genom dörren: ritas från tröskeln och går därifrån till sin plats. up är hur högt över marken tröskeln sitter. inside: så många sekunder är hen kvar innanför dörren, där DoorWalk ritar hen.</summary>
    public void ComeFrom(Vector2 sill, float up, float inside)
    {
        (_inside, _door) = (inside, sill);
        Modulate = new Color(1, 1, 1, inside > 0 ? 0 : 1);
        _sill = up > 0 ? (sill, up) : null;
        _offset = sill - _lastSim;
        _trail = _wagon is null ? new List<Vector2> { _lastSim } : null;
        _wagon?.Place(sill, Vector2.Down);
        _from = _to = Position = _drawn = sill;
    }

    /// <summary>De sista stegen in går DoorWalk.</summary>
    public void GoIn(DoorWalk walk) => walk.FaceLike(_doll);

    /// <summary>DoorWalk är framme på trappan, och hen ritas här igen i samma bildruta.</summary>
    public void StepOut(Klippdocka door)
    {
        if (_inside <= 0 || !IsInstanceValid(this)) return;
        _inside = 0;
        _doll.FaceLike(door);
        Modulate = Colors.White;
    }

    /// <summary>Lämnade nyss det hen bar.</summary>
    public bool DroppedOff { get; private set; }

    public void Sync(bool snap)
    {
        DroppedOff = Person.Carrying < 0 && _carrying >= 0;
        var state = State;
        var sim = StandsAt(Person);
        var before = _offset;
        if (snap) UpdateFigure(state);
        if (Person.IsMoving || _stoodAt != Person.Tile) (_stoodSince, _stoodAt) = (snap ? state.TickCount - 60 * Second : state.TickCount, Person.Tile);
        bool stepping = Person.StepProgress < Person.StepTotal;
        bool nearly = Person.Job == PersonJob.ToField && Person.Tile == Person.TargetTile && FieldWork.HasSomethingInTheWay(state.Map.TerrainAt(Person.Tile));
        if (Person.Job != PersonJob.Gathering && !nearly)
        {
            if (_work is not null) _world.LookAt(_work.Tile);
            if (_work is { Caught: true }) _doll.EndOnce();
            _work = null;
        }
        else _work ??= new FieldWork(Person, _world, big: state.Players[Person.Owner].Faction == Faction.Storgarden);
        if (!nearly && _work?.Tick(state.TickCount) is { } once)
        {
            _doll.PlayOnce(once);
            if (once == "napp") Audio.GameAudio.Hear("plask", Position, Audio.SoundKind.Work);
        }
        Cycle(state, snap);
        SyncHero();
        _stance = StanceFor(state);
        var wanted = WantedOffset(state, sim);
        bool quitting = Quitting && !snap;
        if (snap)
        {
            _offset = wanted;
            var (fx, fy) = Group.Directions[Person.Facing];
            _wagon?.Place(sim + wanted, new Vector2(fx, fy));
        }
        // Simuleringen har redan skickat hem hen, men hen sjunker ihop där hen stod.
        else if (quitting) _offset = (_ride == Ride.Off ? AtBike(state) : _to) - sim;
        else if (Bestrides) _offset = AtBike(state) - sim;
        else if (_wagon is not null) Roll(sim, wanted);
        else Shuffle(wanted, stepping);
        var move = snap ? Vector2.Zero : sim - _lastSim;
        if (_trail is not null && !(snap || quitting || Person.Inside))
        {
            // Hen börjar gå från tröskeln först när hen har kommit ut på den, och sedan samma väg som simuleringen gick
            _trail.Add(sim + wanted);
            var at = _inside > 0 ? _door : AlongTrail(_to);
            (_offset, move) = (at - sim, _inside > 0 ? Vector2.Down : at - _to);
            if (_trail.Count == 0) _trail = null;
        }
        else _trail = null;
        if (Bestrides) (move, stepping) = (sim + _offset - _to, false);
        _lastSim = sim;
        _from = snap ? sim + _offset : _to;
        _to = sim + _offset;
        if (snap) Position = _drawn = _to;
        if (snap && _world.Landmarks.Count > 0 && _world.IsHero(Person)) _climbed = _world.TowerFloor(Person);
        if (snap || (!quitting && _offset.DistanceTo(wanted) < 12)) Late = false;
        // Den som gav upp går hela vägen hem i bild, fast simuleringen redan har låtit hen gå in.
        Visible = (!Person.Inside || Late) && _world.Eyes.Sees(Person);

        _watches = null;
        UpdateFigure(state);
        if (Person.Carrying != _carrying || Person.CarryingCount != _carryingCount)
        {
            (_carrying, _carryingCount) = (Person.Carrying, Person.CarryingCount);
            _doll.SetGood(_carrying >= 0 ? _data.Goods[_carrying].Id : null, Person.CarryingCount);
        }
        var group = GroupOf(state);
        SyncFlag(state, group);
        _doll.SetMedal(Person.Medal);
        _doll.Happy = state.IsHappy(Person);
        if (_doll.Happy && Visible && !snap && (state.TickCount + Person.Id * 5) % 16 == 0) _world.Effects.Float("not", _to + new Vector2(Heading * 14, 0), Tall + 4);
        SyncMood(state);

        // Att gå till sin plats på rutan är också att gå.
        if (quitting) (move, stepping) = (Vector2.Zero, false);
        else if (move.LengthSquared() <= 0.01f && !snap && !Bestrides) move = _offset - before;
        bool walking = _wagon?.Rolls ?? (move.LengthSquared() > 0.01f || stepping);
        // Den som slåss vänder inte ryggen till för att ta ett halvt steg åt sidan. Hönsen gör som de vill.
        bool fighting = !stepping && !Hen && _world.Order.InClash(Person.Id) is not null && Person.Foe >= 0;
        if (fighting) walking = move.Length() > 3;
        _planted = Heavy && _world.Order.InClash(Person.Id) is { } place && !stepping && (_planted is not null || _to.DistanceTo(place) < 8) ? _to : null;
        if (walking) _settled = false;
        // En älg går förbi. Den som inte är på väg någonstans stannar upp, mitt i slaget om det behövs.
        var sight = snap || walking || Person.Job == PersonJob.Eating || Quitting || Bestrides || !Visible || Person.PauseTicks > 0 ? null : _world.Secrets?.Sight(_to, Person.CombatTicks > 0);
        _gapes = sight is not null;
        if (sight is { } seen)
        {
            _settled = false;
            _pace = 0;
            Face(seen.At - _to);
            _doll.Rest();
            if (seen.Up && _doll.Gesturing is null && _doll.Can("molnen")) _doll.Gesture("molnen");
            return;
        }
        if (Bestrides)
        {
            // Vänd som cykeln medan hen kliver, och åt det håll hen springer
            if (_ride == Ride.On && !_mounts) _doll.Face(walking ? move : _parked.Way);
        }
        else if (walking && !fighting)
        {
            if (_wagon is null) _doll.Face(move);
        }
        else if (!Quitting) FaceStanding(state, group);
        // Farten över några tick: en ryckig gång ska inte byta gångart hela tiden.
        float pace = _from.DistanceTo(_to) * GameState.TicksPerSecond;
        _pace = snap || _pace <= 0 ? pace : Mathf.Lerp(_pace, pace, 0.4f);
        if (!snap)
        {
            CutShort(stepping || walking && !fighting);
            if (_due is not null && !_doll.Striking) TakesHold();
            if (!stepping && !walking) StartWinding();
            SwingInTime();
            Celebrate(state, group, walking);
        }
        ChooseMotion(state, group, walking, fighting);
        _doll.KeepPace(_pace / _size);
        Fidget(state, group, walking, snap);

        if (!snap && Visible && Person.Unit >= 0) MakeNoise(state, stepping);
    }

    /// <summary>Den som står still gör småsaker (Fidgets). Den som går kan bli vinkad åt.</summary>
    private void Fidget(GameState state, Group? group, bool walking, bool snap)
    {
        bool person = _doll.Figure.Skeleton.Views[0]!.Index.ContainsKey("armF_o");
        if (Visible && person && !snap && !Quitting) React(state, walking);
        if (!Visible || !person || walking || !_doll.Idle || Person.Foe >= 0 && Person.CombatTicks > 0)
        {
            _fidgets.Leave(_doll);
            bool beaten = Person.Job == PersonJob.ToHome;
            if (walking && person && Visible && (Person.Role != PersonRole.Soldier || beaten)) _world.Crowd.Walk(_to, beaten);
            return;
        }
        int mood = Person.Mood * 100 / Math.Max(1, state.MaxMood(Person)), hungry = _data.Mood.EatAt * 100 / _data.Mood.Max;
        bool soldier = Person.Role == PersonRole.Soldier;
        var mind = _noCoffee || mood < hungry / 2 ? Mind.Sour : mood <= hungry + 6 ? Mind.Hungry
            : _watches is not null ? Mind.SeesFight
            : soldier && (Person.Foe >= 0 || _world.Notices.FightNear(_to) is not null) ? Mind.SeesFoe
            : _world.Notices.IsRaining ? Mind.Rain
            : soldier ? Mind.InRank
            : Person.Job == PersonJob.Idle ? Mind.Calm : Mind.Waiting;
        _fidgets.Tick(_doll, state.TickCount, mind, _to, _world.Crowd, maySwing: !soldier);
    }

    /// <summary>Den som bär gruppens vimpel svarar på en order.</summary>
    public void Dip() => _flag?.Dip();

    private void SyncFlag(GameState state, Group? group)
    {
        // Vid bordet får flaggan stå utanför.
        bool leads = group is not null && Person.Job != PersonJob.Eating && group.Members[0] == Person.Id && (group.Members.Count > 1 || _data.Units[group.Unit].GroupMax == 1 && !_data.Units[group.Unit].Hero);
        if (leads == _flag is not null) return;
        if (!leads)
        {
            _flag!.QueueFree();
            _flag = null;
            return;
        }
        _flag = new GroupFlag(state.Players[Person.Owner].Faction, PlayerColors[Person.Owner % PlayerColors.Length], Person.Id * 0.37f);
        AddChild(_flag);
        MoveChild(_flag, 0);
    }

    private void SyncMood(GameState state)
    {
        float slump = 0;
        if (Person.Role == PersonRole.Soldier && Person.Job is not (PersonJob.ToHome or PersonJob.Resting))
        {
            float mood = Person.Mood * 100f / Math.Max(1, state.MaxMood(Person));
            // Lite marginal, så att molnet inte blinkar.
            Gloom = mood < GloomBelow - (Gloom > 0 ? 0 : 3) ? Mathf.Clamp((GloomBelow - mood) / GloomBelow, 0.05f, 0.9f) : 0;
            slump = Mathf.Clamp((Gloom - 0.25f) * 40, 0, 24);
            // I kyrktid står alla med böjt huvud.
            if (state.IsInChurch(Person)) slump = 24;
        }
        else Gloom = Person.Job == PersonJob.ToHome && Person.Role is PersonRole.Recruit or PersonRole.Soldier ? 1 : 0;
        if (_noCoffee && _sits) Gloom = Math.Max(Gloom, 0.85f);
        _doll.Slump = Quitting ? 0 : Mathf.Round(slump / 4) * 4;
        if (state.IsCoffeeBreak) _noCoffee = false;
    }

    /// <summary>Kafferasten är slut och hen fick inget.</summary>
    public void WentWithout() => _noCoffee = true;

    /// <summary>Fick kaffe eller mat ur kaffepigans eller kaffepysslingens panna, eller hämtade kaffet själv.</summary>
    public void GotServed(int good)
    {
        if (Visible && _data.Goods[good].Id is "kaffe" or "surrogatkaffe") _world.Effects.Steam(_to + new Vector2(Heading * 12, 0), Tall * 0.5f);
    }

    /// <summary>Gav upp och är på väg ikapp sin plats i simuleringen.</summary>
    public bool Late { get; private set; }

    // ---- Slagen och skotten ----

    /// <summary>
    /// Simuleringen har slagit. Figuren gör sin rörelse, och på bildrutan där slaget träffar går skottet
    /// eller viker sig de slagna. Var skottet slog ner och vilka det träffade står i händelsen.
    /// </summary>
    public void Strike(GameEvent e, IReadOnlyList<PersonView> victims)
    {
        if (!Visible || Person.Unit < 0 || _gapes) return;
        var state = State;
        var u = _data.Units[Person.Unit];
        Land(e, victims, state, u);
        _strikes++;
        _struckAt = state.TickCount;
        _struckFrame = Engine.GetProcessFrames();
        if (IsWinding)
        {
            // Han släpper inte veven för det
            TakeEffect();
            return;
        }
        if (WaitsToStrike(state)) return;
        if (_swung && _art is null) Reserve(state.TickCount);
        // Ansatsen började i tid (SwingInTime), så nu träffar det. Annars börjar slaget först nu.
        if (_swung && _doll.Striking)
        {
            if (!_doll.WindingUp) TakeEffect();
        }
        else StrikeOut(u);
        _swung = false;
    }

    /// <summary>Hönan som har slut på ägg nyps i stället.</summary>
    private void StrikeOut(UnitDef u)
    {
        if (PerformNow()) return;
        _art = null;
        if (Hen && Person.Shots == 0 && _doll.Can("nyps")) _doll.PlayOnce("nyps");
        else if (Canes) _doll.PlayOnce("kappslag");
        else _doll.Strike(Variant);
        // Slaget som började i tid har redan fått sin plats (Reserve)
        if (!_swung) Busy(_doll.Motion);
    }

    private void TakeEffect()
    {
        var hit = _onHit;
        _onHit = null;
        TimeTheHit(hit is not null);
        if (hit is not null && !Canes && LaunchSound(_data.Units[Person.Unit].Id) is { } launch) Audio.GameAudio.Hear(launch, Position, Audio.SoundKind.Combat);
        hit?.Invoke();
    }

    /// <summary>Det som hörs när handen släpper, eller när djuren går till anfall. Träffen hörs där den tar.</summary>
    private static string? LaunchSound(string unit) => unit switch
    {
        "slangbellepojkarna" or "hoskrindan" => "slangbella",
        "vedkatapulten" => "katapult",
        "gubben" => "salthagel",
        "honschocktruppen" => "hona",
        "gasskvadronen" => "gas",
        _ => null,
    };

    /// <summary>Vilket av vapnets slag det blir nästa gång.</summary>
    private int Variant => (int)(new TileRandom(Person.Id, _strikes, 74).Next() * 6);

    /// <summary>
    /// Börjar slå så långt innan simuleringen räknar slaget att träffen och det tappade humöret kommer i samma ögonblick.
    /// Kommer slaget aldrig, för att den andre gav upp, blev det ett slag i luften.
    /// </summary>
    private void SwingInTime()
    {
        if (Person.Unit < 0 || Person.StrikeTimer <= 0 || _swung || Quitting || Bestrides || IsWinding || _wagon is { IsBike: true }) return;
        if (Person.Foe < 0 && Person.FoeBuilding < 0 || Person.StepProgress < Person.StepTotal) return;
        var u = _data.Units[Person.Unit];
        var art = Plan(u);
        if (u.IsRanged && u.BreaksWalls) return;
        if (Person.StrikeTimer * Klippdocka.Fps > (art?.Motion.Hit ?? _doll.WindUp) * GameState.TicksPerSecond) return;
        bool shoots = u.IsRanged && Person.Shots > 0;
        var at = Person.Foe >= 0 ? _world.PersonById(Person.Foe)?.Tile : State.Buildings[Person.FoeBuilding].Origin;
        int reach = shoots ? u.Range : u.Reach;
        if (at is not { } tile || Mathf.Max(Mathf.Abs(tile.X - Person.Tile.X), Mathf.Abs(tile.Y - Person.Tile.Y)) > reach) return;
        if (art is { } own)
        {
            if (Perform(own.What, own.Motion)) _swung = true;
            _plan = null;
            // Gick det inte får det bli det vanliga slaget, när det är dags för det
            if (_swung || Person.StrikeTimer * Klippdocka.Fps > _doll.WindUp * GameState.TicksPerSecond) return;
        }
        Reserve(State.TickCount + Person.StrikeTimer);
        if (_doll.Striking && !MayCut) return;
        _swung = true;
        StrikeOut(u);
    }

    /// <summary>Så långt når vapnet i bild när slaget träffar.</summary>
    private float WeaponReach => _doll.Figure.Name switch
    {
        var n when n.StartsWith("gas") => 20,
        var n when n.StartsWith("hon") => 14,
        "traktorn" => 60,
        "flaskkavalleriet" => 58,
        var n when n.StartsWith("t_") => 38,
        _ => 50,
    };

    /// <summary>Vad som ska hända när slaget eller skottet når fram.</summary>
    private void Land(GameEvent e, IReadOnlyList<PersonView> victims, GameState state, UnitDef u)
    {
        if (e.Building < 0)
        {
            var victim = victims.Count > 0 ? victims[0] : null;
            // Bommen slår ner någonstans på sin ruta, inte mitt i den.
            var miss = WorldView.TileCenter(e.At) + Scatter(state.TickCount) * WorldView.Tile * 0.3f;
            Vector2 Aim() => victim is not null && IsInstanceValid(victim) ? victim.Position : victim is not null ? WorldView.TileCenter(e.At) : miss;
            if (e.Kind == GameEventKind.Shot || victim is null) FaceTarget((victim?._to ?? miss) - _to);
            if (e.Kind == GameEventKind.Strike)
            {
                // Hur den slagne värjer sig bestäms när simuleringen slår, inte när det syns: då blir det likadant hos alla
                string? guard = victim?.ChooseParry(state.TickCount, Person.Id);
                _onHit = () => victim?.Struck(this, guard);
            }
            else if (u.HitOneIn > 0)
                _onHit = () =>
                {
                    _world.Effects.Blast(Position + Ahead(34), Tall * 0.62f, Aim() + (victim is null ? new Vector2(0, 40) : Vector2.Zero));
                    victim?.Struck(this);
                };
            else _onHit = () => Throw(u, victims, Aim());
            return;
        }
        var b = state.Buildings[e.Building];
        var house = _world.HouseOf(b.Id);
        // Hunden slår man på där den är, i sin kedja; annat mitt på rutan.
        var at = house?.DogAt ?? WorldView.TileCenter(b.Origin) + new Vector2(0, 12);
        FaceTarget(at - _to);
        var wall = _world.WallOf(b.Id);
        var (damage, stage) = (b.Damage, b.Stage);
        wall?.Hold(state.TickCount + 40);
        void Thud()
        {
            if (house?.DogAt is not null)
            {
                _world.Effects.Smack(at, 16);
                Audio.GameAudio.Hear("traff", at, Audio.SoundKind.Combat);
                return;
            }
            _world.Effects.Thud(at, 1.2f);
            Audio.GameAudio.Hear("vedtra", at, Audio.SoundKind.Combat);
            wall?.Land(damage, stage);
            house?.Shake();
        }
        if (e.Kind == GameEventKind.Strike)
        {
            _onHit = Thud;
            return;
        }
        var kind = MissileOf(u);
        _onHit = () => _world.Effects.Shoot(kind, Position + Ahead(16), Tall * (kind == Missile.Wood ? 1.05f : 0.65f), at, house?.DogAt is null ? 26 : 14, () =>
        {
            Thud();
            if (kind == Missile.Wood) _world.Effects.Marks.Add(EffectArt.Pick("vedspill", Person.Id % 2 * 0.6f), at + new Vector2(-Heading * 46, 26), 14);
        });
    }

    /// <summary>En punkt på rutan, olika för varje skott men lika varje gång matchen spelas.</summary>
    private Vector2 Scatter(int tick)
    {
        var r = new TileRandom(Person.Id, tick, 62);
        return new Vector2(r.Range(-1, 1), r.Range(-1, 1));
    }

    private static Missile MissileOf(UnitDef u) => u.Id switch { "honschocktruppen" => Missile.Egg, "slangbellepojkarna" => Missile.Kart, _ => Missile.Wood };

    private void Throw(UnitDef u, IReadOnlyList<PersonView> victims, Vector2 at)
    {
        var victim = victims.Count > 0 && IsInstanceValid(victims[0]) ? victims[0] : null;
        var kind = MissileOf(u);
        var hand = Position + Ahead(kind == Missile.Kart ? 14 : 9);
        _world.Effects.Shoot(kind, hand, Tall * (kind == Missile.Kart ? 0.68f : kind == Missile.Egg ? 0.6f : 1.05f), at, victim is null ? 0 : victim.Tall * 0.55f, () =>
            _world.MissileLanded(kind, at, victims));
    }

    /// <summary>
    /// Fick ett slag: strecken där det tog och ett steg tillbaka. Den som är beredd parerar ungefär varannan gång, annars rycker
    /// hen till. Den som själv är mitt i ett slag fullföljer det.
    /// </summary>
    public void Struck(PersonView? by, string? guard = null)
    {
        if (!IsInstanceValid(this)) return;
        var from = by is null || !IsInstanceValid(by) ? new Vector2(0, -1) : (Position - by.Position).Normalized();
        _hits++;
        var r = new TileRandom(Person.Id, _hits, 75);
        // Framför den slagne i bild, där vapnet möter kroppen.
        _world.Effects.Smack(Position - new Vector2(from.X * 11, from.Y * 6), Tall * r.Range(0.45f, 0.75f));
        if (Quitting || Person.Unit < 0 || _doll.Swinging) HearBlow(by, null);
        if (Quitting) return;
        // Den som får en ko eller en traktor på sig far längre
        bool rammed = by is not null && IsInstanceValid(by) && (by.Heavy || by._wagon is { IsBike: false });
        Flinch(from * (rammed ? r.Range(14, 18) : r.Range(6, 11)) * Sway);
        if (Person.Unit < 0 || _doll.Swinging) return;
        var facing = Group.Directions[Person.Facing];
        bool sees = by is not null && new Vector2(facing.X, facing.Y).Dot(-from) > 0.3f;
        string parry = _doll.HasShield ? "parera_lock" : "parera";
        if (sees && !_doll.Striking && _doll.Figure.Hold == "vapen" && _doll.Can(parry) && r.Chance(0.5f))
        {
            _art = guard;
            _doll.PlayOnce(guard ?? parry);
            HearBlow(by, _doll.HasShield || guard is not null && guard.StartsWith("parera_duckar") && WearsPan ? "lock" : "parad");
            return;
        }
        _doll.Gesture(r.Chance(0.5f) ? "rycka" : "rycka_2", atOnce: true);
        HearBlow(by, null);
    }

    /// <summary>Slaget hörs när det tar: skaft mot skaft eller i grytlocket när hen fick upp sin gard, annars det som träffade.</summary>
    private void HearBlow(PersonView? by, string? parried)
    {
        // Ett skott och ett bett hörs från den som landade och den som bet.
        if (by is null || !IsInstanceValid(by) || by.Person.Unit < 0) return;
        string name = _data.Units[by.Person.Unit].Id switch
        {
            "angpiskan" => "piska",
            "flaskkavalleriet" or "rosa" or "traktorn" => "tung",
            _ => parried ?? "traff",
        };
        Audio.GameAudio.Hear(name, Position, Audio.SoundKind.Combat);
    }

    public void Flinch(Vector2 push) => _jolt = push;

    /// <summary>Är på väg in på en ruta med en råttfälla som har slagit igen i simuleringen.</summary>
    public void Caught() => _caught = true;

    /// <summary>Är foten framme vid fällan?</summary>
    public bool Reached(Vector2 at) => _to.DistanceTo(at) < 26;

    /// <summary>Klev i en råttfälla: tappar det hen har och hoppar på ett ben.</summary>
    public void Hop()
    {
        _caught = false;
        _hopUntil = State.TickCount + 24;
        Flinch(new Vector2(0, -12));
    }

    /// <summary>Utrustningen blir kvar i gräset när någon ger upp; djuret springer hem och maskinen blir stående.</summary>
    private void LeaveGear(UnitDef u, Vector2? thrown = null)
    {
        switch (u.Id)
        {
            case "flaskkavalleriet":
                _world.RunHome("sugga", Position, Person.Owner, 210);
                break;
            case "rosa":
                _world.RunHome("ko", Position, Person.Owner, 60);
                break;
            case "traktorn" or "vedkatapulten" or "angpiskan" or "hoskrindan" or "cykelkaren":
                if (_wagon is not null) _world.LeaveStanding(_doll.Figure.Name, Position, _doll);
                _bike?.Leave();
                _bike = null;
                if (!Afoot) return;
                break;
        }
        var at = thrown ?? Position + new Vector2(_doll.Mirrored ? 14 : -14, 6);
        foreach (var part in UnitArt.LeftBehind(u, State.Players[Person.Owner].Faction, Person.Id))
        {
            _world.Effects.Marks.AddTool(part, at, FigureScale * 1.15f, _doll.Mirrored, 22);
            // Dörren eller locket hamnar en bit ifrån.
            at += new Vector2(_doll.Mirrored ? 20 : -20, 9);
        }
    }

    /// <summary>Gässen väser åt den som är nära nog att skrämmas.</summary>
    private void MakeNoise(GameState state, bool stepping)
    {
        var u = _data.Units[Person.Unit];
        if (u.Scare is not { TimidOnly: false } scare || (state.TickCount + Person.Id * 7) % 13 != 0) return;
        foreach (var q in _world.People)
        {
            if (q.Person.Owner == Person.Owner || !q.Visible || q.Person.Job is PersonJob.ToHome or PersonJob.Resting) continue;
            if (Mathf.Max(Mathf.Abs(q.Person.Tile.X - Person.Tile.X), Mathf.Abs(q.Person.Tile.Y - Person.Tile.Y)) > scare.Radius) continue;
            float side = q._to.X >= _to.X ? 1 : -1;
            if (!stepping) Face(new Vector2(side, 0));
            _world.Effects.Sound("vas", _to + new Vector2(side * 25, 0), Tall * 0.72f, side);
            return;
        }
    }

    /// <summary>Kaffepigan niger och räcker fram brickan, och kaffepysslingen bugar så att pannan häller. Eller så tar de en smörgås själva.</summary>
    public void Serve(PersonView guest)
    {
        if (guest != this) Face(new Vector2(guest._to.X - _to.X, 0));
        _doll.PlayOnce(_doll.Can(_doll.Figure.Work) ? _doll.Figure.Work : "bjud");
    }

    private Group? GroupOf(GameState state) =>
        Person.Group >= 0 && Person.Group < state.Groups.Count ? state.Groups[Person.Group] : null;

    /// <summary>En soldat är vänd dit reglerna säger: mot sin fiende, annars dit gruppen är vänd.</summary>
    private void FaceStanding(GameState state, Group? group)
    {
        if (FaceAsHero(state)) return;
        if (_work is not null) Face(new Vector2(_work.Side, 0));
        if (Person.Job == PersonJob.Eating)
        {
            Face(new Vector2(Places.TowardsTable(state.Buildings[Person.Target], _to), 0));
            _settled = false;
            return;
        }
        if (IsHammering(Person)) Face(new Vector2(_world.Life.Doing(Person.Id)?.Side ?? -_offset.X, 0));
        bool admires = _world.Life.Admires(Person.Id);
        if (admires) Face(new Vector2(0, -1));
        if (Person.Role != PersonRole.Soldier)
        {
            if (FightToWatch() is { } fight)
            {
                _watches = fight;
                _settled = false;
                Face(fight - _to);
                return;
            }
            if (!_settled && _world.Life.Waiting(Person.Id) is { } waits) Face(new Vector2(waits.Side, 0));
            else if (!_settled && !admires && Person.Job == PersonJob.Idle) LookAround();
            _settled = true;
            return;
        }
        // De som trängs i en strid står inte där rutorna säger. Fåglarna och det på hjul vänder sig dit fienden syns.
        if ((Birds || _wagon is not null) && Person.Foe >= 0 && _world.ViewOf(Person.Foe) is { } prey)
        {
            Face(prey._to - _to);
            return;
        }
        if (Person.Foe < 0 && Person.FoeBuilding >= 0)
        {
            Face(WorldView.TileCenter(state.Buildings[Person.FoeBuilding].Origin) - WorldView.TileCenter(Person.Tile));
            return;
        }
        if (Person.Foe < 0 && group is { Order: GroupOrder.AttackBuilding })
        {
            // Står vid ett hus som håller på att tas: tittar på det.
            var house = state.Buildings[group.Target];
            Face(WorldView.TileCenter(house.Entrance) - new Vector2(0, WorldView.Tile) - _to);
            return;
        }
        var (x, y) = Group.Directions[Person.Facing];
        Face(new Vector2(x, y));
    }

    private void ChooseMotion(GameState state, Group? group, bool walking, bool fighting)
    {
        _sits = false;
        // Framme på sin plats vid kafferepet.
        if (Person.Job == PersonJob.Eating && !walking)
        {
            if (_doll.Can("fika")) _doll.Play("fika");
            else if (_doll.Can("ata")) _doll.Play("ata");
            else _doll.Rest();
            _sits = _doll.Motion == "fika";
            if (_sits && (state.TickCount + Person.Id * 11) % 20 == 0) _world.Effects.Steam(_to + new Vector2(Heading * 11, 1), Tall * 0.42f);
            return;
        }
        if (Quitting) return;
        // Dragspelet sitter i benen: en not då och då om den som går fortare
        if (Person.HurryTicks > 0 && walking && (state.TickCount + Person.Id * 7) % 24 == 0) _world.Effects.Float("not", _to, Tall + 4);
        if (HeroMotion(state, walking)) return;
        // Räfsan är fälld tills hen har klivit av
        if (_couched)
        {
            _doll.Play("storma");
            if (Person.StormTicks > 0 && walking && (state.TickCount + Person.Id) % 2 == 0) _world.Effects.KickUp(_to - (_to - _from).Normalized() * 22, 1.1f);
            return;
        }
        if (!walking && Pastime(state) is { Motion: { } motion } pastime && _doll.Can(motion))
        {
            _doll.Play(motion);
            if (pastime.Look != 0) Face(new Vector2(pastime.Look, 0));
            _sits = motion is "sitta" or "fika";
            return;
        }
        if (Person.Job == PersonJob.ToHome)
        {
            _doll.Play("ge_upp");
            return;
        }
        if (_hopUntil > state.TickCount && Person.Unit >= 0 && _doll.Can("hoppa"))
        {
            _doll.Play("hoppa");
            return;
        }
        if (Person.PauseTicks > 0)
        {
            ShowPause(state);
            return;
        }
        if (state.IsInChurch(Person) && !walking)
        {
            _doll.Rest();
            return;
        }
        bool still = Person.Job == PersonJob.Soldiering && group is not null && group.StillUntil > state.TickCount;
        if (walking && !(still && !_shuffling))
        {
            if (Person.StormTicks > 0 && _doll.Can(StormMotion))
            {
                _doll.Play(StormMotion);
                // Tuvorna yr efter dem.
                bool heavy = _data.Units[Person.Unit].Vehicle;
                if ((state.TickCount + Person.Id) % (heavy ? 2 : 3) == 0) _world.Effects.KickUp(_to - (_to - _from).Normalized() * (heavy ? 22 : 9), heavy ? 1.1f : 0.6f);
                return;
            }
            // Reträtten är en språngmarsch, och det yr lite efter den också.
            if (Person.RetreatTicks > 0 && (state.TickCount + Person.Id) % 3 == 0) _world.Effects.KickUp(_to - (_to - _from).Normalized() * 9, 0.5f);
            _doll.Shouldered = Person.Foe < 0 && Person.CombatTicks == 0;
            _doll.Walk(_pace / _size);
            return;
        }
        if (Person.Unit >= 0 && _data.Units[Person.Unit].BreaksWalls && _data.Units[Person.Unit].IsRanged)
        {
            _doll.EmptyHanded = Person.Shots == 0;
            // Armen är uppe efter ett skott. Den dras ner medan simuleringen räknar ner till nästa.
            if (Person.StrikeTimer > 0 && _doll.Striking) return;
            if (Person.StrikeTimer > 0 && Person.StrikeTimer < _data.Combat.StrikeTicks - 7 && Person.Shots > 0)
            {
                if (_loadedAt != _strikes) _doll.PlayOnce(Reload());
                _loadedAt = _strikes;
                return;
            }
        }
        switch (Person.Job)
        {
            case PersonJob.Resting:
                _doll.Play("sur");
                break;
            case PersonJob.Building or PersonJob.Repairing:
                if (_world.Life.Doing(Person.Id) is not { } doing) _doll.Play(_offset.X > 0 ? "plocka" : "hamra");
                else if (doing.Motion is { } does) _doll.Play(does);
                else _doll.Rest();
                break;
            case PersonJob.Treading or PersonJob.LayingGravel:
                _doll.Play(Person.Job == PersonJob.LayingGravel ? "kratta" : "stampa");
                break;
            case PersonJob.Gathering when _work is { Motion: not "" } && _doll.Can(_work.Motion):
                _doll.Play(_work.Motion);
                break;
            case PersonJob.AtWork or PersonJob.Gathering:
                _doll.Work();
                break;
            case PersonJob.Soldiering when still && Person.Foe < 0 && DrinksCoffee():
                // Kafferasten: alla sätter sig. Den som fått sin kopp dricker, och den som blev utan surar efteråt.
                _doll.Play(!state.IsCoffeeBreak ? _noCoffee ? "sur" : "sitta" : Person.CoffeeDue ? "sitta" : "fika");
                _sits = true;
                // De sätter sig vända mot varandra och inte på led.
                Face(new Vector2(Person.Id % 2 == 0 ? 1 : -1, 0));
                if (_doll.Motion == "fika" && (state.TickCount + Person.Id * 11) % 26 == 0) _world.Effects.Steam(_to + new Vector2(Heading * 11, 1), Tall * 0.42f);
                break;
            case PersonJob.Idle when _world.Life.Waiting(Person.Id) is { } waits:
                if (waits.Motion is { } leans && _doll.Can(leans)) _doll.Play(leans);
                else _doll.Rest();
                _sits = waits.Motion == "sitta";
                break;
            case PersonJob.Idle when _watches is null && SitsInGrass(state):
                _doll.Play("sitta");
                Face(new Vector2(Heading, 0));
                _sits = true;
                break;
            // Mellan stötarna: Rosa och suggan krafsar, gåsen väser med halsen lågt, hönan burrar upp sig och piskorna snurrar.
            case PersonJob.Soldiering when Person.Foe >= 0 && _doll.Can("hotar") && FoeIsClose(state):
                _doll.Play("hotar");
                if (Heavy && (state.TickCount + Person.Id) % 7 == 0) _world.Effects.KickUp(_to + Ahead(_doll.Figure.ShadowWidth * _size * 0.3f), 0.55f);
                break;
            // Har stormat och hämtar andan, om ingen är inpå hen.
            case PersonJob.Soldiering when Person.WindedTicks > 0 && _doll.Can("andfadd") && !(Person.Foe >= 0 && FoeIsClose(state)):
                _doll.Play("andfadd");
                break;
            case PersonJob.Soldiering when _stance is Lowered or FullSteam:
                _doll.Play(_stance, glide: true);
                break;
            // Den som slåss står i gard. I ledet bakom är ungefär varannan det, och de andra väntar.
            case PersonJob.Soldiering when _doll.Figure.Hold == "vapen" && _doll.Can("beredd") && Person.Foe >= 0 && (fighting && FoeIsClose(state) || Person.Id % 2 == 0):
                _doll.Play(_doll.HasShield ? "beredd_lock" : "beredd");
                break;
            case PersonJob.Soldiering when _stance is Alert:
                _doll.Play(Alert, glide: true);
                break;
            default:
                _doll.Rest(glide: LeavesStance);
                break;
        }
    }

    private string StormMotion => _doll.HasShield ? "storma_lock" : "storma";

    /// <summary>Slaget i språng tog: den träffade flyger bakåt i en dammsky. Den som sprang kan ha gett upp i samma tick och är då ingen soldat.</summary>
    public void Shocked(PersonView by)
    {
        _world.Effects.Thud(Position, by.Person.Unit >= 0 && _data.Units[by.Person.Unit].Vehicle ? 1.3f : 0.8f, splinters: false);
        Audio.GameAudio.Hear("tung", Position, Audio.SoundKind.Combat);
        Flinch((Position - by.Position).Normalized() * 20 * Mathf.Max(Sway, 0.3f));
        if (Person.Unit >= 0) _doll.Gesture("rycka", atOnce: true);
    }

    /// <summary>Sprang in i en gärdsgård eller rakt på en högaffel.</summary>
    public void Crashed()
    {
        var facing = Group.Directions[Person.Facing];
        var ahead = new Vector2(facing.X, facing.Y).Normalized();
        _world.Effects.Smack(Position + ahead * 16, Tall * 0.7f);
        _world.Effects.Thud(Position + ahead * 18, 0.9f);
        Audio.GameAudio.Hear("tung", Position, Audio.SoundKind.Combat);
        Flinch(-ahead * 24 * Mathf.Max(Sway, 0.3f));
        _doll.Gesture("rycka", atOnce: true);
    }

    private bool FoeIsClose(GameState state) =>
        _world.PersonById(Person.Foe) is { } foe && Mathf.Max(Mathf.Abs(foe.Tile.X - Person.Tile.X), Mathf.Abs(foe.Tile.Y - Person.Tile.Y)) <= 1;

    /// <summary>Står still av ett skäl som ska synas: pipan, potatisen eller höet, sömnen eller katten på bordet.</summary>
    private void ShowPause(GameState state)
    {
        int beat = state.TickCount + Person.Id * 3;
        switch (Person.Pause)
        {
            case PauseKind.Pipe:
                _doll.Play("roka");
                if (beat % 9 == 0) _world.Effects.Puff(_to + new Vector2(Heading * 17, 0), Tall * 0.74f, beat % 27 == 0 ? 0.62f : 0.4f, exhaust: true);
                break;
            case PauseKind.Treat:
                _doll.Play(_doll.Can("ata") ? "ata" : "vagra");
                if (beat % 8 == 0) _world.Effects.Seeds(_to + Ahead(26), 6, Heading);
                break;
            case PauseKind.LinedUp:
                if (_doll.Can("pa_led")) _doll.Play("pa_led");
                else _doll.Rest();
                break;
            case PauseKind.Nap:
                _doll.Play("sova");
                if (beat % 12 == 0) _world.Effects.Float("sover", _to + new Vector2(Heading * 12, 0), Tall + 2);
                break;
            default:
                _doll.Rest();
                break;
        }
    }

    /// <summary>Blev skrämd: strecken över huvudet, och springer sedan.</summary>
    public void Startle()
    {
        if (!Visible) return;
        _world.Effects.Float("skrack", _to, Tall + 2, 0.8f, 0);
        Flinch(new Vector2(0, -14));
    }

    private bool DrinksCoffee()
    {
        var u = _data.Units[Person.Unit];
        return u.Recruits > 0 && !u.Hero && !u.Server && !u.Vehicle && u.Range < 8;
    }

    /// <summary>
    /// Utfallet i slaget: så långt fram att vapnet når den hen slår på, och tillbaka. Det som väger mycket gör inget utfall: det sticker
    /// fram hornen eller lansen, eller rullar fram på riktigt.
    /// </summary>
    private Vector2 Lunge()
    {
        if (_wagon is not null || Heavy || Bestrides || Person.Unit < 0 || Person.Foe < 0 || _doll.Swing is var swing && swing <= 0 || _data.Units[Person.Unit].IsRanged && Person.Shots > 0) return Vector2.Zero;
        if (_world.ViewOf(Person.Foe) is not { } foe) return Vector2.Zero;
        var way = foe.Position - Position;
        return way.Normalized() * Mathf.Clamp(way.Length() - WeaponReach, 0, Birds ? 10 : 30) * swing;
    }

    private float _climbed;

    /// <summary>Gubben i jakttornet står på golvet där uppe (Landmark). Han är uppe på en halv sekund, och nere lika fort när han ska gå.</summary>
    private void ClimbTower(float seconds)
    {
        if (_world.Landmarks.Count == 0 || !_world.IsHero(Person)) return;
        float floor = _world.TowerFloor(Person);
        if (floor <= 0 && _climbed <= 0) return;
        _climbed = Mathf.MoveToward(_climbed, floor, seconds * 260);
        _lift += _climbed;
    }

    /// <summary>zoom är kamerans: flaggan ritas större i världen när kartan ses på långt håll.</summary>
    public void Interpolate(float alpha, float seconds, float zoom, Rect2 view)
    {
        // Speltiden i vyn: i dubbel fart går figurerna dubbelt så fort, i paus står de still.
        if (!Visible) return;
        bool drawn = Overview.Draws(zoom, Person.Id, Person.Group >= 0) || _world.SelectedPerson == Person;
        if (drawn == LeftOut) Overview.Leave(this, !(LeftOut = !drawn));
        if (_inside > 0 && (_inside -= seconds) <= 0) Modulate = Colors.White;
        var pose = _wagon?.Between(alpha);
        Position = pose?.At ?? _from.Lerp(_to, alpha);
        _doll.OnScreen = view.HasPoint(Position);
        Near = _doll.OnScreen || view.Grow(Reach).HasPoint(Position);
        if (pose is { } rolls && _near)
        {
            var (one, other, ahead) = _wagon!.BackWheels(rolls);
            _rut!.Reach(one, other, ahead);
        }
        float gone = Position.DistanceTo(_drawn);
        // Backar den snurrar hjulen åt andra hållet
        if (pose is { } backs && (Position - _drawn).Dot(backs.Way) < -0.3f * gone) gone = -gone;
        _doll.Advance(seconds, gone / _size);
        _drawn = Position;
        // Uppe på ställningen: fötterna sorteras på marken men ritas högre upp
        _lift = _world.Life.LiftOf(Person.Id, alpha);
        ClimbTower(seconds);
        if (_sill is { } sill)
        {
            float down = Position.DistanceTo(sill.At) / Stairs;
            if (down < 1) _lift += sill.Up * (1 - down);
            else _sill = null;
        }
        _jolt = _jolt.MoveToward(Vector2.Zero, 34 * seconds);
        var at = _jolt + Lunge() - new Vector2(0, _lift);
        if (pose is { } stands && _near)
        {
            _dollAt = at;
            _doll.Face(stands.Way);
            _doll.Transform = _wagon!.Stand(stands, _doll.Shown).Translated(at);
        }
        else if (at != _dollAt) _doll.Position = _dollAt = at;
        if (_exhaust is not null || _wagon is { IsBike: false }) Fume(seconds);
        if (_hoists is not null) HoldLine();
        if (_flag is not null && _near) PlaceFlag(_flag, seconds, zoom);
    }

    /// <summary>
    /// Gruppens flagga står bakom ledaren. På ett ekipage sitter stången fast baktill och följer med runt. Bakom ett djur som kommer mot
    /// oss sticker den upp bakom ryggen, och bakom ett som går ifrån oss står den närmast.
    /// </summary>
    private void PlaceFlag(GroupFlag flag, float seconds, float zoom)
    {
        if (_doll.Joint("flaggstang") is { } fixture) flag.Position = _doll.Transform * fixture;
        else
        {
            var place = new Vector2(-Heading * Mathf.Max(11, FootWidth * 0.55f), -2);
            // Ett djur som inte syns från sidan är långt på djupet och smalt på bredden
            if (_doll.Foreshortened) place = new Vector2(-Heading * FootWidth * 0.3f, 0) - Ahead(_doll.Figure.ShadowWidth * _size * 0.42f);
            flag.Position = flag.Position == Vector2.Zero ? place : flag.Position.Lerp(place, 1 - Mathf.Exp(-9 * seconds));
        }
        // Snett bakifrån står den bredvid, och då skulle vimpeln täcka ryttarens huvud om den låg framför.
        bool last = _doll.FromBehind && (_wagon is not null || (_doll.Foreshortened && Mathf.Abs(_doll.Nose.X) < 0.3f));
        if (last != flag.GetIndex() > _doll.GetIndex())
        {
            MoveChild(flag, last ? -1 : 0);
            // Röken ligger bakom vimpeln också
            if (_exhaust is not null) MoveChild(_exhaust, 0);
        }
        flag.Scale = Vector2.One * Mathf.Clamp(0.58f / zoom, 1, 2.6f);
        // På långt håll har gruppen ett tecken i stället (Ui/GroupTokens.cs).
        if (!Mathf.IsEqualApprox(flag.Modulate.A, 1 - _world.TokenShare)) flag.Modulate = new Color(1, 1, 1, 1 - _world.TokenShare);
        flag.Advance(seconds);
    }
}
