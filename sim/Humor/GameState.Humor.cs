using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim;

/// <summary>
/// De komiska detaljerna som också är regler (designdokumentet, Balansprinciper punkt 7). Siffrorna står i data/humor.json,
/// och utan den finns ingen av reglerna.
///
///     Pipan        drängen stannar på stigen och röker var femte minut, och tar två personers plats
///     Pannkakorna  den som bär dem går långsammare och är lycklig
///     Skräcken     en pyssling som blir skrämd tappar det hen bär och springer
///     Potatisen    suggan stannar och äter
///     Sömnen       en sur höna somnar på stående fot
///     Kyrktiden    på söndag förmiddag slår ingen soldat, men djuren är inte troende
///     Gästen       en kaffedräng med kaffe över bjuder fienden, som stannar och tackar
///
/// Den som stannar har en Pause: jobbet och vägen är kvar, och hen fortsätter där hen var.
/// </summary>
public sealed partial class GameState
{
    /// <summary>Rutor där någon står och röker. Följer av _people, så det behövs inte i Hash().</summary>
    private bool[] Smoke => _smoke ??= new bool[Map.TileCount];
    private bool[]? _smoke;

    /// <summary>Räknar ner pausen och pipan. Svarar om personen står still det här ticket.</summary>
    private bool StandsStill(Person p)
    {
        if (Smokes(p)) p.PipeTimer--;
        if (p.PauseTicks <= 0) return false;
        // Den som ställer upp på led går klart steget först.
        if (p.Pause == PauseKind.LinedUp && p.StepProgress < p.StepTotal) p.StepProgress += EffectiveSpeed(p);
        if (--p.PauseTicks > 0) return true;
        // Den som inte blev störd har fått det hen stannade för.
        if (p.Pause == PauseKind.Treat && Data.Humor!.TreatFor(p.Unit) is { } treat) p.Mood = IntMath.Min(MaxMood(p), p.Mood + treat.Mood);
        if (p.Pause == PauseKind.Nap) p.Mood = IntMath.Min(MaxMood(p), p.Mood + Data.Humor!.Nap.Mood);
        EndPause(p);
        return true;
    }

    private void StartPause(Person p, PauseKind kind, int ticks)
    {
        EndPause(p);
        p.Pause = kind;
        p.PauseTicks = ticks;
        if (kind == PauseKind.Pipe) Smoke[Map.Index(p.Tile)] = true;
    }

    private void EndPause(Person p)
    {
        if (p.Pause == PauseKind.Pipe) Smoke[Map.Index(p.Tile)] = false;
        p.Pause = PauseKind.None;
        p.PauseTicks = 0;
    }

    // ---- Pipan ----

    /// <summary>Drängarna röker, var och en på sin egen tid.</summary>
    private int FirstPipe(int person) => Data.Humor is { } rules ? rules.Pipe.EveryTicks * (person * 7 % 16 + 1) / 16 : 0;

    private bool Smokes(Person p) => p.Role == PersonRole.Carrier && Data.Humor is not null && _players[p.Owner].Faction == Faction.Storgarden;

    /// <summary>Mellan två steg: är det dags, och är det här en bra plats att stå i vägen på? Inte utanför en dörr.</summary>
    private bool LightsPipe(Person p)
    {
        if (p.PipeTimer > 0 || !Smokes(p) || p.Job is not (PersonJob.ToPickup or PersonJob.ToDropoff)) return false;
        var rules = Data.Humor!.Pipe;
        int tile = Map.Index(p.Tile);
        if (Doors[tile] || Smoke[tile] || (!Map.IsTrodden(p.Tile) && p.PipeTimer > -rules.LateTicks)) return false;
        p.PipeTimer = rules.EveryTicks;
        StartPause(p, PauseKind.Pipe, rules.Ticks);
        Emit(new GameEvent(GameEventKind.LitPipe, p.Owner, p.Id, At: p.Tile));
        return true;
    }

    /// <summary>För tester: hen tänder pipan där hen står.</summary>
    internal void LightForTest(Person p) => StartPause(p, PauseKind.Pipe, Data.Humor!.Pipe.Ticks);

    /// <summary>De som står på rutan, och platsen som pipan tar. De som sitter vid kafferepet är inte i vägen.</summary>
    private int CrowdAt(int tile) => PeopleOnTile[tile] - AtTable[tile] + (Smoke[tile] ? Data.Humor!.Pipe.Room - 1 : 0);

