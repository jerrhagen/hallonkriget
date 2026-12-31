using System.Collections.Generic;
using Hallonkriget.Sim.Ai;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim;

/// <summary>
/// Datorspelaren, designdokumentet (Datorspelaren): en byggordning plus tre reflexer. Den gör samma
/// saker som en spelare kan göra med kommandon, och fuskar inte med varor. Den tänker en gång i sekunden.
///
/// Byggordningen placerar varje byggnad på närmaste lediga plats med en ruta fritt runt om, samlare nära
/// sin terräng, och lägger stig från dörren till stugan. Lillstugan utbildar arbetare till byggnader
/// som saknar, bärare, hantlangare och rekryter. Lanthandeln köper verktyg, kaffe och bensin för det
/// gården har mest av. Hus med flera recept gör det som det är ont om (sim/Ai/GameState.Production.cs).
/// Reflex 1, mat: under 10 portioner på kafferepen utbildas inga rekryter.
/// Reflex 2, försvar: fiender inom 15 rutor från en egen byggnad anfalls av grupperna som står still.
/// Reflex 3, anfall: när armén är stor nog och kaffe finns anfalls fiendens loge och sedan förråden, gäss och höns först.
/// Reflex 4, hallonsnåret: en liten vakt står där, och svarar när någon annan gör det (GameState.ComputerThicket.cs).
/// Reflex 5, beredskap: när en granne har byggt en loge bygger den sin egen och beställer en första trupp (GameState.ComputerAlarm.cs).
/// Reflex 6, platserna: gubben tar dem och går hem i tid, och några soldater vaktar (GameState.ComputerHero.cs). Bara på kartor med platser.
/// Reflex 7, vakten från start: några åt gången går till hallonsnåret innan gården har en loge (GameState.ComputerWatch.cs).
/// </summary>
public sealed partial class GameState
{
    private const int ThinkTicks = TicksPerSecond;
    private const int ThreatRadius = 15;

    /// <summary>Så många rekryter i logen utan utrustning betyder att armén går före nya hus.</summary>
    private const int IdleRecruits = 5;

    private readonly List<ComputerState?> _computers = new();

    /// <summary>Datorspelarens tillstånd för spelaren, eller null för en människa.</summary>
    public ComputerState? Computer(int player) => player < _computers.Count ? _computers[player] : null;

    private void RunComputerPlayers()
    {
        if (Data.Computer is not { } plan) return;
        foreach (var player in _players)
        {
            if (!player.IsComputer || player.Defeated || !IsTurnOf(player, ThinkTicks)) continue;
            if (IsBattlefield)
            {
                PlayBattle(player, _computers[player.Id]!);
                continue;
            }
            if (HomeOf(player.Id) is not { } home) continue;
            var ai = _computers[player.Id]!;
            var level = plan.For(player.Difficulty);
            bool arming = StandReady(player, ai, plan, level, home);
            // Medan logen byggs i all hast väntar resten av byggordningen: brädorna räcker inte till båda.
            if (!arming || NearestOwn(player.Id, b => b.Def.Barracks && b.Stage == BuildingStage.Done) is not null) Build(player, ai, plan, level, home);
            MendPaths(player.Id, home);
            GravelMainStreet(player, plan, home);
            Staff(player, ai, plan, level, arming);
            Trade(player, plan);
            ChooseRecipes(player, plan);
            Arm(player, plan, level);
            MergeAtHome(player.Id, home);
            if (!StandWatch(player, ai, plan, level, home)) HoldThicket(player, ai, plan, level, home);
            Defend(player, ai, home);
            Attack(player, ai, plan, level, home);
            PlayHero(player, ai, plan, home);
            if (player.Difficulty != Difficulty.Easy) StormWhenItPays(player.Id);
            PlayScout(player);
        }
    }

    /// <summary>
    /// Är det datorns tur, om den kommer en gång på så många tick? Allt den gör mer sällan än varje sekund ska fråga med en jämn
    /// multipel av ThinkTicks, annars infaller det aldrig när den tänker.
    /// </summary>
    private bool IsTurnOf(Player player, int every) => (TickCount + TurnOf(player) * TurnTicks) % every == 0;

    /// <summary>Så många tick före den förra i ordningen tänker nästa dator.</summary>
    private const int TurnTicks = 3;

    /// <summary>
    /// Datorernas nummer delas ut på nytt mellan dem, efter smaken, som lottas när en dator börjar spela. Den som är först tänker på
    /// samma tick som logens kö betas av: den får sin första trupp färdig först, går först till hallonsnåret och får ta emot anfallet
    /// där. När det alltid var spelare 0 vann den 46,8 matcher av 100 på en spegelvänd karta (docs/beslut.md, F53). En ensam dator
    /// behåller sitt eget nummer.
    /// </summary>
    private int TurnOf(Player player)
    {
        uint own = _computers[player.Id]!.Taste;
        int before = 0;
        for (int i = 0; i < _computers.Count; i++)
            if (i != player.Id && _computers[i] is { } other && (other.Taste < own || (other.Taste == own && i < player.Id))) before++;
        for (int i = 0; i < _computers.Count; i++)
            if (_computers[i] is not null && before-- == 0) return i;
        return player.Id;
    }

    /// <summary>
    /// Datorn tar över en människas gård mitt i matchen. Husen som redan står räknas av mot
    /// byggordningen, så att den fortsätter där spelaren slutade i stället för att bygga allt en gång till.
    /// </summary>
    private void HandOverToComputer(byte player, int difficulty)
    {
        var p = _players[player];
        if (p.IsComputer) return;
        p.IsComputer = true;
        p.Difficulty = difficulty is >= (int)Difficulty.Easy and <= (int)Difficulty.Hard ? (Difficulty)difficulty : Difficulty.Normal;
        var inherited = new int[Data.Buildings.Count];
        foreach (var b in _buildings)
            if (b.Owner == player && b.Stage != BuildingStage.Ruined) inherited[b.Def.Index]++;
        _computers[player] = new ComputerState { Inherited = inherited, Grudges = DrawGrudges(_players.Count), Taste = DrawTaste() };
    }

    // ---- Byggordningen ----

