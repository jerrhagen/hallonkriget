using System;
using Godot;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.View;

/// <summary>
/// Cykelkåren stormar på cykeln med räfsan fälld, men ingen slåss från en sadel. Kommer fienden inpå kliver cyklisten av, ställer cykeln
/// på stödet, tar räfsan från ramen och slåss till fots som Räfsbrigaden. När det är över, eller när gruppen ska vidare, springer hen
/// tillbaka och sitter upp.
///
/// Simuleringen vet ingenting om det här: för den är cyklisten en och samma soldat hela tiden. Allt räknas i tick och ur simuleringen,
/// så att hjulspåren slutar och börjar på samma ställe hos alla. Den som har klivit av har inget ekipage (_wagon är null), och då är
/// hen en soldat som alla andra.
/// </summary>
public partial class PersonView
{
    private enum Ride { Up, Off, Foot, On }

    /// <summary>Så många tick tar rörelserna kliver_av, hoppar_av och kliver_pa (art/people/pa_cykeln.py).</summary>
    private const int StepsOff = 11, JumpsOff = 8, StepsOn = 11;

    /// <summary>Från cykelns mitt till sadeln, i figurens mått: SADEL i art/animals/armedjur.py.</summary>
    private const float Seat = -17;

    private Ride _ride;

    /// <summary>När av- eller påstigningen började, när hen senast stormade, när räfsan senast stöttes fram från sadeln, och hur många tick i följd hen har velat byta.</summary>
    private int _rideAt, _stormAt = -100, _thrustAt = -100, _wished;

    /// <summary>Har hen räfsan fälld på cykeln? Hoppade hen av med den i handen? Och är hen på väg upp på sadeln, eller bara på väg till cykeln?</summary>
    private bool _couched, _jumped, _mounts;

    private Runaway? _bike;
    private Wagon.Pose _parked;
    private Vector2 _beside;

    /// <summary>Har cyklisten klivit av? Då tar hen lika mycket plats som en fotsoldat, och har ingen klocka att ringa i.</summary>
    public bool Afoot => _ride != Ride.Up;

    /// <summary>Kliver av eller på, eller springer till sin cykel. Då bestämmer cykeln var hen är.</summary>
    private bool Bestrides => _ride is Ride.Off or Ride.On;

    private static bool Cycles(UnitDef u) => Wagon.Of(u.Id) is { One: true };

    /// <summary>Marken under sadeln på cykeln som står.</summary>
    private Vector2 Saddle => _parked.At + Wagon.Along(_parked.Way) * (Seat * _size);

    /// <summary>Ett tick: ska hen av eller på?</summary>
    private void Cycle(GameState state, bool snap)
    {
        if (_unit < 0 || Person.Unit != _unit || !Cycles(_data.Units[_unit]) || Quitting) return;
        if (snap || Person.Inside)
        {
            if (Afoot) SitUp();
            return;
        }
        int since = state.TickCount - _rideAt;
        switch (_ride)
        {
            case Ride.Up:
                _wished = WantsDown() ? _wished + 1 : 0;
                if (Person.StormTicks > 0) (_stormAt, _couched) = (state.TickCount, true);
                else if (_wished == 0 && state.TickCount - _stormAt > 15) _couched = false;
                // Den som stormar kör ända fram, och stöten görs färdig först
                _wagon!.Brakes = _wished > 1 && state.TickCount - _thrustAt > 3 && (state.TickCount - _stormAt > 10 || _wished > 8 || FoeView is { } foe && _to.DistanceTo(foe._to) < 96);
                if (_wished > 0 && state.TickCount - _thrustAt >= 6 && (_wagon.Speed < 20 || _wished > 18)) StepOff(state, _couched);
                break;
            case Ride.Off when since >= (_jumped ? JumpsOff : StepsOff):
                (_ride, _wished) = (Ride.Foot, 0);
                // Simuleringen kan ha slagit medan hen klev av: slaget kommer nu
                if (_onHit is not null) _doll.Strike(Variant);
                break;
            case Ride.Foot:
                _wished = WantsUp() ? _wished + 1 : 0;
                // Slaget görs färdigt först, räknat i tick: figurens egen klocka går olika fort hos olika spelare
                if (_wished < 5 || state.TickCount - _struckAt < 8) break;
                (_ride, _mounts, _wished) = (Ride.On, false, 0);
                break;
            case Ride.On when _mounts:
                if (since >= StepsOn) SitUp();
                break;
            case Ride.On:
                if (WantsDown()) (_ride, _wished) = (Ride.Foot, 0);
                else if (_to.DistanceTo(Saddle + _beside) > 1) _wished = 0;
                // Vänder sig mot styret, och sedan upp
                else if (++_wished > 3)
                {
                    (_mounts, _rideAt) = (true, state.TickCount);
                    _doll.StopGesture();
                    _doll.TurnLikeRider(_bike!.Doll);
                    _doll.PlayOnce("kliver_pa");
                }
                break;
        }
    }

    /// <summary>
    /// Simuleringen har slagit. Svarar ja när slaget får vänta tills hen står på marken: från sadeln stöter hen bara i stormningens fart.
    /// </summary>
    private bool WaitsToStrike(GameState state)
    {
        if (_ride == Ride.Off) return true;
        if (_ride != Ride.Up || !Cycles(_data.Units[_unit])) return false;
        if (state.TickCount - _stormAt > 10) return true;
        _thrustAt = state.TickCount;
        return false;
    }

