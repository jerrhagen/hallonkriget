using System.Collections.Generic;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim;

/// <summary>
/// Husen som står när matchen börjar. Snabbstart: en gård som redan går runt (data/snabbstart.json). Vanlig start: det
/// som skiljer lägren åt, Torpets höns och rosteri och Storgårdens ko och mjölkpall (data/start.json), på en karta som har
/// en granne. Husen ställs ut av samma kod som datorspelaren använder, så att det fungerar på alla kartor och blir
/// spegelvänt i öster. Alla i matchen får det, också datorn, som räknar av husen mot sin byggordning.
/// </summary>
public sealed partial class GameState
{
    private QuickStartDef? QuickStartOf(MatchSetup setup, int player)
    {
        if (setup.Mission is not null) return null;
        var faction = setup.Players[player].Faction;
        return setup.Start == MatchStart.Quick ? Data.QuickStartFor(faction) : setup.Map is { Starts.Length: > 1 } ? Data.StartFor(faction) : null;
    }

    /// <summary>Husen, arbetarna och stigarna. Stugan står redan, och bärarna och hantlangarna med den.</summary>
    private void SetUpQuickStart(byte player, QuickStartDef quick)
    {
        if (HomeOf(player) is not { } home) return;
        foreach (var house in quick.Houses)
        {
            var def = Data.Buildings[house.Building];
            // På en karta utan plats för huset, eller utan vatten till fiskeboden, får gården klara sig utan.
            if (FindSpot(player, def, home, house.Recipe) is not { } spot) continue;
            var b = AddBuilding(player, def, spot);
            b.CompleteAtOnce(house.Stock);
            LevelAtOnce(b);
            foreach (var a in house.Input)
                for (int i = 0; i < a.Count; i++) b.PutInput(a.Good);
            if (house.Recipe >= 0) b.SelectRecipe(house.Recipe);
            if (def.Worker is { } job)
            {
                var worker = SpawnProfession(player, Data.Professions[Data.ProfessionIndex(job)], b.Entrance);
                b.WorkerId = worker.Id;
            }
            SowField(b);
            foreach (var t in PathHome(b))
            {
                Map.SetPath(t, PathState.Trodden);
                Map.SetOwner(t, player);
            }
        }
        if (Start == MatchStart.Quick) SpreadHunger(player);
        // Vakten går ut genom dörren och ställer sig bredvid gubben, som den som kommer ur logen.
        foreach (var g in quick.Guard)
            for (int i = 0; i < g.Count; i++) MakeSoldier(SpawnPerson(player, PersonRole.Soldier, home.Entrance), Data.Units[g.Unit], null);
        // Följet är ingen vakt: det räknas inte bland soldaterna och minskar aldrig.
        foreach (var g in quick.Guard) if (!Data.Units[g.Unit].Retinue) _players[player].Watch += g.Count;
        if (_computers[player] is { } ai) _computers[player] = new ComputerState { Inherited = CountBuildings(player), Grudges = ai.Grudges, Taste = ai.Taste };
    }

    /// <summary>Åkern har varit i bruk ett tag: raderna har kommit olika långt.</summary>
    private void SowField(Building b)
    {
        int n = 0;
        foreach (var p in Building.FieldTiles(b.Def, b.Origin))
            Map.SetCrop(p, (n++ % 3) switch { 0 => CropStage.Ripe, 1 => CropStage.Growing, _ => CropStage.Sown }, IntMath.Max(0, b.SelectedRecipe));
    }

    /// <summary>Folket är olika hungrigt, jämnt spritt från mätt till nästan hungrig, så att alla inte går till kafferepet samtidigt.</summary>
    private void SpreadHunger(byte player)
    {
        var own = new List<Person>();
        foreach (var p in _people) if (p.Owner == player && p.Unit < 0) own.Add(p);
        int range = Data.Mood.Max - Data.Mood.EatAt;
        // Vart sjunde: bärarna, som står först i listan, ska inte vara mättast allihop.
        for (int i = 0; i < own.Count; i++) own[i].Mood = Data.Mood.Max - range * (i * 7 % own.Count) / own.Count;
    }
}