    private void Build(Player player, ComputerState ai, ComputerPlan plan, DifficultyPlan level, Building home)
    {
        if (TickCount < ai.NextStepTick) return;
        // Byggplatserna tar bärarnas tid: en byggplats per tre bärare, högst så många som svårighetsgraden tillåter.
        int sites = 0, carriers = 0;
        bool housing = false;
        foreach (var b in _buildings)
        {
            if (b.Owner != player.Id || b.Stage != BuildingStage.Construction || b.Def.IsWall) continue;
            sites++;
            if (b.Def.Beds > 1) housing = true;
        }
        foreach (var p in _people)
            if (p.Owner == player.Id && p.Role == PersonRole.Carrier) carriers++;
        int allowed = IntMath.Clamp(carriers / 3, 1, level.Sites);
        // Med en loge behöver armén också brädor: med tomt förråd ett bygge i taget, och inget nytt alls
        // medan rekryter står och väntar på något att hålla i.
        if (NearestOwn(player.Id, b => b.Def.Barracks && b.Stage == BuildingStage.Done) is { } barn)
        {
            allowed = IntMath.Min(allowed, level.WarSites);
            if (Stored(player.Id, Data.GoodIndex("brador")) < 5) allowed = RecruitsIn(barn).Count >= IdleRecruits ? 0 : 1;
        }
        if (sites >= allowed) return;

        // Fullt i sängarna när Lillstugan finns: ett nytt bod före allt annat, annars står Lillstugan still.
        if (!housing && Population(player.Id) >= Beds(player.Id) - 2
            && NearestOwn(player.Id, b => b.Def.School is not null && b.Stage == BuildingStage.Done) is not null)
        {
            ai.NextStepTick = TickCount + StepDelay(level);
            Place(player, Data.Buildings[plan.House], -1, 1, home);
            return;
        }

        // Steg som bara gäller det andra lägret eller en svårare dator, och hus som redan stod när datorn tog över, kostar ingen tid.
        while (ai.NextStep < plan.Steps.Length && (!IsStepOf(player, plan.Steps[ai.NextStep]) || ai.TakeInherited(plan.Steps[ai.NextStep].Building))) ai.NextStep++;
        if (ai.NextStep >= IntMath.Min(level.Steps, plan.Steps.Length)) return;
        // Inte fler hus än folket hinner med: högst två färdiga byggnader får vänta på sin arbetare (när Lillstugan är på gång).
        int unstaffed = 0;
        foreach (var b in _buildings)
            if (b.Owner == player.Id && b.Stage == BuildingStage.Done && b.Def.Worker is not null && b.WorkerId < 0 && !b.IsTaken) unstaffed++;
        if (unstaffed >= 2 && NearestOwn(player.Id, b => b.Def.School is not null) is not null) return;
        // Står maten kvar i bagarstugor och förråd medan borden är tomma behövs bärarna till den först.
        if (NearestOwn(player.Id, b => b.Def.Table > 0 && b.Stage == BuildingStage.Done) is not null
            && FoodOnTables(player.Id) < 4 && FoodWaiting(player.Id) > 0) return;

        var step = plan.Steps[ai.NextStep++];
        ai.NextStepTick = TickCount + StepDelay(level);
        Place(player, Data.Buildings[step.Building], step.Recipe, step.Count, home);
    }

    /// <summary>Gäller steget i byggordningen den här gården: lägret och svårigheten?</summary>
    private bool IsStepOf(Player player, ComputerStep step) =>
        Data.Buildings[step.Building].AllowedFor(player.Faction) && step.From <= player.Difficulty && step.IsFor(player.Faction);

    /// <summary>Tiden till nästa bygge, en fjärdedel hit eller dit, så att två datorer inte spelar samma match varje gång.</summary>
    private int StepDelay(DifficultyPlan level) => level.StepTicks * Rng.Range(75, 125) / 100;

    private void Place(Player player, BuildingDef def, int recipe, int count, Building home)
    {
        if (def.IsWall)
        {
            PlaceWall(player.Id, def, count, home);
            return;
        }
        if (!def.AllowedFor(player.Faction) || FindSpot(player.Id, def, home, recipe) is not { } spot) return;
        var building = AddBuilding(player.Id, def, spot);
        if (recipe >= 0) building.SelectRecipe(recipe);
        LayPathHome(player.Id, building, home);
    }

    /// <summary>
    /// Närmaste plats där byggnaden får stå med en ruta fritt runt om, räknat från stugan. En samlare
    /// ska ha sin terräng inom räckhåll, och platsen räknas från närmaste sådan terräng.
    ///
    /// En gård i kartans östra halva letar från öster till väster, och avståndet räknas till mitten av huset
    /// och åkerns rutor. Då står husen spegelvänt på en speglad karta, och ingen sida bygger närmare grannen.
    /// Bland platser som är ungefär lika bra avgör datorns smak, som slumpen ger den när den börjar spela.
    /// Annars vore gården likadan i varje match på en karta, och en flyttad ruta kunde avgöra vem som vinner där.
    ///
    /// Marken får vara ojämn: den jämnas före bygget. Att välja jämnare mark längre bort har provats och gav en glesare
    /// gård med längre vägar och färre soldater (docs/beslut.md, F16). Bara det som är för brant väljs bort, av CanPlace.
    /// </summary>
    internal TilePoint? FindSpot(byte player, BuildingDef def, Building home, int recipe = -1)
    {
        // Bärplockarstugan har olika terräng för hallon och kart: receptet avgör.
        var gather = (recipe >= 0 ? def.Recipes[recipe].Gather : null) ?? def.Gather;
        var center = home.Entrance;
        var prefer = center;
        bool mirrored = IsInTheEast(home);
        int width = def.Width + def.FieldWidth;
        uint taste = _computers[player]?.Taste ?? 0;
        if (gather is { } g && NearestTile(center, 40, p => Map.TerrainAt(p) == g.Terrain && Map.OwnerAt(p) is var o && (o == player || o == GameMap.NoOwner), mirrored) is { } t)
            prefer = t;
        if (def.NextTo is { } next && NearestTile(center, 40, p => Map.TerrainAt(p) == next && Map.OwnerAt(p) is var o && (o == player || o == GameMap.NoOwner), mirrored) is { } n)
            prefer = n;

        TilePoint? best = null;
        int bestScore = int.MaxValue, foundAt = -1;
        for (int r = 0; r <= 30; r++)
        {
            if (foundAt >= 0 && r > foundAt + 3) break;
            for (int dy = -r; dy <= r; dy++)
            for (int dx = -r; dx <= r; dx++)
            {
                if (IntMath.Max(IntMath.Abs(dx), IntMath.Abs(dy)) != r) continue;
                int west = dx - width / 2;
                var origin = new TilePoint(prefer.X + (mirrored ? 1 - width - west : west), prefer.Y + dy - def.Height / 2);
                if (!CanPlace(player, def, origin) || !Roomy(def, origin)) continue;
                var door = Building.EntranceFor(def, origin);
                // Dörren sitter inte mitt på huset, och åkerns hus står alltid till vänster om odlingen. Vid en strand får dörren därför plats
                // på ena sidan av en speglad karta men inte på den andra. Rutan där den spegelvända dörren vore ska också gå att stå på.
                if (!Map.IsWalkable(new TilePoint(2 * origin.X + width - 1 - door.X, door.Y), MoveClass.Foot)) continue;
                if (gather is { } near && NearestTile(door, near.Radius - 1, p => Map.TerrainAt(p) == near.Terrain) is null) continue;
                int score = 2 * ToMiddle(prefer) + ToMiddle(center) + Fancy(taste, def.Index, dx, dy);
                if (score < bestScore)
                {
                    (bestScore, best) = (score, origin);
                    if (foundAt < 0) foundAt = r;
                }

                // Räknat i halva rutor: mitten av ett hus med jämn bredd ligger mellan två rutor.
                int ToMiddle(TilePoint p) => Distance(new TilePoint(2 * p.X, 2 * p.Y), new TilePoint(2 * origin.X + width - 1, 2 * origin.Y + def.Height - 1));
            }
        }
        return best;
    }

    /// <summary>
    /// Hur lite datorn tycker om en plats: från noll till Whim, lika för samma smak, hus och plats sedd från
    /// gårdens eget håll. Den som inte har någon smak, en människas gård, får alltid noll.
    /// </summary>
    private static int Fancy(uint taste, int building, int dx, int dy)
    {
        if (taste == 0) return 0;
        uint h = taste ^ (uint)building * 2654435761u ^ (uint)dx * 2246822519u ^ (uint)dy * 3266489917u;
        h ^= h >> 15;
        h *= 2246822519u;
        h ^= h >> 13;
        h *= 3266489917u;
        h ^= h >> 16;
        return (int)(h % (Whim + 1));
    }

    /// <summary>Så mycket sämre får en plats vara och ändå väljas: 60 är en ruta längre bort.</summary>
    private const int Whim = 60;

