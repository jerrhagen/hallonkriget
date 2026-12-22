using Godot;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Data;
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
    /// världspixlar) och en pyssling ungefär hälften, toppluvan oräknad. Djur och maskiner följer med.
    /// </summary>
    public const float FigureScale = 0.42f;

    /// <summary>Fåglarna är lite större än så, som de målade hönsen vid hönshuset, för att synas alls.</summary>
    public static float ScaleOf(string figure) =>
        figure.StartsWith("hon") ? 0.56f : figure.StartsWith("gas") ? 0.50f : FigureScale;

    /// <summary>
    /// Så stor del av sträckan benen räknar med. I full takt mot marken skulle de små stegen flimra i tolv
    /// bilder per sekund; fötterna glider lite i stället.
    /// </summary>
    private const float Stride = 1.35f;

    /// <summary>Bärarna har fyra utseenden per läger.</summary>
    private const int CarrierLooks = 4;

    public Person Person { get; }
    private readonly GameData _data;
    private readonly Klippdocka _doll;
    private readonly Vector2 _spread;
    private Vector2 _offset, _lastSim;
    private GameState? _state;
    private Vector2 _from, _to, _drawn;
    private int _carrying = -2;
    private int _strikeTimer;
    private string _figureKey = "";

    public PersonView(Person person, GameData data)
    {
        Person = person;
        _data = data;
        Name = $"person_{person.Id}";
        // Två på samma ruta ska inte stå i varandra. Samma person hamnar alltid på samma ställe.
        _spread = new Vector2(person.Id % 5 - 2, (person.Id / 5 + person.Id * 2) % 5 - 2);
        _spread *= new Vector2(7, 5);
        _offset = _spread;
        _doll = new Klippdocka("t_barare");
        _doll.SetPhase(person.Id * 0.377f);
        AddChild(_doll);
    }

    /// <summary>Tillståndet, genom WorldView. Vyn läser det bara.</summary>
    private GameState? State
    {
        get
        {
            if (_state is not null) return _state;
            for (var n = GetParent(); n is not null; n = n.GetParent())
                if (n is WorldView world) return _state = world.Match.State;
            return null;
        }
    }

    private void UpdateFigure(GameState state)
    {
        string prefix = state.Players[Person.Owner].Faction == Faction.Storgarden ? "s_" : "t_";
        string key = $"{prefix}{(int)Person.Role}{Person.Unit}";
        if (key == _figureKey) return;
        _figureKey = key;
        string figure = FigureFor(prefix);
        _doll.SetFigure(figure);
        _doll.Scale = Vector2.One * ScaleOf(figure);
        _strikeTimer = Person.StrikeTimer;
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

    /// <summary>Soldater som trängs på samma ruta ställs upp tre i bredd, så att en grupp syns som en grupp.</summary>
    private Vector2 WantedOffset(GameState state)
    {
        bool hammering = IsHammering(Person);
        // De som väntar på arbete ställer sig glest över rutan i stället för i en klunga.
        if (Person.Job == PersonJob.Idle && !Person.IsMoving) return _spread * 3.2f;
        if (Person.Role != PersonRole.Soldier && !hammering) return _spread;
        int before = 0, count = 0;
        foreach (var p in state.People)
        {
            if (p.Inside || p.Tile != Person.Tile || (hammering ? !IsHammering(p) : p.Role != PersonRole.Soldier)) continue;
            count++;
            if (p.Id < Person.Id) before++;
        }
        // Byggarna står på var sin sida om det de hamrar på
        if (hammering) return new Vector2((before % 2 == 0 ? -1 : 1) * (24 + before / 2 * 22), before / 2 * 6);
        if (count <= 1) return _spread * 0.5f;
        int row = before / 3, inRow = Mathf.Min(3, count - row * 3), rows = (count + 2) / 3;
        return new Vector2((before % 3 - (inRow - 1) / 2f) * 30 + row % 2 * 10, (row - (rows - 1) / 2f) * 22 + before % 3 * 4);
    }

    public void Sync(bool snap)
    {
        var state = State;
        var sim = SimPosition();
        var before = _offset;
        if (state is not null) _offset = snap ? WantedOffset(state) : _offset.MoveToward(WantedOffset(state), 5);
        var move = snap ? Vector2.Zero : sim - _lastSim;
        _lastSim = sim;
        _from = snap ? sim + _offset : _to;
        _to = sim + _offset;
        if (snap) Position = _drawn = _to;
        Visible = !Person.Inside;
        if (state is null) return;

        UpdateFigure(state);
        if (Person.Carrying != _carrying)
        {
            _carrying = Person.Carrying;
            _doll.SetGood(_carrying >= 0 ? _data.Goods[_carrying].Id : null);
        }
        var group = GroupOf(state);
        _doll.SetFlag(group is not null && group.Members.Count > 1 && group.Members[0] == Person.Id ? PlayerColors[Person.Owner % PlayerColors.Length] : null);
        _doll.SetMedal(Person.Medal);

        // Att gå till sin plats på rutan är också att gå.
        if (move.LengthSquared() <= 0.01f && !snap) move = _offset - before;
        bool walking = move.LengthSquared() > 0.01f || Person.StepProgress < Person.StepTotal;
        if (walking) _doll.Face(move);
        else FaceStanding(state, group);
        ChooseMotion(state, group, walking);

        // Klockan mellan slagen börjar om när simuleringen har slagit.
        if (Person.StrikeTimer > _strikeTimer) _doll.Strike();
        _strikeTimer = Person.StrikeTimer;
    }

    private Group? GroupOf(GameState state) =>
        Person.Group >= 0 && Person.Group < state.Groups.Count ? state.Groups[Person.Group] : null;

    /// <summary>En soldat tittar på sin fiende, annars dit gruppen är vänd.</summary>
    private void FaceStanding(GameState state, Group? group)
    {
        if (Person.Job == PersonJob.Gathering) FaceWater(state.Map);
        if (IsHammering(Person)) _doll.Face(new Vector2(-_offset.X, 0));
        if (Person.Role != PersonRole.Soldier) return;
        if (Person.Foe >= 0)
        {
            foreach (var p in state.People)
            {
                if (p.Id != Person.Foe) continue;
                _doll.Face(WorldView.TileCenter(p.Tile) - WorldView.TileCenter(Person.Tile));
                return;
            }
        }
        if (Person.FoeBuilding >= 0)
        {
            _doll.Face(WorldView.TileCenter(state.Buildings[Person.FoeBuilding].Origin) - WorldView.TileCenter(Person.Tile));
            return;
        }
        if (group is null) return;
        var (x, y) = Group.Directions[group.Facing];
        _doll.Face(new Vector2(x, y));
    }

    /// <summary>Fiskaren står på stranden och ska kasta ut i sjön, inte dit hen senast gick.</summary>
    private void FaceWater(GameMap map)
    {
        foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
        {
            var p = new TilePoint(Person.Tile.X + dx, Person.Tile.Y + dy);
            if (!map.Inside(p) || map.TerrainAt(p) != Terrain.Water) continue;
            _doll.Face(new Vector2(dx, dy));
            return;
        }
    }

    private void ChooseMotion(GameState state, Group? group, bool walking)
    {
        if (Person.Job == PersonJob.ToHome)
        {
            _doll.Play("ge_upp");
            return;
        }
        if (walking)
        {
            _doll.Walk();
            return;
        }
        switch (Person.Job)
        {
            case PersonJob.Resting:
                _doll.Play("sur");
                break;
            case PersonJob.Building or PersonJob.Repairing:
                _doll.Play("hamra");
                break;
            case PersonJob.Treading:
                _doll.Play("stampa");
                break;
            case PersonJob.AtWork or PersonJob.Gathering:
                _doll.Work();
                break;
            case PersonJob.Soldiering when group is not null && group.StillUntil > state.TickCount && DrinksCoffee():
                // Kafferasten: den som fått sin kopp dricker, den som väntar (eller blev utan) surar.
                _doll.Play(state.IsCoffeeBreak && !Person.CoffeeDue ? "fika" : "sur");
                break;
            default:
                _doll.Rest();
                break;
        }
    }

    private bool DrinksCoffee()
    {
        var u = _data.Units[Person.Unit];
        return u.Recruits > 0 && !u.Hero && !u.Server && !u.Vehicle && u.Range < 8;
    }

    public void Interpolate(float alpha)
    {
        // Speltiden i vyn: i dubbel fart går figurerna dubbelt så fort, i paus står de still.
        if (!Visible) return;
        float seconds = Mathf.Min((float)GetProcessDeltaTime(), 0.25f);
        Position = _from.Lerp(_to, alpha);
        float speed = GetParent()?.GetParent() is WorldView world ? world.Match.Speed : 1;
        _doll.Advance(seconds * speed, Position.DistanceTo(_drawn) * Stride);
        _drawn = Position;
    }
}
