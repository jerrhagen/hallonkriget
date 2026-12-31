using System;
using Hallonkriget.Sim.Ai;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim;

/// <summary>
/// När datorns gubbe trycker på en egenskap eller använder det han har i fickan. En regel per TrickKind, så ofta som
/// HeroLevel.LookTicks säger: en lätt dator kommer på det för sent, och kräver att fler har nytta av det.
/// </summary>
public sealed partial class GameState
{
    /// <summary>Så långt ska det vara kvar för att det ska löna sig att spela upp till marsch.</summary>
    private const int LongMarch = 15;

    /// <summary>Mangeln byggs när de är på väg och strax är inom räckhåll. En fiende närmare än så hinner fram och välter den för fort.</summary>
    private const int SlingReach = 10, SlingTooNear = 4;

    /// <summary>Termosen är värd mest när humöret i snitt är under hälften, men så länge håller de sällan ut. Bjuder han mycket tidigare har de flesta inte plats för den.</summary>
    private const int TiredPercent = 60;

    private void PlayTricks(byte player, HeroLevel level, Person hero)
    {
        foreach (var t in Data.Heroes.Abilities)
            if (CanUseAbility(player, t.Index) == TrickAnswer.Ready && IsTheMoment(level, hero, t)) UseAbility(player, t.Index);
        if (CanUsePocket(player) == TrickAnswer.Ready && IsTheMoment(level, hero, Data.Heroes.Pocket[_players[player].Pocket])) UsePocket(player);
    }

    /// <summary>Är det nu det lönar sig? Om det går över huvud taget svarar CanUseAbility och CanUsePocket på.</summary>
    internal bool IsTheMoment(HeroLevel level, Person hero, HeroTrick t) => t.Kind switch
    {
        // Folket är slitet, och så många soldater står här som får nytta av allt.
        TrickKind.Cheer => Around(hero, t.Radius, p => p.Owner == hero.Owner && p.Mood > 0 && MaxMood(p) - p.Mood >= OnField(t.Mood)) >= level.Tired && AverageAround(hero, t.Radius) <= TiredPercent,

        // Han är låg, och äter i stället för att gå hem. Hemma får han humöret tillbaka ändå.
        TrickKind.Eat => !IsAtHome(hero) && hero.Mood * 100 < MaxMood(hero) * level.HomePercent,

        // Många vuxna på en gång medan de egna slåss, några som stormar, eller så är de för många och han ska hem: på led hinner de
        // inte efter. Djuren bryr sig inte om klockan.
        TrickKind.LineUp => Around(hero, t.Radius, p => IsGrownFoe(hero, p)) >= level.Crowd && Around(hero, t.Radius, p => p.Owner == hero.Owner && !IsHero(p)) >= level.Crowd / 2
            || Around(hero, t.Radius, p => IsGrownFoe(hero, p) && p.StormTicks > 0) >= level.Crowd / 2
            || (Around(hero, t.Radius, p => IsGrownFoe(hero, p)) >= IntMath.Max(1, level.Crowd / 4) && !Dares(hero.Owner, hero.Tile, WorthOf(hero), level)),

        // Fienden är ett språng bort, och så många av de egna kan springa. En färre räcker: de kommer på led, och de sista är inte framme.
        TrickKind.Charge => Around(hero, t.Radius, p => p.Owner == hero.Owner && CanRunAt(p)) >= level.Crowd - 1,

        // Djuren blir skrämda, och den som stormar stannar.
        TrickKind.Scare => Around(hero, t.Radius, p => AreEnemies(p.Owner, hero.Owner) && (p.StormTicks > 0 || !Data.Units[p.Unit].TakesHouses)) >= IntMath.Max(1, level.Crowd / 2),

        // Armén har långt kvar, och ingen slåss än.
        TrickKind.Hurry => Around(hero, t.Radius, p => p.Owner == hero.Owner && !IsHero(p) && p.CombatTicks == 0 && IsOnLongMarch(p)) >= level.Crowd,

        // De kommer, men är inte framme, och han tänker stå kvar.
        TrickKind.Sling => Around(hero, SlingTooNear, p => AreEnemies(p.Owner, hero.Owner)) == 0 && Around(hero, SlingReach, p => AreEnemies(p.Owner, hero.Owner)) >= level.Crowd
            && Dares(hero.Owner, hero.Tile, WorthOf(hero), level),
        _ => false,
    };

    private bool IsGrownFoe(Person hero, Person p) => AreEnemies(p.Owner, hero.Owner) && Data.Units[p.Unit].TakesHouses;

    /// <summary>De egna soldaternas humör omkring honom, i procent av fullt. Hundra när ingen är där.</summary>
    private int AverageAround(Person hero, int radius)
    {
        int mood = 0, max = 0;
        Around(hero, radius, p =>
        {
            if (p.Owner != hero.Owner || p == hero) return false;
            mood += p.Mood;
            max += MaxMood(p);
            return true;
        });
        return max == 0 ? 100 : mood * 100 / max;
    }

    /// <summary>Soldater ute i fält inom så många rutor från gubben, av det slaget. Kaffedrängen räknas inte.</summary>
    private int Around(Person hero, int radius, Func<Person, bool> which)
    {
        int n = 0;
        foreach (var p in _people)
            if (p.Role == PersonRole.Soldier && p.Job == PersonJob.Soldiering && !p.Inside && p.Unit >= 0 && !Data.Units[p.Unit].Server && Chebyshev(p.Tile, hero.Tile) <= radius && which(p)) n++;
        return n;
    }

    /// <summary>Kan soldaten storma på signalen, och lönar det sig? Inte på väg till samlingsplatsen, och inte rakt på ett garde som står och väntar.
    /// Den som redan stormar räknas: på signalen blir ingen andfådd, och Major och hundarna kommer.</summary>
    private bool CanRunAt(Person p)
    {
        if (!CanCharge(p) || _groups[p.Group].Order == GroupOrder.Move) return false;
        Person? nearest = null;
        foreach (var q in _people)
            if (AreEnemies(q.Owner, p.Owner) && TakesRoom(q) && (nearest is null || Chebyshev(p.Tile, q.Tile) < Chebyshev(p.Tile, nearest.Tile))) nearest = q;
        return nearest is not { Unit: >= 0, Group: >= 0 } || !Data.Units[nearest.Unit].Braces || _groups[nearest.Group] is not { Order: GroupOrder.Idle, InBattle: false };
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