    /// <summary>
    /// Gärdsgården och staketet: en rad tvärs över gränsen mot grannen, med luckor där folk går. Raden
    /// står tio rutor från stugan åt grannens håll, och varje sort har sin egen rad.
    /// </summary>
    internal void PlaceWall(byte player, BuildingDef def, int count, Building home)
    {
        int away = 10;
        foreach (var d in Data.Buildings)
            if (d.IsWall && d.Index < def.Index) away += 2;
        int x = home.Entrance.X + (home.Entrance.X < MapWidth / 2 ? away : -away);
        for (int k = 0, placed = 0; k < MapHeight && placed < count; k++)
        {
            var p = new TilePoint(x, home.Entrance.Y + (k % 2 == 0 ? k / 2 : -(k + 1) / 2));
            if (p.Y % 4 == 0 || !Map.Inside(p) || Map.PathAt(p) != PathState.None || !CanPlace(player, def, p)) continue;
            // Ingen mur där en egen soldat står, och ingen som stänger in den. I en smal glugg blev det annars en mur mitt på och en på
            // var sida: den i mitten blir aldrig byggd så länge någon står där, och de andra stänger vägen ut.
            if (HasSoldierAt(player, p) || WouldShutIn(player, def, p, soldiers: true).Kind is EnclosureKind.House or EnclosureKind.People) continue;
            AddBuilding(player, def, p);
            placed++;
        }
    }

    private bool HasSoldierAt(byte player, TilePoint t)
    {
        foreach (var p in _people) if (p.Owner == player && p.Role == PersonRole.Soldier && !p.Inside && p.Tile == t) return true;
        return false;
    }

    /// <summary>En ruta fritt runt byggnaden (och åkerns odlingsrutor), och ingen stig under den. Kartans kant räknas som fri.</summary>
    private bool Roomy(BuildingDef def, TilePoint origin)
    {
        int w = def.Width + def.FieldWidth;
        for (int y = origin.Y - 1; y <= origin.Y + def.Height + 1; y++)
        for (int x = origin.X - 1; x <= origin.X + w; x++)
        {
            var p = new TilePoint(x, y);
            if (!Map.Inside(p)) continue;
            if (Map.OccupantAt(p) != 0 || Map.TerrainAt(p) == Terrain.Field) return false;
            bool inside = x >= origin.X && x < origin.X + w && y >= origin.Y && y < origin.Y + def.Height;
            if (inside && Map.PathAt(p) != PathState.None) return false;
        }
        return true;
    }

    /// <summary>
    /// Planerar stig från dörren till stugans dörr. Vägen följer befintliga stigar där de finns, och går hellre runt en äng eller en
    /// åker än rakt över, för där får ingen stig läggas och folk får gå i gräset.
    /// </summary>
    private void LayPathHome(byte player, Building b, Building home)
    {
        var path = new List<TilePoint>();
        if (!Paths.FindPath(b.Entrance, home.Entrance, MoveClass.Foot, path, IsInTheEast(home), Detour, laying: true)) return;
        foreach (var t in path)
            if (Map.PathAt(t) == PathState.None && Map.CanLayPath(t)) PlanPath(player, t);
    }

    /// <summary>Så mycket dyrare räknas en ruta där ingen stig får läggas, när datorn drar en stig: gräs är 8.</summary>
    private const int Detour = 24;

    /// <summary>
    /// Stigen hem kan få hål: en ruta som var någon annans, en åker som såddes över den. Datorn ser efter ett hus i taget,
    /// när hantlangarna inte redan har stig att trampa.
    /// </summary>
    private void MendPaths(byte player, Building home)
    {
        foreach (var (owner, _) in _plannedPaths) if (owner == player) return;
        var b = _buildings[TickCount / ThinkTicks % _buildings.Count];
        if (b.Owner == player && b != home && b.Stage == BuildingStage.Done && !b.Def.IsWall) LayPathHome(player, b, home);
    }

    // ---- Lillstugan ----

    /// <summary>
    /// Lillstugans kö hålls kort, så att det viktigaste kommer först: handlaren (som köper kaffet som
    /// betalar utbildningen), sedan arbetare till byggnader som saknar, bärare, hantlangare och rekryter.
    /// </summary>
    private void Staff(Player player, ComputerState ai, ComputerPlan plan, DifficultyPlan level, bool arming)
    {
        // Lillstugan med kortast kö tar nästa.
        Building? school = null;
        foreach (var b in _buildings)
            if (b.Owner == player.Id && b.Def.School is not null && b.Stage == BuildingStage.Done && !b.IsTaken
                && (school is null || b.TrainingQueue.Count < school.TrainingQueue.Count)) school = b;
        if (school is null || school.TrainingQueue.Count >= 2) return;

        // Handlaren först: hen köper kaffet som betalar alla andra. Kaffet sparas åt hen redan medan handeln byggs.
        if (MissingWorker(player.Id, b => b.Def.IsTrade) is { } trader)
        {
            TrainIn(school, trader);
            return;
        }
        // Utan handlare finns bara startförrådets kaffe och verktyg: det sista paret är hens.
        if (NoTrader(player.Id) && (CoffeeCups(player.Id) < 2 || Available(player.Id, Data.GoodIndex("verktyg")) < 2)) return;
        if (arming && TrainTheSquad(player, ai, level, school)) return;

        int buildings = 0;
        foreach (var b in _buildings)
            if (b.Owner == player.Id && b.Stage != BuildingStage.Ruined && !b.Def.IsWall) buildings++;
        int carriers = InTraining(player.Id, PersonRole.Carrier), laborers = InTraining(player.Id, PersonRole.Laborer);
        foreach (var p in _people)
        {
            if (p.Owner != player.Id) continue;
            if (p.Role == PersonRole.Carrier) carriers++;
            if (p.Role == PersonRole.Laborer) laborers++;
        }

        // Maten först: yrkena i planens "first", sedan hälften av bärarna, sedan övriga arbetare.
        if (MissingWorker(player.Id, b => System.Array.IndexOf(plan.First, b.Def.Worker) >= 0) is { } cook)
        {
            TrainIn(school, cook);
            return;
        }
        int wantCarriers = IntMath.Min(level.CarriersFor(player.Faction) + plan.BigFarm.MoreCarriers(player.Faction, buildings), 3 + buildings);
        if (carriers < wantCarriers / 2)
        {
            TrainIn(school, "barare");
            return;
        }
        if (MissingWorker(player.Id, _ => true) is { } worker)
        {
            TrainIn(school, worker);
            return;
        }
        // En kopp kaffe sparas till arbetaren som en byggplats snart behöver.
        int sitesNeedingWorkers = 0;
        foreach (var b in _buildings)
            if (b.Owner == player.Id && b.Stage == BuildingStage.Construction && b.Def.Worker is not null) sitesNeedingWorkers++;
        int reserve = sitesNeedingWorkers > 0 ? 2 : 1;
        // Reflex 3 behöver kaffe till rasten: när armén är halvvägs sparas en bricka.
        if (ArmySize(player.Id) >= level.AttackAt / 2) reserve += Data.Combat.Tray;
        if (CoffeeCups(player.Id) < reserve) return;
        // Reflex 1: med lite mat på borden utbildas inga rekryter. Annars går rekryterna före resten av bärarna.
        if (FoodOnTables(player.Id) + FoodWaiting(player.Id) >= 10 && RecruitsWanted(player.Id))
        {
            TrainIn(school, "rekryt");
            return;
        }
        if (carriers < wantCarriers)
        {
            TrainIn(school, "barare");
            return;
        }
        if (laborers < plan.Laborers)
        {
            TrainIn(school, "hantlangare");
            return;
        }
    }

