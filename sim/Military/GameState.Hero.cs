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

    /// <summary>
    /// Går den i gänget som har vilat ut igen? Bara i början av matchen (gang_returns_minutes i data/platser.json): gänget är till för
    /// de små mötena innan gårdarna har sina soldater. När det gick ut hela matchen tog de sena anfallen aldrig slut, och med fyra
    /// datorer på hallonbacken slutade nästan fyra matcher av tio oavgjort.
    /// </summary>
    public bool GangReturns => Data.Places is { } rules && TickCount < rules.GangReturnTicks;

    /// <summary>
    /// Kommer den i gänget ut igen om den ger upp nu, eller när den som redan är hemma har vilat ut? Vilan och vägen hem räknas med: den
    /// som ger upp strax innan gänget slutar gå ut igen kommer aldrig ut. Det är för texterna, och ändrar ingenting i tillståndet. Utan
    /// person räknas bara vilan.
    /// </summary>
    public bool ComesBack(Person? p = null)
    {
        if (Data.Places is not { } rules || p is not null && !(p.Unit >= 0 && Data.Units[p.Unit].Gang)) return false;
        if (p is { Job: PersonJob.Resting }) return TickCount + p.Timer < rules.GangReturnTicks;
        // Vägen är ungefärlig, och hellre några sekunder för mycket än ett löfte som inte hålls.
        int walk = p is not null && HomeOf(p.Owner) is { } home ? WalkTicks(p, home.Entrance) + 10 * TicksPerSecond : 0;
        return TickCount + walk + Data.Mood.RestTicks < rules.GangReturnTicks;
    }

    /// <summary>Stannar den här hemma för gott? Den som blir av med stugan går ut som alla andra.</summary>
    private bool StaysInside(Person p) => p.Unit >= 0 && Data.Units[p.Unit].Gang && !GangReturns && HomeOf(p.Owner) is not null;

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
