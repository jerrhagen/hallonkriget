using System;
using Hallonkriget.Sim;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.View;

/// <summary>
/// Hållningen hos den som står still med en fiende så nära att det går att storma (storm i data/units.json, åtta rutor). Den säger bara
/// det som är sant just då:
///
/// - Högaffelgardet och Ångpiskan tar emot den som stormar rakt på dem (GameState.IsBraced), och det ska synas innan någon springer:
///   gaffeln fälls framåt, och Ångpiskan får upp ångan medan han bakom tar spjärn.
/// - De som själva kan storma är på sin vakt: räfsan lyfts ur backen, ryttaren sänker lansen halvvägs och suggan krafsar, och cyklisten
///   lutar sig över styret med ena foten på en hög trampa.
///
/// Hemma på gården står de som vanligt. De som skjuter har ingen egen hållning: ser de någon inom skotthåll skjuter de, och annars ska
/// de inte se ut att sikta.
/// </summary>
public partial class PersonView
{
    /// <summary>Rörelserna: art/people/stridsrorelser.py och art/animals. Ett redskap eller ett ekipage som saknar en står som vanligt.</summary>
    private const string Lowered = "beredd_falld_lock", FullSteam = "tar_emot", Alert = "vaken";

    /// <summary>Hållningen det här ticket, eller null för den som står som vanligt.</summary>
    private string? _stance;

    /// <summary>
    /// Den som redan har fällt gaffeln står kvar på sin fläck tills det smäller. Annars skulle ledet flytta sig till stridens platser
    /// (BattleOrder), och resa gafflarna, just när den som stormar är framme.
    /// </summary>
    private bool HoldsGround => _stance == Lowered && _doll.Playing == Lowered;

    /// <summary>Kommer figuren ur en hållning som ska släppas mjukt?</summary>
    private bool LeavesStance => _doll.Playing is Lowered or FullSteam or Alert;

    /// <summary>
    /// Vilken hållning? Beror bara på simuleringen och på vad den som tittar ser: en fiende som inte syns får inte röjas av att
    /// gaffeln åker ner.
    /// </summary>
    private string? StanceFor(GameState state)
    {
        if (Person.Unit < 0 || Person.Job != PersonJob.Soldiering || Person.FoeBuilding >= 0) return null;
        var u = _data.Units[Person.Unit];
        string stance;
        if (u.Braces)
        {
            stance = _doll.HasShield ? Lowered : FullSteam;
            if (!_doll.Can(stance) || !state.IsBraced(Person)) return null;
        }
        else
        {
            stance = Alert;
            if (u.Storm <= 0 || Person.WindedTicks > 0 || Person.StepProgress < Person.StepTotal || !_doll.Can(stance)) return null;
        }
        return SeesFoeWithin(state, _data.Combat.Storm.Reach) ? stance : null;
    }

    private bool SeesFoeWithin(GameState state, int reach)
    {
        // Den hen redan har siktet på är oftast nära, och då behöver ingen leta
        if (Person.Foe >= 0 && _world.PersonById(Person.Foe) is { } foe && IsNearFoe(foe)) return true;
        foreach (var q in state.People)
            if (IsNearFoe(q)) return true;
        return false;

        bool IsNearFoe(Person q) =>
            q.Role == PersonRole.Soldier && !q.Inside && q.Job is not (PersonJob.ToHome or PersonJob.Resting) && state.AreEnemies(q.Owner, Person.Owner)
            && Math.Max(Math.Abs(q.Tile.X - Person.Tile.X), Math.Abs(q.Tile.Y - Person.Tile.Y)) <= reach && _world.Eyes.Sees(q);
    }
}