    /// <summary>De med rollen som står i kö i någon av spelarens Lillstugor.</summary>
    private int InTraining(byte player, PersonRole role)
    {
        int n = 0;
        foreach (var b in _buildings)
            if (b.Owner == player && b.Def.School is not null)
                foreach (var q in b.TrainingQueue)
                    if (q.Role == role) n++;
        return n;
    }

    private int InTraining(byte player, string profession)
    {
        int n = 0;
        foreach (var b in _buildings)
            if (b.Owner == player && b.Def.School is not null)
                foreach (var q in b.TrainingQueue)
                    if (q.Id == profession) n++;
        return n;
    }

    /// <summary>Kaffet som kan betala en utbildning. Två koppar surrogat är en kopp.</summary>
    private int CoffeeCups(byte player) =>
        Available(player, Data.GoodIndex("kaffe")) + Available(player, Data.GoodIndex("surrogatkaffe")) / 2;

    /// <summary>Färre än tre rekryter väntar i logen eller är på väg dit, eller färre än logens kö behöver.</summary>
    private bool RecruitsWanted(byte player)
    {
        if (NearestOwn(player, b => b.Def.Barracks && b.Stage == BuildingStage.Done) is not { } barn) return false;
        return RecruitsIn(barn).Count + RecruitsComing(player) < IntMath.Max(3, RecruitsOrdered(barn));
    }

    /// <summary>Rekryterna i Lillstugan och de som är på väg till logen, eller väntar på att den ska bli färdig.</summary>
    private int RecruitsComing(byte player)
    {
        int recruits = InTraining(player, PersonRole.Recruit);
        foreach (var p in _people)
            if (p.Owner == player && p.Role == PersonRole.Recruit && p.Job != PersonJob.InBarracks) recruits++;
        return recruits;
    }

    /// <summary>Gården har ingen handlare, varken utbildad eller i kö.</summary>
    private bool NoTrader(byte player)
    {
        foreach (var d in Data.Buildings)
        {
            if (!d.IsTrade || d.Worker is not { } job) continue;
            if (InTraining(player, job) > 0) return false;
            foreach (var p in _people)
                if (p.Owner == player && p.Profession == job) return false;
        }
        return true;
    }

    /// <summary>
    /// Yrket för första färdiga byggnaden utan arbetare, om ingen ledig eller i kön redan finns för den. early räknar också de hus
    /// som byggs.
    /// </summary>
    private string? MissingWorker(byte player, System.Func<Building, bool> which, bool early = false)
    {
        bool Open(Building b) => b.Owner == player && (b.Stage == BuildingStage.Done || (early && b.Stage == BuildingStage.Construction)) && b.WorkerId < 0 && !b.IsTaken;
        foreach (var b in _buildings)
        {
            if (b.Def.Worker is not { } job || !Open(b) || !which(b)) continue;
            int wanted = 0, have = 0;
            foreach (var o in _buildings)
                if (o.Def.Worker == job && Open(o)) wanted++;
            foreach (var p in _people)
                if (p.Owner == player && p.Profession == job && p.Job is PersonJob.Idle or PersonJob.ToEat or PersonJob.Eating or PersonJob.ToHome or PersonJob.Resting) have++;
            have += InTraining(player, job);
            if (have < wanted) return job;
        }
        return null;
    }

    private void TrainIn(Building school, string profession)
    {
        int index = Data.ProfessionIndex(profession);
        school.Enqueue(Data.Professions[index]);
    }

    /// <summary>Mat som ligger färdig i byggnader och förråd men inte på något bord.</summary>
    private int FoodWaiting(byte player)
    {
        int food = 0;
        foreach (var b in _buildings)
        {
            if (b.Owner != player || b.Stage != BuildingStage.Done || b.IsTaken) continue;
            foreach (var f in Data.Foods)
                if (f.IsMeal && Data.Goods[f.Good].Id != "kaffe") food += b.OutputCount(f.Good);
        }
        return food;
    }

    private int FoodOnTables(byte player)
    {
        int food = 0;
        foreach (var b in _buildings)
        {
            if (b.Owner != player || b.Def.Table == 0 || b.Stage != BuildingStage.Done) continue;
            foreach (var f in Data.Foods)
                if (f.IsMeal && Data.Goods[f.Good].Id != "kaffe") food += b.InputCount(f.Good);
        }
        return food;
    }

    private Building? NearestOwn(byte player, System.Func<Building, bool> match)
    {
        foreach (var b in _buildings)
            if (b.Owner == player && !b.IsTaken && match(b)) return b;
        return null;
    }

    /// <summary>Hur många av varan spelarens förråd har.</summary>
    public int Stored(byte player, int good)
    {
        int n = 0;
        foreach (var b in _buildings)
            if (b.Owner == player && b.Def.IsStorage && b.Stage == BuildingStage.Done && !b.IsTaken) n += b.OutputCount(good);
        return n;
    }

    /// <summary>Varan i förråden, i utlagren där den görs eller köps, och i Lillstugan.</summary>
    private int Available(byte player, int good)
    {
        int n = 0;
        foreach (var b in _buildings)
        {
            if (b.Owner != player || b.Stage != BuildingStage.Done || b.IsTaken) continue;
            n += b.OutputCount(good);
            if (b.Def.School is not null) n += b.InputCount(good);
        }
        return n;
    }

    // ---- Armén ----

    /// <summary>Logen gör enheterna i planens ordning.</summary>
    private void Arm(Player player, ComputerPlan plan, DifficultyPlan level)
    {
        int servers = 0;
        foreach (var p in _people)
            if (p.Owner == player.Id && p.Unit >= 0 && Data.Units[p.Unit].Server) servers++;

        foreach (var barn in _buildings)
        {
            if (barn.Owner != player.Id || !barn.Def.Barracks || barn.Stage != BuildingStage.Done || barn.IsTaken) continue;
            // Står maskinen klar och väntar på sin besättning tar ingen räfsa rekryterna från den: höskrindan kräver tre på en gång.
            bool saving = false;
            foreach (var (unit, max, after) in plan.Army)
            {
                var u = Data.Units[unit];
                if (!u.AllowedFor(player.Faction) || (saving && u.Recruits > 0) || (after > 0 && ArmySize(player.Id) < after)) continue;
                // Taket gäller inte när rekryterna blir stående: hellre en räfsa än en tomhänt.
                // Vakten vid snåret räknas inte: armén ska bli lika stor ändå.
                if (UnitCount(player.Id, unit) - Guards(player.Id, unit) >= max && (u.Recruits == 0 || RecruitsIn(barn).Count < IdleRecruits)) continue;
                // Drängarna först när det finns några att bjuda: fem soldater per dräng.
                if (u.Server && (servers >= plan.Servers || ArmySize(player.Id) < 5 * (servers + 1))) continue;
                // Ingen med avståndsvapen utan ammunition, utom den vars ammunition logen börjar ta emot först då.
                if (u.Ammo is { } ammo && !barn.IsBlocked(ammo.Good) && barn.InputCount(ammo.Good) == 0) continue;
                if (EquipOne(barn, u) && u.Server) servers++;
                else if (u.Recruits > 1 && !HasMost(player.Id, u) && HasGear(barn, u) && RecruitsIn(barn).Count < u.Recruits) saving = true;
            }
        }

        foreach (var g in _groups)
            if (g.Owner == player.Id && !g.IsEmpty && g.Columns != IntMath.Min(level.Columns, Data.Units[g.Unit].GroupMax))
                g.Columns = IntMath.Min(level.Columns, Data.Units[g.Unit].GroupMax);
    }

