using System;
using Godot;
using Hallonkriget.Game.Audio;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;
using Hallonkriget.Sim.Places;

namespace Hallonkriget.Game.View;

/// <summary>
/// Det bara Algot och Holger gör, i en match med platser: hissar vimpeln, slåss med käppen när skotten är slut, och använder sina
/// egenskaper och det de har i fickan. Rörelserna är ritade i art/people/gubbarna.py och sakerna i handen i art/platser/saker.py.
///
/// Reglerna säger att något hände (AbilityUsed och PocketUsed), och här väljs rörelsen efter vilken regel det är (TrickKind), aldrig
/// efter ett nummer i listan. Det som hörs och syns kommer på bildrutan där det händer (tecknen i rörelsen). Går han vidare innan dess
/// kommer det ändå: det har ju hänt.
/// </summary>
public partial class PersonView
{
    /// <summary>Så långt från linan står han som drar i den, i världspixlar.</summary>
    private const float FromLine = 25;

    private Landmark? _hoists;
    private HeroTrick? _due;
    private int _playsUntil = -1, _builtAt = -1000;

    /// <summary>
    /// Så många tick vevar han upp stenen på vedmangeln, och så länge står han sedan en bit ifrån om han stannar: så länge
    /// mangeln går, så att den inte skymmer honom när den vänder sig. Mangeln vevar klart utan
    /// honom, så han går vidare så fort han får en order.
    /// </summary>
    private const int Winds = 25, Admires = 575;

    /// <summary>Så långt undan kliver han när han har släppt veven, i världspixlar.</summary>
    private static readonly Vector2 OutOfItsWay = new(-30, 8);

    private bool _winds;
    private TilePoint _builtOn;

    /// <summary>Åt vilket håll mangeln ställdes upp, 1 eller -1. Han står bakom den.</summary>
    private float _mangleSide = 1;

    /// <summary>Vevar upp stenen när han står still. Var han mitt i ett steg när mangeln kom upp hakar han i där veven är då.</summary>
    private void StartWinding()
    {
        int late = State.TickCount - _builtAt;
        if (_winds || late < 0 || late > Winds * 2 / 3 || Person.Tile != _builtOn || !_doll.Can("vevar_mangel")) return;
        _winds = true;
        _doll.Face(new Vector2(_mangleSide, 0));
        Show("vevar_mangel", late * 12 / GameState.TicksPerSecond);
    }

    /// <summary>Vevar han upp stenen just nu? Då gör han inget annat.</summary>
    private bool IsWinding => _builtAt >= 0 && State.TickCount < _builtAt + Winds && _doll.Motion == "vevar_mangel";

    /// <summary>Står han kvar bredvid mangeln han byggde nyss?</summary>
    private bool StandsBack => State.TickCount is var now && now >= _builtAt + Winds && now < _builtAt + Winds + Admires && Person.Tile == _builtOn && !Person.IsMoving && FoeTiles > 1;
    private bool _canes;

    private bool IsHeroHere => State.PlaceRule == PlaceRule.Places && _world.IsHero(Person);

    /// <summary>Slår han när skotten är slut? Käppen är framme då, utom uppe i tornet, där han laddar om bössan i ett kör.</summary>
    private bool Canes => _canes || IsHeroHere && Person.Shots == 0;

    /// <summary>Platsen där han står och hissar just nu, eller null.</summary>
    private Landmark? HoistsAt()
    {
        if (_world.Landmarks.Count == 0 || !_world.IsHero(Person) || Person.IsMoving || Person.StepProgress < Person.StepTotal || Person.Foe >= 0) return null;
        foreach (var l in _world.Landmarks)
            if (l.Hoisting is not null && l.Place.Taker == Person.Owner && Math.Max(Math.Abs(l.Place.Tile.X - Person.Tile.X), Math.Abs(l.Place.Tile.Y - Person.Tile.Y)) <= _data.Places!.TakeRadius) return l;
        return null;
    }

    /// <summary>Där han står när han drar i linan: på den sida av stången som vetter bort från platsen, så att inget räcke skymmer honom.</summary>
    private Vector2 AtLine(Landmark place) => place.LineAt + new Vector2(place.LineAt.X < WorldView.TileCenter(place.Place.Tile).X ? -FromLine : FromLine, 3);

