using System.Collections.Generic;
using Hallonkriget.Sim.Advice;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Campaign;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Ai;

/// <summary>
/// En låtsad nybörjare: gör det Sixten eller Major säger, när de säger det, och nästan inget annat. Den lyssnar på samma rådgivare
/// som spelaren ser i hörnet och svarar med vanliga kommandon, en sak åt gången med några sekunder emellan. Husen ställs där datorn
/// hade ställt dem, med en stig till stugan. Med den går det att mäta om den som följer råden kan vinna (sim.cli -- nyborjare).
///
/// Det den gör på egen hand är det ingen behöver få höra: beställer räfsor så länge det finns folk, bygger mer mat när bordet är tomt,
/// och går till snåret med alla när de är fler än de som står där.
/// </summary>
public sealed class AdvicePlayer
{
    /// <summary>Så ofta hinner nybörjaren göra en sak. Att titta, bestämma sig och klicka tar några sekunder.</summary>
    public const int HandTicks = 6 * GameState.TicksPerSecond;

    /// <summary>Så ofta ser hen till armén.</summary>
    private const int LookTicks = 15 * GameState.TicksPerSecond;

    /// <summary>Så många hus av samma slag bygger hen för att råden säger att det behövs ett till.</summary>
    private const int MostAlike = 4;

    private readonly Advisor _advisor;
    private readonly byte _player;
    private readonly GameData _data;
    private int _withoutPath = -1;
    private bool _toThicket, _armed;

    /// <summary>Tick mellan två saker. Den som aldrig har spelat förr, på en liten skärm, behöver längre tid än HandTicks.</summary>
    public int Hand { get; init; } = HandTicks;

    /// <summary>
    /// Så många tick ska det ha varit tyst innan nästa råd kommer, räknat från att bubblan gick undan. Telefonen väntar så
    /// (game/Ui/AdvisorCorner.cs), och då får också den som följer råden veta saker senare. Noll är datorn.
    /// </summary>
    public int Breath { get; init; }

    /// <summary>
    /// Så många rutor från stugan, åt grannens håll, ställs utkiken vid landsvägen när rådgivaren ber om en. Utan tal är det halvvägs, som
    /// han säger. Noll är ingen utkik.
    /// </summary>
    public int? LookoutTiles { get; init; }

    private int _quietUntil;

    public AdvicePlayer(GameData data, string advice, Faction faction, byte player, MatchStart start = MatchStart.Normal, bool thicket = true, SightRule sight = SightRule.All, PlaceRule places = PlaceRule.None, bool gang = false)
    {
        _data = data;
        _player = player;
        _advisor = new Advisor(AdvisorLines.Parse(advice, faction), player) { Lessons = Lesson.ParseMatch(advice, faction, data, start, thicket, sight, places, gang) };
    }

    /// <summary>Det rådgivaren har sagt, med ticket.</summary>
    public List<Remark> Heard { get; } = new();

    public List<Command> Next(GameState s)
    {
        var commands = new List<Command>();
        _advisor.HoldsBack = s.TickCount < _quietUntil;
        if (_advisor.Update(s) is { } remark)
        {
            Heard.Add(remark);
            if (Breath > 0) _quietUntil = s.TickCount + Advisor.ReadingTicks(remark.Text) + Breath;
        }
        if (_withoutPath >= 0 && _withoutPath < s.Buildings.Count)
        {
            foreach (var t in s.PathHome(s.Buildings[_withoutPath])) commands.Add(new Command(s.TickCount, _player, CommandType.PlanPath, t.X, t.Y));
            _withoutPath = -1;
            return commands;
        }
        if (s.Players[_player].Defeated) return commands;
        if (s.TickCount % LookTicks == 0) LeadArmy(s, commands);
        if (_storms && s.TickCount % LookTicks == 0) Storm(s, commands);
        if (s.TickCount % Hand != 0) return commands;
        if (_advisor.Current is { } lesson && Follow(s, lesson, commands)) return commands;
        foreach (var kind in _advisor.Active)
            if (Help(s, kind, commands)) return commands;
        if (_armed) KeepOrdering(s, commands);
        return commands;
    }

