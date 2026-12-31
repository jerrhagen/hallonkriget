using System.Collections.Generic;
using Hallonkriget.Sim.Ai;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;
using Hallonkriget.Sim.Places;

namespace Hallonkriget.Sim;

/// <summary>
/// Datorns gubbe och platserna, reflex 6. Bara i en match där kartan har platser: utan dem finns inget ComputerState.Hero, och
/// datorn gör exakt som förut.
///
/// Gubben gör en sak i taget, den första i listan som gäller (Decide): går hem när han är slut eller när de är för många, hjälper
/// till när gården anfalls, går med när armén anfaller, och går annars till en plats. Han väljer den som snabbast ger något: vägen
/// dit, tiden det tar att hissa vimpeln och en del av tiden tills den betalar. En egen plats som snart betalar går före.
///
/// Soldater som blir över vaktar en plats på den egna sidan (GuardPlaces), och går dit och röjer när någon annan står där.
/// Grannens gubbe är ingen armé: när han kommer ensam går några stycken ut mot honom (HuntHero).
/// </summary>
public sealed partial class GameState
{
    /// <summary>Så långt bort ser datorn efter vilka som är emot gubben, och vilka av det egna folket som är med honom.</summary>
    private const int DangerRadius = 10;

    /// <summary>Så många räfsor räknar datorn en pigg gubbe som, uppe i sitt torn, och med bara käppen när skotten är slut.</summary>
    private const int HeroRakes = 3, TowerRakes = 6, CaneRakes = 1;

    /// <summary>Så länge vilar han högst hemma. Kan han inte vila, som när stugan är tagen, går han ut ändå.</summary>
    private const int RestTicks = 75 * TicksPerSecond;

    /// <summary>Den som har flytt håller sig undan så länge, i stället för att vända så fort ingen är nära.</summary>
    private const int FleeTicks = 12 * TicksPerSecond;

    /// <summary>Tar det så mycket längre tid än det borde är något i vägen. Då väljer han en annan plats en stund.</summary>
    private const int StuckTicks = 90 * TicksPerSecond, AvoidTicks = 180 * TicksPerSecond;

    /// <summary>Det som gör en plats lite sämre eller bättre, i tick: en fiende som är på väg dit, och en ägare som ligger hemma.</summary>
    private const int ContestedTicks = 15 * TicksPerSecond, AbandonedTicks = 10 * TicksPerSecond, KeepTicks = 8 * TicksPerSecond;

    /// <summary>
    /// Så långt från sin plats får han vara utan att kallas tillbaka. Den som står still och slåss följer efter den som går, och en
    /// gubbe som går vänder sig inte om: utan det här gick den ena efter den andra tvärs över kartan.
    /// </summary>
    private const int LeashTiles = 5;

    /// <summary>Så nära är den som förföljer honom.</summary>
    private const int HeelTiles = 2;

    /// <summary>Så långt bort får armén vara för att han ska gå efter den: han är långsammare än räfsorna.</summary>
    private const int ArmyReach = 45;

    private void PlayHero(Player player, ComputerState ai, ComputerPlan plan, Building home)
    {
        if (_places.Count == 0) return;
        var level = HeroLevel.For(player.Difficulty);
        var state = ai.Hero ??= new ComputerHero();
        SendHeroOut(player, ai, state, plan, level, home);
        LeadGang(player.Id, state, level, home);
    }

