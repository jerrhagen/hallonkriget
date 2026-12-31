using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim;

/// <summary>
/// Kafferasten och kaffedrängen, designdokumentet (Mat och humör). Var tionde minut tar alla soldater
/// rast där de står i en minut. Den som inte har fått kaffe när rasten är slut tappar 20 humör, och
/// gruppen står still en minut till. Kaffet kommer med kaffedrängen, som bär upp till 10 koppar och 4 portioner
/// mat och räcker dem till alla inom två rutor, eller från ett eget kafferep inom 8 rutor. Finns inget kaffe tar
/// han surrogat: den som får det muttrar och tappar lite humör, men står kvar. Utanför rasten bjuder drängen
/// hungriga soldater på mat.
/// </summary>
public sealed partial class GameState
{
    /// <summary>Soldater så här nära ett eget kafferep med kaffe på bordet hämtar sin kopp själva.</summary>
    public const int TableReach = 8;

    /// <summary>Pågår kafferasten?</summary>
    public bool IsCoffeeBreak => !IsBattlefield && BreakStarted(TickCount) >= 0;

    /// <summary>Ticket då rasten som pågår började, eller -1.</summary>
    private int BreakStarted(int tick)
    {
        int every = Data.Combat.BreakEveryTicks;
        if (every <= 0 || tick < every) return -1;
        int start = tick - tick % every;
        return tick - start < Data.Combat.BreakTicks ? start : -1;
    }

    /// <summary>
    /// Rasten gäller den som kan rusta en kaffedräng. I kampanjens första strider är han låst, och då finns ingen
    /// som kan komma med kaffet. Det gör det inte heller för vakten från start innan gården har en loge att rusta honom i.
    /// På ett slagfält är det ingen rast.
    /// </summary>
    public bool HasCoffeeBreak(byte player)
    {
        if (IsBattlefield || HasOnlyTheWatch(player)) return false;
        foreach (var u in Data.Units)
            if (u.Server && u.AllowedFor(_players[player].Faction) && IsUnlocked(player, u)) return true;
        return false;
    }

    /// <summary>Djur, gubben och drängen själv dricker inget kaffe.</summary>
    private bool DrinksCoffee(Person p)
    {
        if (p.Role != PersonRole.Soldier || p.Job != PersonJob.Soldiering || p.Group < 0) return false;
        var u = Data.Units[p.Unit];
        return u.Recruits > 0 && !u.Hero && !u.Server && HasCoffeeBreak(p.Owner);
    }

    private void CoffeeBreak()
    {
        int every = Data.Combat.BreakEveryTicks;
        if (every <= 0 || TickCount < every) return;
        int phase = TickCount % every;
        if (phase == 0)
        {
            foreach (var p in _people)
            {
                if (!DrinksCoffee(p)) continue;
                p.CoffeeDue = true;
                var g = _groups[p.Group];
                g.StillUntil = IntMath.Max(g.StillUntil, TickCount + Data.Combat.BreakTicks);
            }
        }
        else if (phase < Data.Combat.BreakTicks - 1 && phase % TicksPerSecond == 0)
        {
            foreach (var p in _people)
                if (p.CoffeeDue && NearTableWithCoffee(p) is { } table && table.TakeInput(Data.GoodIndex("kaffe"))) Drink(p, null, table.Id);
        }
        else if (phase == Data.Combat.BreakTicks - 1)
        {
            // Sista ticket i rasten, så att gruppen inte hinner ta ett steg innan den sätter sig.
            foreach (var p in _people)
            {
                if (!p.CoffeeDue) continue;
                p.CoffeeDue = false;
                if (p.Group < 0) continue;
                var g = _groups[p.Group];
                g.StillUntil = IntMath.Max(g.StillUntil, TickCount + 1 + Data.Combat.BreakTicks);
                Emit(new GameEvent(GameEventKind.NoCoffee, p.Owner, p.Id, At: p.Tile));
                Disappoint(p, Data.Combat.NoCoffeeMood);
            }
        }
    }

    /// <summary>Drar humör utan att det är en strid: hungern går som vanligt, och ingen får medalj av det.</summary>
    private void Disappoint(Person p, int mood)
    {
        if (p.Mood <= 0) return;
        p.Mood -= mood;
        if (p.Mood <= 0) GiveUp(p);
    }

    private Building? NearTableWithCoffee(Person p)
    {
        int coffee = Data.GoodIndex("kaffe");
        foreach (var b in _buildings)
            if (b.Owner == p.Owner && b.Def.Table > 0 && b.Stage == BuildingStage.Done && !b.IsTaken
                && b.InputCount(coffee) > 0 && Chebyshev(b.Entrance, p.Tile) <= TableReach) return b;
        return null;
    }

    /// <summary>Kaffet kommer från drängen (server) eller från kafferepet table.</summary>
    private void Drink(Person p, Person? server, int table = -1)
    {
        p.CoffeeDue = false;
        int coffee = Data.GoodIndex("kaffe");
        int mood = Data.Food(coffee)?.Mood ?? 0;
        p.Mood = IntMath.Min(MaxMood(p), p.Mood + mood);
        _players[p.Owner].Eaten[coffee]++;
        Emit(new GameEvent(GameEventKind.Served, p.Owner, server?.Id ?? -1, p.Id, table, p.Tile, coffee));
    }

