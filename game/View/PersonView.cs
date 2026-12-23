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

    /// <summary>Under så här många procent av sitt humör slokar en soldat och får ett moln över sig.</summary>
    private const int SulkBelow = 35;

    public Person Person { get; }
    private readonly GameData _data;
    private readonly WorldView _world;
    private readonly Klippdocka _doll;
    private readonly Vector2 _spread;
    private GroupFlag? _flag;
    private Vector2 _offset, _lastSim;
    private Vector2 _from, _to, _drawn, _jolt;
    private float _pace, _lift;
    private int _carrying = -2, _carryingCount;
    private int _unit = -1, _hopUntil, _strikes, _loadedAt, _eatUntil;
    private bool _shuffling, _noCoffee, _caught, _sits;
    private Action? _onHit;
    private FieldWork? _work;
    private string _figureKey = "";

    public PersonView(Person person, WorldView world, GameData data)
    {
        Person = person;
        _world = world;
        _data = data;
        Name = $"person_{person.Id}";
        // Två på samma ruta ska inte stå i varandra. Samma person hamnar alltid på samma ställe.
        _spread = new Vector2(person.Id % 5 - 2, (person.Id / 5 + person.Id * 2) % 5 - 2);
        _spread *= new Vector2(7, 5);
        _offset = _spread;
        _doll = new Klippdocka("t_barare");
        _doll.SetPhase(person.Id * 0.377f);
        _doll.Hit += () => _onHit?.Invoke();
        _doll.Worked += () => { if (_doll.OnScreen && Visible) _work?.Hit(); };
        AddChild(_doll);
    }

    private GameState State => _world.Match.State;

    /// <summary>Håller på att ge upp, eller har just gjort det.</summary>
    public bool Sulking { get; private set; }

    /// <summary>Blev utan kaffe och sitter och surar.</summary>
    public bool Sour => _noCoffee && _sits;

    /// <summary>Den ritade figurens höjd i världen.</summary>
    public float Tall => _doll.Figure.Height * _doll.Scale.Y * (_sits ? 0.82f : 1);

    public float FootWidth => _doll.Figure.ShadowWidth * _doll.Scale.X * 0.62f + 6;
    public string Figure => _doll.Figure.Name;
    private float Heading => _doll.Mirrored ? -1 : 1;

    private void UpdateFigure(GameState state)
    {
        string prefix = state.Players[Person.Owner].Faction == Faction.Storgarden ? "s_" : "t_";
        string key = $"{prefix}{(int)Person.Role}{Person.Unit}";
        if (key == _figureKey) return;
        _figureKey = key;
        string figure = FigureFor(prefix);
        _doll.SetFigure(figure);
        _doll.Scale = Vector2.One * ScaleOf(figure);
        _doll.Team = PlayerColors[Person.Owner % PlayerColors.Length];
        if (_unit >= 0 && Person.Unit < 0) LeaveGear(_data.Units[_unit]);
        _unit = Person.Unit;
    }

    private string FigureFor(string prefix)
    {
        int look = Person.Id % CarrierLooks;
        string carrier = look == 0 ? $"{prefix}barare" : $"{prefix}barare_{look + 1}";
        if (Person.Unit >= 0)
        {
            string unit = _data.Units[Person.Unit].Id;
            if (DollLibrary.Has(prefix + unit)) return prefix + unit;
            // Djur och maskiner ser likadana ut i båda lägren. Var tredje höna är brun.
            if (Person.Id % 3 == 0 && DollLibrary.Has(unit + "_2")) return unit + "_2";
            return DollLibrary.Has(unit) ? unit : carrier;
        }
        string figure = Person.Role switch
        {
            PersonRole.Laborer => prefix + "hantlangare",
            PersonRole.Recruit => prefix + "rekryt",
            PersonRole.Worker => prefix + Person.Profession,
            _ => carrier,
        };
        return DollLibrary.Has(figure) ? figure : carrier;
    }

    /// <summary>Var personen står enligt simuleringen just nu, i världskoordinater (fötterna).</summary>
    private Vector2 SimPosition()
    {
        var from = WorldView.TileCenter(Person.From);
        var to = WorldView.TileCenter(Person.Tile);
        if (Person.StepTotal <= 0 || Person.StepProgress >= Person.StepTotal) return to;
        return from.Lerp(to, Person.StepProgress / (float)Person.StepTotal);
    }

    private static bool IsHammering(Person p) =>
        p.Job is (PersonJob.Building or PersonJob.Repairing) && p.StepProgress >= p.StepTotal;

    /// <summary>Var personen ritas, räknat från platsen i simuleringen. Soldaternas platser räknas ut av BattleOrder.</summary>
    private Vector2 WantedOffset(GameState state, Vector2 sim)
    {
        // Den som klev i en råttfälla gjorde det mitt på rutan.
        if (_caught || _hopUntil > state.TickCount) return Vector2.Zero;
        // Stigen och bygget bestämmer var hen går (FarmLife)
        if (_world.Life.Offset(Person, sim, _to) is { } led) return led;
        if (_work is not null) return _work.At - sim;
        if (Person.Role == PersonRole.Soldier && Person.Job == PersonJob.Soldiering)
        {
            if (_world.Order.InLine(Person.Id) is { } place) return place.At - sim;
            // Djuren står inte i givakt.
            bool animal = _data.Units[Person.Unit].Recruits == 0 && !_data.Units[Person.Unit].Hero;
            var lean = Person.FoeBuilding >= 0 && Person.Foe < 0 && !_data.Units[Person.Unit].IsRanged
                ? (WorldView.TileCenter(state.Buildings[Person.FoeBuilding].Origin) - WorldView.TileCenter(Person.Tile)) * 0.42f : Vector2.Zero;
            var group = GroupOf(state);
            if (group is { Order: GroupOrder.AttackBuilding } && Person.StepProgress >= Person.StepTotal)
            {
                // Framme vid huset: de trängs runt dörren i stället för att stå i givakt på gården.
                var door = WorldView.TileCenter(state.Buildings[group.Target].Entrance) - new Vector2(0, WorldView.Tile * 0.3f);
                var to = door - sim;
                if (to.Length() < WorldView.Tile * 2.6f) return to * 0.42f + _spread * 0.8f;
            }
            return _world.Order.Offset(state, Person, group) + _spread * (animal ? 0.9f : 0.25f) + lean;
        }
        bool hammering = IsHammering(Person);
        // De som väntar på arbete ställer sig glest över rutan i stället för i en klunga.
        if (Person.Job == PersonJob.Idle && !Person.IsMoving) return _spread * 3.2f;
        if (!hammering) return _spread;
        int before = 0;
        foreach (var p in state.People)
            if (p.Id < Person.Id && !p.Inside && p.Tile == Person.Tile && IsHammering(p)) before++;
        // Byggarna står på var sin sida om det de hamrar på
        return new Vector2((before % 2 == 0 ? -1 : 1) * (24 + before / 2 * 22), before / 2 * 6);
    }

    /// <summary>Går mot sin plats. Den som redan står bra bryr sig inte om några pixlar hit eller dit.</summary>
    private void Shuffle(Vector2 wanted, bool stepping)
    {
        float off = _offset.DistanceTo(wanted);
        _shuffling = stepping || off > (_shuffling ? 0.5f : 8);
        // Den som satt kvar vid bordet skyndar sig ikapp.
        if (_shuffling) _offset = _offset.MoveToward(wanted, Late ? 14 : Mathf.Max(8, off * 0.35f));
    }

    /// <summary>Kom ut genom dörren: ritas från tröskeln och går därifrån till sin plats.</summary>
    public void ComeFrom(Vector2 sill)
    {
        _offset = sill - _lastSim;
        _from = _to = Position = _drawn = sill;
    }

    /// <summary>Lämnade nyss det hen bar.</summary>
    public bool DroppedOff { get; private set; }

    public void Sync(bool snap)
    {
        DroppedOff = Person.Carrying < 0 && _carrying >= 0;
        var state = State;
        var sim = SimPosition();
        var before = _offset;
        bool stepping = Person.StepProgress < Person.StepTotal;
        if (Person.Job != PersonJob.Gathering)
        {
            if (_work is not null) _world.LookAt(_work.Tile);
            _work = null;
        }
        else _work ??= new FieldWork(Person, _world, big: state.Players[Person.Owner].Faction == Faction.Storgarden);
        if (_work?.Tick(state.TickCount) is { } once) _doll.PlayOnce(once);
        var wanted = WantedOffset(state, sim);
        bool eating = _eatUntil > state.TickCount && !snap;
        if (snap) _offset = wanted;
        // Vid kafferepet: simuleringen har redan skickat hen vidare, men hen sitter kvar och äter en stund.
        else if (eating) _offset = _to - sim;
        else Shuffle(wanted, stepping);
        var move = snap ? Vector2.Zero : sim - _lastSim;
        _lastSim = sim;
        _from = snap ? sim + _offset : _to;
        _to = sim + _offset;
        if (snap) Position = _drawn = _to;
        if (snap || (!eating && _offset.DistanceTo(wanted) < 12)) Late = false;
        // Den som åt går hela vägen hem i bild, fast simuleringen redan har låtit hen gå in.
        Visible = !Person.Inside || Late;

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
        if (eating) (move, stepping) = (Vector2.Zero, false);
        else if (move.LengthSquared() <= 0.01f && !snap) move = _offset - before;
        bool walking = move.LengthSquared() > 0.01f || stepping;
        if (_world.Order.InLine(Person.Id) is { } place) _doll.Face(new Vector2(place.Face.X, 0));
        else if (walking) _doll.Face(move);
        else FaceStanding(state, group);
        // Farten över några tick: en ryckig gång ska inte byta gångart hela tiden.
        float pace = _from.DistanceTo(_to) * GameState.TicksPerSecond;
        _pace = snap || _pace <= 0 ? pace : Mathf.Lerp(_pace, pace, 0.4f);
        ChooseMotion(state, group, walking);
        _doll.KeepPace(_pace / _doll.Scale.X);

        if (!snap && Visible && Person.Unit >= 0) MakeNoise(state, stepping);
    }

    private void SyncFlag(GameState state, Group? group)
    {
        bool leads = group is not null && group.Members[0] == Person.Id && (group.Members.Count > 1 || _data.Units[group.Unit].GroupMax == 1 && !_data.Units[group.Unit].Hero);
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
        if (Person.Role == PersonRole.Soldier && Person.Job is not (PersonJob.ToHome or PersonJob.Resting))
        {
            Sulking = Person.Mood * 100 <= state.MaxMood(Person) * (Sulking ? SulkBelow + 7 : SulkBelow);
            // I kyrktid står alla med böjt huvud.
            _doll.Slump = Sulking || state.IsInChurch(Person) ? 24 : 0;
        }
        else
        {
            Sulking = Person.Job == PersonJob.ToHome && Person.Role is PersonRole.Recruit or PersonRole.Soldier;
            _doll.Slump = 0;
        }

        if (state.IsCoffeeBreak) _noCoffee = false;
    }

    /// <summary>Kafferasten är slut och hen fick inget.</summary>
    public void WentWithout() => _noCoffee = true;

    /// <summary>Fick kaffe eller mat ur kaffedrängens korg, eller hämtade kaffet själv.</summary>
    public void GotServed(int good)
    {
        if (Visible && _data.Goods[good].Id is "kaffe" or "surrogatkaffe") _world.Effects.Steam(_to + new Vector2(Heading * 12, 0), Tall * 0.5f);
    }

    /// <summary>Så länge sitter någon och äter i vyn. I simuleringen tar måltiden ingen tid.</summary>
    private const int MealTicks = 22;

    /// <summary>Åt vid kafferepet. Hen är redan på väg därifrån, men sitter kvar i bild en stund och kommer ikapp sedan.</summary>
    public void SitDownToEat()
    {
        if (!Visible) return;
        _eatUntil = State.TickCount + MealTicks;
        Late = true;
    }

    /// <summary>Satt kvar vid bordet och är på väg ikapp sin plats i simuleringen.</summary>
    public bool Late { get; private set; }

    // ---- Slagen och skotten ----

    /// <summary>
    /// Simuleringen har slagit. Figuren gör sin rörelse, och på bildrutan där slaget träffar går skottet
    /// eller viker sig de slagna. Var skottet slog ner och vilka det träffade står i händelsen.
    /// </summary>
    public void Strike(GameEvent e, IReadOnlyList<PersonView> victims)
    {
        if (!Visible || Person.Unit < 0) return;
        var state = State;
        var u = _data.Units[Person.Unit];
        _doll.Strike();
        _strikes++;
        if (e.Building < 0)
        {
            var victim = victims.Count > 0 ? victims[0] : null;
            // Bommen slår ner någonstans på sin ruta, inte mitt i den.
            var miss = WorldView.TileCenter(e.At) + Scatter(state.TickCount) * WorldView.Tile * 0.3f;
            Vector2 Aim() => victim is not null && IsInstanceValid(victim) ? victim.Position : victim is not null ? WorldView.TileCenter(e.At) : miss;
            _doll.Face(new Vector2((victim?._to ?? miss).X - _to.X, 0));
            if (e.Kind == GameEventKind.Strike) _onHit = () => victim?.Struck(this);
            else if (u.HitOneIn > 0)
                _onHit = () =>
                {
                    _world.Effects.Blast(Position + new Vector2(Heading * 34, 0), Tall * 0.62f, Aim() + (victim is null ? new Vector2(0, 40) : Vector2.Zero));
                    victim?.Struck(this);
                };
            else _onHit = () => Throw(u, victims, Aim());
            return;
        }
        var b = state.Buildings[e.Building];
        var house = _world.HouseOf(b.Id);
        // Hunden slår man på där den är, i sin kedja; annat mitt på rutan.
        var at = house?.DogAt ?? WorldView.TileCenter(b.Origin) + new Vector2(0, 12);
        _doll.Face(new Vector2(at.X - _to.X, 0));
        var wall = _world.WallOf(b.Id);
        var (damage, stage) = (b.Damage, b.Stage);
        wall?.Hold(state.TickCount + 40);
        void Land()
        {
            if (house?.DogAt is not null)
            {
                _world.Effects.Smack(at, 16);
                return;
            }
            _world.Effects.Thud(at, 1.2f);
            wall?.Land(damage, stage);
            house?.Shake();
        }
        if (e.Kind == GameEventKind.Strike)
        {
            _onHit = Land;
            return;
        }
        var kind = MissileOf(u);
        _onHit = () => _world.Effects.Shoot(kind, Position + new Vector2(Heading * 16, 0), Tall * (kind == Missile.Wood ? 1.05f : 0.65f), at, house?.DogAt is null ? 26 : 14, () =>
        {
            Land();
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
        var hand = Position + new Vector2(Heading * (kind == Missile.Kart ? 14 : 9), 0);
        _world.Effects.Shoot(kind, hand, Tall * (kind == Missile.Kart ? 0.68f : kind == Missile.Egg ? 0.6f : 1.05f), at, victim is null ? 0 : victim.Tall * 0.55f, () =>
            _world.MissileLanded(kind, at, victims));
    }

    /// <summary>Fick ett slag: ett knippe streck och ett steg tillbaka.</summary>
    public void Struck(PersonView? by)
    {
        if (!IsInstanceValid(this)) return;
        var from = by is null || !IsInstanceValid(by) ? new Vector2(0, -1) : (Position - by.Position).Normalized();
        _world.Effects.Smack(Position - new Vector2(from.X * 8, 0), Tall * 0.6f);
        Flinch(from * 7);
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
    private void LeaveGear(UnitDef u)
    {
        switch (u.Id)
        {
            case "flaskkavalleriet":
                _world.RunHome("sugga", Position, Person.Owner, 210);
                break;
            case "traktorn" or "vedkatapulten":
                _world.LeaveStanding(u.Id, Position);
                break;
        }
        string? tool = u.Id switch
        {
            "rafsbrigaden" => "rafsa", "hogaffelgardet" => "hogaffel", "slangbellepojkarna" => "slangbella", "kaffedrangen" => "kaffepanna", "flaskkavalleriet" => "tralans", _ => null,
        };
        if (tool is not null && DollLibrary.Part(tool) is { } part)
            _world.Effects.Marks.AddTool(part, Position + new Vector2(_doll.Mirrored ? 14 : -14, 6), FigureScale, _doll.Mirrored, 15);
    }

    /// <summary>Gässen väser åt den som är nära nog att skrämmas, och traktorn puttrar.</summary>
    private void MakeNoise(GameState state, bool stepping)
    {
        var u = _data.Units[Person.Unit];
        if (u.Fuel is not null)
        {
            if (Person.Fuel > 0 && (state.TickCount + Person.Id) % (stepping ? 4 : 9) == 0)
                _world.Effects.Puff(_to + new Vector2(Heading * 14, 0), Tall * 0.72f, stepping ? 0.42f : 0.3f, exhaust: true);
            return;
        }
        if (u.Scare is not { TimidOnly: false } scare || (state.TickCount + Person.Id * 7) % 13 != 0) return;
        foreach (var q in _world.People)
        {
            if (q.Person.Owner == Person.Owner || !q.Visible || q.Person.Job is PersonJob.ToHome or PersonJob.Resting) continue;
            if (Mathf.Max(Mathf.Abs(q.Person.Tile.X - Person.Tile.X), Mathf.Abs(q.Person.Tile.Y - Person.Tile.Y)) > scare.Radius) continue;
            float side = q._to.X >= _to.X ? 1 : -1;
            if (!stepping) _doll.Face(new Vector2(side, 0));
            _world.Effects.Sound("vas", _to + new Vector2(side * 25, 0), Tall * 0.72f, side);
            return;
        }
    }

    /// <summary>Kaffedrängen häller upp åt gästen, eller tar en smörgås själv.</summary>
    public void Serve(PersonView guest)
    {
        if (guest != this) _doll.Face(new Vector2(guest._to.X - _to.X, 0));
        _doll.PlayOnce("bjud");
    }

    private Group? GroupOf(GameState state) =>
        Person.Group >= 0 && Person.Group < state.Groups.Count ? state.Groups[Person.Group] : null;

    /// <summary>En soldat tittar på sin fiende, annars dit gruppen är vänd.</summary>
    private void FaceStanding(GameState state, Group? group)
    {
        if (_work is not null) _doll.Face(new Vector2(_work.Side, 0));
        if (IsHammering(Person)) _doll.Face(new Vector2(_world.Life.Doing(Person.Id)?.Side ?? -_offset.X, 0));
        if (_world.Life.Admires(Person.Id)) _doll.Face(new Vector2(0, -1));
        if (Person.Role != PersonRole.Soldier) return;
        if (Person.Foe >= 0 && _world.PersonById(Person.Foe) is { } foe)
        {
            _doll.Face(WorldView.TileCenter(foe.Tile) - WorldView.TileCenter(Person.Tile));
            return;
        }
        if (Person.FoeBuilding >= 0)
        {
            _doll.Face(WorldView.TileCenter(state.Buildings[Person.FoeBuilding].Origin) - WorldView.TileCenter(Person.Tile));
            return;
        }
        if (group is { Order: GroupOrder.AttackBuilding })
        {
            // Står vid ett hus som håller på att tas: tittar på det.
            var house = state.Buildings[group.Target];
            _doll.Face(WorldView.TileCenter(house.Entrance) - new Vector2(0, WorldView.Tile) - _to);
            return;
        }
        if (group is null) return;
        var (x, y) = Group.Directions[group.Facing];
        _doll.Face(new Vector2(x, y));
    }

    private void ChooseMotion(GameState state, Group? group, bool walking)
    {
        _sits = false;
        if (_eatUntil > state.TickCount && _doll.Can("fika") && Person.Job != PersonJob.ToHome)
        {
            _doll.Play("fika");
            _sits = true;
            if ((state.TickCount + Person.Id * 11) % 20 == 0) _world.Effects.Steam(_to + new Vector2(Heading * 11, 1), Tall * 0.42f);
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
            _doll.Walk(_pace / _doll.Scale.X);
            return;
        }
        if (Person.Unit >= 0 && _data.Units[Person.Unit].BreaksWalls && _data.Units[Person.Unit].IsRanged)
        {
            _doll.EmptyHanded = Person.Shots == 0;
            // Armen är uppe efter ett skott. Den dras ner medan simuleringen räknar ner till nästa.
            if (Person.StrikeTimer > 0 && _doll.Striking) return;
            if (Person.StrikeTimer > 0 && Person.StrikeTimer < _data.Combat.StrikeTicks - 7 && Person.Shots > 0)
            {
                if (_loadedAt != _strikes) _doll.PlayOnce("ladda");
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
                _doll.Play(_world.Life.Doing(Person.Id) is { } doing ? doing.Motion ?? "hamra" : "hamra");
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
                _doll.Face(new Vector2(Person.Id % 2 == 0 ? 1 : -1, 0));
                if (_doll.Motion == "fika" && (state.TickCount + Person.Id * 11) % 26 == 0) _world.Effects.Steam(_to + new Vector2(Heading * 11, 1), Tall * 0.42f);
                break;
            default:
                _doll.Rest();
                break;
        }
    }

    /// <summary>Står still av ett skäl som ska synas: pipan, potatisen, sömnen eller katten på bordet.</summary>
    private void ShowPause(GameState state)
    {
        int beat = state.TickCount + Person.Id * 3;
        switch (Person.Pause)
        {
            case PauseKind.Pipe:
                _doll.Play("roka");
                if (beat % 9 == 0) _world.Effects.Puff(_to + new Vector2(Heading * 17, 0), Tall * 0.74f, beat % 27 == 0 ? 0.62f : 0.4f, exhaust: true);
                break;
            case PauseKind.Potato:
                _doll.Play("ata");
                if (beat % 8 == 0) _world.Effects.Seeds(_to + new Vector2(Heading * 26, 0), 6, Heading);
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

    /// <summary>zoom är kamerans: flaggan ritas större i världen när kartan ses på långt håll.</summary>
    public void Interpolate(float alpha, float seconds, float zoom, Rect2 view)
    {
        // Speltiden i vyn: i dubbel fart går figurerna dubbelt så fort, i paus står de still.
        if (!Visible) return;
        Position = _from.Lerp(_to, alpha);
        _doll.OnScreen = view.HasPoint(Position);
        _doll.Advance(seconds, Position.DistanceTo(_drawn) / _doll.Scale.X);
        _drawn = Position;
        if (Person.Unit >= 0 && _data.Units[Person.Unit].Vehicle) _world.Life.Rolled(Person.Id, Position);
        // Uppe på ställningen: fötterna sorteras på marken men ritas högre upp
        float lift = _world.Life.LiftOf(Person.Id, alpha);
        if (_jolt != Vector2.Zero || lift != _lift)
        {
            _lift = lift;
            _doll.Position = _jolt - new Vector2(0, lift);
            _jolt = _jolt.MoveToward(Vector2.Zero, 34 * seconds);
            if (_jolt == Vector2.Zero) _doll.Position = new Vector2(0, -lift);
        }
        if (_flag is null) return;
        _flag.Position = new Vector2(-Heading * Mathf.Max(11, FootWidth * 0.55f), -2);
        _flag.Scale = Vector2.One * Mathf.Clamp(0.58f / zoom, 1, 2.6f);
        _flag.Advance(seconds);
    }
}
