using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim;

/// <summary>
/// Humör, mat och Lillstugan, som i designdokumentet (Mat och humör, Folk och yrken). Humöret
/// sjunker en enhet var 6:e sekund. Vid 30 går personen till närmaste kafferep och äter när hen har
/// gjort klart det hen håller på med. Att äta tar tid, en stund per portion, och bordet har så många platser som står i
/// buildings.json; de andra väntar på sin tur. Vid 0 ger hen upp: släpper det hen bär, går hem och vilar i
/// tre minuter, och kommer sedan tillbaka med fullt humör.
/// </summary>
public sealed partial class GameState
{
    /// <summary>Hungrig vid 30 av 100, och lika stor del av max för soldater.</summary>
    private bool Hungry(Person p) => p.Mood <= MaxMood(p) * Data.Mood.EatAt / Data.Mood.Max;

    /// <summary>Humörets max: 100, eller enhetens för en soldat.</summary>
    public int MaxMood(Person p) => p.Unit >= 0 ? OnField(Data.Units[p.Unit].Mood) : Data.Mood.Max;

    /// <summary>
    /// Tick per humörenhet. Soldater tappar 50 procent fortare än de som arbetar, dubbelt i strid, räknat i andel av fullt
    /// humör: en gås med 40 tappar en enhet mer sällan än en traktor med 150, och båda är halvhungriga lika snart.
    /// </summary>
    private int MoodTicks(Person p)
    {
        if (p.Role != PersonRole.Soldier) return Data.Mood.TicksPerPoint;
        int percent = p.CombatTicks > 0 ? Data.Combat.CombatHungerPercent : Data.Combat.SoldierHungerPercent;
        return IntMath.Max(1, Data.Mood.TicksPerPoint * 100 * Data.Mood.Max / (percent * MaxMood(p)));
    }

    private void UpdateMood()
    {
        foreach (var p in _people)
        {
            if (p.SpeedBonusTicks > 0) p.SpeedBonusTicks--;
            if (p.WorkBonusTicks > 0) p.WorkBonusTicks--;
            if (p.AttackBonusTicks > 0) p.AttackBonusTicks--;
            if (p.Job == PersonJob.Resting)
            {
                if (--p.Timer > 0) continue;
                if (StaysInside(p))
                {
                    p.Timer = TicksPerSecond;
                    continue;
                }
                if (p.Inside) PeopleOnTile[Map.Index(p.Tile)]++;
                p.Inside = false;
                p.Mood = MaxMood(p);
                p.MoodTimer = MoodTicks(p);
                if (IsHero(p) && HomeOf(p.Owner) is { } home) TopUpShots(p, Data.Units[p.Unit], home);
                MakeIdle(p);
                continue;
            }
            if (p.Job is PersonJob.ToHome or PersonJob.Eating || IsOfTheHousehold(p) || IsFed(p.Owner) || IsHappy(p)) continue;
            if (--p.MoodTimer > 0) continue;
            p.MoodTimer = MoodTicks(p);
            if (--p.Mood <= 0) GiveUp(p);
        }
    }

    // ---- Vid kafferepet ----

    /// <summary>
    /// Hur många som sitter vid eller är på väg till varje bord, och hur många som sitter eller väntar vid varje bords dörr.
    /// Räknas om i varje tick ur _people, så det behövs inte i Hash().
    /// </summary>
    private readonly System.Collections.Generic.List<int> _guests = new();
    private int[] AtTable => _atTable ??= new int[Map.TileCount];
    private int[]? _atTable;

    /// <summary>Så många rutor längre bort får ett bord ligga för varje omgång som redan sitter eller står i kö vid det närmaste.</summary>
    private const int RoundOfGuests = 20 * Pathfinder.Straight;

    private void CountGuests()
    {
        _guests.Clear();
        foreach (var b in _buildings)
        {
            _guests.Add(0);
            if (b.Def.Table > 0) AtTable[Map.Index(b.Entrance)] = 0;
        }
        foreach (var p in _people)
        {
            if (p.Job is not (PersonJob.ToEat or PersonJob.Eating) || p.Target < 0) continue;
            _guests[p.Target]++;
            // Den som sitter vid bordet står inte i vägen för den som bär dit maten.
            if (!p.IsMoving && p.Tile == _buildings[p.Target].Entrance) AtTable[Map.Index(p.Tile)]++;
        }
    }

    private int QueueAt(Building table) =>
        table.Def.Seats > 0 && table.Id < _guests.Count ? _guests[table.Id] / table.Def.Seats * RoundOfGuests : 0;