    /// <summary>Surrogat. Hen muttrar, och gruppen står kvar.</summary>
    private void DrinkSurrogate(Person p, Person server)
    {
        p.CoffeeDue = false;
        int surrogate = Data.GoodIndex("surrogatkaffe");
        _players[p.Owner].Eaten[surrogate]++;
        Emit(new GameEvent(GameEventKind.Served, p.Owner, server.Id, p.Id, At: p.Tile, Good: surrogate));
        Disappoint(p, Data.Combat.SurrogateMood);
    }

    // ---- Kaffedrängen ----

    /// <summary>
    /// Under rasten går drängen till närmaste soldat som väntar på kaffe, och två drängar går åt var sitt håll.
    /// Annars till närmaste hungriga soldat inom 20 rutor. Fattas det något på brickan hämtar han kaffe och den bästa
    /// maten i närmaste förråd, men inte den sista minuten före rasten om han har kaffe att ge.
    /// </summary>
    private void UpdateServer(Person p, UnitDef u)
    {
        if (p.StepProgress < p.StepTotal)
        {
            p.StepProgress += EffectiveSpeed(p);
            return;
        }

        // Kaffet först: rasten är kort, och hungern kan vänta en minut.
        Person? guest = null;
        if (p.TrayCups > 0) guest = NearestOwnSoldier(p, q => q.CoffeeDue, Data.Combat.ServeRadius)
            ?? NearestOwnSoldier(p, q => q.CoffeeDue && !HasOtherServer(p, q), 40) ?? NearestOwnSoldier(p, q => q.CoffeeDue, 40);

        // Drängen äter själv ur brickan lika tidigt som han bjuder de andra, eller på kafferepet när den är tom.
        if (guest is null && p.TrayFood > 0 && (p.MealDue || p.Mood * 100 <= MaxMood(p) * Data.Combat.SoldierEatAt))
        {
            Serve(p, p);
            return;
        }
        if (guest is null && (Hungry(p) || p.MealDue))
        {
            bool sent = p.MealDue && !Hungry(p);
            p.MealDue = false;
            if (sent ? SendToEat(p) : TryGoEat(p)) return;
        }

        if (guest is null && p.TrayFood > 0) guest = NearestOwnSoldier(p, q => q.MealDue && q.Job == PersonJob.Soldiering && !Data.Units[q.Unit].Server && Data.Units[q.Unit].Recruits > 0, int.MaxValue);
        if (guest is null && p.TrayFood > 0) guest = NearestOwnSoldier(p, q => q.Mood * 100 <= MaxMood(q) * Data.Combat.SoldierEatAt && q.Job == PersonJob.Soldiering && Data.Units[q.Unit].Recruits > 0, 20);
        if (guest is not null)
        {
            if (Chebyshev(guest.Tile, p.Tile) <= Data.Combat.ServeRadius)
            {
                StopWalking(p);
                Serve(p, guest);
                return;
            }
            if (PathGoal(p) != guest.Tile) WalkTo(p, guest.Tile);
            FollowPath(p, u);
            return;
        }

        if (TreatsNeighbour(p, u)) return;

        if (!(p.TrayCups > 0 && BreakIsNear) && NearestStoreWithTray(p) is { } store)
        {
            if (p.Tile == store.Entrance)
            {
                StopWalking(p);
                FillTray(p, store);
                return;
            }
            if (PathGoal(p) != store.Entrance && !WalkTo(p, store.Entrance)) return;
            FollowPath(p, u);
            return;
        }

        var g = _groups[p.Group];
        var slot = SlotFor(g, g.Members.IndexOf(p.Id), p);
        if (p.Tile == slot) StopWalking(p);
        else if (PathGoal(p) == slot || WalkTo(p, slot)) FollowPath(p, u);
    }

    /// <summary>Mindre än en minut till nästa rast, eller mitt i den.</summary>
    private bool BreakIsNear
    {
        get
        {
            int every = Data.Combat.BreakEveryTicks;
            return every > 0 && (IsCoffeeBreak || every - TickCount % every <= Data.Combat.BreakTicks);
        }
    }

    /// <summary>Är en annan dräng med kaffe redan framme hos soldaten eller på väg dit?</summary>
    private bool HasOtherServer(Person p, Person guest)
    {
        foreach (var q in _people)
            if (q.Owner == p.Owner && q.Id != p.Id && q.TrayCups > 0 && q.Role == PersonRole.Soldier
                && Chebyshev(PathGoal(q) ?? q.Tile, guest.Tile) <= Data.Combat.ServeRadius) return true;
        return false;
    }