    /// <summary>Efter varje tick, innan platsen och rörelsen väljs.</summary>
    private void SyncHero()
    {
        if (!IsHeroHere) return;
        _hoists = HoistsAt();
        if (_playsUntil > State.TickCount && Visible) Audio.GameAudio.Accordion(Position);
        bool canes = Person.Unit >= 0 && Person.Shots == 0 && State.TowerOf(Person) is null;
        if (canes == _canes) return;
        _canes = canes;
        if (canes) _doll.TakeUp(PlaceArt.Held("kapp"));
        else _doll.TakeOwnTool();
        _doll.KeepsTool = canes;
    }

    /// <summary>Linan går från toppen av stången genom händerna och ner. Varje bildruta, så att den följer dem.</summary>
    private void HoldLine()
    {
        if (_hoists is not { } place || _doll.Motion != "hissa_vimpel" || !_doll.OnScreen) return;
        if (_doll.Joint("verktyg") is not { } front || _doll.Joint("andra") is not { } back) return;
        var feet = Lay.Point(Position);
        place.Hold(feet + _doll.Transform * front, feet + _doll.Transform * back);
    }

    /// <summary>Han hissade vimpeln: hatten i luften, om han fortfarande står där.</summary>
    public void Hoisted()
    {
        if (!Visible || Person.IsMoving || Person.Foe >= 0) return;
        foreach (var motion in new[] { "seger_mossa_axel", "heja" })
        {
            if (!_doll.Can(motion)) continue;
            Show(motion);
            return;
        }
    }

    // ---- Egenskaperna och det han har i fickan ----

    private static string MotionOf(TrickKind kind) => kind switch
    {
        TrickKind.LineUp => "ringa",
        TrickKind.Charge => "blasa",
        TrickKind.Cheer => "bjuder_termos",
        TrickKind.Eat => "ater_abborre",
        TrickKind.Scare => "kastar_smallare",
        _ => "spelar_dragspel",
    };

    /// <summary>Han använde en egenskap, eller saken i fickan.</summary>
    public void Use(HeroTrick what)
    {
        if (!Visible) return;
        if (what.Kind == TrickKind.Hurry)
        {
            _playsUntil = State.TickCount + what.Ticks;
            return;
        }
        if (what.Kind == TrickKind.Sling)
        {
            (_builtAt, _winds, _builtOn, _mangleSide) = (State.TickCount, false, Person.Tile, Mangle.SideFor(_world, Person.Owner, Person.Tile));
            return;
        }
        _due = what;
        string motion = MotionOf(what.Kind);
        if (Person.IsMoving || Person.StepProgress < Person.StepTotal || !_doll.Can(motion))
        {
            TakesHold();
            return;
        }
        // Rörelserna är ritade från sidan: mot fienden, om det är hen det gäller
        if (what.Kind is TrickKind.LineUp or TrickKind.Charge or TrickKind.Scare && NearestFoe(12) is { } foe) _doll.Face(new Vector2(foe.X >= _to.X ? 1 : -1, 0));
        Show(motion);
    }

    /// <summary>Där den närmaste fienden som syns är, eller null.</summary>
    private Vector2? NearestFoe(int tiles)
    {
        Vector2? nearest = null;
        float least = tiles * WorldView.Tile;
        foreach (var p in _world.People)
        {
            if (!p.Visible || p.Person.Unit < 0 || !State.AreEnemies(p.Person.Owner, Person.Owner) || p._to.DistanceTo(_to) is var far && far >= least) continue;
            (nearest, least) = (p._to, p._to.DistanceTo(_to));
        }
        return nearest;
    }

    /// <summary>Tecknet i rörelsen: "klang", "blas", "hall", "tugga" och "kast". Svarar om det var ett av gubbens.</summary>
    private bool HeroCue(string name)
    {
        switch (name)
        {
            case "klang":
                for (int side = -1; side <= 1; side += 2) _world.Effects.Call("klang", Position + new Vector2(Heading * 12 + side * 24, 0), Tall * 1.08f, side);
                HearHero("skolklocka");
                _due = null;
                return true;
            case "blas" or "hall" or "kast":
                TakesHold();
                return true;
            case "tugga":
                _world.Effects.Seeds(Position + Ahead(-4), Tall * 0.72f, Heading);
                HearHero("tugga");
                _due = null;
                return true;
        }
        return false;
    }

