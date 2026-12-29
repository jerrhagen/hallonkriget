using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Economy;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Stability;

/// <summary>
/// Håller ögonen på en match. CheckBooks är sådant som aldrig får vara fel: lager under noll, reservationer som inte
/// stämmer med leveranserna, folk utanför kartan. Look anropas en gång i sekunden och letar efter sådant som har fastnat:
/// folk, varor, hus och grupper som inte kommer vidare fast de borde.
/// </summary>
public sealed class Watchdog
{
    private const int Second = GameState.TicksPerSecond, Minute = 60 * Second;

    /// <summary>Så länge får någon stå på samma ruta med samma jobb.</summary>
    private const int StillFor = 5 * Minute;

    /// <summary>
    /// Den som står vid en fiendes dörr väntar på klockan där, och varje ny försvarare låter den börja om. Går den, eller har den
    /// gått de senaste två minuterna, får gruppen stå så här länge. I 300 matcher höll den längsta belägringen på i knappt 16 minuter.
    /// </summary>
    private const int BesiegeFor = 20 * Minute, ClockFor = 2 * Minute;

    /// <summary>Så länge får ett hus vänta på en vara som finns medan en bärare är ledig.</summary>
    private const int WaitFor = 90 * Second;

    /// <summary>Så länge får en gård stå utan att göra en enda vara.</summary>
    private const int QuietFor = 10 * Minute;

    private readonly GameState _state;
    private readonly Pathfinder _paths;
    private readonly List<TilePoint> _way = new();
    private readonly Dictionary<int, (TilePoint Tile, PersonJob Job, int Target, int Since)> _still = new();
    private readonly Dictionary<(int Building, int Good), int> _waiting = new();
    private readonly Dictionary<int, (TilePoint At, GroupOrder Order, int Since)> _groups = new();
    private readonly Dictionary<int, int> _clocks = new();
    private readonly Dictionary<int, (int To, int Turns, int Since)> _deliveries = new();
    private readonly Dictionary<int, (int Work, int Since)> _sites = new();
    private readonly (int Made, int Since)[] _farms;
    private readonly HashSet<string> _said = new();

    /// <summary>Det som hittats, ett av varje slag och sak.</summary>
    public List<string> Found { get; } = new();

    public Watchdog(GameState state)
    {
        _state = state;
        _paths = new Pathfinder(state.Map);
        _farms = new (int, int)[state.Players.Count];
    }

    /// <summary>Ledig fast det finns något att göra räknas först när det har varit så i tio sekunder.</summary>
    private void SayIfItLasts(string what, string key)
    {
        int since = _idle.TryGetValue(key, out var was) && _state.TickCount - was.Last <= Second ? was.Since : _state.TickCount;
        _idle[key] = (since, _state.TickCount);
        if (_state.TickCount - since > 10 * Second) Say("ledig", what, key);
    }

    private readonly Dictionary<string, (int Since, int Last)> _idle = new();

    private void Say(string kind, string what, string key)
    {
        if (_said.Add(kind + key)) Found.Add($"[{kind}] {_state.TickCount / Minute}:{_state.TickCount / Second % 60:00} {what}");
    }

    private string Name(Building b) => $"{b.Def.Id} {b.Id} ({b.Entrance.X},{b.Entrance.Y}) hos {b.Owner}";
    private string Name(Person p) => $"{(p.Unit >= 0 ? _state.Data.Units[p.Unit].Id : p.Profession.Length > 0 ? p.Profession : p.Role)} {p.Id} hos {p.Owner} vid ({p.Tile.X},{p.Tile.Y})";

    private bool Reaches(TilePoint from, TilePoint to, MoveClass move = MoveClass.Foot) => from == to || _paths.FindPath(from, to, move, _way);

    // ---- Det som aldrig får vara fel ----

