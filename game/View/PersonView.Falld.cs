using System;
using Hallonkriget.Sim;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.View;

/// <summary>
/// Den fällda gaffeln. Högaffelgardet som står still tar emot den som stormar rakt på det (GameState.IsBraced), och det ska synas
/// innan någon springer: gaffeln fälls framåt när en fiende är så nära att den kan storma. Hemma på gården står de som vanligt.
/// Ångpiskan tar också emot, men den är en maskin och har ingen egen hållning för det.
/// </summary>
public partial class PersonView
{
    private const string Lowered = "beredd_falld_lock";

    /// <summary>Ska gaffeln vara fälld det här ticket?</summary>
    private bool _lowers;

    /// <summary>
    /// Den som redan har fällt gaffeln står kvar på sin fläck tills det smäller. Annars skulle ledet flytta sig till stridens platser
    /// (BattleOrder), och resa gafflarna, just när den som stormar är framme.
    /// </summary>
    private bool HoldsGround => _lowers && _doll.Playing == Lowered;

    /// <summary>
    /// Ska gaffeln vara fälld? Beror bara på simuleringen och på vad den som tittar ser: en fiende som inte syns får inte röjas av att
    /// gaffeln åker ner.
    /// </summary>
    private bool LowersFork(GameState state)
    {
        if (Person.Unit < 0 || !_data.Units[Person.Unit].Braces || Person.Job != PersonJob.Soldiering || Person.FoeBuilding >= 0) return false;
        if (!_doll.Can(Lowered) || !_doll.HasShield || !state.IsBraced(Person)) return false;
        int reach = _data.Combat.Storm.Reach;
        foreach (var q in state.People)
        {
            if (q.Role != PersonRole.Soldier || q.Inside || q.Job is PersonJob.ToHome or PersonJob.Resting || !state.AreEnemies(q.Owner, Person.Owner)) continue;
            if (Math.Max(Math.Abs(q.Tile.X - Person.Tile.X), Math.Abs(q.Tile.Y - Person.Tile.Y)) <= reach && _world.Eyes.Sees(q)) return true;
        }
        return false;
    }
}
