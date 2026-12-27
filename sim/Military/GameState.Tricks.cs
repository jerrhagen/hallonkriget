using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim;

/// <summary>Går egenskapen att använda just nu, och om inte: varför?</summary>
public enum TrickAnswer : byte
{
    Ready,

    /// <summary>Gården har ingen sådan egenskap, eller inget i fickan.</summary>
    None,

    /// <summary>Gubben är inte ute i fält.</summary>
    HeroAway,

    /// <summary>Den går att använda igen om en stund (AbilityTicksLeft).</summary>
    Cooling,

    /// <summary>Den är tom och fylls på hemma vid stugan, när förrådet har det den kostar.</summary>
    Empty,

    /// <summary>Förrådet har inte det den kostar.</summary>
    CannotPay,
}

/// <summary>
/// Det Algot och Holger gör när spelaren trycker: två egenskaper var, och en sak i fickan (data/gubbarna.json). Allt verkar en
/// kort stund där gubben står. Vilken regel som gäller säger TrickKind, och Perform är stället där den utförs.
/// </summary>
public sealed partial class GameState
{
    /// <summary>Står gubben ute i fält, men hemma framför sin egen stuga? Där fylls det som är tomt på.</summary>
    public bool IsAtHome(Person hero) =>
        IsHero(hero) && hero.Job == PersonJob.Soldiering && HomeOf(hero.Owner) is { IsTaken: false } home && Chebyshev(hero.Tile, home.Entrance) <= Data.Heroes.HomeRadius;

    /// <summary>Går egenskapen att använda? ability är platsen i HeroRules.Abilities.</summary>
    public TrickAnswer CanUseAbility(int player, int ability)
    {
        if (!Exists(player) || (uint)ability >= (uint)Data.Heroes.Abilities.Length) return TrickAnswer.None;
        var t = Data.Heroes.Abilities[ability];
        if (t.Faction != _players[player].Faction) return TrickAnswer.None;
        if (HeroOf(player) is null) return TrickAnswer.HeroAway;
        int ready = _players[player].AbilityReadyAt[ability];
        if (ready == HeroTrick.Empty) return TrickAnswer.Empty;
        if (ready > TickCount) return TrickAnswer.Cooling;
        return t.FillAtHome || HasInStore(player, t.Cost) ? TrickAnswer.Ready : TrickAnswer.CannotPay;
    }

    /// <summary>Tick tills egenskapen går att använda igen. Noll när den är redo, när den är tom och när den inte finns.</summary>
    public int AbilityTicksLeft(int player, int ability)
    {
        if (!Exists(player) || (uint)ability >= (uint)_players[player].AbilityReadyAt.Length) return 0;
        int ready = _players[player].AbilityReadyAt[ability];
        return ready == HeroTrick.Empty ? 0 : IntMath.Max(0, ready - TickCount);
    }

    /// <summary>Går det att använda det gubben har i fickan?</summary>
    public TrickAnswer CanUsePocket(int player) =>
        !Exists(player) || _players[player].Pocket < 0 ? TrickAnswer.None : HeroOf(player) is null ? TrickAnswer.HeroAway : TrickAnswer.Ready;

    private void UseAbility(byte player, int ability)
    {
        if (CanUseAbility(player, ability) != TrickAnswer.Ready) return;
        var t = Data.Heroes.Abilities[ability];
        var hero = HeroOf(player)!;
        // Den som inte tar på någon är kvar: ingen ska slösa bort den genom att trycka för tidigt.
        if (Perform(hero, t) is not (> 0 and var count)) return;
        if (!t.FillAtHome) TakeFromStore(player, t.Cost);
        _players[player].AbilityReadyAt[ability] = t.FillAtHome ? HeroTrick.Empty : TickCount + t.CooldownTicks;
        Emit(new GameEvent(GameEventKind.AbilityUsed, player, Person: hero.Id, At: hero.Tile, Count: count, Trick: ability));
    }

    private void UsePocket(byte player)
    {
        if (CanUsePocket(player) != TrickAnswer.Ready) return;
        int thing = _players[player].Pocket;
        var hero = HeroOf(player)!;
        if (Perform(hero, Data.Heroes.Pocket[thing]) is not (> 0 and var count)) return;
        _players[player].Pocket = -1;
        Emit(new GameEvent(GameEventKind.PocketUsed, player, Person: hero.Id, At: hero.Tile, Count: count, Trick: thing));
    }

    /// <summary>
    /// Utför regeln där gubben står och svarar hur många den tog på. Noll betyder att ingenting hände, och då kostar det inget.
    /// En ny regel får sin rad här och tappar sin "off" i data/gubbarna.json.
    /// </summary>
    private int Perform(Person hero, HeroTrick t) => t.Kind switch
    {
        TrickKind.Cheer => CheerAround(hero, t),
        TrickKind.Eat => Cheer(hero, t.Mood) ? 1 : 0,
        _ => 0,
    };

    private int CheerAround(Person hero, HeroTrick t)
    {
        int n = 0;
        foreach (var p in _people)
            if (p.Owner == hero.Owner && !p.Inside && Chebyshev(p.Tile, hero.Tile) <= t.Radius && Cheer(p, t.Mood)) n++;
        return n;
    }

    /// <summary>En gång i sekunden: är gubben hemma vid stugan fylls det som är tomt, om förrådet har det den kostar.</summary>
    private void UpdateTricks()
    {
        if (TickCount % TicksPerSecond != 0 || Data.Heroes.Abilities.Length == 0) return;
        foreach (var player in _players)
        {
            for (int k = 0; k < player.AbilityReadyAt.Length; k++)
            {
                if (player.AbilityReadyAt[k] != HeroTrick.Empty || HeroOf(player.Id) is not { } hero || !IsAtHome(hero)) continue;
                var t = Data.Heroes.Abilities[k];
                if (!HasInStore(player.Id, t.Cost)) continue;
                TakeFromStore(player.Id, t.Cost);
                player.AbilityReadyAt[k] = TickCount + t.CooldownTicks;
                Emit(new GameEvent(GameEventKind.AbilityFilled, player.Id, Person: hero.Id, At: hero.Tile, Trick: k));
            }
        }
    }

    /// <summary>Finns varorna i gårdens förråd, utöver det som bärarna redan är på väg att hämta?</summary>
    private bool HasInStore(int player, GoodAmount[] cost)
    {
        foreach (var c in cost)
        {
            int n = 0;
            foreach (var b in _buildings)
                if (IsOpenStore(b, player)) n += IntMath.Max(0, Available(b, c.Good));
            if (n < c.Count) return false;
        }
        return true;
    }

    private void TakeFromStore(byte player, GoodAmount[] cost)
    {
        foreach (var c in cost)
        {
            int left = c.Count;
            foreach (var b in _buildings)
                if (IsOpenStore(b, player))
                    while (left > 0 && Available(b, c.Good) > 0 && b.TakeOutput(c.Good)) left--;
        }
    }

    private static bool IsOpenStore(Building b, int player) => b.Owner == player && b.Def.IsStorage && b.Stage == BuildingStage.Done && !b.IsTaken;
}