    /// <summary>Halva grupper av samma slag som står hemma går ihop, så att de slåss i en linje i stället för en och en.</summary>
    private void MergeAtHome(byte player, Building home)
    {
        for (int a = 0; a < _groups.Count; a++)
        {
            var g = _groups[a];
            if (g.Owner != player || !WaitsAtHome(g, home)) continue;
            for (int b = a + 1; b < _groups.Count; b++)
            {
                var o = _groups[b];
                if (o.Owner == player && o.Unit == g.Unit && WaitsAtHome(o, home) && g.Members.Count + o.Members.Count <= Data.Units[g.Unit].GroupMax)
                    MergeGroups(player, g.Id, o.Id);
            }
        }
    }

    /// <summary>Figurerna av enheten som finns nu.</summary>
    private int UnitCount(byte player, int unit)
    {
        int n = 0;
        foreach (var p in _people)
            if (p.Owner == player && p.Unit == unit) n++;
        return n;
    }

    /// <summary>Soldater som kan anfalla: inte gubben och hans följe, och inte kaffedrängarna.</summary>
    public int ArmySize(byte player)
    {
        int n = 0;
        foreach (var p in _people)
            if (p.Owner == player && p.Role == PersonRole.Soldier && IsFighter(p)) n++;
        return n;
    }

    /// <summary>
    /// Armén utom det som är kvar av vakten från start. Den har alla, och den är ingen upprustning: datorn anfaller, bygger logen och
    /// räknar grannens soldater som om vakten inte fanns.
    /// </summary>
    private int Armed(byte player) => IntMath.Max(0, ArmySize(player) - _players[player].Watch);

    private bool IsFighter(Person p) => p.Unit >= 0 && !Data.Units[p.Unit].Household && !Data.Units[p.Unit].Server;

    private bool IsFightingGroup(Group g) => !Data.Units[g.Unit].Household && !Data.Units[g.Unit].Server;

    // ---- Reflex 2: försvar ----

    private void Defend(Player player, ComputerState ai, Building home)
    {
        if ((TickCount / ThinkTicks + TurnOf(player)) % 2 != 0) return;
        // Där det finns platser kommer grannens gubbe ofta ensam förbi. Han är ingen armé, och får ett eget svar (HuntHero).
        var threat = Threat(player.Id, heroes: ai.Hero is null);
        // Den som flyr hem till sin egen gård förföljs inte.
        if (!ai.Attacking)
            foreach (var g in _groups)
                if (g.Owner == player.Id && !g.IsEmpty && g.Order == GroupOrder.AttackGroup && IsFightingGroup(g) && !HasOtherWork(ai, g) && !NearOwnBuilding(player.Id, GroupCenter(_groups[g.Target]), ThreatRadius + 5))
                    MoveGroup(player.Id, g.Id, Gathering(home));

        if (threat is null)
        {
            // Faran är över: de som jagade fienden går hem igen i stället för att stå kvar ute.
            var guards = TakeBack(player.Id, home);
            if (ai.Attacking) return;
            if (ai.Hero is not null) HuntHero(player.Id, ai, home);
            foreach (var g in _groups)
                if (g.Owner == player.Id && !g.IsEmpty && g.Order == GroupOrder.Idle && g != guards && !HasOtherWork(ai, g) && !Data.Units[g.Unit].Server && !WaitsAtHome(g, home))
                    MoveGroup(player.Id, g.Id, Gathering(home));
            return;
        }
        // En fiende som bara står i närheten är inget anfall, och inte den som jagar vakten från snåret heller.
        var foe = _groups[threat.Group];
        if (foe.Order == GroupOrder.AttackBuilding || (foe.Order == GroupOrder.AttackGroup && !ai.Guard.Contains(foe.Target)))
        {
            // Den som bara kommer med sin vakt från start har inte börjat kriget.
            if (Armed(foe.Owner) > 0) ai.WasAttacked = true;
            CallGuardsHome(player.Id, ai);
        }
        var stand = LastStand(player.Id, ai, home);
        foreach (var g in _groups)
        {
            if (g.Owner != player.Id || g.IsEmpty || g.Order != GroupOrder.Idle || HasOtherWork(ai, g)) continue;
            if (stand is { } door)
            {
                if (!Data.Units[g.Unit].Server && Chebyshev(g.Anchor, door) > 3) MoveGroup(player.Id, g.Id, door);
                continue;
            }
            if (IsFightingGroup(g)) AttackGroup(player.Id, g.Id, threat.Group);
        }
    }

    /// <summary>
    /// Fienden har gått men ett hus står taget: närmaste grupp hemma ställer sig vid dörren tills det är
    /// gårdens igen, logen först. Utan soldater går gubben. Svarar gruppen som har uppdraget.
    /// </summary>
    private Group? TakeBack(byte player, Building home)
    {
        Building? taken = null;
        foreach (var b in _buildings)
            if (b.Owner == player && b.IsTaken && (taken is null || (b.Def.Barracks && !taken.Def.Barracks))) taken = b;
        if (taken is null) return null;
        Group? best = null;
        int bestDistance = int.MaxValue;
        foreach (var g in _groups)
        {
            if (g.Owner != player || g.IsEmpty || g.Order != GroupOrder.Idle || Data.Units[g.Unit].Server || !Data.Units[g.Unit].TakesHouses) continue;
            int d = Distance(g.Anchor, taken.Entrance);
            if (d > 10 * CaptureRadius && !WaitsAtHome(g, home)) continue;
            if (IsFightingGroup(g)) d -= 1_000_000;
            if (d < bestDistance) (bestDistance, best) = (d, g);
        }
        if (best is not null && Chebyshev(best.Anchor, taken.Entrance) > 2)
            MoveGroup(player, best.Id, new TilePoint(taken.Entrance.X, IntMath.Min(MapHeight - 1, taken.Entrance.Y + 1)));
        return best;
    }

    private bool NearOwnBuilding(byte player, TilePoint tile, int radius)
    {
        foreach (var b in _buildings)
            if (b.Owner == player && !b.Def.IsWall && Chebyshev(b.Entrance, tile) <= radius) return true;
        return false;
    }

    // ---- Reflex 3: anfall ----

