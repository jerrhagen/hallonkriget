using System.Collections.Generic;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Military;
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

    /// <summary>Ingen har någon nytta av den här och nu: ingen att ringa in, ingen att storma mot, eller alla är redan nöjda.</summary>
    NobodyNear,

    /// <summary>En fiende står intill gubben, och skulle välta vedslungan med en gång.</summary>
    FoeTooNear,

    /// <summary>Gubben står själv på led för den andras skolklocka.</summary>
    InLine,
}

/// <summary>
/// Det Algot och Holger gör när spelaren trycker: två egenskaper var, och en sak i fickan (data/gubbarna.json). Allt verkar en
/// kort stund där gubben står. Vilken regel som gäller säger TrickKind, och Perform är stället där den utförs.
/// </summary>
public sealed partial class GameState
{
    /// <summary>Går egenskapen att använda? ability är platsen i HeroRules.Abilities.</summary>
    public TrickAnswer CanUseAbility(int player, int ability)
    {
        if (!Exists(player) || (uint)ability >= (uint)Data.Heroes.Abilities.Length) return TrickAnswer.None;
        var t = Data.Heroes.Abilities[ability];
        if (t.Faction != _players[player].Faction) return TrickAnswer.None;
        if (HeroOf(player) is not { } hero) return TrickAnswer.HeroAway;
        int ready = _players[player].AbilityReadyAt[ability];
        if (ready == HeroTrick.Empty) return TrickAnswer.Empty;
        if (ready > TickCount) return TrickAnswer.Cooling;
        if (hero.Pause == PauseKind.LinedUp) return TrickAnswer.InLine;
        // På ett slagfält finns inget förråd: där har han med sig det som går åt till en gång.
        return t.FillAtHome || IsBattlefield || HasInStore(player, t.Cost) ? Helps(hero, t) : TrickAnswer.CannotPay;
    }

    /// <summary>Tick tills egenskapen går att använda igen. Noll när den är redo, när den är tom och när den inte finns.</summary>
    public int AbilityTicksLeft(int player, int ability)
    {
        if (!Exists(player) || (uint)ability >= (uint)_players[player].AbilityReadyAt.Length) return 0;
        int ready = _players[player].AbilityReadyAt[ability];
        return ready == HeroTrick.Empty ? 0 : IntMath.Max(0, ready - TickCount);
    }

    /// <summary>Går det att använda det gubben har i fickan?</summary>
    public TrickAnswer CanUsePocket(int player)
    {
        if (!Exists(player) || _players[player].Pocket < 0) return TrickAnswer.None;
        if (HeroOf(player) is not { } hero) return TrickAnswer.HeroAway;
        return hero.Pause == PauseKind.LinedUp ? TrickAnswer.InLine : Helps(hero, Data.Heroes.Pocket[_players[player].Pocket]);
    }

    /// <summary>
    /// Gör den någon nytta där gubben står? Den som inte tar på någon är kvar: ingen ska slösa bort den genom att trycka för tidigt.
    /// Samma frågor som Perform ställer till var och en, så att svaret alltid stämmer.
    /// </summary>
    private TrickAnswer Helps(Person hero, HeroTrick t)
    {
        if (t.Kind == TrickKind.Sling) return HasFoeBeside(hero) ? TrickAnswer.FoeTooNear : TrickAnswer.Ready;
        if (t.Kind == TrickKind.Eat) return CanCheer(hero) ? TrickAnswer.Ready : TrickAnswer.NobodyNear;
        foreach (var p in _people)
            if (Takes(hero, t, p)) return TrickAnswer.Ready;
        if (t.Kind == TrickKind.Scare)
            foreach (var s in _scouts)
                if (s is not null && IsScaredOff(hero, t, s)) return TrickAnswer.Ready;
        return TrickAnswer.NobodyNear;
    }

    /// <summary>Tar den på personen?</summary>
    private bool Takes(Person hero, HeroTrick t, Person p)
    {
        if (p.Inside || Chebyshev(p.Tile, hero.Tile) > t.Radius) return false;
        bool foe = AreEnemies(p.Owner, hero.Owner), soldier = p.Role == PersonRole.Soldier && p.Job == PersonJob.Soldiering && p.Mood > 0;
        return t.Kind switch
        {
            // Vuxna är de som går, rider eller kör. Gässen och hönsen har aldrig gått i skolan.
            TrickKind.LineUp => foe && soldier && (Data.Units[p.Unit].Recruits > 0 || Data.Units[p.Unit].Household),
            TrickKind.Cheer => p.Owner == hero.Owner && CanCheer(p),
            TrickKind.Charge => p.Owner == hero.Owner && soldier && CanCharge(p),
            TrickKind.Scare => foe && (soldier && (Data.Units[p.Unit].Animal || p.StormTicks > 0) || IsTimidAtWork(p)),
            TrickKind.Hurry => p.Owner == hero.Owner && p.Mood > 0 && p.Job is not (PersonJob.ToHome or PersonJob.Resting),
            _ => false,
        };
    }

