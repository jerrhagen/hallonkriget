using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Stability;

/// <summary>
/// Bokför alla varor i världen, tick för tick. Allt som finns räknas: i husens inlager och utlager, i händerna på folk, i
/// munnen på katten, på marken, på kaffedrängens bricka och på stigrutor som väntar på grus. Mellan två tick ska
/// skillnaden vara precis det som har tillverkats minus det som har gått åt:
///
///     in     det husen har gjort (Player.Produced: recept, arbete ute och för hand)
///     ut     det som har ätits och druckits (Player.Eaten), det som gick in i ett recept som började, material som kom
///            fram till ett bygge, utrustningen till en enhet i logen, och sten som blev grus
///
/// Det som blir över ska vara noll. En förlust godtas bara när något som får kosta varor hände i samma tick: ett hus togs
/// eller revs, Lillstugan tog betalt, någon gav upp med händerna fulla, suggan åt, en grusbeställning togs tillbaka.
/// Ammunition, bensin och hundmat går åt i sim/Military utan att räknas någonstans, så för dem kontrolleras bara att
/// inget kommer till. En vara som kommer ur intet godtas aldrig.
/// </summary>
public sealed class GoodsLedger
{
    private readonly GameState _s;
    private readonly int _goods;
    private readonly bool[] _spentInTheField;
    private Snapshot _before;

    /// <summary>Det som hittats, en rad per tick och vara.</summary>
    public List<string> Found { get; } = new();

    /// <summary>Förluster som reglerna tillåter, per orsak: hur många varor. För rapporten.</summary>
    public Dictionary<string, int> Allowed { get; } = new();

    public GoodsLedger(GameState state)
    {
        _s = state;
        _goods = state.Data.Goods.Count;
        _spentInTheField = new bool[_goods];
        foreach (var u in state.Data.Units)
        {
            if (u.Ammo is { } ammo) _spentInTheField[ammo.Good] = true;
            if (u.Fuel is { } fuel) _spentInTheField[fuel.Good] = true;
            if (u.Fixed is not null && u.Eats >= 0) _spentInTheField[u.Eats] = true;
        }
        _before = Take();
    }

    private sealed class House
    {
        public int Recipe, Training;
        public byte TakenBy;
        public bool Demolished;
        public BuildingStage Stage;
        public int[] Holds = Array.Empty<int>();
        public int[] Delivered = Array.Empty<int>();
    }

    private sealed class Snapshot
    {
        public int[] World = Array.Empty<int>(), Produced = Array.Empty<int>(), Eaten = Array.Empty<int>();
        public int[][] Equipped = Array.Empty<int[]>();
        public List<House> Houses = new();
        public Dictionary<TilePoint, int> Gravel = new();
        public Dictionary<int, (int Good, int Count, PersonJob Job)> Hands = new();
        public Dictionary<int, (int Good, int Count)[]> Trays = new();
        public List<Parcel> Parcels = new();
    }

    /// <summary>Följer utrustningen med den som ger upp hem? Inte i uppdragen, och inte på slagfälten.</summary>
    private bool Keeps(int unit) => unit >= 0 && _s.Data.Units[unit].KeepsGear && _s.Mission is null && !_s.IsBattlefield;