    /// <summary>
    /// Anfallet börjar när armén är stor nog, och går i vågor. Soldaterna som väntar hemma går till en
    /// samlingsplats utom synhåll för fienden, väntar in varandra och går sedan fram tillsammans.
    /// Djuren är snabbast och kommer fram först (designdokumentet: höns och gäss först som störning,
    /// tunga enheter efter). Nästa våg går när tillräckligt många har samlats hemma.
    /// </summary>
    private void Attack(Player player, ComputerState ai, ComputerPlan plan, DifficultyPlan level, Building home)
    {
        int army = Armed(player.Id) - Guards(player.Id), theirs = ArmyAgainst(player.Id, home);
        if (!ai.Attacking)
        {
            // När striden väl har börjat räcker en mindre armé, och den som är dubbelt så stark går till motanfall med ännu färre.
            int enough = !ai.WasAttacked ? level.AttackAt : army >= 2 * theirs ? level.AgainAt / 2 : level.AgainAt;
            bool dares = level.Attacks || ai.WasAttacked || (level.AttacksAfter > 0 && TickCount >= level.AttacksAfter);
            // De som ska gå väntar hemma. Den vars folk är på väg hem från förra anfallet eller står vid snåret har inget att skicka.
            if (!dares || army < enough || WaitingAtHome(player.Id, home) * 2 < enough || army * 100 < theirs * level.EdgePercent || TickCount < level.NotBefore || !CoffeeForBreak(player.Id)
                || (army < 2 * theirs && !ArrivesBeforeBreak(player.Id, home))) return;
            byte against = EnemyToAttack(player.Id, home);
            if (against == GameMap.NoOwner) return;
            ai.Attacking = ai.WasAttacked = true;
            ai.Against = against;
            StartWave(player.Id, ai, level, home);
        }
        else if (_players[ai.Against].Defeated)
        {
            // Grannen är ute. De som är kvar går hem, äter och hämtar skott, och nästa granne får vänta tills armén är stor igen.
            EndAttack(player.Id, ai, home);
            return;
        }
        else if (army < level.AttackAt / 3 && army < 2 * theirs)
        {
            // Armén är slut, och fienden har folk kvar: de som är kvar går hem, och nästa anfall väntar tills den är stor igen.
            EndAttack(player.Id, ai, home);
            return;
        }

        // När vågen är samlad går den, också om samlingsplatsen ligger så nära stugan att den annars räknas som hemma.
        int released = 0;
        if (ai.WaveGroups > 0) Depart(player.Id, ai, home);
        if (ai.WaveGroups > 0 && (TickCount >= ai.WaveStart + ai.WaveTravel + GatherTicks || !OnTheirWay(player.Id, ai)))
        {
            released = ai.WaveGroups;
            ai.WaveGroups = 0;
        }
        else if (ai.WaveGroups == 0)
        {
            if (WaitingAtHome(player.Id, home) >= level.Wave && (army >= 2 * theirs || ArrivesBeforeBreak(player.Id, home))) StartWave(player.Id, ai, level, home);
        }

        var target = EnemyBuildingToTake(player.Id, home);
        // Är fienden slagen delar grupperna upp sig och tar var sitt hus, i stället för att alla går till samma dörr.
        bool beaten = army >= 4 * theirs;
        Group? biggest = null;
        foreach (var g in _groups)
        {
            if (g.Owner != player.Id || g.IsEmpty || !IsFightingGroup(g) || HasOtherWork(ai, g)) continue;
            bool ready = g.Id < released && Chebyshev(g.Anchor, ai.Rally) <= RallyRadius;
            if (!ready && WaitsAtHome(g, home)) continue;
            if (biggest is null || g.Members.Count > biggest.Members.Count) biggest = g;
            // De som samlas väntar in varandra. De som redan är i strid fortsätter.
            if (g.Order != GroupOrder.Idle || (g.Id < ai.WaveGroups && Chebyshev(g.Anchor, ai.Rally) <= RallyRadius)) continue;
            if (target is not null) AttackBuilding(player.Id, g.Id, (beaten && Data.Units[g.Unit].TakesHouses ? OwnBuildingToTake(g, target.Owner) ?? target : target).Id);
            else if (NearestEnemyGroup(ai.Against, GroupCenter(g)) is { } enemy) AttackGroup(player.Id, g.Id, enemy.Id);
        }

        // Kaffedrängarna följer den största gruppen.
        if (biggest is null) return;
        foreach (var g in _groups)
            if (g.Owner == player.Id && !g.IsEmpty && Data.Units[g.Unit].Server && !ai.Guard.Contains(g.Id) && Chebyshev(g.Anchor, GroupCenter(biggest)) > 6)
                MoveGroup(player.Id, g.Id, GroupCenter(biggest));
    }

    /// <summary>Soldaterna som står hemma utan order.</summary>
    private int WaitingAtHome(byte player, Building home)
    {
        int n = 0;
        foreach (var g in _groups)
            if (g.Owner == player && IsFightingGroup(g) && WaitsAtHome(g, home)) n += g.Members.Count;
        return n;
    }

    private void EndAttack(byte player, ComputerState ai, Building home)
    {
        ai.Attacking = false;
        ai.WaveGroups = 0;
        ai.Departures.Clear();
        ai.Against = GameMap.NoOwner;
        foreach (var g in _groups)
            if (g.Owner == player && !g.IsEmpty && IsFightingGroup(g) && !HasOtherWork(ai, g)) MoveGroup(player, g.Id, Gathering(home));
    }

    /// <summary>Soldaterna hos den spelare armén ska möta härnäst.</summary>
    private int ArmyAgainst(byte player, Building home) => EnemyToAttack(player, home) is var enemy && enemy != GameMap.NoOwner ? Armed(enemy) : 0;

    /// <summary>
    /// Hinner de som väntar hemma fram och slåss innan nästa kafferast? Annars står de stilla framför fienden
    /// i en minut, långt från kaffet, medan djuren går vidare ensamma. Då är det bättre att dricka kaffet hemma
    /// och gå när rasten är slut. Den som är dubbelt så stark frågar inte: då gäller det att komma fram innan
    /// fienden har rustat nya soldater. Är vägen så lång att det aldrig går att hinna går de strax efter rasten.
    /// </summary>
    private bool ArrivesBeforeBreak(byte player, Building home)
    {
        int every = Data.Combat.BreakEveryTicks;
        if (every <= 0 || !HasCoffeeBreak(player)) return true;
        int sinceBreak = TickCount % every - Data.Combat.BreakTicks;
        if (sinceBreak < 0) return TickCount < every;
        if (sinceBreak <= FightTicks || EnemyBuildingToTake(player, home) is not { } target) return true;
        // Vägen räknas bara ut när den kan avgöra svaret: frågan ställs varje gång datorn tänker, och vägen är lång.
        int left = every - Data.Combat.BreakTicks - sinceBreak - MealTicks - FightTicks;
        if (left < 0) return false;
        foreach (var g in _groups)
            if (g.Owner == player && IsFightingGroup(g) && WaitsAtHome(g, home) && TravelTicks(g, target.Entrance, home) > left) return false;
        return true;
    }

    /// <summary>Den som har mindre humör än så äter innan vågen går, och så länge väntar de andra.</summary>
    private const int FedPercent = 85, MealTicks = 40 * TicksPerSecond;

    /// <summary>Så lång tid vill datorn ha hos fienden före rasten.</summary>
    private const int FightTicks = 120 * TicksPerSecond;

    /// <summary>Så länge väntar en våg som längst på de sista vid samlingsplatsen, räknat från när de skulle ha varit framme.</summary>
    private const int GatherTicks = 90 * TicksPerSecond;
    private const int RallyRadius = 12;

    /// <summary>
    /// En ny våg: alla som väntar hemma, utom reserven, går till samlingsplatsen. De långsamma går först och de
    /// snabba när de hinner ikapp. Då är de framme samtidigt, och den som är snabb äter hemma i stället för att
    /// bli hungrig på vägen: hungern tar lika mycket humör av alla, och mest märks det på den som har lite.
    /// </summary>
    private void StartWave(byte player, ComputerState ai, DifficultyPlan level, Building home)
    {
        ai.WaveStart = TickCount;
        ai.WaveGroups = _groups.Count;
        ai.WaveTravel = 0;
        ai.Departures.Clear();
        (ai.Rally, bool across) = RallyPoint(player, home);
        int placed = 0;
        // Reserven är de minsta grupperna, och bara det som blir över när anfallet är stort nog.
        var reserve = new List<int>();
        while (reserve.Count < level.Reserve)
        {
            Group? smallest = null;
            foreach (var g in _groups)
                if (g.Owner == player && IsFightingGroup(g) && WaitsAtHome(g, home) && !reserve.Contains(g.Id)
                    && (smallest is null || g.Members.Count < smallest.Members.Count)) smallest = g;
            if (smallest is null || ArmySize(player) - smallest.Members.Count < level.AttackAt) break;
            reserve.Add(smallest.Id);
        }
        // De tunga först, så att de får mitten av raden.
        var wave = new List<Group>();
        foreach (var g in _groups)
            if (g.Owner == player && IsFightingGroup(g) && WaitsAtHome(g, home) && !reserve.Contains(g.Id))
                InsertSorted(wave, g, (a, b) => Data.Units[b.Unit].Mood - Data.Units[a.Unit].Mood);
        foreach (var g in wave)
        {
            // Grupperna ställer sig bredvid varandra tvärs över vägen: mitten, söder, norr, söder ... Kommer de norrifrån
            // eller söderifrån är det i sidled. Annars står de sista mitt i fiendens gård och blir anfallna en och en.
            int aside = (placed + 1) / 2 * 4 * (placed % 2 == 0 ? -1 : 1);
            placed++;
            var wanted = across ? new TilePoint(ai.Rally.X, ai.Rally.Y + aside) : new TilePoint(ai.Rally.X + (IsInTheEast(home) ? -aside : aside), ai.Rally.Y);
            var to = NearestTile(wanted, 6, t => Map.IsWalkable(t, MoveClass.Vehicle) && !SeenByEnemy(player, t), IsInTheEast(home)) ?? ai.Rally;
            int travel = TravelTicks(g, to, home);
            ai.WaveTravel = IntMath.Max(ai.WaveTravel, travel);
            ai.Departures.Add(new Departure(g.Id, to, travel));
        }
        ai.WaveTravel += MealTicks;
        Depart(player, ai, home);
    }