    /// <summary>Hur många som sitter och äter vid bordet.</summary>
    public int SeatsTaken(Building table)
    {
        int n = 0;
        foreach (var p in _people) if (p.Job == PersonJob.Eating && p.Target == table.Id) n++;
        return n;
    }

    /// <summary>Hur många som står och väntar på en plats vid bordet.</summary>
    public int WaitingForSeat(Building table)
    {
        int n = 0;
        foreach (var p in _people) if (p.Job == PersonJob.ToEat && p.Pause == PauseKind.FullTable && p.Target == table.Id) n++;
        return n;
    }

    /// <summary>Närmaste färdiga kafferep med något att äta på bordet. Är det fullt där går man hellre till nästa, om det inte är för långt.</summary>
    private Building? FindTable(Person p)
    {
        Building? best = null;
        int bestDistance = int.MaxValue;
        foreach (var b in _buildings)
        {
            if (b.Owner != p.Owner || b.Stage != BuildingStage.Done || b.Def.Table == 0 || !HasFood(b)) continue;
            int d = Distance(p.Tile, b.Entrance) + QueueAt(b);
            if (d < bestDistance && CanReach(p, b.Entrance)) (bestDistance, best) = (d, b);
        }
        return best;
    }

    private bool HasFood(Building table)
    {
        foreach (var f in Data.Foods)
            if (f.IsMeal && table.InputCount(f.Good) > 0) return true;
        return false;
    }

    /// <summary>Släpper det personen gör och går till kafferepet, om det finns mat någonstans.</summary>
    private bool TryGoEat(Person p)
    {
        var table = FindTable(p);
        if (table is null || !WalkTo(p, table.Entrance)) return false;
        p.Job = PersonJob.ToEat;
        p.MealTrip = MealTrip.None;
        p.Target = table.Id;
        p.Timer = 0;
        if (table.Id < _guests.Count) _guests[table.Id]++;
        return true;
    }

    /// <summary>Arbetaren går ut och äter mellan två omgångar, aldrig mitt i en.</summary>
    private void LeaveWorkToEat(Person p)
    {
        if (!Hungry(p)) return;
        var work = _buildings[p.Target];
        if (work.CurrentRecipe >= 0 || FindTable(p) is null) return;
        LeaveBuilding(p);
        MakeIdle(p);
        TryGoEat(p);
    }

    private void LeaveBuilding(Person p)
    {
        if (!p.Inside) return;
        p.Inside = false;
        PeopleOnTile[Map.Index(p.Tile)]++;
        if (p.Job == PersonJob.AtWork) _buildings[p.Target].HasWorker = false;
    }

    /// <summary>Framme vid kafferepet: sätter sig om det finns mat och en ledig plats, och väntar annars på en plats.</summary>
    private void ArriveAtTable(Person p)
    {
        var table = _buildings[p.Target];
        if (p.Tile != table.Entrance)
        {
            if (!WalkTo(p, table.Entrance)) MakeIdle(p);
            return;
        }
        if (WaitsForCat(p, table)) return;
        if (table.Def.Seats > 0 && HasFood(table) && SeatsTaken(table) >= table.Def.Seats)
        {
            if (IsCalledAway(p)) MakeIdle(p);
            else StartPause(p, PauseKind.FullTable, TicksPerSecond);
            return;
        }

        p.MealDue = false;
        p.MealTrip = MealTrip.None;
        p.Plate = 0;
        int best = TakePortion(p, table);
        if (best < 0)
        {
            MakeIdle(p);
            return;
        }
        p.Job = PersonJob.Eating;
        Emit(new GameEvent(GameEventKind.Ate, p.Owner, p.Id, Building: table.Id, At: p.Tile, Good: best));
    }

    /// <summary>Sitter vid bordet. När portionen är uppäten tar hen nästa, eller reser sig.</summary>
    private void Eat(Person p)
    {
        if (--p.Timer > 0) return;
        if (IsCalledAway(p) || TakePortion(p, _buildings[p.Target]) < 0) MakeIdle(p);
    }

    /// <summary>Gruppen har fått en order, och soldaten är inte hungrigare än att hen kan gå.</summary>
    private bool IsCalledAway(Person p) => p.Role == PersonRole.Soldier && p.Group >= 0 && _groups[p.Group].Order != GroupOrder.Idle && !Hungry(p);