    public void CheckBooks()
    {
        var s = _state;
        int goods = s.Data.Goods.Count;
        var coming = new int[s.Buildings.Count, goods];
        var leaving = new int[s.Buildings.Count, goods];
        var carriers = new HashSet<int>();
        var people = s.People.ToDictionary(p => p.Id);
        foreach (var d in s.Deliveries)
        {
            // Sten till en grusväg ska till en stigruta och inte till ett hus.
            if (d.Tile is null) coming[d.To, d.Good] += d.Count;
            else if (d.To != -1 || d.Good != s.Data.Gravel!.Stone.Good) Say("bok", $"leverans {d.Id} till {d.Tile} har också huset {d.To}", $"väg{d.Id}");
            if (!d.PickedUp) leaving[d.From, d.Good] += d.Count;
            if (d.Count <= 0) Say("bok", $"leverans {d.Id} av {d.Count} {s.Data.Goods[d.Good].Id}", $"d{d.Id}");
            if (!carriers.Add(d.Carrier)) Say("bok", $"bäraren {d.Carrier} har två leveranser", $"två{d.Carrier}");
            if (!people.TryGetValue(d.Carrier, out var c)) Say("bok", $"leverans {d.Id} utan bärare", $"utan{d.Id}");
            else if (c.Job is not (PersonJob.ToPickup or PersonJob.ToDropoff) || c.Target != d.Id) Say("bok", $"{Name(c)} har en leverans men gör {c.Job}", $"fel{d.Id}");
        }
        foreach (var b in s.Buildings)
        for (int g = 0; g < goods; g++)
        {
            string what = $"{s.Data.Goods[g].Id} i {Name(b)}", key = $"{b.Id}/{g}";
            if (b.InputCount(g) < 0 || b.OutputCount(g) < 0) Say("bok", $"minus {what}: in {b.InputCount(g)}, ut {b.OutputCount(g)}", "minus" + key);
            if (b.Incoming[g] != coming[b.Id, g]) Say("bok", $"på väg {b.Incoming[g]}, leveranser {coming[b.Id, g]}: {what}", "in" + key);
            if (b.Outgoing[g] != leaving[b.Id, g]) Say("bok", $"hämtas {b.Outgoing[g]}, leveranser {leaving[b.Id, g]}: {what}", "ut" + key);
        }
        var on = new int[s.Map.TileCount];
        foreach (var p in s.People)
        {
            if (!s.Map.Inside(p.Tile) || !s.Map.Inside(p.From))
            {
                Say("bok", $"{Name(p)} är utanför kartan", $"ute{p.Id}");
                continue;
            }
            if (!p.Inside) on[s.Map.Index(p.Tile)]++;
            if (p.Mood < 0 || p.Mood > s.MaxMood(p)) Say("bok", $"{Name(p)} har humör {p.Mood}", $"humör{p.Id}");
            if (p.Shots < 0 || p.Fuel < 0 || p.TrayCoffee < 0 || p.TrayFood < 0 || p.TraySurrogate < 0) Say("bok", $"{Name(p)} har minus skott, bensin eller bricka", $"skott{p.Id}");
            if (p.Carrying < 0 && p.CarryingCount > 0) Say("bok", $"{Name(p)} bär {p.CarryingCount} av ingenting", $"bär{p.Id}");
            if (p.Job == PersonJob.AtWork && (s.Buildings[p.Target].WorkerId != p.Id || !p.Inside)) Say("bok", $"{Name(p)} arbetar i {Name(s.Buildings[p.Target])}, som har {s.Buildings[p.Target].WorkerId}", $"arb{p.Id}");
            if (p.Group >= 0 && !s.Groups[p.Group].Members.Contains(p.Id)) Say("bok", $"{Name(p)} är inte med i sin grupp", $"grupp{p.Id}");
            if (p.Role == PersonRole.Soldier && p.Job == PersonJob.Soldiering && p.Group < 0) Say("bok", $"{Name(p)} har ingen grupp", $"utangrupp{p.Id}");
        }
        for (int i = 0; i < on.Length; i++)
            if (on[i] != s.PeopleOnTile[i]) Say("bok", $"{on[i]} står på {s.Map.PointOf(i)}, räknat till {s.PeopleOnTile[i]}", $"ruta{i}");
        foreach (var b in s.Buildings)
            if (b.WorkerId >= 0 && (!people.TryGetValue(b.WorkerId, out var w) || w.Owner != b.Owner || w.Profession != b.Def.Worker)) Say("bok", $"{Name(b)} har fel arbetare {b.WorkerId}", $"arbetare{b.Id}");
        foreach (var g in s.Groups)
        foreach (int m in g.Members)
            if (!people.TryGetValue(m, out var p) || p.Group != g.Id || p.Unit != g.Unit) Say("bok", $"grupp {g.Id} har {m} som inte är med", $"med{g.Id}/{m}");
    }

    // ---- Det som har fastnat ----

    public void Look()
    {
        LookAtPeople();
        LookAtDeliveries();
        LookAtHouses();
        LookAtRoads();
        LookAtGroups();
        LookAtFarms();
    }