    /// <summary>Så många tick tar det gruppen att gå dit i sin egen takt.</summary>
    private int TravelTicks(Group g, TilePoint to, Building home)
    {
        var path = new List<TilePoint>();
        var unit = Data.Units[g.Unit];
        return Paths.FindPath(GroupCenter(g), to, unit.Vehicle ? MoveClass.Vehicle : MoveClass.Foot, path, IsInTheEast(home)) ? Paths.LastCost * 10 / unit.Speed : 0;
    }

    /// <summary>Skickar dem i vågen vars tur det är, så att alla kommer fram till samlingsplatsen på en gång.</summary>
    private void Depart(byte player, ComputerState ai, Building home)
    {
        for (int i = 0; i < ai.Departures.Count; i++)
        {
            var (group, to, travel) = ai.Departures[i];
            int left = ai.WaveStart + ai.WaveTravel - travel - TickCount;
            // Alla äter innan de går: ute bjuder bara drängen, och brickan räcker till fyra.
            if (left <= MealTicks && left > MealTicks - ThinkTicks)
                foreach (int m in _groups[group].Members)
                    if (FindPerson(m) is { Job: PersonJob.Soldiering, Foe: < 0 } p && p.Mood * 100 < MaxMood(p) * FedPercent) TryGoEat(p);
            if (left > 0) continue;
            // Den som har tagit strid hemma under tiden stannar där.
            if (WaitsAtHome(_groups[group], home)) MoveGroup(player, group, to);
            ai.Departures.RemoveAt(i--);
        }
    }

    /// <summary>Är någon grupp i vågen fortfarande på väg till samlingsplatsen?</summary>
    private bool OnTheirWay(byte player, ComputerState ai)
    {
        if (ai.Departures.Count > 0) return true;
        foreach (var g in _groups)
            if (g.Id < ai.WaveGroups && g.Owner == player && !g.IsEmpty && IsFightingGroup(g)
                && g.Order == GroupOrder.Move && Chebyshev(g.Anchor, ai.Rally) <= RallyRadius) return true;
        return false;
    }

    /// <summary>
    /// Den sista rutan på vägen till målet där ingen fiendebyggnad är så nära att försvaret märker något, och om
    /// vägen där går i sidled, så att gruppernas rad ska stå i höjdled.
    /// </summary>
    private (TilePoint Rally, bool Across) RallyPoint(byte player, Building home)
    {
        var path = new List<TilePoint>();
        var rally = Gathering(home);
        if (EnemyBuildingToTake(player, home) is not { } target || !Paths.FindPath(home.Entrance, target.Entrance, MoveClass.Foot, path, IsInTheEast(home))) return (rally, true);
        int at = 0;
        while (at < path.Count && !SeenByEnemy(player, path[at])) rally = path[at++];
        var (from, to) = (path[IntMath.Max(0, at - 8)], path[IntMath.Min(path.Count - 1, at + 8)]);
        return (rally, IntMath.Abs(to.X - from.X) >= IntMath.Abs(to.Y - from.Y));
    }

    /// <summary>Står någon fiendes hus så nära att försvaret där märker den som står på rutan? Den som är ute märker inget.</summary>
    private bool SeenByEnemy(byte player, TilePoint t)
    {
        foreach (var b in _buildings)
            if (AreEnemies(player, b.Owner) && !_players[b.Owner].Defeated && b.Stage != BuildingStage.Ruined && !b.Def.IsWall && Chebyshev(b.Entrance, t) <= ThreatRadius + 2) return true;
        return false;
    }

    /// <summary>Hemma utan order. Den som vaktar en plats är inte hemma, hur nära den än ligger.</summary>
    private bool WaitsAtHome(Group g, Building home) =>
        !g.IsEmpty && g.Order == GroupOrder.Idle && Chebyshev(g.Anchor, home.Entrance) < 20 && Computer(g.Owner)?.Hero?.Post.Contains(g.Id) != true;

    /// <summary>Kaffe för nästa rast: i förråden, i handeln eller på drängarnas brickor.</summary>
    private bool CoffeeForBreak(byte player)
    {
        int coffee = Available(player, Data.GoodIndex("kaffe"));
        foreach (var p in _people)
            if (p.Owner == player) coffee += p.TrayCoffee;
        return coffee >= Data.Combat.Tray;
    }

    /// <summary>
    /// Grannen som armén möter: den som anfallet gäller så länge det pågår, annars den närmaste. Den som bara har
    /// soldater kvar och inget att ta kommer sist. Är två grannar lika nära går datorn till den som slumpen valde
    /// när matchen började. Ingen: NoOwner.
    /// </summary>
    private byte EnemyToAttack(byte player, Building home)
    {
        var ai = _computers[player];
        if (ai is { Attacking: true } && ai.Against != GameMap.NoOwner) return ai.Against;
        byte best = GameMap.NoOwner;
        var bestNeighbour = (Empty: true, Distance: int.MaxValue, Grudge: 0);
        foreach (var enemy in _players)
        {
            if (!AreEnemies(player, enemy.Id) || enemy.Defeated || HomeOf(enemy.Id) is not { } farm) continue;
            var neighbour = (Empty: BuildingToTake(home, enemy.Id) is null, Distance: Distance(home.Entrance, farm.Entrance), Grudge: ai is null ? 0 : ai.Grudges[enemy.Id]);
            if (neighbour.CompareTo(bestNeighbour) < 0) (best, bestNeighbour) = (enemy.Id, neighbour);
        }
        return best;
    }

    /// <summary>Det armén ska ta härnäst hos grannen den möter, eller null när allt är taget.</summary>
    internal Building? EnemyBuildingToTake(byte player, Building home) =>
        EnemyToAttack(player, home) is var enemy && enemy != GameMap.NoOwner ? BuildingToTake(home, enemy) : null;

    /// <summary>
    /// Grannens loge först, för utan den kommer inga nya soldater, och sedan det närmaste förrådet, räknat från
    /// stugan. Hus som redan är tagna räknas inte.
    /// </summary>
    private Building? BuildingToTake(Building home, byte enemy)
    {
        Building? target = null;
        int bestDistance = int.MaxValue;
        foreach (var b in _buildings)
        {
            if (b.Owner != enemy || !(b.Def.IsStorage || b.Def.Barracks) || b.Stage != BuildingStage.Done || b.IsTaken) continue;
            int d = Distance(home.Entrance, b.Entrance);
            if (target is null || (b.Def.Barracks, -d).CompareTo((target.Def.Barracks, -bestDistance)) > 0) (target, bestDistance) = (b, d);
        }
        return target;
    }