    /// <summary>
    /// Tar det bästa som står på bordet, en portion av varje sort, tills humöret är fullt. Mat som bara räknas ihop med en
    /// annan (sylt på pannkakor och på bröd) äts bara efter den. Svarar varan, eller -1 när hen är mätt eller inget finns.
    /// </summary>
    private int TakePortion(Person p, Building table)
    {
        if (p.Mood >= MaxMood(p)) return -1;
        for (int i = 0; i < Data.Foods.Count; i++)
        {
            var f = Data.Foods[i];
            if ((p.Plate >> i & 1) != 0 || (!f.IsMeal && !System.Array.Exists(f.With, w => HasEaten(p, w))) || !table.TakeInput(f.Good)) continue;
            p.Plate |= 1 << i;
            p.Timer = Data.Mood.PortionTicks;
            p.Mood = IntMath.Min(MaxMood(p), p.Mood + f.Mood);
            _players[p.Owner].Eaten[f.Good]++;
            switch (f.Bonus)
            {
                case FoodBonus.Speed: p.SpeedBonusTicks = IntMath.Max(p.SpeedBonusTicks, f.BonusTicks); break;
                case FoodBonus.Work: p.WorkBonusTicks = IntMath.Max(p.WorkBonusTicks, f.BonusTicks); break;
                case FoodBonus.Attack: p.AttackBonusTicks = IntMath.Max(p.AttackBonusTicks, f.BonusTicks); break;
            }
            return f.Good;
        }
        return -1;
    }

    private bool HasEaten(Person p, int good)
    {
        for (int i = 0; i < Data.Foods.Count; i++)
            if (Data.Foods[i].Good == good && (p.Plate >> i & 1) != 0) return true;
        return false;
    }

    /// <summary>Humöret tog slut. Det personen bär är borta, och hen går hem till stugan.</summary>
    private void GiveUp(Person p)
    {
        p.Mood = 0;
        p.MealDue = false;
        p.MealTrip = MealTrip.None;
        _players[p.Owner].GaveUp++;
        Emit(new GameEvent(GameEventKind.GaveUp, p.Owner, p.Id, At: p.Tile, Unit: p.Unit));
        if (p.Role == PersonRole.Soldier) SoldierGivesUp(p);
        EndPause(p);
        if (_leaving.Contains(p.Id)) return;
        LeaveBuilding(p);
        LeaveTrip(p);
        // Leveransen släpps, men varan följer med hem och läggs i stugan (beslut 2026-10-08).
        if (p.Job is PersonJob.ToPickup or PersonJob.ToDropoff && FindDelivery(p.Target) is { } d) CancelDelivery(d, p);
        MakeIdle(p);
        StopWalking(p);

        var home = HomeOf(p.Owner);
        if (home is not null && WalkTo(p, home.Entrance))
        {
            p.Job = PersonJob.ToHome;
            p.Target = home.Id;
            return;
        }
        if (home is null && WayOut(p) is { } way && WalkTo(p, way))
        {
            p.Job = PersonJob.ToHome;
            return;
        }
        LieDown(p);
    }

    private void LieDown(Person p)
    {
        if (p.Carrying >= 0)
        {
            bool home = p.Target >= 0 && p.Tile == _buildings[p.Target].Entrance;
            // En bärare har sin vara från ett hus. Samlaren har hämtat sin ute på kartan, och den har ingen räknat än: den är tillverkad nu.
            bool gathered = p.CarryingCount == 0;
            for (int i = 0; home && i < IntMath.Max(1, p.CarryingCount); i++)
                if (_buildings[p.Target].PutInput(p.Carrying) && gathered) _players[p.Owner].Produced[p.Carrying]++;
            p.Carrying = -1; // utan plats i stugan är varan borta
            p.CarryingCount = 0;
        }
        p.Job = PersonJob.Resting;
        p.Timer = Data.Mood.RestTicks;
        if (p.Target >= 0 && p.Tile == _buildings[p.Target].Entrance && !p.Inside)
        {
            p.Inside = true;
            PeopleOnTile[Map.Index(p.Tile)]--;
        }
    }

    /// <summary>Stugan eller mangårdsbyggnaden.</summary>
    internal Building? HomeOf(byte owner)
    {
        foreach (var b in _buildings)
            if (b.Owner == owner && !b.Def.Buildable && b.Def.IsStorage) return b;
        return null;
    }

    // ---- Befolkningen och Lillstugan ----

    /// <summary>Sovplatserna i spelarens färdiga byggnader.</summary>
    public int Beds(byte owner)
    {
        int beds = 0;
        foreach (var b in OwnBuildings(owner))
            if (b.Stage == BuildingStage.Done) beds += b.Def.Beds;
        return beds;
    }