    private void SendHeroOut(Player player, ComputerState ai, ComputerHero state, ComputerPlan plan, HeroLevel level, Building home)
    {
        GuardPlaces(player.Id, ai, state, plan, level, home);
        if (HeroOf(player.Id) is not { Group: >= 0 } hero)
        {
            // Hemma i sängen, och pigg när han kommer ut igen.
            (state.Errand, state.Place, state.Resting, state.WornAt) = (HeroErrand.None, -1, false, int.MaxValue);
            return;
        }
        if (TickCount < state.LookAt) return;
        state.LookAt = TickCount + level.LookTicks;
        PlayTricks(player.Id, level, hero);
        // Där det slåss följer han med de andra och måste tänka om oftare.
        if (TickCount < state.ThinkAt && state.Errand is not (HeroErrand.Defend or HeroErrand.Army or HeroErrand.Fight)) return;
        state.ThinkAt = TickCount + level.ThinkTicks;

        var g = _groups[hero.Group];
        bool strayed = g.Order == GroupOrder.Idle && Chebyshev(hero.Tile, g.Anchor) > LeashTiles;
        // Ett taget hus och inga soldater: gubben går hem, och där säger TakeBack vilken dörr han ska stå vid.
        bool mustRetake = ArmySize(player.Id) == 0 && _buildings.Exists(b => b.Owner == player.Id && b.IsTaken);
        if (mustRetake && WaitsAtHome(g, home) && !strayed) return;

        // Förföljs han av någon han rår på vänder han sig om. Går han vidare blir han slagen i ryggen hela vägen.
        if (AtHisHeels(hero) is { } foe && Dares(player.Id, hero.Tile, WorthOf(hero), level))
        {
            (state.Errand, state.Place) = (HeroErrand.Fight, -1);
            if (g.Order != GroupOrder.AttackGroup || g.Target != foe.Group) AttackGroup(player.Id, g.Id, foe.Group);
            return;
        }

        var (errand, to, place) = mustRetake ? (HeroErrand.Defend, Doorstep(home), null) : Decide(player, ai, state, level, home, hero);
        int at = place?.Id ?? -1;
        if (errand != state.Errand || at != state.Place) (state.Errand, state.Place, state.Until) = (errand, at, TickCount + WalkTicks(hero, to) + StuckTicks);
        // Efter armén går han i stora steg, så att han inte får en ny order för varje ruta de rör sig. Den som går skjuter inte.
        int slack = errand switch
        {
            HeroErrand.Army => 3,
            HeroErrand.Defend => hero.CombatTicks > 0 ? 3 : 1,
            _ => 0,
        };
        if (!strayed && g.Order is GroupOrder.Idle or GroupOrder.Move && Chebyshev(g.Anchor, to) <= slack) return;
        MoveGroup(player.Id, g.Id, to);
    }

    /// <summary>Så många rutor före gubben står gänget, åt grannens håll, och så lite spelar det ingen roll att de står fel.</summary>
    private const int GangAhead = 2, GangSlack = 2;

    /// <summary>
    /// Gänget går med gubben till platserna, strax före honom, och hem igen. När han är med armén, sitter i tornet eller vilar står det
    /// vid stugan: det är till för platserna och de små mötena där. När det gick med honom överallt förlorade den låtsade nybörjaren
    /// oftare. Den som är trött går hem tills den är pigg, som han. När gården har fått sina första soldater är gängets krig slut, och det
    /// stannar hemma: då vaktar soldaterna platserna (GuardPlaces).
    /// </summary>
    private void LeadGang(byte player, ComputerHero state, HeroLevel level, Building home)
    {
        if (!HasGang) return;
        var his = HeroOf(player) is { Group: >= 0 } hero ? _groups[hero.Group] : null;
        bool withHim = his is not null && state.Errand is HeroErrand.Visit or HeroErrand.Fight && ArmySize(player) == 0;
        var rival = EnemyToAttack(player, home) is var enemy && enemy != GameMap.NoOwner ? HomeOf(enemy)!.Entrance : home.Entrance;
        foreach (var g in _groups)
        {
            if (g.Owner != player || g.IsEmpty || !Data.Units[g.Unit].Gang) continue;
            bool goes = withHim && AverageMood(g) >= (WaitsAtHome(g, home) ? level.FitPercent : level.HomePercent);
            if (goes && his!.Order == GroupOrder.AttackGroup)
            {
                if (g.Order != GroupOrder.AttackGroup || g.Target != his.Target) AttackGroup(player, g.Id, his.Target);
                continue;
            }
            // Den som slåss där gubben är slåss klart.
            if (goes && g.InBattle && g.Order == GroupOrder.Idle) continue;
            var to = Towards(goes ? his!.Anchor : Doorstep(home), rival, GangAhead);
            if (g.Order is GroupOrder.Idle or GroupOrder.Move && Chebyshev(g.Anchor, to) <= GangSlack) continue;
            MoveGroup(player, g.Id, to);
        }
    }