    private void LookAtPeople()
    {
        var s = _state;
        foreach (var p in s.People)
        {
            if (!_still.TryGetValue(p.Id, out var was) || was.Tile != p.Tile || was.Job != p.Job || was.Target != p.Target || p.Inside)
            {
                _still[p.Id] = (p.Tile, p.Job, p.Target, s.TickCount);
                continue;
            }
            if (s.TickCount - was.Since < StillFor || s.Players[p.Owner].Defeated) continue;
            string key = $"{p.Id}/{p.Job}";
            switch (p.Job)
            {
                case PersonJob.Idle when p.Role == PersonRole.Worker:
                    if (s.Buildings.FirstOrDefault(b => b.Owner == p.Owner && b.Stage == BuildingStage.Done && !b.IsTaken && b.Def.Worker == p.Profession
                            && (b.WorkerId < 0 || b.WorkerId == p.Id) && Reaches(p.Tile, b.Entrance)) is { } job) SayIfItLasts($"{Name(p)} är ledig fast {Name(job)} saknar arbetare", key);
                    break;
                case PersonJob.Idle when p.Role == PersonRole.Recruit:
                    if (s.Buildings.Any(b => b.Owner == p.Owner && b.Def.Barracks && b.Stage == BuildingStage.Done && !b.IsTaken && Reaches(p.Tile, b.Entrance))) SayIfItLasts($"{Name(p)} går inte till logen", key);
                    break;
                case PersonJob.Idle when p.Role == PersonRole.Laborer:
                    if (s.Buildings.FirstOrDefault(b => b.Owner == p.Owner && b.Stage == BuildingStage.Construction && b.WorkDone < b.WorkAllowed && Reaches(p.Tile, b.Entrance)
                            && s.People.Count(q => q.Job is PersonJob.ToSite or PersonJob.Building && q.Target == b.Id) < GameState.LaborersPerSite) is { } site) SayIfItLasts($"{Name(p)} bygger inte på {Name(site)}", key);
                    break;
                case PersonJob.Idle or PersonJob.Building or PersonJob.Resting or PersonJob.Soldiering or PersonJob.AtWork or PersonJob.InBarracks:
                    break;
                case PersonJob.Repairing: // Lagar en mur: sextio poäng tar en minut var tionde.
                    if (s.TickCount - was.Since > 12 * Minute) Say("still", $"{Name(p)} har lagat i tolv minuter", key);
                    break;
                default:
                    Say("still", $"{Name(p)} har stått still i fem minuter med {p.Job}, mål {p.Target}", key);
                    break;
            }
        }
    }

    private void LookAtDeliveries()
    {
        var alive = new HashSet<int>();
        foreach (var d in _state.Deliveries)
        {
            alive.Add(d.Id);
            if (!_deliveries.TryGetValue(d.Id, out var was)) was = (d.To, 0, _state.TickCount);
            if (was.To != d.To) was = (d.To, was.Turns + 1, was.Since);
            _deliveries[d.Id] = was;
            if (_state.Players[_state.People.First(p => p.Id == d.Carrier).Owner].Defeated) continue;
            string what = $"{_state.Data.Goods[d.Good].Id} från {(d.From < 0 ? "marken" : Name(_state.Buildings[d.From]))} till {(d.Tile is { } road ? $"vägen vid {road}" : Name(_state.Buildings[d.To]))}";
            if (was.Turns >= 6) Say("fram och tillbaka", $"{what} har bytt mål {was.Turns} gånger", $"{d.Id}");
            if (_state.TickCount - was.Since > StillFor) Say("leverans", $"{what} har tagit fem minuter", $"{d.Id}");
        }
        foreach (int id in _deliveries.Keys.Where(k => !alive.Contains(k)).ToList()) _deliveries.Remove(id);
    }

    /// <summary>En ruta där stenen ligger framme ska få sitt grus så snart en hantlangare är ledig.</summary>
    private void LookAtRoads()
    {
        var s = _state;
        foreach (var site in s.GravelSites)
        {
            if (!s.Map.IsTrodden(site.Tile) && s.Map.PathAt(site.Tile) != PathState.Planned) Say("bok", $"ingen stig att grusa vid {site.Tile}", $"grus{site.Tile}");
            if (s.Players[site.Owner].Defeated || site.Stone < s.Data.Gravel!.Stone.Count || s.Map.PathAt(site.Tile) != PathState.Trodden) continue;
            if (s.People.FirstOrDefault(p => p.Owner == site.Owner && p.Role == PersonRole.Laborer && p.Job == PersonJob.Idle && Reaches(p.Tile, site.Tile)) is { } idle
                && !s.People.Any(p => p.Job is PersonJob.ToGravel or PersonJob.LayingGravel && p.TargetTile == site.Tile))
                SayIfItLasts($"{Name(idle)} lägger inte gruset vid {site.Tile}", $"grus{site.Tile}");
        }
    }

