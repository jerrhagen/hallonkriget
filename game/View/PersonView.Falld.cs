using Hallonkriget.Sim;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.View;

/// <summary>
/// Hållningen hos den som står still med en fiende så nära att det går att storma (storm i data/units.json, åtta rutor). Den säger bara
/// det som är sant just då:
///
/// - Högaffelgardet och Ångpiskan tar emot den som stormar rakt på dem (GameState.IsBraced), och det ska synas innan någon springer:
///   gaffeln fälls framåt, och Ångpiskan får upp ångan medan han bakom tar spjärn.
/// - De som själva kan storma just nu är på sin vakt (GameState.IsPoised, som säger nej medan gruppen vilar efter en stormning eller
///   har rast): räfsan lyfts ur backen, ryttaren sänker lansen halvvägs och suggan krafsar, och cyklisten lutar sig över styret med
///   ena foten på en hög trampa.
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
        bool braces = _data.Units[Person.Unit].Braces;
        string stance = !braces ? Alert : _doll.HasShield ? Lowered : FullSteam;
        if (!_doll.Can(stance) || !(braces ? state.IsBraced(Person) : state.IsPoised(Person))) return null;
        // Den som har en fiende intill sig slåss, och stormar inte
        if (!braces && _world.Muster.HasFoeNear(state, Person, 1, _world.Eyes)) return null;
        return _world.Muster.HasFoeNear(state, Person, _data.Combat.Storm.Reach, _world.Eyes) ? stance : null;
    }
}