    /// <summary>Fiendesoldaten som går alldeles bakom honom och slår, medan han själv är på väg någonstans.</summary>
    private Person? AtHisHeels(Person hero)
    {
        if (_groups[hero.Group].Order == GroupOrder.Idle || hero.CombatTicks == 0) return null;
        Person? best = null;
        foreach (var p in _people)
            if (AreEnemies(p.Owner, hero.Owner) && TakesRoom(p) && p.Group >= 0 && Chebyshev(p.Tile, hero.Tile) <= HeelTiles
                && (best is null || Distance(p.Tile, hero.Tile) < Distance(best.Tile, hero.Tile))) best = p;
        return best;
    }

    /// <summary>Vad gubben ska göra nu, var han ska stå, och vilken plats det gäller.</summary>
    private (HeroErrand Errand, TilePoint To, Place? Place) Decide(Player player, ComputerState ai, ComputerHero state, HeroLevel level, Building home, Person hero)
    {
        var door = Doorstep(home);
        if (TickCount < level.From) return (HeroErrand.None, door, null);
        int own = WorthOf(hero);

        // Hem i tid: de är för många, humöret är lågt eller skotten är slut.
        if (!Dares(player.Id, hero.Tile, own, level)) state.FleeUntil = TickCount + FleeTicks;
        if (TickCount < state.FleeUntil) return (HeroErrand.Flee, door, null);
        if (NeedsRest(state, level, hero)) return (HeroErrand.Rest, door, null);

        if (Attackers(player.Id) is { } threat) return StandBy(player.Id, ai, level, home, hero, threat);
        if (level.WithArmy && ai.Attacking && ArmyAt(player.Id, ai, home) is { } army && CatchesUp(ai, hero, army))
            return TowerNear(player.Id, level, hero, army) is { } post ? (HeroErrand.Tower, post.Tile, post) : (HeroErrand.Army, Towards(army, home.Entrance, 3), null);
        if (ChooseVisit(player.Id, state, level, home, hero, own) is { } visit) return (HeroErrand.Visit, visit.Tile, visit);

        // Allt är taget, och inget betalar än. Då vilar han hemma, och står sedan i tornet närmast gården, om det finns ett.
        if (level.Tower && hero.Mood * 100 >= MaxMood(hero) * level.FitPercent && OwnTower(player.Id, home) is { } tower) return (HeroErrand.Tower, tower.Tile, tower);
        return (HeroErrand.None, door, null);
    }

    /// <summary>
    /// Är han slut, eller vilar han redan? Han vilar tills han är pigg nog, eller tills tiden är ute. Fick han inget humör av det går
    /// han hem igen först när han har blivit sämre än då. I tornet får han nya skott, så därifrån går han inte för deras skull.
    /// </summary>
    private bool NeedsRest(ComputerHero state, HeroLevel level, Person hero)
    {
        int max = MaxMood(hero);
        if (state.Resting)
        {
            bool fit = hero.Mood * 100 >= max * level.FitPercent && hero.Shots > 0;
            if (!fit && TickCount < state.RestUntil) return true;
            state.Resting = false;
            state.WornAt = fit ? int.MaxValue : hero.Mood * 9 / 10;
            return false;
        }
        if ((hero.Shots > 0 || TowerOf(hero) is not null) && (hero.Mood * 100 >= max * level.HomePercent || hero.Mood >= state.WornAt)) return false;
        state.Resting = true;
        state.RestUntil = TickCount + WalkTicks(hero, HomeOf(hero.Owner)!.Entrance) + RestTicks;
        return true;
    }

    // ---- Valet av plats ----

    /// <summary>Platsen som snabbast ger något, eller null när det inte finns någon att ta. En egen som strax betalar går före de andra.</summary>
    private Place? ChooseVisit(byte player, ComputerHero state, HeroLevel level, Building home, Person hero, int own)
    {
        // Står han vid samma plats för länge är något i vägen, och då får den vara en stund.
        if (state.Errand == HeroErrand.Visit && state.Place >= 0 && _places[state.Place].Flag != player && TickCount > state.Until)
            (state.Avoid, state.AvoidUntil) = (state.Place, TickCount + AvoidTicks);
        Place? best = null;
        int bestScore = int.MaxValue;
        foreach (var place in _places)
        {
            if (place.Id == state.Avoid && TickCount < state.AvoidUntil) continue;
            if (ScoreOf(player, state, level, home, hero, place) is not { } score || score >= bestScore || !Dares(player, place.Tile, own, level)) continue;
            (best, bestScore) = (place, score);
        }
        return best;
    }