    private void LookAtHouses()
    {
        var s = _state;
        foreach (var b in s.Buildings)
        {
            if (s.Players[b.Owner].Defeated) continue;
            if (b.Stage == BuildingStage.Construction)
            {
                if (!_sites.TryGetValue(b.Id, out var was) || was.Work != b.WorkDone || b.WorkDone >= b.WorkAllowed) _sites[b.Id] = (b.WorkDone, s.TickCount);
                else if (s.TickCount - was.Since > QuietFor && s.People.Any(p => p.Owner == b.Owner && p.Role == PersonRole.Laborer && Reaches(p.Tile, b.Entrance)))
                    Say("bygge", $"{Name(b)} har material men ingen har byggt på tio minuter", $"{b.Id}");
            }
            else if (b.Stage != BuildingStage.Done || b.IsTaken || b.Def.IsStorage) continue;
            if (b.Stage == BuildingStage.Done && b.Def.Worker is not null && b.WorkerId < 0) continue;
            for (int g = 0; g < s.Data.Goods.Count; g++)
            {
                var key = (b.Id, g);
                bool waits = (b.Stage == BuildingStage.Construction || b.Uses(g)) && s.Wanted(b, g) > 0;
                if (!waits || !s.People.Any(p => IdleCarrier(p, b.Owner)))
                {
                    _waiting.Remove(key);
                    continue;
                }
                var from = s.Buildings.FirstOrDefault(o => o != b && o.Owner == b.Owner && !o.IsTaken && o.CanGive(g) - o.Outgoing[g] > 0 && Reaches(o.Entrance, b.Entrance)
                    && s.People.Any(p => IdleCarrier(p, b.Owner) && Reaches(p.Tile, o.Entrance)));
                if (from is null) _waiting.Remove(key);
                else if (!_waiting.TryGetValue(key, out int since)) _waiting[key] = s.TickCount;
                else if (s.TickCount - since > WaitFor) Say("väntar", $"{Name(b)} får ingen {s.Data.Goods[g].Id} fast den finns i {Name(from)} och bärare är lediga", $"{b.Id}/{g}");
            }
        }
    }

    private static bool IdleCarrier(Person p, byte owner) => p.Owner == owner && p.Role == PersonRole.Carrier && p.Job == PersonJob.Idle && !p.IsMoving;

    private void LookAtGroups()
    {
        var s = _state;
        foreach (var g in s.Groups)
        {
            if (g.IsEmpty || s.Players[g.Owner].Defeated) continue;
            var at = s.GroupMiddle(g);
            if (IsTakingAHouse(g)) _clocks[g.Id] = s.TickCount;
            bool busy = g.Order == GroupOrder.Idle || g.Members.Any(m => s.People.First(p => p.Id == m) is { } p && (p.Foe >= 0 || p.FoeBuilding >= 0 || p.CombatTicks > 0 || (s.Data.Units[p.Unit].Fuel is not null && p.Fuel == 0)));
            if (busy || !_groups.TryGetValue(g.Id, out var was) || GameState.Chebyshev(was.At, at) > 1 || was.Order != g.Order)
            {
                _groups[g.Id] = (at, g.Order, s.TickCount);
                continue;
            }
            bool besieges = _clocks.TryGetValue(g.Id, out int ran) && s.TickCount - ran < ClockFor;
            if (s.TickCount - was.Since < (besieges ? BesiegeFor : StillFor)) continue;
            string target = g.Order switch
            {
                GroupOrder.AttackBuilding => Name(s.Buildings[g.Target]) + $" {s.Buildings[g.Target].Stage}",
                GroupOrder.AttackGroup => $"grupp {g.Target} hos {s.Groups[g.Target].Owner}",
                _ => "",
            };
            Say("grupp", $"grupp {g.Id} ({g.Members.Count} {s.Data.Units[g.Unit].Id}) hos {g.Owner} har stått vid ({at.X},{at.Y}) i fem minuter med {g.Order} mot ({g.Anchor.X},{g.Anchor.Y}) {target}", $"{g.Id}/{g.Order}");
        }
    }

    /// <summary>Någon i gruppen står vid dörren till huset den ska ta, och klockan där går för deras gård.</summary>
    private bool IsTakingAHouse(Group g) =>
        g.Order == GroupOrder.AttackBuilding && _state.Buildings[g.Target] is { IsTaken: false, CaptureTicks: > 0 } b && b.CaptureBy == g.Owner
        && g.Members.Any(m => _state.People.First(p => p.Id == m) is { Inside: false } p && GameState.Chebyshev(p.Tile, b.Entrance) <= 1);

    private void LookAtFarms()
    {
        foreach (var p in _state.Players)
        {
            int made = p.Produced.Sum();
            if (made != _farms[p.Id].Made || p.Defeated || !_state.People.Any(q => q.Owner == p.Id && q.Role == PersonRole.Worker)) _farms[p.Id] = (made, _state.TickCount);
            else if (_state.TickCount - _farms[p.Id].Since > QuietFor) Say("ekonomi", $"gård {p.Id} ({p.Faction}) har inte gjort något på tio minuter", $"{p.Id}/{_farms[p.Id].Since}");
        }
    }
}