    /// <summary>Logen eller förrådet hos grannen som är närmast gruppen och som ingen av de andra grupperna är på väg till.</summary>
    private Building? OwnBuildingToTake(Group g, byte enemy)
    {
        Building? target = null;
        int bestDistance = int.MaxValue;
        foreach (var b in _buildings)
        {
            if (b.Owner != enemy || !(b.Def.IsStorage || b.Def.Barracks) || b.Stage != BuildingStage.Done || b.IsTaken) continue;
            if (_groups.Exists(o => o.Owner == g.Owner && !o.IsEmpty && o.Order == GroupOrder.AttackBuilding && o.Target == b.Id && Data.Units[o.Unit].TakesHouses)) continue;
            int d = Distance(GroupCenter(g), b.Entrance);
            if (d < bestDistance) (target, bestDistance) = (b, d);
        }
        return target;
    }

    /// <summary>Ett slumptal per spelare: den med lägst tal anfalls först av dem som är lika nära.</summary>
    private int[] DrawGrudges(int players)
    {
        var grudges = new int[players];
        for (int i = 0; i < players; i++) grudges[i] = Rng.Next(1 << 30);
        return grudges;
    }

    private uint DrawTaste() => (uint)Rng.Next(int.MaxValue) + 1;

    private Group? NearestEnemyGroup(byte enemy, TilePoint from)
    {
        Group? best = null;
        int bestDistance = int.MaxValue;
        foreach (var g in _groups)
        {
            if (g.Owner != enemy || g.IsEmpty) continue;
            int d = Distance(from, GroupCenter(g));
            if (d < bestDistance) (bestDistance, best) = (d, g);
        }
        return best;
    }

    /// <summary>Samlingsplatsen hemma: några rutor framför stugan.</summary>
    private TilePoint Gathering(Building home) => new(home.Entrance.X, IntMath.Min(MapHeight - 1, home.Entrance.Y + 4));

    private void AddComputersToHash(ref StateHasher h)
    {
        h.Add(_computers.Count);
        foreach (var c in _computers)
        {
            h.Add(c is not null);
            c?.AddToHash(ref h);
        }
    }
}

/// <summary>En grupp som ska till vågens samlingsplats, och hur många tick det tar den.</summary>
internal readonly record struct Departure(int Group, TilePoint To, int Travel);

/// <summary>Det datorspelaren kommer ihåg mellan två tankar.</summary>
public sealed class ComputerState
{
    public int NextStep { get; internal set; }
    public int NextStepTick { get; internal set; }
    public bool WasAttacked { get; internal set; }
    public bool Attacking { get; internal set; }
    /// <summary>Den första truppen har stått uppställd: beredskapen har gjort sitt (StandReady).</summary>
    public bool StoodReady { get; internal set; }
    /// <summary>Överrumplad: en granne hade sin loge klar långt innan gården skulle bygga sin (StandReady).</summary>
    public bool Behind { get; internal set; }
    /// <summary>Grannen som anfallet gäller. Det tar slut när hen är ute, och nästa granne är ett nytt anfall.</summary>
    public byte Against { get; internal set; } = GameMap.NoOwner;
    /// <summary>När den senaste vågen började gå, och var den samlas.</summary>
    public int WaveStart { get; internal set; }
    public TilePoint Rally { get; internal set; }

    /// <summary>Medan en våg samlas: grupper med lägre nummer hör till den. Noll när ingen våg samlas.</summary>
    public int WaveGroups { get; internal set; }

    /// <summary>Tiden till samlingsplatsen för den långsammaste i vågen, och de som inte har gått än.</summary>
    internal int WaveTravel { get; set; }
    internal List<Departure> Departures { get; } = new();

    /// <summary>
    /// Hus av varje slag som stod när datorn tog över efter en människa och som ännu inte räknats av mot
    /// byggordningen. Null för en datorspelare som varit med från början.
    /// </summary>
    internal int[]? Inherited { get; set; }

    /// <summary>Huset är byggt före sin tur, så steget ska hoppas över när det kommer.</summary>
    internal void NoteAhead(int building, int buildings) => (Inherited ??= new int[buildings])[building]++;

    /// <summary>Grupperna som har vakten vid hallonsnåret, eller är på väg dit, och drängen som bjuder dem.</summary>
    internal System.Collections.Generic.List<int> Guard { get; } = new();

    /// <summary>Ticket då gården senast var anfallen, eller långt före matchen. Så länge och en stund till går ingen till snåret.</summary>
    internal int AttackedAt { get; set; } = -GameClock.WeekTicks;

    /// <summary>Ticket då gården hade sylten som krävs för att vinna vid snåret, eller -1.</summary>
    internal int JamAt { get; set; } = -1;

    /// <summary>Några har gått till snåret för att störa grannens klocka. Det görs en gång, tills klockan har gått tillbaka en bit och kommer dit igen.</summary>
    internal bool HasDisturbed { get; set; }

    /// <summary>Några ur vakten från start har gått till snåret innan gården hade en loge, och ticket då nästa får gå (StandWatch).</summary>
    internal bool OnWatch { get; set; }
    internal int WatchNext { get; set; }

    /// <summary>Vem som anfalls först av två grannar som är lika nära: den med lägst tal. Dras när datorn börjar spela.</summary>
    internal int[] Grudges { get; init; } = System.Array.Empty<int>();

    /// <summary>Datorns smak när den väljer mellan platser som är ungefär lika bra (FindSpot). Dras när datorn börjar spela.</summary>
    internal uint Taste { get; init; }

    /// <summary>Gubben och vakten vid platserna, eller null i en match som inte har några (GameState.ComputerHero.cs).</summary>
    public ComputerHero? Hero { get; internal set; }

    /// <summary>Armén på ett slagfält, eller null i en match med gårdar (sim/Battlefield/GameState.ComputerBattle.cs).</summary>
    public Battlefield.ComputerBattle? Battle { get; internal set; }

    /// <summary>Finns steget redan på gården? Då räknas huset av, och steget ska hoppas över.</summary>
    internal bool TakeInherited(int building)
    {
        if (Inherited is null || Inherited[building] == 0) return false;
        Inherited[building]--;
        return true;
    }

    internal void AddToHash(ref StateHasher h)
    {
        h.Add(NextStep);
        h.Add(NextStepTick);
        h.Add(WasAttacked);
        h.Add(Attacking);
        h.Add(StoodReady);
        h.Add(Behind);
        h.Add(Against);
        h.Add(WaveStart);
        h.Add(Rally.X);
        h.Add(Rally.Y);
        h.Add(WaveGroups);
        h.Add(WaveTravel);
        h.Add(Departures.Count);
        foreach (var d in Departures)
        {
            h.Add(d.Group);
            h.Add(d.To.X);
            h.Add(d.To.Y);
            h.Add(d.Travel);
        }
        if (Inherited is not null) h.AddSparse(Inherited);
        h.Add(Guard.Count);
        foreach (int g in Guard) h.Add(g);
        h.Add(AttackedAt);
        h.Add(JamAt);
        h.Add(HasDisturbed);
        // Bara i en match med en vakt från start: uppdragens summor är desamma som innan den fanns.
        if (WatchNext != 0)
        {
            h.Add(OnWatch);
            h.Add(WatchNext);
        }
        foreach (int g in Grudges) h.Add(g);
        h.Add(Taste);
        Hero?.AddToHash(ref h);
        Battle?.AddToHash(ref h);
    }
}