    /// <summary>Det som syns när egenskapen verkar.</summary>
    private void TakesHold()
    {
        if (_due is not { } what) return;
        _due = null;
        switch (what.Kind)
        {
            case TrickKind.LineUp:
                for (int side = -1; side <= 1; side += 2) _world.Effects.Call("klang", Position + new Vector2(Heading * 12 + side * 24, 0), Tall * 1.08f, side);
                HearHero("skolklocka");
                foreach (var p in _world.People)
                    if (p.Visible && p.Person.Pause == PauseKind.LinedUp) _world.Effects.Float("skrack", p._to, p.Tall + 2, 0.8f, 0);
                break;
            case TrickKind.Charge:
                _world.Effects.Call("visselton", Position + Ahead(12), Tall * 0.84f, Heading, 1.2f, 0.75f);
                HearHero("visselpipa");
                break;
            case TrickKind.Cheer:
                _world.Effects.Steam(Position + Ahead(24), Tall * 0.55f);
                HearHero("termos");
                // De som fick en kopp: det ryker om dem också
                foreach (var p in _world.People)
                    if (p != this && p.Visible && p.Person.Owner == Person.Owner && p.Person.Unit >= 0 && Math.Max(Math.Abs(p.Person.Tile.X - Person.Tile.X), Math.Abs(p.Person.Tile.Y - Person.Tile.Y)) <= what.Radius)
                        p.Warmed();
                break;
            case TrickKind.Scare:
                var spot = NearestFoe(what.Radius) is { } foe ? foe.Lerp(Position, 0.35f) : Position + new Vector2(Heading * 130, 10);
                HearHero("stubin");
                _world.Effects.Toss("hand_smallarpase", Position + Ahead(18), Tall * 0.7f, spot, () => _world.Effects.Crackers(spot, 11, at => Audio.GameAudio.Hear("smallare", at)));
                break;
        }
    }

    /// <summary>Hörs svagt också utanför bilden när det är spelarens egen gubbe.</summary>
    private void HearHero(string name) => Audio.GameAudio.Hear(name, Position, own: Person.Owner == _world.Match.LocalPlayer);

    /// <summary>Fick en kopp ur Holgers termos.</summary>
    private void Warmed()
    {
        _world.Effects.Steam(_to + new Vector2(Heading * 12, 0), Tall * 0.5f);
        _world.Effects.Float("not", _to, Tall + 4);
    }

    /// <summary>Drar i linan eller spelar. Svarar om rörelsen är vald.</summary>
    private bool HeroMotion(GameState state, bool walking)
    {
        if (_playsUntil > state.TickCount && (state.TickCount + Person.Id * 5) % 8 == 0) _world.Effects.Float("not", _to + new Vector2(Heading * 16, 0), Tall + 4);
        if (walking) return false;
        string? motion = _hoists is not null ? "hissa_vimpel" : _playsUntil > state.TickCount && Person.Foe < 0 ? "spelar_dragspel" : null;
        if (motion is null || !_doll.Can(motion)) return false;
        _doll.Play(motion);
        return true;
    }

    /// <summary>Vänd mot linan, eller åt sidan med dragspelet. Svarar om hållet är valt.</summary>
    private bool FaceAsHero(GameState state)
    {
        if (_hoists is { } place) _doll.Face(new Vector2(place.LineAt.X - _to.X, 0));
        else if (IsWinding || state.TickCount - _builtAt < 2 * Winds && Person.Foe < 0 && !Person.IsMoving) _doll.Face(new Vector2(_mangleSide, 0));
        else if (_playsUntil > state.TickCount && Person.Foe < 0) _doll.Face(new Vector2(Heading, 0));
        // Käppslaget är ritat från sidan: åt det håll fienden syns, också när hen står på rutan rakt ovanför
        else if (Canes && Person.Foe >= 0 && _world.ViewOf(Person.Foe) is { } foe) _doll.Face(new Vector2(foe.Position.X < Position.X ? -1 : 1, 0));
        else return false;
        return true;
    }
}