    /// <summary>Så länge väntar man på en full stigruta. En dräng med pipa väntar man lite längre på, av artighet.</summary>
    private int PatienceAt(int tile) => Smoke[tile] ? Data.Humor!.Pipe.WaitTicks : MaxWaitTicks;

    // ---- Pannkakorna ----

    /// <summary>Bär på pannkakor.</summary>
    public bool IsHappy(Person p) => p.Role == PersonRole.Carrier && p.CarryingCount > 0 && p.Carrying == Data.Humor?.HappyGood;

    private int HumorSpeed(Person p, int speed) =>
        IsHappy(p) ? speed * (100 - Data.Humor!.HappySlowerPercent) / 100
        : p.Job == PersonJob.Scared ? speed * Data.Humor!.Fright.SpeedPercent / 100 : speed;

    // ---- Skräcken ----

    /// <summary>
    /// En pyssling som hör gäss, en hund eller en traktor tappar det hen bär och springer sin väg. Varan ligger kvar.
    /// Sedan är hen lugn en stund, annars kom ingen någonsin förbi.
    /// </summary>
    private bool Frighten(Person q, TilePoint from)
    {
        if (Data.Humor is not { } rules || q.Unit >= 0 || !IsTimid(q) || q.Inside || q.Mood <= 0 || TickCount < q.CalmUntil
            || q.Job is PersonJob.ToHome or PersonJob.Resting) return false;
        q.CalmUntil = TickCount + rules.Fright.CalmTicks;
        int good = q.CarryingCount > 0 ? q.Carrying : -1;
        if (q.Job is PersonJob.ToPickup or PersonJob.ToDropoff && FindDelivery(q.Target) is { } d) CancelDelivery(d, q);
        Drop(q.Tile, good, q.CarryingCount);
        q.Carrying = -1;
        q.CarryingCount = 0;
        Emit(new GameEvent(GameEventKind.Frightened, q.Owner, q.Id, At: q.Tile, Good: good));

        EndPause(q);
        MakeIdle(q);
        int dx = q.Tile.X.CompareTo(from.X), dy = q.Tile.Y.CompareTo(from.Y), run = rules.Fright.RunTiles;
        var away = new TilePoint(q.Tile.X + dx * run, q.Tile.Y + dy * run);
        var refuge = (dx, dy) == (0, 0) ? null : NearestTile(away, run - 1, t => Map.IsWalkable(t, MoveClass.Foot) && Map.OccupantAt(t) == 0 && Connected(q.Tile, t), IsInTheEast(q.Owner));
        if ((refuge ?? HomeOf(q.Owner)?.Entrance) is { } to && WalkTo(q, to)) q.Job = PersonJob.Scared;
        else StopWalking(q);
        return true;
    }

    // ---- Potatisen och höet ----

    /// <summary>
    /// En sugga på väg förbi mogen potatis, en låda utanför ett hus eller en potatis på marken stannar och äter, och Rosa gör
    /// detsamma vid hö. Mitt i en strid, en stormning eller en reträtt har de annat för sig.
    /// </summary>
    private bool StopsToEat(Person p)
    {
        if (Data.Humor?.TreatFor(p.Unit) is not { } rules || p.Foe >= 0 || p.CombatTicks > 0 || p.StormTicks > 0 || p.RetreatTicks > 0 || TickCount < p.SatedUntil || p.PathIndex >= p.Path.Count - 1) return false;
        int house = -1;
        if (DroppedNear(p.Tile, rules.Radius, rules.Good) is { } found) TakeDropped(found, 1);
        else if (TreatHouse(p.Tile, rules) is { } b) house = b.Id;
        else return false;
        p.SatedUntil = TickCount + rules.Ticks + rules.FullTicks;
        StartPause(p, PauseKind.Treat, rules.Ticks);
        Emit(new GameEvent(GameEventKind.AteTreat, p.Owner, p.Id, Building: house, At: p.Tile, Good: rules.Good, Unit: p.Unit));
        return true;
    }