    private Snapshot Take()
    {
        var s = _s;
        var snap = new Snapshot { World = new int[_goods], Produced = new int[_goods], Eaten = new int[_goods], Equipped = s.Players.Select(p => (int[])p.Equipped.Clone()).ToArray() };
        foreach (var p in s.Players)
            for (int g = 0; g < _goods; g++)
            {
                snap.Produced[g] += p.Produced[g];
                snap.Eaten[g] += p.Eaten[g];
            }
        foreach (var b in s.Buildings)
        {
            var house = new House { Recipe = b.CurrentRecipe, Training = b.Training, TakenBy = b.TakenBy, Demolished = b.Demolished, Stage = b.Stage, Holds = new int[_goods], Delivered = new int[_goods] };
            for (int g = 0; g < _goods; g++)
            {
                house.Holds[g] = b.InputCount(g) + b.OutputCount(g);
                snap.World[g] += house.Holds[g];
            }
            // Materialet som har kommit fram. Ett färdigt hus har fått allt, och ett rivet bygge behåller det som stod sist.
            var was = b.Id < _before?.Houses.Count ? _before.Houses[b.Id] : null;
            foreach (var c in b.Def.Cost)
                house.Delivered[c.Good] = b.Stage switch
                {
                    BuildingStage.Construction => c.Count - b.MaterialNeeded(c.Good),
                    BuildingStage.Ruined when was is { Stage: BuildingStage.Construction or BuildingStage.Ruined } => was.Delivered[c.Good],
                    _ => c.Count,
                };
            snap.Houses.Add(house);
        }
        foreach (var p in s.People)
        {
            // Den som får behålla räfsan har den i handen också när han är soldat: den kommer hem igen när han ger upp.
            if (Keeps(p.Unit)) foreach (var a in s.Data.Units[p.Unit].Gear) snap.World[a.Good] += a.Count;
            if (p.Carrying >= 0 && p.CarryingCount > 0) snap.World[p.Carrying] += p.CarryingCount;
            snap.Hands[p.Id] = (p.Carrying, p.CarryingCount, p.Job);
            // Brickan följer med den som bär den, också när han har gett upp och är rekryt igen: då blir den stående tills han rustas om.
            if (p.TrayCups == 0 && p.TrayFood == 0) continue;
            var tray = new[] { (s.Data.GoodIndex("kaffe"), p.TrayCoffee), (s.Data.GoodIndex("surrogatkaffe"), p.TraySurrogate), (p.TrayFoodGood, p.TrayFood) };
            foreach (var (good, count) in tray)
                if (count > 0) snap.World[good] += count;
            snap.Trays[p.Id] = tray;
        }
        for (int i = 0; i < s.Players.Count; i++)
            if (s.ScoutOf(i) is { Carrying: >= 0 } scout) snap.World[scout.Carrying]++;
        foreach (var d in s.Dropped) snap.World[d.Good] += d.Count;
        // Lassen som är på väg mellan lagkamrater: borta ur förrådet på en gång, framme efter en halv minut.
        foreach (var parcel in s.Parcels)
        {
            snap.World[parcel.Good] += parcel.Count;
            snap.Parcels.Add(parcel);
        }
        foreach (var site in s.GravelSites)
        {
            snap.Gravel[site.Tile] = site.Stone;
            snap.World[s.Data.Gravel!.Stone.Good] += site.Stone;
        }
        return snap;
    }