    /// <summary>
    /// Så många koppar vill drängen ha på brickan: en till var och en i armén som ingen annan dräng bär till, minst fyra
    /// och högst tio. Kaffet betalar också eleverna i Lillstugan, så han tar inte mer än det finns soldater.
    /// </summary>
    private int CoffeeWanted(Person p)
    {
        int cups = 0;
        foreach (var q in _people)
        {
            if (q.Owner != p.Owner) continue;
            if (DrinksCoffee(q)) cups++;
            else if (q.Id != p.Id) cups -= q.TrayCups;
        }
        return IntMath.Clamp(cups, Data.Combat.Tray, Data.Combat.TrayCoffee);
    }

    private Person? NearestOwnSoldier(Person p, System.Func<Person, bool> wants, int radius)
    {
        Person? best = null;
        int bestDistance = int.MaxValue;
        foreach (var q in _people)
        {
            if (q.Owner != p.Owner || q.Role != PersonRole.Soldier || q.Id == p.Id) continue;
            int d = Chebyshev(p.Tile, q.Tile);
            if (d <= radius && d < bestDistance && wants(q)) (bestDistance, best) = (d, q);
        }
        return best;
    }

    private void Serve(Person server, Person guest)
    {
        if (guest.CoffeeDue && server.TrayCoffee > 0 && guest != server)
        {
            server.TrayCoffee--;
            Drink(guest, server);
            return;
        }
        if (guest.CoffeeDue && server.TraySurrogate > 0 && guest != server)
        {
            server.TraySurrogate--;
            DrinkSurrogate(guest, server);
            return;
        }
        if (server.TrayFood > 0 && Data.Food(server.TrayFoodGood) is { } food)
        {
            server.TrayFood--;
            guest.MealDue = false;
            Emit(new GameEvent(GameEventKind.Served, guest.Owner, server.Id, guest.Id, At: guest.Tile, Good: food.Good));
            guest.Mood = IntMath.Min(MaxMood(guest), guest.Mood + food.Mood);
            _players[guest.Owner].Eaten[food.Good]++;
            if (server.TrayFood == 0) server.TrayFoodGood = -1;
        }
    }

    /// <summary>
    /// Närmaste egna hus som har kaffe eller mat som får plats på brickan: ett förråd, eller Lanthandeln och mjölkpallen
    /// med kaffe som ingen bärare är på väg efter. Finns inget kaffe duger surrogat, också direkt från rosteriet. Långt
    /// från gården går han inte hem för en enda portion mat, bara när hälften är borta.
    /// </summary>
    private Building? NearestStoreWithTray(Person p)
    {
        int cup = CupsToFetch(p.Owner), missing = CoffeeWanted(p) - p.TrayCups, meals = Data.Combat.Tray - p.TrayFood;
        if (missing <= 0 && meals <= 0) return null;
        Building? best = null;
        int bestDistance = int.MaxValue;
        foreach (var b in _buildings)
        {
            if (b.Owner != p.Owner || b.Stage != BuildingStage.Done || b.IsTaken) continue;
            bool useful = (missing > 0 && Available(b, cup) > 0) || (b.Def.IsStorage && meals > 0 && TrayFoodIn(b, p) >= 0
                && (meals * 2 >= Data.Combat.Tray || Chebyshev(b.Entrance, p.Tile) <= SoldierTableReach));
            if (!useful) continue;
            int d = Distance(p.Tile, b.Entrance);
            if (d < bestDistance) (bestDistance, best) = (d, b);
        }
        return best;
    }

    /// <summary>Det drängen hämtar till rasten: kaffe så länge det finns någonstans på gården, annars surrogat.</summary>
    private int CupsToFetch(byte owner)
    {
        int coffee = Data.GoodIndex("kaffe");
        return Offered(owner, coffee, null) > 0 ? coffee : Data.GoodIndex("surrogatkaffe");
    }

    /// <summary>Den bästa maten i förrådet, eller den som redan ligger på brickan. Kaffe räknas inte som mat här.</summary>
    private int TrayFoodIn(Building store, Person p)
    {
        if (p.TrayFoodGood >= 0) return store.CanGive(p.TrayFoodGood) > 0 ? p.TrayFoodGood : -1;
        int coffee = Data.GoodIndex("kaffe");
        foreach (var f in Data.Foods)
            if (f.Good != coffee && f.IsMeal && store.CanGive(f.Good) > 0) return f.Good;
        return -1;
    }

    private void FillTray(Person p, Building store)
    {
        int coffee = Data.GoodIndex("kaffe"), cups = CoffeeWanted(p);
        while (p.TrayCups < cups && Available(store, coffee) > 0 && store.TakeOutput(coffee)) p.TrayCoffee++;
        int surrogate = Data.GoodIndex("surrogatkaffe");
        if (CupsToFetch(p.Owner) == surrogate)
            while (p.TrayCups < cups && Available(store, surrogate) > 0 && store.TakeOutput(surrogate)) p.TraySurrogate++;
        if (!store.Def.IsStorage) return;
        int food = TrayFoodIn(store, p);
        if (food < 0) return;
        p.TrayFoodGood = food;
        while (p.TrayFood < Data.Combat.Tray && store.TakeOutput(food)) p.TrayFood++;
    }
}