    /// <summary>Spelarens personer, och de som utbildas just nu.</summary>
    public int Population(byte owner)
    {
        int n = 0;
        foreach (var p in _people) if (p.Owner == owner && !NeedsNoBed(p)) n++;
        foreach (var b in OwnBuildings(owner)) if (b.Training >= 0) n++;
        return n;
    }

    private void UpdateSchools()
    {
        foreach (var b in _buildings)
        {
            if (b.Def.School is null || b.IsTaken) continue;
            // Om det finns en säng till frågar bara den som ska börja lära upp någon.
            bool begins = b.Training < 0 && b.TrainingQueue.Count > 0;
            var done = b.UpdateSchool(room: begins && Population(b.Owner) < Beds(b.Owner), unpaid: b.Training < 0 ? TraderWithoutPay(b) : -1, turn: b.Training < 0 ? NextInLine(b) : 0);
            if (done is not null) SpawnProfession(b.Owner, done, b.Entrance);
        }
    }

    /// <summary>
    /// Den vars tur det är i Lillstugans kö: den första, eller den första som inget saknar när den som står före väntar på ett
    /// verktyg som inte finns någonstans på gården. Är verktyget på väg väntar alla på det.
    /// </summary>
    private int NextInLine(Building school)
    {
        for (int i = 0; i < school.TrainingQueue.Count; i++)
            if (HasToolFor(school, school.TrainingQueue[i])) return i;
        return 0;
    }

    /// <summary>Finns verktyget den som lärs upp behöver, i Lillstugan, på väg dit eller någon annanstans på gården?</summary>
    public bool HasToolFor(Building school, ProfessionDef profession) =>
        profession.Tool < 0 || Available(school.Owner, profession.Tool) + school.Incoming[profession.Tool] > 0;

    /// <summary>
    /// Kaffet och verktygen kommer från handlaren, och handlaren kostar kaffe och ett verktyg. Den som har gjort av
    /// med startförrådet innan hen har en handlare skulle sitta fast. Därför kommer den första ändå. Svarar platsen i
    /// kön, eller -1 när ingen handlare väntar, när gården redan har en eller när det finns att betala med.
    /// </summary>
    private int TraderWithoutPay(Building school)
    {
        for (int i = 0; i < school.TrainingQueue.Count; i++)
        {
            var wanted = school.TrainingQueue[i];
            if (!IsTrader(wanted.Id)) continue;
            return HasTrader(school.Owner) || CanPayFor(school, wanted) ? -1 : i;
        }
        return -1;
    }

    private bool IsTrader(string profession)
    {
        foreach (var d in Data.Buildings) if (d.IsTrade && d.Worker == profession) return true;
        return false;
    }

    /// <summary>Finns det en handlare på gården, eller en som lärs upp just nu?</summary>
    public bool HasTrader(byte player)
    {
        foreach (var p in _people) if (p.Owner == player && p.Role == PersonRole.Worker && IsTrader(p.Profession)) return true;
        foreach (var b in _buildings) if (b.Owner == player && b.Training >= 0 && IsTrader(b.TrainingQueue[0].Id)) return true;
        return false;
    }

    /// <summary>Finns kaffet (eller surrogatet) och verktyget någonstans på gården, eller på väg till Lillstugan?</summary>
    private bool CanPayFor(Building school, ProfessionDef profession)
    {
        bool Has(int good, int count) => Available(school.Owner, good) + school.Incoming[good] >= count;
        if (profession.Tool >= 0 && !Has(profession.Tool, 1)) return false;
        foreach (var pay in school.Def.School!.Pay)
        {
            bool all = true;
            foreach (var a in pay) if (!Has(a.Good, a.Count)) all = false;
            if (all) return true;
        }
        return false;
    }

    private Person SpawnProfession(byte owner, ProfessionDef profession, TilePoint tile)
    {
        var p = SpawnPerson(owner, profession.Role, tile, profession.Role == PersonRole.Worker ? profession.Id : "");
        if (profession.Role != PersonRole.Carrier) return p;
        var carrier = profession.For(_players[owner].Faction);
        p.Speed = carrier.Speed;
        p.Load = carrier.Load;
        return p;
    }

    private void Train(byte player, int building, int profession)
    {
        if (building < 0 || building >= _buildings.Count || _buildings[building].Owner != player) return;
        if (profession < 0 || profession >= Data.Professions.Count) return;
        _buildings[building].Enqueue(Data.Professions[profession]);
    }
}