    /// <summary>Rådet och varningarna som gäller just nu, för den som undrar vad hen väntar på.</summary>
    public string Doing => $"Råd: {(_advisor.Current is { } l ? l.Text[..System.Math.Min(40, l.Text.Length)] : "inget")}. Varningar: {string.Join(", ", _advisor.Active)}";

    /// <summary>Har rådgivaren sagt att gänget får storma?</summary>
    private bool _storms;

    /// <summary>Gänget stormar när knappen går att trycka på.</summary>
    private void Storm(GameState s, List<Command> commands)
    {
        foreach (var g in s.Groups)
            if (g.Owner == _player && !g.IsEmpty && _data.Units[g.Unit].Gang && s.CanStorm(_player, g.Id)) Do(s, commands, CommandType.StormGroup, g.Id);
    }

    // ---- Råden ----

    /// <summary>Gör nästa sak som rådet ber om. Svarar nej när det bara är att vänta.</summary>
    private bool Follow(GameState s, Lesson lesson, List<Command> commands)
    {
        _storms |= lesson.NextPlace;
        if (lesson.PlaceOf(s, _player) is { } place && !lesson.IsFollowed(s, _player))
        {
            foreach (var g in s.Groups)
                if (g.Owner == _player && !g.IsEmpty && _data.Units[g.Unit].Gang) Do(s, commands, CommandType.MoveGroup, g.Id, place.Tile.X, place.Tile.Y + 1);
            return Do(s, commands, CommandType.MoveGroup, s.HeroOf(_player)!.Group, place.Tile.X, place.Tile.Y);
        }
        if (lesson.Choose >= 0 && Choose(s, lesson.Choose, commands)) return true;
        if (lesson.Turns >= 0)
            foreach (var b in s.Buildings)
                if (Mine(b) && b.Def.Index == lesson.Turns && b.SelectedRecipe >= 0) return Do(s, commands, CommandType.SelectRecipe, b.Id, -1);
        foreach (var c in lesson.Until)
        {
            if (c.Kind == ConditionKind.Thicket) _toThicket = true;
            if (s.Meets(_player, c)) continue;
            switch (c.Kind)
            {
                case ConditionKind.Placed when Place(s, _data.Buildings[c.Index], commands):
                case ConditionKind.Profession when Train(s, _data.Professions[c.Index], commands):
                    return true;
                case ConditionKind.Equipped:
                    _armed |= !_data.Units[c.Index].Server;
                    if (Order(s, _data.Units[c.Index], c.Count - s.Players[_player].Equipped[c.Index], commands)) return true;
                    break;
                // "Grusa den där det är som trängst."
                case ConditionKind.Gravel when s.Busiest(_player, 1) is { } tile && s.CanPlanGravel(_player, tile):
                    return Do(s, commands, CommandType.PlanGravel, tile.X, tile.Y);
            }
        }
        // "Räkna dem, utrusta fler än så och skicka samtliga på en gång."
        if (lesson.NeighbourInThicket == true && CountMen(s) is var (ours, foes) && ours < foes + MoreThanThem)
        {
            _armed = true;
            if (Recruits(s) + ours < foes + MoreThanThem && TrainRecruit(s, commands)) return true;
        }
        return lesson.Recruits > 0 && !lesson.IsFollowed(s, _player) && TrainRecruit(s, commands);
    }