    /// <summary>Hur länge det dröjer innan platsen ger något, i tick, eller null när han inte har något där att göra.</summary>
    private int? ScoreOf(byte player, ComputerHero state, HeroLevel level, Building home, Person hero, Place place)
    {
        int walk = WalkTicks(hero, place.Tile), left = TicksToPayment(place);
        if (place.Flag == player)
        {
            // Den egna: han ska vara där strax före klockslaget, om han hinner.
            bool soon = level.EarlyTicks > 0 && left >= 0 && left >= walk * 3 / 4 && left <= walk + level.EarlyTicks;
            return soon ? left - DayTicks : null;
        }
        if (place.Flag != GameMap.NoOwner && !AreEnemies(place.Flag, player)) return null;

        int there = walk + Data.Places!.TakeTicks - (place.Taker == player ? place.TakeTicks : 0);
        // Grannens plats på grannens sida är hans igen om en stund. Den är värd vägen bara när den betalar innan dess, och tornet där
        // bara när hans gubbe inte är ute.
        if (place.Flag != GameMap.NoOwner && !IsOnOurSide(player, home, place.Tile) && (left < 0 ? HeroOf(place.Flag) is not null : left < there || left > there + SoonTicks)) return null;
        // Tornet ger inget på en viss tid. Det räknas som en plats som betalar om ett drygt halvt dygn.
        int wait = left < 0 ? DayTicks * 2 / 3 : left >= there ? left - there : left + DayTicks - there;
        int score = there + wait / 8;
        foreach (var rival in _players)
        {
            if (rival.Id == player) continue;
            bool enemy = AreEnemies(rival.Id, player);
            bool nearer = HeroOf(rival.Id) is { } other && WalkTicks(other, place.Tile) < walk;
            // Två i samma lag går till var sin plats: den som är närmast får den.
            if (!enemy && nearer) return null;
            if (enemy && nearer) score += ContestedTicks;
            if (enemy && place.Flag == rival.Id && HeroOf(rival.Id) is null) score -= AbandonedTicks;
        }
        return state.Errand == HeroErrand.Visit && state.Place == place.Id ? score - KeepTicks : score;
    }

    /// <summary>Ett dygn, och så långt i förväg det lönar sig att ta en plats som grannen snart tar tillbaka.</summary>
    private const int DayTicks = GameClock.WeekTicks / 7, SoonTicks = DayTicks / 4;

    /// <summary>Ungefär så lång tid tar det honom att gå dit. Vägen är lite längre än fågelvägen.</summary>
    private int WalkTicks(Person p, TilePoint to) => Distance(p.Tile, to) * 100 / Data.Units[p.Unit].Speed * 6 / 5;

    // ---- Striden ----

    /// <summary>De som är emot honom vid rutan, mot honom själv, det egna folket där och gänget som går med honom dit.</summary>
    private bool Dares(byte player, TilePoint at, int own, HeroLevel level)
    {
        int foes = 0, friends = own;
        var hero = HasGang ? HeroOf(player) : null;
        foreach (var p in _people)
        {
            if (p.Role != PersonRole.Soldier || p.Job != PersonJob.Soldiering || p.Unit < 0 || Data.Units[p.Unit].Server) continue;
            bool along = hero is not null && p.Owner == player && Data.Units[p.Unit].Gang && Chebyshev(p.Tile, hero.Tile) <= DangerRadius;
            if (!along && Chebyshev(p.Tile, at) > DangerRadius) continue;
            if (AreEnemies(p.Owner, player)) foes += WorthOf(p);
            else if (!IsHero(p)) friends += WorthOf(p);
        }
        return foes * 100 <= friends * level.DarePercent;
    }

    /// <summary>Vad en soldat är värd i strid, räknat som i Worth: en mätt räfsa är hundra.</summary>
    internal int WorthOf(Person p)
    {
        var u = Data.Units[p.Unit];
        if (u.Hero) return (TowerOf(p) is not null ? TowerRakes : p.Shots > 0 ? HeroRakes : CaneRakes) * Rake * p.Mood / MaxMood(p);
        // Humöret mot det enheten har hemma på gården: på ett slagfält har alla mer, och gubben räknas i delar av sitt.
        return p.Mood * u.Mood / MaxMood(p) * IntMath.Max(u.Attack + u.Defence, u.Scare is { TimidOnly: false } ? 5 : 1) * Rake / 300;
    }

