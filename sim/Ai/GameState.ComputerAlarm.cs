using Hallonkriget.Sim.Ai;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim;

/// <summary>
/// Datorspelarens beredskap, reflex 5. Den som ser att en granne har byggt en loge bygger sin egen före allt annat, och beställer
/// en första trupp räfsor i logens kö, så att Lillstugan lär upp rekryterna på en gång. Utan det hade en granne som rustade
/// tidigt vunnit mot en gård utan en enda soldat. När truppen har stått uppställd en gång styr armén i planen som vanligt.
///
/// Har grannen sin loge klar långt innan gården skulle bygga sin är den överrumplad (<see cref="ComputerState.Behind"/>). Då är
/// truppen större, rekryterna lärs upp redan medan logen byggs, och ingen går till hallonsnåret förrän truppen är fulltalig. Två
/// datorer bygger sina loger ungefär samtidigt, så deras matcher rörs nästan aldrig av det.
///
/// Lätt märker det först när grannen har soldater.
/// </summary>
public sealed partial class GameState
{
    /// <summary>Svarar ja medan den första truppen fattas och en granne har rustat: då går den före allt annat på gården.</summary>
    private bool StandReady(Player player, ComputerState ai, ComputerPlan plan, DifficultyPlan level, Building home)
    {
        if (ai.StoodReady || level.Squad == 0) return false;
        int own = Armed(player.Id), squad = SquadWanted(player.Id, ai, level);
        var barn = NearestOwn(player.Id, b => b.Def.Barracks && b.Stage == BuildingStage.Done);
        if (own >= squad)
        {
            ai.StoodReady = true;
            if (barn is not null) OrderSquad(barn, 0);
            return false;
        }
        if (!SeesArms(player.Id, level)) return false;
        if (NearestOwn(player.Id, b => b.Def.Barracks) is null && StepsToBarn(player, ai, plan) >= BehindSteps) ai.Behind = true;
        if (barn is null || !HasArmoury(player)) CallToArms(player, ai, level, home);
        if (barn is not null) OrderSquad(barn, SquadWanted(player.Id, ai, level) - own);
        return true;
    }

    /// <summary>
    /// Truppen växer med det grannen har: soldaterna och de rekryter som väntar på något att hålla i. En nybörjare med fyra räfsor
    /// möter en handfull, och den som samlar tio möter tolv. Förut var den lika stor mot båda, och då stod åtta man i hallonsnåret
    /// strax efter det att en ny spelare hade byggt sin första loge.
    /// </summary>
    private int SquadWanted(byte player, ComputerState ai, DifficultyPlan level)
    {
        int most = 0;
        foreach (var rival in _players)
            if (AreEnemies(player, rival.Id) && !rival.Defeated) most = IntMath.Max(most, Armed(rival.Id) + RecruitsOf(rival.Id));
        return level.SquadFor(ai.Behind, most);
    }

    private int RecruitsOf(byte player)
    {
        int n = 0;
        foreach (var p in _people) if (p.Owner == player && p.Role == PersonRole.Recruit) n++;
        return n;
    }

    /// <summary>Så många steg ska vara kvar till logen i byggordningen för att gården ska vara överrumplad, ungefär en minut per steg.</summary>
    private const int BehindSteps = 3;

    /// <summary>Husen som gården skulle bygga före logen.</summary>
    private int StepsToBarn(Player player, ComputerState ai, ComputerPlan plan)
    {
        int steps = 0;
        for (int i = ai.NextStep; i < plan.Steps.Length; i++)
        {
            if (!IsStepOf(player, plan.Steps[i])) continue;
            if (Data.Buildings[plan.Steps[i].Building].Barracks) break;
            steps++;
        }
        return steps;
    }

    /// <summary>
    /// Medan truppen fattas lär Lillstugan upp snickaren och sedan rekryterna som logens kö väntar på, före de andra. Den som är
    /// överrumplad börjar med dem redan medan husen byggs: en granne som har haft sin loge i åtta minuter kommer med tio man, och
    /// de rekryter som hinner bli klara sedan den egna logen står räcker inte. Svarar nej när det inte finns något sådant att göra,
    /// eller när maten inte räcker till fler.
    /// </summary>
    private bool TrainTheSquad(Player player, ComputerState ai, DifficultyPlan level, Building school)
    {
        if (MissingWorker(player.Id, b => System.Array.Exists(b.Def.Recipes, MakesWeapon), ai.Behind) is { } smith)
        {
            TrainIn(school, smith);
            return true;
        }
        if (FoodOnTables(player.Id) + FoodWaiting(player.Id) < SquadFood || !(RecruitsWanted(player.Id) || WantsEarlyRecruits(player, ai, level))) return false;
        TrainIn(school, "rekryt");
        return true;
    }

    /// <summary>
    /// Överrumplad, och logen byggs: då lärs rekryterna upp i förväg, så många som truppen ska ha. Den som ska arbeta i ett färdigt
    /// hus går ändå först: utan vedhuggare och sågare blir det inga brädor till räfsorna.
    /// </summary>
    private bool WantsEarlyRecruits(Player player, ComputerState ai, DifficultyPlan level) =>
        ai.Behind && NearestOwn(player.Id, b => b.Def.Barracks) is { Stage: BuildingStage.Construction }
        && MissingWorker(player.Id, _ => true) is null && RecruitsComing(player.Id) + Armed(player.Id) < SquadWanted(player.Id, ai, level);

    /// <summary>Så många portioner ska finnas på gården innan en rekryt till lärs upp när det är bråttom.</summary>
    private const int SquadFood = 5;

    /// <summary>Har någon granne en färdig loge, eller redan soldater utom vakten från start?</summary>
    private bool SeesArms(byte player, DifficultyPlan level)
    {
        foreach (var rival in _players)
        {
            if (!AreEnemies(player, rival.Id) || rival.Defeated) continue;
            if (Armed(rival.Id) > 0 || (level.Attacks && NearestOwn(rival.Id, b => b.Def.Barracks && b.Stage == BuildingStage.Done) is not null)) return true;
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
    /// räfsa kommer ut och gubben når med bössan. Han räknas inte in: med honom är åtta räfsor starkare än tio på papperet, men de går
    /// fortare än han och möter tio ensamma. Svarar rutan de ska stå på, eller null när de är starka nog att gå emot.
    /// </summary>
    private TilePoint? LastStand(byte player, ComputerState ai, Building home)
    {
        if (ai.StoodReady) return null;
        int ours = 0, theirs = 0;
        foreach (var g in _groups)
        {
            if (!IsFightingGroup(g) || g.IsEmpty) continue;
            if (g.Owner == player) ours += Worth(g);
            else if (AreEnemies(player, g.Owner) && NearOwnBuilding(player, GroupCenter(g), ThreatRadius)) theirs += Worth(g);
        }
        if (ours > theirs) return null;
        var door = (NearestOwn(player, b => b.Def.Barracks && b.Stage == BuildingStage.Done) ?? home).Entrance;
        return new TilePoint(door.X, IntMath.Min(MapHeight - 1, door.Y + 2));
    }
}