    private void UseAbility(byte player, int ability)
    {
        if (CanUseAbility(player, ability) != TrickAnswer.Ready) return;
        var t = Data.Heroes.Abilities[ability];
        var hero = HeroOf(player)!;
        if (Perform(hero, t) is not (> 0 and var count)) return;
        bool once = t.FillAtHome || (IsBattlefield && t.Cost.Length > 0);
        if (!once) TakeFromStore(player, t.Cost);
        // En vedslunga åt gången: den nya får vänta tills den gamla är borta.
        _players[player].AbilityReadyAt[ability] = once ? HeroTrick.Empty : TickCount + IntMath.Max(t.CooldownTicks, t.Kind == TrickKind.Sling ? t.Ticks : 0);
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
    /// En ny regel får sin rad här och i Takes, och tappar sin "off" i data/gubbarna.json.
    /// </summary>
    private int Perform(Person hero, HeroTrick t)
    {
        if (t.Kind == TrickKind.Eat) return Cheer(hero, t.Mood) ? 1 : 0;
        if (t.Kind == TrickKind.Sling) return BuildSling(hero, t);
        // Först vilka, sedan vad som händer: den som blir skrämd eller går hem ska inte ändra svaret för nästa.
        var around = new List<Person>();
        foreach (var p in _people)
            if (Takes(hero, t, p)) around.Add(p);
        int n = around.Count;
        if (t.Kind == TrickKind.Charge) Charge(hero, t, around);
        else
            foreach (var p in around)
                switch (t.Kind)
                {
                    case TrickKind.LineUp:
                        if (p.StormTicks > 0) EndStorm(p);
                        StartPause(p, PauseKind.LinedUp, t.Ticks);
                        break;
                    case TrickKind.Cheer:
                        Cheer(p, t.Mood);
                        break;
                    case TrickKind.Scare:
                        ScareByCrackers(hero, t, p);
                        break;
                    case TrickKind.Hurry:
                        p.HurryTicks = t.Ticks;
                        break;
                }
        if (t.Kind == TrickKind.Scare)
            foreach (var s in _scouts)
            {
                if (s is null || !IsScaredOff(hero, t, s)) continue;
                Flee(s, hero.Id, -1, -1);
                n++;
            }
        return n;
    }

    // ---- Visselpipan ----

    /// <summary>Kan soldaten storma på signalen? Som när gruppen stormar, men var och en för sig, och också medan gruppen vilar från sin egen stormning.</summary>
    private bool CanCharge(Person p)
    {
        if (p.Group < 0 || Data.Units[p.Unit].Storm <= 0 || Storming.Ticks <= 0 || p.Pause == PauseKind.LinedUp || _groups[p.Group].StillUntil > TickCount || IsInChurch(p)) return false;
        int nearest = int.MaxValue;
        foreach (var q in _people)
            if (AreEnemies(q.Owner, p.Owner) && TakesRoom(q)) nearest = IntMath.Min(nearest, Chebyshev(p.Tile, q.Tile));
        return nearest > 1 && nearest <= Storming.Reach;
    }

    /// <summary>Alla stormar på signalen, och Major och hundarna springer med. Den vars grupp var på väg någon annanstans går till anfall i stället.</summary>
    private void Charge(Person hero, HeroTrick t, List<Person> men)
    {
        foreach (var g in _groups)
        {
            if (g.Owner != hero.Owner || !men.Exists(p => p.Group == g.Id)) continue;
            if (g.Order == GroupOrder.Move && NearestEnemyOf(g) is { } enemy) StartAttack(g, enemy);
            Emit(new GameEvent(GameEventKind.Storm, g.Owner, Target: g.Id, At: GroupCenter(g), Unit: g.Unit));
        }
        foreach (var p in men) StartStorm(p, signal: true);
        CallToCharge(hero, t);
    }

    // ---- Smällarna ----

    private bool IsTimidAtWork(Person p) => p.Unit < 0 && IsTimid(p) && p.Mood > 0 && TickCount >= p.CalmUntil && p.Job is not (PersonJob.ToHome or PersonJob.Resting);

    /// <summary>Skrämmer smällarna bort den andres katt eller hund?</summary>
    private bool IsScaredOff(Person hero, HeroTrick t, Scouts.Scout s) =>
        s.IsOut && s.State != Scouts.ScoutState.Fleeing && AreEnemies(s.Owner, hero.Owner) && Chebyshev(s.Tile, hero.Tile) <= t.Radius;

    private void ScareByCrackers(Person hero, HeroTrick t, Person p)
    {
        if (p.Unit < 0)
        {
            Frighten(p, hero.Tile);
            return;
        }
        if (p.StormTicks > 0) EndStorm(p);
        // Hönsen tappar dubbelt, som av allt annat som skrämmer dem.
        if (Data.Units[p.Unit].Animal) Hurt(p, IsTimid(p) ? 2 * t.Mood : t.Mood, null);
    }

    /// <summary>En gång i sekunden: är gubben hemma vid stugan fylls det som är tomt, om förrådet har det den kostar.</summary>
    private void UpdateTricks()
    {
        UpdateSlings();
        FindLostThings();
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