    /// <summary>
    /// Gården är anfallen: han klättrar upp i tornet om det är nära, ställer sig med de andra vid logen om de är för få, eller hos
    /// dem som möter fienden.
    /// </summary>
    private (HeroErrand, TilePoint, Place?) StandBy(byte player, ComputerState ai, HeroLevel level, Building home, Person hero, Person threat)
    {
        // Det slåss där fienden är, eller vid huset som den är på väg till.
        var aim = _groups[threat.Group] is { Order: GroupOrder.AttackBuilding } g0 && _buildings[g0.Target].Owner == player ? _buildings[g0.Target].Entrance : threat.Tile;
        if ((TowerNear(player, level, hero, threat.Tile) ?? TowerNear(player, level, hero, aim)) is { } tower) return (HeroErrand.Tower, tower.Tile, tower);
        if (LastStand(player, ai, home) is { } stand) return (HeroErrand.Defend, stand, null);
        Group? nearest = null;
        foreach (var g in _groups)
            if (g.Owner == player && !g.IsEmpty && IsFightingGroup(g) && Chebyshev(GroupCenter(g), threat.Tile) <= 2 * ThreatRadius
                && (nearest is null || Distance(GroupCenter(g), threat.Tile) < Distance(GroupCenter(nearest), threat.Tile))) nearest = g;
        if (nearest is null) return (HeroErrand.Defend, Doorstep(home), null);
        // Han är långsammare än räfsorna. Innan de har mött fienden går han lite före, så att de springer förbi honom, och sedan står
        // han strax bakom dem.
        var middle = GroupMiddle(nearest);
        return (HeroErrand.Defend, nearest.InBattle ? Towards(middle, home.Entrance, 2) : Towards(middle, threat.Tile, 4), null);
    }

    /// <summary>
    /// Fienden som gården ska försvaras mot: den första soldaten inom ThreatRadius från ett eget hus. Den som är på väg till eller från
    /// hallonen räknas bara nära stugan, bodarna eller logen, eller när den har fått order att ta ett hus. heroes: räkna också en gubbe.
    /// Ensam är han annars inget hot, för han tar inga hus.
    /// </summary>
    private Person? Threat(byte player, bool heroes, int radius = ThreatRadius)
    {
        foreach (var q in _people)
        {
            if (!AreEnemies(player, q.Owner) || q.Role != PersonRole.Soldier || q.Job != PersonJob.Soldiering || q.Group < 0 || (!heroes && IsOfTheHousehold(q))) continue;
            // Den som är på väg till eller från hallonen går förbi samlarnas hus och är inget hot mot gården. Dem tar vakten vid
            // snåret hand om. Den räknas först när den kommer nära stugan, bodarna eller logen, eller har fått order att ta ett hus.
            bool passing = HasThicketVictory && _groups[q.Group].Order != GroupOrder.AttackBuilding;
            if (passing && IsNearThicket(q.Tile)) continue;
            foreach (var b in _buildings)
                if (b.Owner == player && !b.Def.IsWall && Chebyshev(b.Entrance, q.Tile) <= radius && (!passing || b.Def.IsStorage || b.Def.Barracks)) return q;
        }
        return null;
    }

    /// <summary>
    /// Hotet, när det är ett anfall: någon har fått order att slå till, eller står redan i strid. Den som är på väg för att ta ett hus
    /// räknas från dubbla avståndet, för gubben är långsam och ska hinna hem och upp i tornet.
    /// </summary>
    private Person? Attackers(byte player)
    {
        if (Threat(player, heroes: false) is { } q && (_groups[q.Group].Order is GroupOrder.AttackBuilding or GroupOrder.AttackGroup || q.CombatTicks > 0)) return q;
        return Threat(player, heroes: false, 2 * ThreatRadius) is { } far && _groups[far.Group] is { Order: GroupOrder.AttackBuilding } g && _buildings[g.Target].Owner == player ? far : null;
    }