    /// <summary>Det som varningen ber om, när den säger vad som hjälper.</summary>
    private bool Help(GameState s, WarningKind kind, List<Command> commands)
    {
        int subject = _advisor.SubjectOf(kind);
        switch (kind)
        {
            case WarningKind.NoTable: return Place(s, First(d => d.Table > 0), commands, 1);
            case WarningKind.EmptyTable:
            case WarningKind.Starving: return MoreFood(s, commands);
            case WarningKind.StorageFull:
            case WarningKind.NoBeds: return Place(s, First(d => d.IsStorage && d.Buildable), commands, MostAlike);
            case WarningKind.NoWorker: return subject >= 0 && Train(s, _data.Professions[_data.ProfessionIndex(s.Buildings[subject].Def.Worker!)], commands);
            case WarningKind.NoCarriers:
            case WarningKind.CarriersBusy: return Train(s, Carrier, commands);
            case WarningKind.NoTrader: return Train(s, _data.Professions[_data.ProfessionIndex(First(d => d.IsTrade)!.Worker!)], commands);
            case WarningKind.SchoolWaits: return subject >= 0 && Choose(s, Wanted(s.Buildings[subject]), commands);
            case WarningKind.LowCoffeeSaturday: return Choose(s, _data.GoodIndex("kaffe"), commands);
            case WarningKind.SiteWaits when _advisor.Shortage is { } shortage:
                return shortage.Kind == ShortageKind.NotFetched ? Train(s, Carrier, commands) : Place(s, (shortage.Source ?? shortage.House).Def, commands, MostAlike);
            case WarningKind.HouseWaits when _advisor.Standstill is { } why: return Unblock(s, why, commands);
            case WarningKind.GuardTired when _advisor.Guard is { } guard: return FeedGuard(s, guard, commands);
            case WarningKind.RecruitsReady:
            case WarningKind.RecruitsWithoutGear: return Order(s, Rakes, 5, commands);
            case WarningKind.GearWithoutRecruits: return TrainRecruit(s, commands);
            default: return false;
        }
    }

    /// <summary>Huset som står stilla: staplarna först, för det är ett klick, och sedan det som kostar något.</summary>
    private bool Unblock(GameState s, Standstill why, List<Command> commands)
    {
        if (why.HelpsToPrioritize) return Do(s, commands, CommandType.SetPriority, why.Stops.Id, (int)Priority.High);
        switch (why.Kind)
        {
            case StandstillKind.NotFetched: return Train(s, Carrier, commands);
            case StandstillKind.Unstaffed: return Train(s, _data.Professions[_data.ProfessionIndex(why.Source!.Worker!)], commands);
            case StandstillKind.NotChosen when why.IsItsOwn: return Do(s, commands, CommandType.SelectRecipe, why.At!.Id, -1);
            case StandstillKind.NotChosen:
                for (int r = 0; r < why.Source!.Recipes.Length; r++)
                    if (why.Source.Recipes[r].Out[0].Good == why.Lacks) return Do(s, commands, CommandType.SelectRecipe, why.At!.Id, r);
                return false;
            // "När brädorna räcker": inte medan något annat byggs, och inte för de sista. "När det är lugnt" blir det aldrig i en match.
            case StandstillKind.TooSlow:
            case StandstillKind.Shared: return why.IsWorthBuildingFor && Affords(s, why.Source!) && Place(s, why.Source, commands, MostAlike);
            default: return why.WantsHouse && Place(s, why.Source, commands, MostAlike);
        }
    }

    /// <summary>Finns det till huset i förråden, utan att något annat bygge väntar på det?</summary>
    private bool Affords(GameState s, BuildingDef def)
    {
        foreach (var b in s.Buildings) if (Mine(b) && b.Stage == BuildingStage.Construction) return false;
        foreach (var c in def.Cost) if (s.OnHand(_player, c.Good) < c.Count) return false;
        return true;
    }

    /// <summary>"En åker till, eller en fiskebod": fiskeboden först, sedan det som ger bröd.</summary>
    private bool MoreFood(GameState s, List<Command> commands)
    {
        foreach (var b in s.Buildings) if (Mine(b) && b.Stage == BuildingStage.Construction && (b.Def.Id is "fiskeboden" or "akern" or "bagarstugan")) return false;
        return Place(s, _data.Building("fiskeboden"), commands, 2) || Place(s, _data.Building("akern"), commands, 3) || Place(s, _data.Building("bagarstugan"), commands, 2);
    }