    /// <summary>Åkern eller huset som godsaken togs ur. Vems det är spelar ingen roll för ett djur.</summary>
    private Building? TreatHouse(TilePoint at, TreatRules rules)
    {
        foreach (var b in _buildings)
        {
            if (b.Stage != BuildingStage.Done || b.Def.IsStorage || Chebyshev(b.Entrance, at) > rules.Radius + 6) continue;
            if (b.Def.FieldWidth > 0)
                foreach (var t in Building.FieldTiles(b.Def, b.Origin))
                {
                    if (Chebyshev(t, at) > rules.Radius || Map.TerrainAt(t) != Terrain.Field || Map.CropAt(t) != CropStage.Ripe) continue;
                    int kind = Map.CropKindAt(t);
                    if (b.Def.Recipes[kind].Out[0].Good != rules.Good) continue;
                    Map.SetCrop(t, CropStage.Stubble, kind);
                    return b;
                }
            if (Chebyshev(b.Entrance, at) <= rules.Radius && Available(b, rules.Good) > 0 && b.TakeOutput(rules.Good)) return b;
        }
        return null;
    }

    // ---- Sömnen ----

    /// <summary>En höna som är på för dåligt humör somnar där hon står, om ingen slåss med henne.</summary>
    private bool FallsAsleep(Person p, UnitDef u)
    {
        if (!u.Timid || Data.Humor?.Nap is not { } rules || p.Foe >= 0 || p.CombatTicks > 0 || p.RetreatTicks > 0 || TickCount < p.SatedUntil || p.Mood * 100 > MaxMood(p) * rules.BelowPercent) return false;
        p.SatedUntil = TickCount + rules.Ticks + rules.AgainTicks;
        StartPause(p, PauseKind.Nap, rules.Ticks);
        Emit(new GameEvent(GameEventKind.FellAsleep, p.Owner, p.Id, At: p.Tile, Unit: p.Unit));
        return true;
    }

    // ---- Kyrktiden ----

    /// <summary>Söndag förmiddag, när klockorna ringer.</summary>
    public bool IsChurchTime => Data.Humor is { } rules && GameClock.IsSunday(Clock) && GameClock.Hour(Clock) is var hour && hour >= rules.ChurchFrom && hour < rules.ChurchTo;

    /// <summary>Folk står med mössan i handen. Djur och maskiner utan folk bryr sig inte.</summary>
    public bool IsInChurch(Person p) => IsChurchTime && IsChurchgoer(p);

    private bool IsChurchgoer(Person p) => p.Role == PersonRole.Soldier && p.Job == PersonJob.Soldiering && Data.Units[p.Unit] is { Server: false } u && (u.Recruits > 0 || u.Household);

    /// <summary>Grupperna står still så länge klockorna ringer.</summary>
    private void ChurchTime()
    {
        if (!IsChurchTime) return;
        bool begins = TickCount == 0 || GameClock.Hour(Clock - 1) < Data.Humor!.ChurchFrom;
        foreach (var player in _players)
        {
            int soldier = -1;
            foreach (var p in _people)
            {
                if (p.Owner != player.Id || !IsChurchgoer(p)) continue;
                if (p.Group >= 0) _groups[p.Group].StillUntil = IntMath.Max(_groups[p.Group].StillUntil, TickCount + 2);
                if (soldier < 0) soldier = p.Id;
            }
            if (begins && soldier >= 0) Emit(new GameEvent(GameEventKind.ChurchBegan, player.Id, soldier, At: FindPerson(soldier)!.Tile));
        }
    }

    // ---- Gästen ----

    /// <summary>
    /// Alla egna har fått sitt, och det finns kaffe kvar i kannan: då bjuds fienden som sitter intill. Allt annat vore
    /// ohyfsat. Gästen tappar inget humör av rasten men stannar och tackar.
    /// </summary>
    private bool TreatsNeighbour(Person p, UnitDef u)
    {
        if (Data.Humor is not { } rules || !IsCoffeeBreak || p.TrayCoffee == 0) return false;
        foreach (var guest in _people)
        {
            if (guest.Owner == p.Owner || !guest.CoffeeDue || Chebyshev(guest.Tile, p.Tile) > rules.GuestRadius) continue;
            StopWalking(p);
            p.TrayCoffee--;
            Drink(guest, p);
            // En lagkamrat får gärna en kopp, men är ingen fiende som måste stå kvar och tacka.
            if (!AreEnemies(guest.Owner, p.Owner)) return true;
            if (guest.Group >= 0)
            {
                var g = _groups[guest.Group];
                g.StillUntil = IntMath.Max(g.StillUntil, BreakStarted(TickCount) + Data.Combat.BreakTicks + rules.GuestStillTicks);
            }
            Emit(new GameEvent(GameEventKind.GuestServed, p.Owner, p.Id, guest.Id, At: guest.Tile, Good: Data.GoodIndex("kaffe")));
            return true;
        }
        return false;
    }
}
