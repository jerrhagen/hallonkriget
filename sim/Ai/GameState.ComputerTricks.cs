using Hallonkriget.Sim.Ai;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim;

/// <summary>
/// När datorns gubbe trycker på en egenskap eller använder det han har i fickan. En regel per TrickKind, i samma takt som han
/// tänker om i övrigt (HeroLevel.ThinkTicks): en lätt dator kommer på det för sent, och kräver att fler har nytta av det.
/// En egenskap utan regel här använder datorn inte.
/// </summary>
public sealed partial class GameState
{
    private void PlayTricks(byte player, HeroLevel level, Person hero)
    {
        foreach (var t in Data.Heroes.Abilities)
            if (CanUseAbility(player, t.Index) == TrickAnswer.Ready && IsTheMoment(player, level, hero, t)) UseAbility(player, t.Index);
        if (CanUsePocket(player) == TrickAnswer.Ready && IsTheMoment(player, level, hero, Data.Heroes.Pocket[_players[player].Pocket])) UsePocket(player);
    }

    private bool IsTheMoment(byte player, HeroLevel level, Person hero, HeroTrick t) => t.Kind switch
    {
        // Folket är slitet: så många soldater står här som får nytta av allt.
        TrickKind.Cheer => TiredAround(player, hero, t) >= level.Tired,
        // Han är låg, och äter i stället för att gå hem. Hemma får han humöret tillbaka ändå.
        TrickKind.Eat => !IsAtHome(hero) && hero.Mood * 100 < MaxMood(hero) * level.HomePercent,
        _ => false,
    };

    /// <summary>Soldaterna omkring honom som saknar minst så mycket humör som de skulle få.</summary>
    private int TiredAround(byte player, Person hero, HeroTrick t)
    {
        int n = 0;
        foreach (var p in _people)
            if (p.Owner == player && p.Role == PersonRole.Soldier && p.Job == PersonJob.Soldiering && !p.Inside && p.Mood > 0
                && MaxMood(p) - p.Mood >= t.Mood && Chebyshev(p.Tile, hero.Tile) <= t.Radius) n++;
        return n;
    }
}