    /// <summary>Det första i kön saknar ett verktyg eller en kopp kaffe.</summary>
    private int Wanted(Building school)
    {
        foreach (var q in school.TrainingQueue) if (q.Tool is >= 0 and var tool && school.InputCount(tool) == 0) return tool;
        return _data.GoodIndex("kaffe");
    }

    // ---- Klicken ----

    private bool Mine(Building b) => b.Owner == _player && !b.IsTaken && b.Stage != BuildingStage.Ruined;

    private BuildingDef? First(System.Func<BuildingDef, bool> wanted)
    {
        foreach (var d in _data.Buildings) if (d.Buildable && wanted(d)) return d;
        return null;
    }

    private ProfessionDef Carrier => OfRole(PersonRole.Carrier);
    private ProfessionDef Recruit => OfRole(PersonRole.Recruit);

    private ProfessionDef OfRole(PersonRole role)
    {
        foreach (var p in _data.Professions) if (p.Role == role) return p;
        throw new System.InvalidOperationException($"Inget yrke för {role}");
    }

    private UnitDef Rakes => _data.Unit("rafsbrigaden");

    private bool Do(GameState s, List<Command> commands, CommandType type, int a, int b = 0, int c = 0)
    {
        commands.Add(new Command(s.TickCount, _player, type, a, b, c));
        return true;
    }

    private bool Place(GameState s, BuildingDef? def, List<Command> commands, int most = int.MaxValue)
    {
        if (def is null || !def.AllowedFor(s.Players[_player].Faction)) return false;
        int n = 0;
        foreach (var b in s.Buildings)
        {
            if (!Mine(b) || b.Def != def) continue;
            n++;
            // Ett till, sade råden. Det som redan är på väg räknas.
            if (most != int.MaxValue && b.Stage == BuildingStage.Construction) return false;
        }
        if (s.IsLookout(def)) return n == 0 && LookoutTiles != 0 && LookoutSpot(s, def) is { } post && Do(s, commands, CommandType.PlaceBuilding, def.Index, post.X, post.Y);
        if (n >= most || s.FindSpot(_player, def, AtThicket(def)) is not { } spot || !s.CanPlace(_player, def, spot)) return false;
        _withoutPath = s.Buildings.Count;
        return Do(s, commands, CommandType.PlaceBuilding, def.Index, spot.X, spot.Y);
    }

    /// <summary>
    /// "Bygg en vedtrave vid vägen, halvvägs till grannen": platsen som är närmast vägen, så långt hemifrån mot närmaste granne. Går det inte
    /// att bygga där blir det lite närmare. Ingen stig behövs, för vägen går dit.
    /// </summary>
    private TilePoint? LookoutSpot(GameState s, BuildingDef def)
    {
        if (s.HomeOf(_player) is not { } home) return null;
        Building? theirs = null;
        foreach (var p in s.Players)
            if (s.AreEnemies(_player, p.Id) && !p.Defeated && s.HomeOf(p.Id) is { } farm && (theirs is null || Away(farm.Entrance, home.Entrance) < Away(theirs.Entrance, home.Entrance))) theirs = farm;
        if (theirs is null) return null;
        int far = IntMath.Max(IntMath.Abs(theirs.Entrance.X - home.Entrance.X), IntMath.Abs(theirs.Entrance.Y - home.Entrance.Y));
        TilePoint? best = null;
        for (int tiles = LookoutTiles ?? far / 2; tiles > 0 && best is null; tiles -= 5)
        {
            var post = OnTheRoad(s, home.Entrance, theirs.Entrance, tiles);
            for (int y = 0; y < s.Map.Height; y++)
            for (int x = 0; x < s.Map.Width; x++)
                if (new TilePoint(x, y) is var t && Away(t, post) <= 64 && (best is not { } b || Away(t, post) < Away(b, post)) && s.CanPlace(_player, def, t)) best = t;
        }
        return best;
    }