    /// <summary>Var armén är under det egna anfallet: samlingsplatsen medan den samlas, och sedan den största gruppen som är ute.</summary>
    private TilePoint? ArmyAt(byte player, ComputerState ai, Building home)
    {
        if (ai.WaveGroups > 0) return ai.Rally;
        Group? biggest = null;
        foreach (var g in _groups)
            if (g.Owner == player && !g.IsEmpty && IsFightingGroup(g) && !HasOtherWork(ai, g) && !WaitsAtHome(g, home) && (biggest is null || g.Members.Count > biggest.Members.Count)) biggest = g;
        // Mitten och inte ledaren, som kan vara den som går sist.
        return biggest is null ? null : GroupMiddle(biggest);
    }

    /// <summary>Hinner han till samlingsplatsen innan vågen går därifrån, eller är armén så nära att det lönar sig att gå efter?</summary>
    private bool CatchesUp(ComputerState ai, Person hero, TilePoint army) =>
        ai.WaveGroups > 0 ? TickCount + WalkTicks(hero, army) <= ai.WaveStart + ai.WaveTravel + GatherTicks : Chebyshev(hero.Tile, army) <= ArmyReach;

    /// <summary>Det egna jakttornet som når dit det slåss, om han hinner upp och de som är där tillsammans klarar sig.</summary>
    private Place? TowerNear(byte player, HeroLevel level, Person hero, TilePoint fight)
    {
        if (!level.Tower) return null;
        Place? best = null;
        foreach (var p in _places)
        {
            if (!p.Def.IsTower || p.Flag != player || Chebyshev(p.Tile, fight) > p.Def.TowerRange + 4 || Chebyshev(p.Tile, hero.Tile) > 2 * DangerRadius) continue;
            if (NearestFoe(player, p.Tile) is { } foe && Chebyshev(foe.Tile, p.Tile) <= 1 && p.Tile != hero.Tile) continue;
            if (!Dares(player, p.Tile, WorthOf(hero), level)) continue;
            if (best is null || Distance(p.Tile, fight) < Distance(best.Tile, fight)) best = p;
        }
        return best;
    }

    /// <summary>Det egna tornet närmast gården, om det är så nära att han hinner hem.</summary>
    private Place? OwnTower(byte player, Building home)
    {
        Place? best = null;
        foreach (var p in _places)
            if (p.Def.IsTower && p.Flag == player && Chebyshev(p.Tile, home.Entrance) <= 2 * ThreatRadius && (best is null || Distance(p.Tile, home.Entrance) < Distance(best.Tile, home.Entrance))) best = p;
        return best;
    }

    /// <summary>Grannens gubbe är ensam på gården: några går ut mot honom, och resten står kvar.</summary>
    private void HuntHero(byte player, ComputerState ai, Building home)
    {
        int hunt = HeroLevel.For(_players[player].Difficulty).Hunt;
        if (hunt == 0 || ai.Attacking || Threat(player, heroes: true) is not { } thief) return;
        int missing = hunt * Rake;
        foreach (var g in _groups)
            if (g.Owner == player && !g.IsEmpty && g.Order == GroupOrder.AttackGroup && g.Target == thief.Group) missing -= Worth(g);
        while (missing > 0)
        {
            Group? best = null;
            foreach (var g in _groups)
                if (CanGuard(g, player, home) && (best is null || Distance(GroupCenter(g), thief.Tile) < Distance(GroupCenter(best), thief.Tile))) best = g;
            if (best is null) return;
            while (Worth(best) >= 2 * missing && best.Members.Count > 1) SplitGroup(player, best.Id);
            missing -= Worth(best);
            AttackGroup(player, best.Id, thief.Group);
        }
    }

    // ---- Vakten ----

