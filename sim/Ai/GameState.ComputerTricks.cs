using System;
using Hallonkriget.Sim.Ai;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim;

/// <summary>
/// När datorns gubbe trycker på en egenskap eller använder det han har i fickan. En regel per TrickKind, i samma takt som han
/// tänker om i övrigt (HeroLevel.ThinkTicks): en lätt dator kommer på det för sent, och kräver att fler har nytta av det.
/// </summary>
public sealed partial class GameState
{
    /// <summary>Så långt ska det vara kvar för att det ska löna sig att spela upp till marsch.</summary>
    private const int LongMarch = 15;

    /// <summary>Slungan når ungefär så långt, och en fiende närmare än så hinner fram och välter den.</summary>
    private const int SlingReach = 8, SlingTooNear = 3;

    private void PlayTricks(byte player, HeroLevel level, Person hero)
    {
        foreach (var t in Data.Heroes.Abilities)
            if (CanUseAbility(player, t.Index) == TrickAnswer.Ready && IsTheMoment(level, hero, t)) UseAbility(player, t.Index);
        if (CanUsePocket(player) == TrickAnswer.Ready && IsTheMoment(level, hero, Data.Heroes.Pocket[_players[player].Pocket])) UsePocket(player);
    }

    /// <summary>Är det nu det lönar sig? Om det går över huvud taget svarar CanUseAbility och CanUsePocket på.</summary>
    internal bool IsTheMoment(HeroLevel level, Person hero, HeroTrick t) => t.Kind switch
    {
        // Folket är slitet: så många soldater står här som får nytta av allt.
        TrickKind.Cheer => Around(hero, t.Radius, p => p.Owner == hero.Owner && p.Mood > 0 && MaxMood(p) - p.Mood >= t.Mood) >= level.Tired,

        // Han är låg, och äter i stället för att gå hem. Hemma får han humöret tillbaka ändå.
        TrickKind.Eat => !IsAtHome(hero) && hero.Mood * 100 < MaxMood(hero) * level.HomePercent,

        // Många vuxna fiender på en gång. Djuren bryr sig inte om klockan.
        TrickKind.LineUp => Around(hero, t.Radius, p => AreEnemies(p.Owner, hero.Owner) && Data.Units[p.Unit].TakesHouses) >= level.Crowd,

        // Fienden är ett språng bort, och så många av de egna kan springa.
        TrickKind.Charge => Around(hero, t.Radius, p => p.Owner == hero.Owner && CanRunAt(p)) >= level.Crowd,

        // Djuren blir skrämda, och den som stormar stannar.
        TrickKind.Scare => Around(hero, t.Radius, p => AreEnemies(p.Owner, hero.Owner) && (p.StormTicks > 0 || !Data.Units[p.Unit].TakesHouses)) >= IntMath.Max(1, level.Crowd / 2),

        // Armén har långt kvar, och ingen slåss än.
        TrickKind.Hurry => Around(hero, t.Radius, p => p.Owner == hero.Owner && !IsHero(p) && p.CombatTicks == 0 && IsOnLongMarch(p)) >= level.Crowd,

        // De kommer, men är inte framme.
        TrickKind.Sling => Around(hero, SlingTooNear, p => AreEnemies(p.Owner, hero.Owner)) == 0 && Around(hero, SlingReach, p => AreEnemies(p.Owner, hero.Owner)) >= level.Crowd,
        _ => false,
    };

    /// <summary>Soldater ute i fält inom så många rutor från gubben, av det slaget. Kaffedrängen räknas inte.</summary>
    private int Around(Person hero, int radius, Func<Person, bool> which)
    {
        int n = 0;
        foreach (var p in _people)
            if (p.Role == PersonRole.Soldier && p.Job == PersonJob.Soldiering && !p.Inside && p.Unit >= 0 && !Data.Units[p.Unit].Server && Chebyshev(p.Tile, hero.Tile) <= radius && which(p)) n++;
        return n;
    }

    /// <summary>
    /// Kan soldaten storma, och är närmaste fiende precis så långt bort att det lönar sig? Inte på väg till samlingsplatsen, och
    /// inte rakt på ett garde som står och väntar, som i StormWhenItPays.
    /// </summary>
    private bool CanRunAt(Person p)
    {
        if (Data.Units[p.Unit].Storm <= 0 || p.StormTicks > 0 || p.Group < 0 || _groups[p.Group].Order == GroupOrder.Move) return false;
        Person? nearest = null;
        foreach (var q in _people)
            if (AreEnemies(q.Owner, p.Owner) && TakesRoom(q) && (nearest is null || Chebyshev(p.Tile, q.Tile) < Chebyshev(p.Tile, nearest.Tile))) nearest = q;
        if (nearest is null || Chebyshev(p.Tile, nearest.Tile) < 2 || Chebyshev(p.Tile, nearest.Tile) > Storming.Reach) return false;
        return !(nearest.Unit >= 0 && nearest.Group >= 0 && Data.Units[nearest.Unit].Braces && _groups[nearest.Group] is { Order: GroupOrder.Idle, InBattle: false });
    }

    private bool IsOnLongMarch(Person p)
    {
        if (p.Group < 0) return false;
        var g = _groups[p.Group];
        return g.Order switch
        {
            GroupOrder.Move => Chebyshev(p.Tile, g.Anchor) >= LongMarch,
            GroupOrder.AttackBuilding => Chebyshev(p.Tile, _buildings[g.Target].Entrance) >= LongMarch,
            _ => false,
        };
    }
}