    /// <summary>Rutan på landsvägen som är närmast en punkt så många rutor från den ena dörren mot den andra. På en karta utan väg är det själva punkten.</summary>
    private static TilePoint OnTheRoad(GameState s, TilePoint from, TilePoint to, int tiles)
    {
        int far = IntMath.Max(1, IntMath.Max(IntMath.Abs(to.X - from.X), IntMath.Abs(to.Y - from.Y)));
        var there = new TilePoint(from.X + (to.X - from.X) * tiles / far, from.Y + (to.Y - from.Y) * tiles / far);
        var post = there;
        int best = int.MaxValue;
        for (int y = 0; y < s.Map.Height; y++)
        for (int x = 0; x < s.Map.Width; x++)
            if (s.Map.TerrainAt(new TilePoint(x, y)) == Terrain.Road && Away(new TilePoint(x, y), there) is var d && d < best) (best, post) = (d, new TilePoint(x, y));
        return post;
    }

    /// <summary>Avståndet i kvadrat.</summary>
    private static int Away(TilePoint a, TilePoint b) => (a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y);

    /// <summary>Receptet som plockar i hallonsnåret, eller -1. Rådet säger "vid snåret", och utan det hamnade stugan vid mossen där karten växer.</summary>
    private static int AtThicket(BuildingDef def)
    {
        for (int r = 0; r < def.Recipes.Length; r++) if (def.Recipes[r].Gather?.Terrain == Terrain.RaspberryThicket) return r;
        return -1;
    }

    private Building? School(GameState s)
    {
        foreach (var b in s.Buildings) if (Mine(b) && b.Def.School is not null && b.Stage == BuildingStage.Done) return b;
        return null;
    }

    private bool Train(GameState s, ProfessionDef profession, List<Command> commands)
    {
        if (School(s) is not { } school || s.Population(_player) >= s.Beds(_player)) return false;
        // En av slaget i kön räcker: nästa kommer när rådet säger det igen.
        int waiting = 0;
        foreach (var q in school.TrainingQueue) if (q == profession) waiting++;
        if (waiting >= (profession.Role == PersonRole.Worker ? 1 : 3) || school.TrainingQueue.Count >= 6) return false;
        return Do(s, commands, CommandType.Train, school.Id, profession.Index);
    }

    private bool TrainRecruit(GameState s, List<Command> commands) => Train(s, Recruit, commands);

    /// <summary>Ställer huset som gör varan på den.</summary>
    private bool Choose(GameState s, int good, List<Command> commands)
    {
        foreach (var b in s.Buildings)
        {
            if (!Mine(b) || b.Stage != BuildingStage.Done) continue;
            for (int r = 0; r < b.Def.Recipes.Length; r++)
            {
                if (b.Def.Recipes[r].Out[0].Good != good || b.Def.Recipes.Length == 1) continue;
                // Lanthandeln köper allt för ved: det är det råden säger.
                if (b.Def.IsTrade && b.Def.Recipes[r].In[0].Good != _data.GoodIndex("ved")) continue;
                if (b.SelectedRecipe == r) return false;
                return Do(s, commands, CommandType.SelectRecipe, b.Id, r);
            }
        }
        return false;
    }

    private Building? Barn(GameState s)
    {
        foreach (var b in s.Buildings) if (Mine(b) && b.Def.Barracks && b.Stage == BuildingStage.Done) return b;
        return null;
    }

    private bool Order(GameState s, UnitDef unit, int count, List<Command> commands)
    {
        if (Barn(s) is not { } barn) return false;
        foreach (var o in barn.Orders) if (o.Unit == unit.Index) count -= o.Count;
        return count > 0 && Do(s, commands, CommandType.OrderUnits, barn.Id, unit.Index, count);
    }

    /// <summary>När de första är beställda fortsätter hen, så att det alltid står några i kön.</summary>
    private void KeepOrdering(GameState s, List<Command> commands)
    {
        if (Barn(s) is not { } barn || barn.Orders.Count > 0) return;
        Order(s, Rakes, 5, commands);
    }

