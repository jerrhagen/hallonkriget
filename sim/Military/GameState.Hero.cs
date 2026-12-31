using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim;

/// <summary>
/// Algot och Holger i fält, och det som skiljer dem från andra soldater: de lyder alltid en order att gå, de vilar och laddar om hemma
/// vid stugan, och uppe i ett jakttorn når de längre. Det de gör när spelaren trycker står i GameState.Tricks.cs, och platserna de tar i
/// sim/Places.
/// </summary>
public sealed partial class GameState
{
    /// <summary>
    /// Står gubben, eller någon i gänget, ute i fält men hemma framför sin egen stuga? Där fylls det som är tomt på. Gänget är flera och
    /// får inte plats på farstukvisten: det är hemma på hela gårdsplanen.
    /// </summary>
    public bool IsAtHome(Person hero) =>
        hero.Unit >= 0 && Data.Units[hero.Unit] is { Household: true } u && hero.Job == PersonJob.Soldiering && HomeOf(hero.Owner) is { IsTaken: false } home
        && Chebyshev(hero.Tile, home.Entrance) <= Data.Heroes.HomeRadius * (u.Gang ? 2 : 1);

    /// <summary>Så nära stugans dörr är en fiendesoldat på gården, för den i gänget som ska gå ut.</summary>
    private const int YardRadius = 15;

    /// <summary>
    /// Den i gänget som har vilat färdigt går inte ut medan det står fiendesoldater på gården. Annars kom de ut igen gång på gång mitt i
    /// ett anfall, och då tog det aldrig slut: matcherna blev sex minuter längre, och med fyra gårdar slutade nästan hälften oavgjort.
    /// </summary>
    private bool StaysInside(Person p)
    {
        if (p.Unit < 0 || !Data.Units[p.Unit].Gang || HomeOf(p.Owner) is not { } home) return false;
        foreach (var q in _people)
            if (q.Role == PersonRole.Soldier && q.Job == PersonJob.Soldiering && AreEnemies(p.Owner, q.Owner) && Chebyshev(q.Tile, home.Entrance) <= YardRadius) return true;
        return false;
    }

    /// <summary>Så långt når soldaten. Gubben når längre uppe i sitt jakttorn.</summary>
    private int RangeOf(Person p, UnitDef u) => u.Hero && TowerOf(p) is { } tower ? tower.Def.TowerRange : u.Range;

    /// <summary>
    /// Går soldaten dit spelaren har sagt, utan att slåss på vägen? Gubben är den enda i spelet som alltid lyder. De andra stannar för en
    /// fiende som står i vägen, utom i en reträtt (GameState.Retreat.cs).
    /// </summary>
    private bool WalksAway(Person p) => p.Group >= 0 && _groups[p.Group].Order == GroupOrder.Move && (IsHero(p) || p.RetreatTicks > 0);

    /// <summary>
    /// Går gubben hem och laddar om av sig själv? Bara när skotten är slut och stugan är nära, som för de andra som skjuter, och aldrig
    /// ifrån en order, en fiende eller en plats som han håller på med. Sedan går han tillbaka dit han stod.
    /// </summary>
    private bool GoesHomeToReload(Person p, Group g) =>
        p.Shots == 0 && p.Foe < 0 && g.Order == GroupOrder.Idle && !IsAtPlace(p) && HomeOf(p.Owner) is { IsTaken: false } home && Chebyshev(home.Entrance, g.Anchor) <= AmmoReach;

    /// <summary>
    /// Ett tick för gubben, och för var och en i gänget: hemma vid stugan får han tillbaka sitt humör och laddar om, och uppe i tornet får han ett skott i taget.
    /// Medan han slåss hemma får han ingetdera.
    /// </summary>
    private void LookAfterHero(Person p, UnitDef u)
    {
        if (TowerOf(p) is { } tower)
        {
            if (p.Shots >= u.MaxShots) p.ReloadTicks = 0;
            else if (++p.ReloadTicks >= tower.Def.TowerReloadTicks) (p.Shots, p.ReloadTicks) = (p.Shots + 1, 0);
            return;
        }
        if (p.CombatTicks > 0 || !IsAtHome(p))
        {
            p.ReloadTicks = 0;
            return;
        }
        if (TickCount % TicksPerSecond == 0 && Data.Heroes.HomeTicks > 0) Cheer(p, IntMath.Max(1, MaxMood(p) * TicksPerSecond / Data.Heroes.HomeTicks));
        if (p.Shots >= u.MaxShots) p.ReloadTicks = 0;
        else if (++p.ReloadTicks >= u.ReloadAtHomeTicks && HomeOf(p.Owner) is { } home) TopUpShots(p, u, home);
    }
}