    /// <summary>Efter varje tick: stämmer böckerna med förra ticket?</summary>
    public void AfterTick()
    {
        var s = _s;
        var was = _before;
        var now = Take();
        _before = now;

        // Det som får kosta: per vara hur många som högst får saknas i det här ticket, och varför.
        var excuse = new int[_goods];
        var why = new string?[_goods];
        void Allow(int good, int count, string reason)
        {
            if (good < 0 || count <= 0) return;
            excuse[good] += count;
            why[good] = why[good] is null ? reason : why[good] + ", " + reason;
        }

        var spent = new int[_goods];
        for (int id = 0; id < now.Houses.Count; id++)
        {
            var b = s.Buildings[id];
            var h = now.Houses[id];
            var old = id < was.Houses.Count ? was.Houses[id] : null;
            foreach (var c in b.Def.Cost) spent[c.Good] += h.Delivered[c.Good] - (old?.Delivered[c.Good] ?? 0);
            if (old is null) continue;
            if (old.Recipe < 0 && h.Recipe >= 0 && !b.Def.WorksOutside)
                foreach (var a in b.Def.Recipes[h.Recipe].In) spent[a.Good] += a.Count * b.Times;
            if (old.Training < 0 && h.Training >= 0 && b.Def.School is { } school)
            {
                Allow(s.Data.Professions[h.Training].Tool, 1, "Lillstugan tog verktyget");
                foreach (var pay in school.Pay)
                foreach (var a in pay) Allow(a.Good, a.Count, "Lillstugan tog betalt");
            }
            bool taken = old.TakenBy == GameMap.NoOwner && h.TakenBy != GameMap.NoOwner;
            if (taken || (!old.Demolished && h.Demolished))
                for (int g = 0; g < _goods; g++) Allow(g, old.Holds[g], taken ? "ett hus togs" : "ett hus revs");
            // Bäraren kommer fram före striden i samma tick: det hen ställde in i huset togs med resten.
            if (taken)
                foreach (var (carrier, held) in was.Hands)
                    if (held.Count > 0 && held.Job == PersonJob.ToDropoff && s.People.FirstOrDefault(p => p.Id == carrier) is { CarryingCount: 0 } p && p.Tile == b.Entrance)
                        Allow(held.Good, held.Count, "ett hus togs i samma tick som varan bars in");
            // Produktionen går också före striden: det som blev klart i samma tick hann ställas in och togs med resten. Husets egen
            // klocka visar om det blev det: den är nere på noll, och plundringen rör den inte.
            if (taken && old.Recipe >= 0 && !b.Def.WorksOutside && b.CycleTicksLeft <= 0)
                foreach (var a in b.Def.Recipes[old.Recipe].Out) Allow(a.Good, a.Count * b.Times, "ett hus togs i samma tick som varan blev klar");
        }
        for (int p = 0; p < s.Players.Count; p++)
        for (int u = 0; u < s.Data.Units.Count; u++)
            if (!Keeps(u)) foreach (var a in s.Data.Units[u].Gear) spent[a.Good] += (now.Equipped[p][u] - was.Equipped[p][u]) * a.Count;
        if (s.Data.Gravel is { } gravel)
            foreach (var (tile, stone) in was.Gravel)
            {
                if (now.Gravel.ContainsKey(tile)) continue;
                if (s.Map.PathAt(tile) == PathState.Gravel) spent[gravel.Stone.Good] += stone;
                else Allow(gravel.Stone.Good, stone, "en grusbeställning togs tillbaka");
            }
        foreach (var p in s.People)
            if (p.Job == PersonJob.Resting && was.Hands.TryGetValue(p.Id, out var held) && held.Job != PersonJob.Resting) Allow(held.Good, held.Count, "någon gav upp och stugan var full eller tagen");
        bool WasTaken(int id) => id < was.Houses.Count && was.Houses[id].TakenBy == GameMap.NoOwner && now.Houses[id].TakenBy != GameMap.NoOwner;
        foreach (var e in s.Events)
        {
            if (e.Kind == GameEventKind.AteTreat) Allow(e.Good, 1, "suggan eller Rosa åt");
            // Lasset från en lagkamrat ställs in före striden: togs just det huset i samma tick gick lasset med.
            if (e.Kind == GameEventKind.ParcelArrived && WasTaken(e.Building)) Allow(e.Good, e.Count, "ett hus togs i samma tick som lasset kom fram");
            // Platserna betalar med varor som inte fanns, och gubbarnas egenskaper kostar.
            if (e.Kind == GameEventKind.PlacePaid && e.Good >= 0) spent[e.Good] -= e.Count;
            bool paid = e.Kind == GameEventKind.AbilityFilled || (e.Kind == GameEventKind.AbilityUsed && !s.Data.Heroes.Abilities[e.Trick].FillAtHome);
            if (paid) foreach (var c in s.Data.Heroes.Abilities[e.Trick].Cost) spent[c.Good] += c.Count;
        }
        foreach (var (id, tray) in was.Trays)
            if (!now.Hands.ContainsKey(id))
                foreach (var (good, count) in tray) Allow(good, count, "en rekryt med en gammal bricka gick upp i en katapult");
        // Ett lass som är framme när varken mottagaren eller avsändaren har ett förråd kvar har ingenstans att ta vägen.
        foreach (var parcel in was.Parcels)
            if (!now.Parcels.Contains(parcel) && !HasStore(parcel.To) && !HasStore(parcel.From)) Allow(parcel.Good, parcel.Count, "ett lass kom fram när ingen av de två hade ett förråd kvar");
        // Den som bär något till ett hus som är rivet, eller ett grus som är avbeställt, och inte har något förråd kvar att gå till.
        foreach (var (id, held) in was.Hands)
            if (held.Count > 0 && held.Job == PersonJob.ToDropoff && s.People.FirstOrDefault(p => p.Id == id) is { CarryingCount: 0 } p && !HasStore(p.Owner))
                Allow(held.Good, held.Count, "alla förråd var tagna");

        for (int g = 0; g < _goods; g++)
        {
            int left = now.World[g] - was.World[g] - (now.Produced[g] - was.Produced[g]) + (now.Eaten[g] - was.Eaten[g]) + spent[g];
            if (left == 0) continue;
            string good = s.Data.Goods[g].Id;
            if (left > 0)
            {
                Found.Add($"tick {s.TickCount}: {left} {good} ur intet");
                continue;
            }
            if (_spentInTheField[g])
            {
                Note("ammunition, bensin och hundmat", -left);
                continue;
            }
            if (-left <= excuse[g]) Note(why[g]!, -left);
            else Found.Add($"tick {s.TickCount}: {-left} {good} försvann" + (why[g] is null ? "" : $" (högst {excuse[g]} av dem: {why[g]})"));
        }
    }

    private bool HasStore(byte owner) => _s.Buildings.Any(b => b.Owner == owner && b.Def.IsStorage && b.Stage == BuildingStage.Done && !b.IsTaken);

    private void Note(string reason, int count) => Allowed[reason] = Allowed.GetValueOrDefault(reason) + count;
}