    /// <summary>Vid en plats på den egna sidan står några soldater som gården har över. De byts av när de är hungriga.</summary>
    private void GuardPlaces(byte player, ComputerState ai, ComputerHero state, ComputerPlan plan, HeroLevel level, Building home)
    {
        state.Post.RemoveAll(id => _groups[id].IsEmpty);
        if (level.Guard == 0) return;
        if (state.Post.Count == 0)
        {
            if (ai.Attacking || TickCount - ai.AttackedAt < CalmTicks || (ai.Behind && !ai.StoodReady)) return;
            int atHome = 0;
            foreach (var g in _groups) if (CanGuard(g, player, home)) atHome += Worth(g);
            Place? best = null;
            foreach (var p in _places)
            {
                if (!IsOnOurSide(player, home, p.Tile)) continue;
                int foes = FoesAt(player, p.Tile);
                bool ours = p.Flag != GameMap.NoOwner && !AreEnemies(p.Flag, player);
                // En plats som ingen är vid tar gubben själv. Soldaterna behövs vid den han har tagit, och där någon står i vägen.
                if (!ours && foes == 0) continue;
                if (atHome < level.GuardFrom * Rake + PostWorth(level, plan, foes)) continue;
                if (best is null || Distance(p.Tile, home.Entrance) < Distance(best.Tile, home.Entrance)) best = p;
            }
            if (best is null) return;
            state.PostAt = best.Id;
            int missing = PostWorth(level, plan, FoesAt(player, best.Tile));
            while (missing > 0)
            {
                Group? next = null;
                foreach (var g in _groups)
                    if (CanGuard(g, player, home) && (next is null || g.Members.Count > next.Members.Count)) next = g;
                if (next is null) break;
                while (Worth(next) >= 2 * missing && next.Members.Count > 1) SplitGroup(player, next.Id);
                state.Post.Add(next.Id);
                missing -= Worth(next);
            }
        }

        var place = _places[state.PostAt];
        var enemy = NearestFoe(player, place.Tile);
        int guards = 0;
        foreach (int id in state.Post) guards += Worth(_groups[id]);
        // Fler än de klarar: de går hem, i stället för att gå åt en och en.
        if (FoesAt(player, place.Tile) > guards * 3 / 2)
        {
            CallPostHome(player, state, home);
            return;
        }
        var stand = Towards(place.Tile, EnemyToAttack(player, home) is var rival && rival != GameMap.NoOwner ? HomeOf(rival)!.Entrance : home.Entrance, 2);
        for (int i = state.Post.Count - 1; i >= 0; i--)
        {
            var g = _groups[state.Post[i]];
            if (enemy is null && AverageMood(g) < plan.Thicket.ReliefPercent)
            {
                state.Post.RemoveAt(i);
                MoveGroup(player, g.Id, Gathering(home));
                continue;
            }
            if (enemy is not null && g.Order != GroupOrder.AttackGroup && Chebyshev(GroupCenter(g), enemy.Tile) <= ReadyTiles) AttackGroup(player, g.Id, enemy.Group);
            else if (g.Order == GroupOrder.AttackGroup ? enemy is null : g.Order == GroupOrder.Idle && Chebyshev(g.Anchor, stand) > 1) MoveGroup(player, g.Id, stand);
        }
    }

    /// <summary>Så många behövs där: vakten, eller fler än dem som redan står där.</summary>
    private static int PostWorth(HeroLevel level, ComputerPlan plan, int foes) => IntMath.Max(level.Guard * Rake, foes * plan.Thicket.AgainstPercent / 100);

    private void CallPostHome(byte player, ComputerHero state, Building home)
    {
        foreach (int id in state.Post) if (!_groups[id].IsEmpty) MoveGroup(player, id, Gathering(home));
        state.Post.Clear();
    }

    /// <summary>Ligger rutan närmare den egna gården än någon fiendes?</summary>
    private bool IsOnOurSide(byte player, Building home, TilePoint t)
    {
        foreach (var p in _players)
            if (AreEnemies(p.Id, player) && !p.Defeated && HomeOf(p.Id) is { } farm && Distance(farm.Entrance, t) < Distance(home.Entrance, t)) return false;
        return true;
    }

    /// <summary>Fienderna som är så nära platsen att ingen kan ta den, räknat i Worth.</summary>
    private int FoesAt(byte player, TilePoint at)
    {
        int n = 0;
        foreach (var p in _people) if (IsFoeAt(player, p, at)) n += WorthOf(p);
        return n;
    }

    private Person? NearestFoe(byte player, TilePoint at)
    {
        Person? best = null;
        foreach (var p in _people)
            if (IsFoeAt(player, p, at) && p.Group >= 0 && (best is null || Distance(p.Tile, at) < Distance(best.Tile, at))) best = p;
        return best;
    }