    // ---- Armén ----

    /// <summary>Så många fler än de som står i snåret ska hen vara innan hen går dit.</summary>
    private const int MoreThanThem = 2;

    /// <summary>De egna som slåss, och hur många av grannens som står i snåret.</summary>
    private (int Ours, int Foes) CountMen(GameState s)
    {
        int foes = 0, ours = 0;
        foreach (var p in s.People)
        {
            if (p.Role != PersonRole.Soldier || p.Unit < 0 || _data.Units[p.Unit] is { Household: true } or { Server: true }) continue;
            if (p.Owner == _player) ours++;
            else if (s.IsAtThicket(p.Tile) && s.AreEnemies(p.Owner, _player)) foes++;
        }
        return (ours, foes);
    }

    /// <summary>
    /// "Skicka dit de utvilade och mata de andra": de som är hemma går dit av LeadArmy, så det som är kvar är att välja en trött grupp
    /// och klicka på skålen. En i taget, och aldrig fler än hälften på en gång, så att någon står kvar.
    /// </summary>
    private bool FeedGuard(GameState s, TiredGuard guard, List<Command> commands)
    {
        int men = 0, away = 0;
        foreach (var p in s.People)
        {
            if (p.Owner != _player || p.Role != PersonRole.Soldier || p.Group < 0 || _data.Units[p.Unit] is { Household: true } or { Server: true }) continue;
            var g = s.Groups[p.Group];
            if (g.Order != GroupOrder.Idle || !s.IsAtThicket(g.Anchor)) continue;
            men++;
            if (p.MealDue || p.Job is PersonJob.ToEat or PersonJob.Eating) away++;
        }
        foreach (int id in guard.Tired)
            if ((away + s.Groups[id].Members.Count) * 2 <= men && s.CanFeed(_player, id)) return Do(s, commands, CommandType.FeedGroup, id);
        return false;
    }

    private int Recruits(GameState s)
    {
        int n = 0;
        foreach (var p in s.People) if (p.Owner == _player && p.Role == PersonRole.Recruit) n++;
        return n;
    }

    /// <summary>
    /// "Välj dem, högerklicka mitt i ringen." Står grannens folk där räknar hen dem först och går inte förrän de egna är fler.
    /// </summary>
    private void LeadArmy(GameState s, List<Command> commands)
    {
        if (!_toThicket || s.Thicket is not { } place) return;
        var middle = new TilePoint((place.X0 + place.X1) / 2, (place.Y0 + place.Y1) / 2);
        var (ours, foes) = CountMen(s);
        if (foes > 0 ? ours < foes + MoreThanThem : ours < 4) return;
        var going = new List<Group>();
        foreach (var g in s.Groups)
        {
            if (g.Owner != _player || g.IsEmpty || g.Order is GroupOrder.AttackGroup or GroupOrder.AttackBuilding || _data.Units[g.Unit].Household) continue;
            if (g.Order == GroupOrder.Move && s.IsAtThicket(g.Anchor)) continue;
            if (g.Order == GroupOrder.Idle && s.IsNearThicket(g.Anchor)) continue;
            going.Add(g);
        }
        var rows = new List<(int Width, int Depth, bool Back)>();
        foreach (var g in going)
        {
            int wide = IntMath.Min(g.Columns, g.Members.Count);
            rows.Add((wide, (g.Members.Count + wide - 1) / wide, _data.Units[g.Unit] is { IsRanged: true } or { Server: true }));
        }
        var spots = Lineup.Arrange(rows);
        for (int i = 0; i < going.Count; i++)
        {
            var to = new TilePoint(middle.X + spots[i].Along, middle.Y + spots[i].Behind);
            if (!s.IsAtThicket(to) || !s.Map.IsWalkable(to, MoveClass.Foot)) to = middle;
            Do(s, commands, CommandType.MoveGroup, going[i].Id, to.X, to.Y);
        }
    }
}
