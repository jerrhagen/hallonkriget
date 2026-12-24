using Hallonkriget.Sim.Ai;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Sim;

/// <summary>
/// Datorspelarens beredskap, reflex 5. Den som ser att en granne har byggt en loge bygger sin egen före allt annat, och beställer
/// en första trupp räfsor i logens kö, så att Lillstugan lär upp rekryterna på en gång. Utan det hade en granne som rustade
/// tidigt vunnit mot en gård utan en enda soldat. När truppen har stått uppställd en gång styr armén i planen som vanligt.
///
/// Lätt märker det först när grannen har soldater.
/// </summary>
public sealed partial class GameState
{
    /// <summary>Svarar ja medan den första truppen fattas och en granne har rustat: då går den före allt annat på gården.</summary>
    private bool StandReady(Player player, ComputerState ai, DifficultyPlan level, Building home)
    {
        if (ai.StoodReady || level.Squad == 0) return false;
        int own = ArmySize(player.Id);
        var barn = NearestOwn(player.Id, b => b.Def.Barracks && b.Stage == BuildingStage.Done);
        if (own >= level.Squad)
        {
            ai.StoodReady = true;
            if (barn is not null) OrderSquad(barn, 0);
            return false;
        }
        if (!SeesArms(player.Id, level)) return false;
        if (barn is null || !HasArmoury(player)) CallToArms(player, ai, level, home);
        if (barn is not null) OrderSquad(barn, level.Squad - own);
        return true;
    }

    /// <summary>
    /// Medan truppen fattas lär Lillstugan upp snickaren och sedan rekryterna som logens kö väntar på, före de andra. Svarar nej
    /// när det inte finns något sådant att göra, eller när maten inte räcker till fler.
    /// </summary>
    private bool TrainTheSquad(Player player, Building school)
    {
        if (MissingWorker(player.Id, b => System.Array.Exists(b.Def.Recipes, MakesWeapon)) is { } smith)
        {
            TrainIn(school, smith);
            return true;
        }
        if (FoodOnTables(player.Id) + FoodWaiting(player.Id) < SquadFood || !RecruitsWanted(player.Id)) return false;
        TrainIn(school, "rekryt");
        return true;
    }

    /// <summary>Så många portioner ska finnas på gården innan en rekryt till lärs upp när det är bråttom.</summary>
    private const int SquadFood = 5;

    /// <summary>Har någon granne en färdig loge, eller redan soldater?</summary>
    private bool SeesArms(byte player, DifficultyPlan level)
    {
        foreach (var rival in _players)
        {
            if (!AreEnemies(player, rival.Id) || rival.Defeated) continue;
            if (ArmySize(rival.Id) > 0 || (level.Attacks && NearestOwn(rival.Id, b => b.Def.Barracks && b.Stage == BuildingStage.Done) is not null)) return true;
        }
        return false;
    }

    /// <summary>Finns, eller byggs, ett hus som gör något att hålla i?</summary>
    private bool HasArmoury(Player player)
    {
        foreach (var b in _buildings)
            if (b.Owner == player.Id && b.Stage != BuildingStage.Ruined && !b.IsTaken && System.Array.Exists(b.Def.Recipes, MakesWeapon)) return true;
        return false;
    }

    /// <summary>Så många räfsor ska stå i logens kö: det som en rekryt kan ta i handen utan något mer.</summary>
    private void OrderSquad(Building barn, int count)
    {
        foreach (var u in Data.Units)
        {
            if (u is not { Recruits: 1, GroupMax: > 1, Gear.Length: 1 } || u.Ammo is not null || !CanOrder(barn.Owner, u)) continue;
            int ordered = 0;
            foreach (var o in barn.Orders) if (o.Unit == u.Index) ordered = o.Count;
            if (ordered != count) barn.ChangeOrder(u.Index, count - ordered);
            return;
        }
    }

    /// <summary>Rekryterna som logens kö väntar på.</summary>
    private int RecruitsOrdered(Building barn)
    {
        int n = 0;
        foreach (var o in barn.Orders) n += o.Count * Data.Units[o.Unit].Recruits;
        return n;
    }

    /// <summary>
    /// En första trupp i underläge möter inte fienden en och en ute på åkern. Den ställer sig vid logen, dit fienden ändå ska, där nästa
    /// räfsa kommer ut och gubben når med bössan. Svarar rutan de ska stå på, eller null när de är starka nog att gå emot.
    /// </summary>
    private TilePoint? LastStand(byte player, ComputerState ai, Building home)
    {
        if (ai.StoodReady) return null;
        int ours = 0, theirs = 0;
        foreach (var g in _groups)
        {
            if (g.IsEmpty || Data.Units[g.Unit].Server) continue;
            if (g.Owner == player) ours += Worth(g);
            else if (AreEnemies(player, g.Owner) && NearOwnBuilding(player, GroupCenter(g), ThreatRadius)) theirs += Worth(g);
        }
        if (ours > theirs) return null;
        var door = (NearestOwn(player, b => b.Def.Barracks && b.Stage == BuildingStage.Done) ?? home).Entrance;
        return new TilePoint(door.X, IntMath.Min(MapHeight - 1, door.Y + 2));
    }
}