    private bool IsFoeAt(byte player, Person p, TilePoint at) =>
        p.Role == PersonRole.Soldier && p.Job == PersonJob.Soldiering && p.Unit >= 0 && !Data.Units[p.Unit].Server && AreEnemies(p.Owner, player) && Chebyshev(p.Tile, at) <= Data.Places!.ClearRadius + 2;

    // ---- Småsaker ----

    /// <summary>Har gruppen en egen uppgift, så att den inte hör till armén? Vakterna, och gubben i en match med platser.</summary>
    private bool HasOtherWork(ComputerState ai, Group g) =>
        ai.Guard.Contains(g.Id) || (ai.Hero is { } hero && (hero.Post.Contains(g.Id) || Data.Units[g.Unit].Household));

    /// <summary>På farstukvisten: där får han tillbaka humöret, skotten och det som är tomt.</summary>
    private TilePoint Doorstep(Building home) => new(home.Entrance.X, IntMath.Min(MapHeight - 1, home.Entrance.Y + 2));

    /// <summary>Rutan så många steg från den ena mot den andra, eller närmaste där det går att stå.</summary>
    private TilePoint Towards(TilePoint from, TilePoint to, int steps)
    {
        int dx = to.X - from.X, dy = to.Y - from.Y, far = IntMath.Max(IntMath.Abs(dx), IntMath.Abs(dy));
        var t = far <= steps ? to : new TilePoint(from.X + dx * steps / far, from.Y + dy * steps / far);
        return NearestTile(t, 3, q => Map.IsWalkable(q, MoveClass.Foot), dx > 0) ?? from;
    }
}

/// <summary>Det datorns gubbe håller på med.</summary>
public enum HeroErrand : byte
{
    /// <summary>Hemma, utan något särskilt att göra.</summary>
    None,

    /// <summary>På väg till en plats, eller där.</summary>
    Visit,

    /// <summary>Hem och vila.</summary>
    Rest,

    /// <summary>Hem, för de är för många.</summary>
    Flee,

    /// <summary>Gården är anfallen.</summary>
    Defend,

    /// <summary>Med armén när den anfaller.</summary>
    Army,

    /// <summary>Uppe i det egna jakttornet.</summary>
    Tower,

    /// <summary>Har vänt sig om mot den som förföljde honom.</summary>
    Fight,
}

/// <summary>Det datorn kommer ihåg om sin gubbe och vakten vid platserna. Finns bara i en match med platser.</summary>
public sealed class ComputerHero
{
    public HeroErrand Errand { get; internal set; }

    /// <summary>Platsen det gäller, eller -1, och när han borde ha varit klar där. Räknat från när han gick, med hela vägen dit.</summary>
    public int Place { get; internal set; } = -1;
    internal int Until { get; set; }

    /// <summary>När han tänker om nästa gång, och när han ser efter om det är läge för en egenskap.</summary>
    internal int ThinkAt { get; set; }
    internal int LookAt { get; set; }

    /// <summary>Han vilar, som längst till RestUntil. WornAt: humöret han gick ut med när han inte fick vila klart.</summary>
    public bool Resting { get; internal set; }
    internal int RestUntil { get; set; }
    internal int WornAt { get; set; } = int.MaxValue;

    internal int FleeUntil { get; set; }

    /// <summary>Platsen som inte gick att ta, och när han får försöka igen.</summary>
    internal int Avoid { get; set; } = -1;
    internal int AvoidUntil { get; set; }

    /// <summary>Grupperna som vaktar en plats, och vilken.</summary>
    internal List<int> Post { get; } = new();
    internal int PostAt { get; set; } = -1;

    /// <summary>Så många grupper vaktar en plats just nu.</summary>
    public int Guards => Post.Count;

    internal void AddToHash(ref StateHasher h)
    {
        h.Add((byte)Errand);
        h.Add(Place);
        h.Add(Until);
        h.Add(ThinkAt);
        h.Add(LookAt);
        h.Add(Resting);
        h.Add(RestUntil);
        h.Add(WornAt);
        h.Add(FleeUntil);
        h.Add(Avoid);
        h.Add(AvoidUntil);
        h.Add(PostAt);
        h.Add(Post.Count);
        foreach (int g in Post) h.Add(g);
    }
}