    private PersonView? FoeView => Person.Foe >= 0 ? _world.ViewOf(Person.Foe) : null;

    /// <summary>Så många rutor bort är den hen slåss med, eller långt bort om det inte är någon.</summary>
    private int FoeTiles => Person.Foe >= 0 && _world.PersonById(Person.Foe) is { } foe
        ? Math.Max(Math.Abs(foe.Tile.X - Person.Tile.X), Math.Abs(foe.Tile.Y - Person.Tile.Y)) : int.MaxValue;

    /// <summary>
    /// Av två rutor före fienden: då står cykeln bakom hen när de slåss, och inte mitt i striden. Den som bara stormar kör ända fram.
    /// </summary>
    private bool WantsDown() =>
        Person.Job == PersonJob.Soldiering && Person.StormTicks == 0
        && (FoeTiles <= 2 || Person.FoeBuilding >= 0 && Person.StrikeTimer > 0 && Person.StepProgress >= Person.StepTotal);

    /// <summary>Upp när ingen är nära och det har varit lugnt en liten stund, eller när gruppen redan är på väg.</summary>
    private bool WantsUp() =>
        Person.Job != PersonJob.Soldiering || Person.FoeBuilding < 0 && FoeTiles > 3 && (Person.IsMoving || Person.CombatTicks < _data.Combat.StrikeTicks + 6);

    /// <summary>Kliver av. armed: hen har räfsan i handen sedan stormningen. Cykeln blir stående på stödet precis som den stod.</summary>
    private void StepOff(GameState state, bool armed)
    {
        (_ride, _rideAt, _jumped, _couched, _wished) = (Ride.Off, state.TickCount, armed, false, 0);
        _parked = _wagon!.Now;
        LiftWheels();
        _doll.Transform = _wagon.Stand(_parked, _doll.Shown);
        _wagon = null;
        _bike = _world.Park(_doll.Figure.Name, _parked.At, _doll);
        _bike.HasTool = !armed;
        // Av på den sida som är närmast oss. Rakt framifrån och bakifrån är det cykelns högra, där räfsan sitter.
        var way = _parked.Way;
        var side = _doll.Mirrored ? new Vector2(way.Y, -way.X) : new Vector2(-way.Y, way.X);
        _beside = side * new Vector2(24, 15);
        _doll.BecomeRider();
        _dollAt = Vector2.Zero;
        _doll.Transform = new Transform2D(0, Vector2.One * _size, 0, _dollAt);
        _drawn = _from = _to = Saddle;
        _doll.PlayOnce(armed ? "hoppar_av" : "kliver_av");
        Audio.GameAudio.Hear("cykelstod", Position, Audio.SoundKind.Combat);
    }

    /// <summary>Sitter på sadeln igen, och cykeln rullar därifrån den stod.</summary>
    private void SitUp()
    {
        _doll.SetFigure(FigureFor("s_"));
        if (_bike is not null)
        {
            _doll.FaceLike(_bike.Doll);
            _world.PickUp(_bike);
        }
        (_ride, _bike, _wished, _mounts) = (Ride.Up, null, 0, false);
        GetWheels(_parked.At, _parked.Way);
        _drawn = _parked.At;
    }

    /// <summary>Var hen är medan hen kliver av eller på, eller springer till cykeln.</summary>
    private Vector2 AtBike(GameState state)
    {
        float since = state.TickCount - _rideAt + 1;
        if (_ride == Ride.Off) return Saddle + _beside * Mathf.SmoothStep(1, _jumped ? 5 : 7, since);
        if (_mounts) return Saddle + _beside * Mathf.SmoothStep(StepsOn - 1, StepsOn - 7, since);
        return _to.MoveToward(Saddle + _beside, 16);
    }

    /// <summary>Handen tar räfsan från ramen.</summary>
    private void TakeTool()
    {
        if (_ride != Ride.Off || _bike is null) return;
        _bike.HasTool = false;
        Audio.GameAudio.Hear("rafsa_ur", Position, Audio.SoundKind.Combat);
    }

    /// <summary>Räfsan ligger på ramen igen.</summary>
    private void PutToolBack()
    {
        _bike!.HasTool = true;
        Audio.GameAudio.Hear("rafsa_ur", Position, Audio.SoundKind.Work);
    }

    /// <summary>
    /// Har fått nog. Den som satt på sadeln kliver av, låter cykeln stå och går. Den som redan står på marken slänger räfsan som alla
    /// andra, och cykeln står där den ställdes. Svarar hur många tick det tar innan hen går, eller null för den som ska slänga räfsan.
    /// </summary>
    private int? LeaveBike(GameState state)
    {
        bool rode = _wagon is not null;
        if (rode) StepOff(state, armed: false);
        _bike?.Leave();
        _bike = null;
        if (!rode)
        {
            _ride = Ride.Foot;
            return null;
        }
        // Räfsan får sitta kvar på ramen: hen har gått innan handen når den
        _unit = -1;
        return 6;
    }
}
