using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.Net;
using Hallonkriget.Game.Ui;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Campaign;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.View;

/// <summary>
/// Sixten och Major på kartan: en katt per Torp och en hund per Storgård, och vad de tar sig för när ingen har bett dem om något. Bara vy: de läser
/// spelets tillstånd och påverkar det aldrig. Platsen följer av tillståndet, ticket och matchens frö, så samma match
/// ger samma dag.
///
/// Det som gäller först vinner (Choose):
///
///     ärendet       spelaren (eller datorn) har skickat hen någonstans, och simuleringen säger var hen är (MascotErrands.cs)
///     förlusten     de två sitter bredvid varandra hos den som har förlorat
///     skammen       den som blev bortjagad håller sig undan en stund
///     faran         Sixten kikar fram under stugan, Major står och skäller
///     tröttnat      någon har klickat för många gånger (Gomt/Patience.cs)
///     varningen     hen går till huset som rådgivaren just har varnat för
///     kafferasten   hen sitter med hos soldaterna
///     snåret        de sitter på var sin sida och ser på varandra
///     rådet         hen sitter vid huset som rådet i ett uppdrag gäller tills det är gjort
///     livet         trappan, veden, hönsen, bordet, stigen; dörren, gränsen, drängarna, grannen (Life)
///
/// Den som inte har någon gård, som Major i de uppdrag där Holger bara skickar folk, håller till vid snåret.
/// </summary>
public sealed partial class Mascots
{
    private const int T = WorldView.Tile, Second = GameState.TicksPerSecond;

    /// <summary>Så länge stannar de på en plats. En katt som springer runt hela tiden är inte en katt.</summary>
    private const int Stay = 65 * Second;

    /// <summary>Var tolfte gång är det snårets tur, två gånger i rad.</summary>
    private const int Rounds = 12, StareFrom = 6, StareLength = 2;

    /// <summary>Hur nära husen en fiende är när Sixten kryper in under stugan, och när Major går dit och skäller.</summary>
    private const int CatAlarm = 3, DogAlarm = 8;

    /// <summary>Så länge efter att den sista fienden gick vågar de sig fram igen.</summary>
    private const int CatCalm = 25 * Second, DogCalm = 9 * Second;

    /// <summary>Så länge efter en fara går Sixten inte till gränsen för att titta.</summary>
    private const int Wary = 100 * Second;

    /// <summary>Så långt från huset håller de sig när inget särskilt är på gång.</summary>
    private const int Yard = 20;

    private readonly IMatch _match;
    private readonly GameMap _map;
    private readonly Eyesight _eyes;
    private readonly Pathfinder _finder;
    private readonly List<Mascot> _all = new();
    private readonly List<Keeper> _keepers = new();
    private readonly List<Person> _soldiers = new();
    private readonly Func<int, HouseStand?> _stands;
    private bool _placed;

    /// <summary>Det Mascots minns om var och en: vem den stirrar på, och hur dagen ser ut just nu.</summary>
    private sealed class Keeper
    {
        public required Mascot Pet { get; init; }
        public Keeper? Rival;
        public (Vector2 At, TilePoint Tile, int Look)? Thicket;
        public MascotPost? Life;
        /// <summary>Så länge syns grannens fast ingen av de egna ser den just nu (Eyesight).</summary>
        public int SeenUntil;
        public int LifeEnds, LifeRest, AlarmUntil, WaryUntil, ErrandUntil;
        public MascotPost? Alarm, Errand;
        public int AskedHouse = -1, AskedAt;
    }

    /// <summary>För skärmbilder: början på nyckeln till det de helst gör (trapp, ved, hons, bord, runda, dorr, grans, spanar, foljer), eller varv, som de bara gör här.</summary>
    public string? Wish { get; set; }

    /// <summary>Huset som rådgivaren hos spelaren vid den här datorn talar om, och om det är en varning.</summary>
    public Func<(Building House, bool Warning)?>? Advice { get; set; }

    /// <summary>stands: hur ett hus står i backen, eller null när det inte finns i bild.</summary>
    public Mascots(IMatch match, Node2D layer, Eyesight eyes, Func<int, HouseStand?> stands)
    {
        (_eyes, _stands) = (eyes, stands);
        _match = match;
        _map = match.State.Map;
        _layer = layer;
        _finder = new Pathfinder(_map);
        // Den egna heter som rådgivaren i hörnet. Har grannen en likadan är det en annan.
        foreach (var p in State.Players)
        {
            bool first = p.Id == match.LocalPlayer || (State.Players[match.LocalPlayer].Faction != p.Faction && !_all.Any(m => m.Faction == p.Faction));
            string name = p.Faction == Faction.Torpet ? "Sixten" : "Major";
            var pet = new Mascot(p.Id, p.Faction, first ? name : $"En annan {name}", _map, _finder) { GoodName = g => match.Data.Goods[g].Id };
            _all.Add(pet);
            _keepers.Add(new Keeper { Pet = pet });
            layer.AddChild(pet);
        }
        FindRivals();
    }

    private GameState State => _match.State;
    private int Now => State.TickCount;

    // ---- Det WorldView anropar ----

    /// <summary>Efter varje tick: ett steg på vägen, och en gång i sekunden en tanke om vart.</summary>
    public void Tick()
    {
        if (!_placed) return;
        LeadThem();
        foreach (var k in _keepers) k.Pet.Step();
        if (Now % Second == 0 || IsOver) Think(snap: IsOver);
        else if (Now % 4 == 0) foreach (var k in _keepers) KeepFollowing(k);
    }

    public void Show(float alpha, float seconds, Rect2 near)
    {
        // Först här vet rådgivaren vilken match det är. De som redan är i gång, i ett laddat spel, är på plats direkt.
        if (!_placed)
        {
            Think(snap: true);
            LeadThem(snap: true);
        }
        _placed = true;
        foreach (var k in _keepers) k.Pet.Show(alpha, seconds, near, IsSeen(k));
        ShowDogs(alpha, seconds, near);
    }

    /// <summary>Den egna och lagkamraternas syns alltid. Grannens syns när någon ser den, och en liten stund efteråt.</summary>
    private bool IsSeen(Keeper k)
    {
        if (!_eyes.IsOn || !State.AreEnemies(k.Pet.Player, _match.LocalPlayer)) return true;
        if (_eyes.Sees(k.Pet.At) || State.ScoutOf(k.Pet.Player) is { IsOut: true } s && _eyes.Sees(s)) k.SeenUntil = Now + _match.Data.Sight!.LingerTicks;
        return k.SeenUntil > Now;
    }

    /// <summary>Sixten eller Major under musen, eller null. reach är hur nära man måste peka, i världspixlar.</summary>
    public Mascot? At(Vector2 world, float reach)
    {
        Mascot? best = null;
        foreach (var m in _all)
        {
            float d = m.Middle.DistanceTo(world);
            if (m.Visible && d < reach) (best, reach) = (m, d);
        }
        return best;
    }

    public IReadOnlyList<Mascot> All => _all;

    // ---- Vad de gör ----

    private void Think(bool snap)
    {
        _soldiers.Clear();
        foreach (var p in State.People)
            if (p.Unit >= 0 && !p.Inside && p.Job == PersonJob.Soldiering) _soldiers.Add(p);
        foreach (var k in _keepers)
            if (!k.Pet.IsLed && Choose(k) is { } post) k.Pet.GoTo(post, snap);
    }

    private MascotPost? Choose(Keeper k) =>
        Aftermath(k) ?? InHiding(k) ?? Danger(k) ?? Offended(k) ?? Called(k, warning: true) ?? CoffeeBreak(k) ?? Stare(k) ?? Called(k, warning: false) ?? Life(k);

    // ---- När det är över ----

    private bool IsOver => State.Winner >= 0 || State.Mission is { Outcome: not MissionOutcome.Ongoing };

    /// <summary>Ticket då gården förlorade, eller -1.</summary>
    private int LostAt(byte player) =>
        State.Players[player].Defeated ? State.Players[player].DefeatedAt
        : State.Mission is { Outcome: MissionOutcome.Lost } m && player == _match.LocalPlayer ? m.EndedAt : -1;

    private MascotPost? Aftermath(Keeper k)
    {
        const int company = 3 * 60 * Second;
        if (LostAt(k.Pet.Player) >= 0) return Beside(k.Pet, k.Rival?.Pet, 0);
        // Den andra håller sällskap ett tag. Är hela kriget slut finns inget annat att göra.
        if (k.Rival is { } r && LostAt(r.Pet.Player) is >= 0 and var at && (IsOver || Now - at < company)) return Beside(r.Pet, r.Pet, 1);
        return null;

        MascotPost? Beside(Mascot host, Mascot? other, int place)
        {
            if (Home(host.Player, evenTaken: true) is not { } home) return null;
            return Yardside(home, $"slut{home.Id}", place == 0 ? -104 : -58, 34, place == 0 ? MascotPose.Sit : MascotPose.SitFront,
                other is null ? "Sitter på gården. Säger inget." : $"Sitter bredvid {other.Called}. De säger inget.", 1) with { Going = "På väg över till andra sidan. Obeväpnad." };
        }
    }

    // ---- Faran ----

    private MascotPost? Danger(Keeper k)
    {
        var pet = k.Pet;
        Person? near = null;
        Building? house = null;
        int best = int.MaxValue;
        foreach (var foe in _soldiers)
        {
            if (foe.Owner == pet.Player) continue;
            foreach (var b in State.Buildings)
            {
                if (b.Owner != pet.Player || b.Def.IsWall || b.Stage != BuildingStage.Done) continue;
                int d = Apart(b, foe.Tile);
                if (d < best) (best, near, house) = (d, foe, b);
            }
        }
        if (pet.IsCat)
        {
            bool rough = IsRough(pet.Player, pet.Tile);
            if (Home(pet.Player) is { } home && (best <= CatAlarm || (rough && Apart(home, near?.Tile ?? pet.Tile) <= 12)))
                return Raise(new MascotPost($"goms{home.Id}", HidingPlace(home), home.Entrance, MascotPose.Peek, "Leder försvaret från under stugan.")
                    { Pace = MascotPace.Run, Going = "Drar sig tillbaka. Det är taktik." });
            // Ute på egen hand: när det blir slagsmål intill, eller någon kommer ända fram, har han något att göra hemma.
            if (rough && Home(pet.Player) is { } safe)
                return Raise(Steps(safe, "Hade ett ärende hemma.") with { Pace = MascotPace.Run, Going = "Kom på att han hade ett ärende hemma." });
        }
        else if (house is not null ? best <= DogAlarm : NearestFoe(pet, 3) is not null)
        {
            // Den som inte har någon gård att vakta sitter kvar där han sitter och skäller därifrån.
            var foe = house is null ? NearestFoe(pet, 3)! : near!;
            var at = WorldView.TileCenter(foe.Tile);
            float away = pet.At.DistanceTo(at) / T;
            bool stays = house is null || (k.Alarm is not null && away is > 1.4f and < 7);
            var spot = stays ? pet.Post?.Key == "skall" ? pet.Post.At : pet.At : Guard(house!, at);
            return Raise(new MascotPost("skall", spot, WorldView.TileAt(spot), MascotPose.Bark, "Skäller. Det är en varning.", at.X < spot.X ? -1 : 1)
                { Pace = MascotPace.Run, Going = "Rycker ut." });
        }
        if (Now < k.AlarmUntil) return k.Alarm;
        k.Alarm = null;
        return null;

        MascotPost Raise(MascotPost post)
        {
            (k.Alarm, k.AlarmUntil) = (post, Now + (pet.IsCat ? CatCalm : DogCalm));
            k.WaryUntil = Now + (pet.IsCat ? Wary : 0);
            return post;
        }
    }

    private Person? NearestFoe(Mascot pet, int within) =>
        _soldiers.Where(f => f.Owner != pet.Player && Apart(f.Tile, pet.Tile) <= within).OrderBy(f => WorldView.TileCenter(f.Tile).DistanceSquaredTo(pet.At)).ThenBy(f => f.Id).FirstOrDefault();

    /// <summary>Mellan huset och fienden, tre rutor från den som kommer.</summary>
    private Vector2 Guard(Building house, Vector2 foe)
    {
        var from = Middle(house);
        var way = foe - from;
        var at = from + way.Normalized() * Mathf.Max(1.6f * T, way.Length() - 3 * T);
        return NearestFree(_map, WorldView.TileAt(at), 5) is { } p ? WorldView.TileCenter(p) : WorldView.TileCenter(house.Entrance);
    }

    // ---- Rådet ----

    private MascotPost? Called(Keeper k, bool warning)
    {
        // Den som har gått hela vägen dit sitter kvar en stund, fast felet redan är avhjälpt.
        if (warning && Now < k.ErrandUntil) return k.Errand;
        if (k.Pet.Player != _match.LocalPlayer || Advice?.Invoke() is not { } advice || advice.Warning != warning) return null;
        var b = advice.House;
        if (k.AskedHouse != b.Id) (k.AskedHouse, k.AskedAt) = (b.Id, Now);
        // Den som får vänta länge lägger sig.
        bool tired = !warning && Now - k.AskedAt > 100 * Second;
        string name = NarratorLines.Small(b.Def.Name);
        var post = Yardside(b, $"rad{b.Id}", -60, 30, tired ? MascotPose.Lie : MascotPose.Sit,
            tired ? $"Väntar vid {name}. Har lagt sig." : k.Pet.IsCat ? $"Sitter vid {name}. Har sagt vad som behövs." : $"Vaktar {name} tills det är åtgärdat.", 1) with { Going = $"På väg till {name}.", Pace = MascotPace.Trot };
        if (warning) (k.Errand, k.ErrandUntil) = (post, Now + 40 * Second);
        return post;
    }

    // ---- Kafferasten ----

    private MascotPost? CoffeeBreak(Keeper k)
    {
        if (!State.IsCoffeeBreak || !State.HasCoffeeBreak(k.Pet.Player)) return null;
        Group? group = null;
        int best = 40;
        foreach (var g in State.Groups)
        {
            if (g.Owner != k.Pet.Player || g.IsEmpty || g.StillUntil <= Now) continue;
            var u = _match.Data.Units[g.Unit];
            if (u.Recruits == 0 || u.Hero || u.Server) continue;
            int d = Apart(State.GroupMiddle(g), k.Pet.Tile);
            if (d < best) (best, group) = (d, g);
        }
        if (group is null) return null;
        int left = int.MaxValue, y = State.GroupMiddle(group).Y;
        foreach (var p in _soldiers) if (p.Group == group.Id) left = Math.Min(left, p.Tile.X);
        if (left == int.MaxValue || NearestFree(_map, new TilePoint(left - 1, y), 2) is not { } spot) return null;
        return new MascotPost($"rast{group.Id}", WorldView.TileCenter(spot) + new Vector2(16, 6), spot, MascotPose.Sit,
            k.Pet.IsCat ? "Har rast med de andra. Från vad är oklart." : "Har rast. Det står i reglementet.", 1) { Going = "På väg till rasten.", Pace = MascotPace.Trot };
    }

    // ---- Snåret ----

    private bool IsStareTime()
    {
        // Där uppdraget handlar om snåret är de där varannan gång.
        if (State.Mission?.Mission.Goals.Any(g => g.Kind == GoalKind.Hold) == true) return Now / Stay % 4 is 1 or 2;
        return Now / Stay % Rounds is >= StareFrom and < StareFrom + StareLength;
    }

    private bool CanStare(Keeper k)
    {
        if (k.Thicket is not { } spot || k.Rival is null || IsAway(k) || Now < k.WaryUntil || LostAt(k.Pet.Player) >= 0) return false;
        return !IsRough(k.Pet.Player, spot.Tile);
    }

    /// <summary>
    /// Slåss någon här intill, eller står en främmande soldat alldeles bredvid? De som bara väntar på bussen en bit
    /// bort är inget att bry sig om.
    /// </summary>
    private bool IsRough(byte player, TilePoint p) =>
        _soldiers.Any(s => Apart(s.Tile, p) is var d && ((s.CombatTicks > 0 && d <= 5) || (s.Owner != player && d <= 1)));

    private MascotPost? Stare(Keeper k) => IsStareTime() && CanStare(k) && CanStare(k.Rival!) ? AtThicket(k, MascotPose.Stare, $"Ser på {k.Rival!.Pet.Called}.") : null;

    private static MascotPost AtThicket(Keeper k, MascotPose pose, string doing) =>
        new("snaret", k.Thicket!.Value.At, k.Thicket.Value.Tile, pose, doing, k.Thicket.Value.Look) { Going = "På väg till gränsen. Bara för att titta." };

    /// <summary>
    /// Katterna och hundarna två och två, närmast först, och var de sitter: på var sin sida om snåret mellan dem, eller på
    /// var sin sida om mitten där det inte finns något snår.
    /// </summary>
    private void FindRivals()
    {
        var clumps = Clumps();
        while (true)
        {
            (Keeper Cat, Keeper Dog)? pair = null;
            float best = float.MaxValue;
            foreach (var c in _keepers.Where(k => k.Pet.IsCat && k.Rival is null))
            foreach (var d in _keepers.Where(k => !k.Pet.IsCat && k.Rival is null))
                if (Base(c.Pet.Player).DistanceTo(Base(d.Pet.Player)) is var far && far < best) (best, pair) = (far, (c, d));
            if (pair is not { } two) return;
            (two.Cat.Rival, two.Dog.Rival) = (two.Dog, two.Cat);
            Vector2 a = Base(two.Cat.Pet.Player), b = Base(two.Dog.Pet.Player), middle = (a + b) / 2;
            // Snåret ska ligga mellan gårdarna, inte bakom någon av dem.
            var clump = clumps.Where(c => Center(c) is var at && at.DistanceTo(a) + at.DistanceTo(b) < best * 1.6f && at.DistanceTo(a) > 9).OrderBy(c => Center(c).DistanceTo(middle)).FirstOrDefault();
            int row = (int)middle.Y, left = (int)middle.X - 1, right = (int)middle.X + 1;
            if (clump is not null)
            {
                // Vid den nedre kanten: där är snåret smalast, och ingen buske skymmer dem.
                row = clump.Max(p => p.Y);
                var near = clump.Where(p => p.Y >= row - 1).ToList();
                (left, right) = (near.Min(p => p.X) - 1, near.Max(p => p.X) + 1);
            }
            bool catLeft = a.X <= b.X;
            two.Cat.Thicket = Side(catLeft);
            two.Dog.Thicket = Side(!catLeft);

            (Vector2, TilePoint, int)? Side(bool west)
            {
                for (int i = 0; i < 6; i++)
                {
                    var p = new TilePoint(west ? left - i : right + i, row);
                    if (IsLawn(_map, p)) return (WorldView.TileCenter(p) + new Vector2(west ? 34 : -34, 10), p, west ? 1 : -1);
                }
                return null;
            }
        }
    }

    private static Vector2 Center(List<TilePoint> clump) => new((float)clump.Average(p => p.X), (float)clump.Average(p => p.Y));

    /// <summary>Kartans hallonsnår. Buskar som nästan rör vid varandra är samma snår.</summary>
    private List<List<TilePoint>> Clumps()
    {
        var left = new HashSet<TilePoint>();
        var clumps = new List<List<TilePoint>>();
        foreach (var p in _map.AllTiles()) if (_map.TerrainAt(p) == Terrain.RaspberryThicket) left.Add(p);
        foreach (var p in _map.AllTiles())
        {
            if (!left.Remove(p)) continue;
            var clump = new List<TilePoint> { p };
            for (int i = 0; i < clump.Count; i++)
            for (int dy = -2; dy <= 2; dy++)
            for (int dx = -2; dx <= 2; dx++)
                if (new TilePoint(clump[i].X + dx, clump[i].Y + dy) is var q && left.Remove(q)) clump.Add(q);
            clumps.Add(clump);
        }
        return clumps;
    }

    // ---- Livet på gården ----

    private MascotPost? Life(Keeper k)
    {
        var pet = k.Pet;
        int turn = (Now + pet.Player * 17 * Second) / Stay;
        // Den som just har kommit fram vilar en stund, också när vägen dit tog hela tiden.
        if (k.Life?.Follows < 0 && pet.Post?.Key == k.Life.Key && !pet.IsThere) k.LifeRest = Now + 20 * Second;
        if (k.Life is { } now && (turn < k.LifeEnds || Now < k.LifeRest) && StillGood(k, now)) return k.Life;
        bool busyTable = k.Life is { Key: var key } && key.StartsWith("bord") && turn < k.LifeEnds;
        var random = new TileRandom(turn, pet.Player + (int)(_match.Replay.Seed % 9973), 71);
        var choices = new List<(float Weight, MascotPost Post)>();
        var home = Home(pet.Player);
        if (home is null) Post();
        else if (pet.IsCat) CatDay(home);
        else DogDay(home);
        if (Wish == "varv" && home is not null)
        {
            // Börjar på trappan och går därifrån med en gång.
            if (!_placed) return (k.Life = Steps(home, "Ska gå ett varv."), k.LifeEnds = turn).Item1;
            Around(home);
        }
        if (Wish is { } wish && choices.Any(c => c.Post.Key.StartsWith(wish))) choices.RemoveAll(c => !c.Post.Key.StartsWith(wish));
        // Inte samma sak två gånger i rad, om det finns något annat.
        if (choices.Count > 1 && k.Life is { } last) choices.RemoveAll(c => Kind(c.Post) == Kind(last));
        if (choices.Count == 0) return k.Life;
        float at = random.Next() * choices.Sum(c => c.Weight);
        var post = choices[^1].Post;
        foreach (var c in choices)
            if ((at -= c.Weight) < 0)
            {
                post = c.Post;
                break;
            }
        // Den som satt på bordet när någon kom har inte suttit där.
        if (busyTable && TableOf(pet.Player) is { } set)
            post = Yardside(set, "bredvid", -88, 24, MascotPose.SitFront, "Har inte suttit på bordet.") with { Going = "Har inte suttit på bordet." };
        (k.Life, k.LifeEnds) = (post, turn + (post.Pose == MascotPose.Sleep ? 2 : 1));
        return post;

        void Add(float weight, MascotPost? post)
        {
            if (post is not null) choices.Add((weight, post));
        }

        // Bara för prov och film: ett varv runt huset, så att man ser hen från alla håll.
        void Around(Building home)
        {
            var (at, w, h) = (home.Origin, home.Def.Width, home.Def.Height);
            var corners = new[] { new TilePoint(at.X - 2, at.Y + h + 1), new(at.X - 2, at.Y - 2), new(at.X + w + 1, at.Y - 2), new(at.X + w + 1, at.Y + h + 1) };
            var round = corners.Select(c => NearestFree(_map, c, 2)).OfType<TilePoint>().ToArray();
            if (round.Length > 1) Add(1, Steps(home, "Har gått ett varv.") with { Key = "varv", Round = round, Going = "Går ett varv runt gården." });
        }

        void CatDay(Building home)
        {
            foreach (var store in Mine(home).Where(b => b.Def.IsStorage)) Add(store == home ? 2 : 1.2f, Steps(store, "Sitter på trappan. Det är hans trappa."));
            var shed = Mine(home).FirstOrDefault(b => b.Def.Id == "vedboden");
            if (shed is not null) Add(3, Spot(shed, "ved", new Vector2(104, -8), 27, MascotPose.Sleep, "Sover på veden. Den ska ändå torka.", 1));
            else Add(1, Yardside(home, "sover", -90, 26, MascotPose.Sleep, "Sover. Väck honom inte för något mindre än fisk.", 1));
            if (Mine(home).FirstOrDefault(b => b.Def.Id == "honshuset") is { } coop) Add(2.5f, Yardside(coop, "hons", -230, 22, MascotPose.Crouch, "Tittar på hönsen. Har gjort det en stund.", 1));
            if (TableOf(pet.Player) is { } table && !SomeoneAt(table)) Add(2, Spot(table, "bord", new Vector2(150, -52), 44, MascotPose.SitFront, "Sitter på bordet. Ingen har sett det."));
            if (PathSpot(home, ref random) is { } path)
                Add(2.5f, new MascotPost("runda", WorldView.TileCenter(path) + new Vector2(-44, 34), path, MascotPose.Sit, "Sitter vid stigen och räknar bärare.", 1) { Going = "Går en runda. Svansen är uppe." });
        }

        void DogDay(Building home)
        {
            Add(2.5f, Spot(home, "dorr", new Vector2(home.Def.Width >= 3 ? 268 : 150, -34), 0, random.Chance(0.4f) ? MascotPose.Sleep : MascotPose.Lie, "Ligger vid dörren. I tjänst.", -1));
            var yard = YardOf(home);
            var toward = (k.Rival is { } r ? Base(r.Pet.Player) : new Vector2(_map.Width, _map.Height) / 2) - yard.GetCenter();
            // Den sida av tomten som vetter mot grannen, från det ena hörnet till det andra.
            var corners = new[] { yard.Position, new(yard.End.X, yard.Position.Y), yard.End, new Vector2(yard.Position.X, yard.End.Y) }.OrderByDescending(c => (c - yard.GetCenter()).Dot(toward.Normalized())).Take(2).ToArray();
            int first = random.Chance(0.5f) ? 1 : 0;
            if (NearestFree(_map, Clamp(corners[first]), 5) is { } from && NearestFree(_map, Clamp(corners[1 - first]), 5) is { } to && Apart(from, to) > 3)
                Add(3.5f, new MascotPost("grans", WorldView.TileCenter(to), to, MascotPose.Sit, "Har gått gränsen. Allt lugnt, tills vidare.", toward.X < 0 ? -1 : 1) { Round = new[] { from }, Going = "Går gränsen." });
            var post = yard.GetCenter() + toward.Normalized() * Mathf.Max(3, Mathf.Min(yard.Size.X, yard.Size.Y) / 2);
            if (NearestFree(_map, Clamp(post), 5) is { } lookout)
                Add(2.5f, new MascotPost("spanar", WorldView.TileCenter(lookout), lookout, MascotPose.Stand, "Håller ögonen på grannen.", toward.X < 0 ? -1 : 1) { Going = "På väg till sin post." });
            var carriers = State.People.Where(p => p.Owner == pet.Player && p.Role == PersonRole.Carrier && !p.Inside && Apart(p.Tile, home.Entrance) <= Yard).ToList();
            if (carriers.Count > 0 && carriers[(int)(random.Next() * carriers.Count)] is var man)
                Add(2.5f, Behind(man));
        }

        // Ingen gård på kartan: han håller till vid snåret och väntar.
        void Post()
        {
            if (k.Thicket is not { } spot) return;
            Add(4, AtThicket(k, MascotPose.Sit, "Sitter på sin sida.") with { Key = "snaret" });
            Add(1.5f, AtThicket(k, MascotPose.Lie, "Ligger på sin sida.") with { Key = "snaret_ligger" });
            if (NearestFree(_map, new TilePoint(spot.Tile.X, spot.Tile.Y - 4), 2) is { } north && NearestFree(_map, new TilePoint(spot.Tile.X, spot.Tile.Y + 3), 2) is { } south)
                Add(1.5f, AtThicket(k, MascotPose.Sit, "Har gått gränsen. Allt lugnt, tills vidare.") with { Key = "snaret_gar", Round = new[] { north, south }, Going = "Går gränsen." });
        }
    }

    /// <summary>Bakom bäraren han följer efter.</summary>
    private static MascotPost Behind(Person man)
    {
        var at = WorldView.TileCenter(man.Tile);
        return new MascotPost($"foljer{man.Id}", at + new Vector2(-46, 12), man.Tile, MascotPose.Stand, "Följer efter en bärare. Rutinkontroll.", 1)
            { Follows = man.Id, Going = "Följer efter en bärare. Rutinkontroll." };
    }

    private void KeepFollowing(Keeper k)
    {
        if (k.Pet.IsLed || k.Pet.Post is not { Follows: >= 0 } post || k.Life?.Key != post.Key) return;
        if (State.People.FirstOrDefault(p => p.Id == post.Follows) is not { Inside: false } man) return;
        if (WorldView.TileCenter(man.Tile).DistanceTo(post.At) < 1.3f * T) return;
        k.Life = Behind(man);
        k.Pet.GoTo(k.Life, snap: false);
    }

    /// <summary>Sysslan, vilket hus eller vilken bärare det än är.</summary>
    private static string Kind(MascotPost post) => post.Key.TrimEnd("0123456789".ToCharArray());

    /// <summary>Går det fortfarande att vara där? Huset kan vara rivet, och till bordet kan någon ha kommit.</summary>
    private bool StillGood(Keeper k, MascotPost post)
    {
        if (post.Follows >= 0 || post.Key is "snaret" or "snaret_ligger" or "snaret_gar") return Home(k.Pet.Player) is null == (post.Follows < 0);
        if (post.Key == "bord") return TableOf(k.Pet.Player) is { } table && !SomeoneAt(table);
        return _map.Inside(post.Via) && _map.IsWalkable(post.Via, MoveClass.Foot);
    }

    private bool SomeoneAt(Building table) => State.People.Any(p => p.Owner == table.Owner && !p.Inside && Apart(p.Tile, table.Entrance) <= 1);

    // ---- Platser ----

    /// <summary>En plats räknad från husets nedre vänstra hörn, med bildens mått.</summary>
    private static MascotPost Spot(Building b, string key, Vector2 offset, float lift, MascotPose pose, string doing, int look = 0) =>
        new($"{key}{(key == "bord" ? "" : b.Id)}", new Vector2(b.Origin.X * T, (b.Origin.Y + b.Def.Height) * T) + offset, b.Entrance, pose, doing, look) { Lift = lift };

    /// <summary>På gården framför huset, så många pixlar från dörren.</summary>
    private static MascotPost Yardside(Building b, string key, float fromDoor, float down, MascotPose pose, string doing, int look = 0) =>
        Spot(b, key, new Vector2(WorldView.TileCenter(b.Entrance).X - b.Origin.X * T + fromDoor, down), 0, pose, doing, look);

    /// <summary>Trappan till stugan eller boden, som den är ritad. Den hör till huset och är på dess höjd.</summary>
    private MascotPost Steps(Building b, string doing)
    {
        return b.Def.Id switch
        {
            "stugan" => On(new Vector2(180, -78), 2),
            "boden" => On(new Vector2(150, -58), 6),
            _ => Yardside(b, "trapp", 40, 10, MascotPose.SitFront, doing),
        };

        MascotPost On(Vector2 at, float up) => Spot(b, "trapp", at, up + Mathf.Max(0, _stands(b.Id)?.Under(at) ?? 0), MascotPose.SitFront, doing);
    }

    /// <summary>Hålet i stenfoten, bredvid farstun.</summary>
    private static Vector2 HidingPlace(Building b)
    {
        float foot = HouseArt.Find(b.Def.Id, "torpet", b.Def.Width)?.Foot ?? HouseArt.UsualFoot(b.Def.Width);
        return new Vector2(b.Origin.X * T, (b.Origin.Y + b.Def.Height) * T) + new Vector2(b.Def.Width >= 3 ? 124 : 62, -foot + 6);
    }

    /// <summary>Stugan eller mangårdsbyggnaden, annars en bod. Null när gården inte har något av dem kvar.</summary>
    private Building? Home(byte player, bool evenTaken = false)
    {
        Building? store = null;
        foreach (var b in State.Buildings)
        {
            if (b.Owner != player || b.Stage != BuildingStage.Done || (b.IsTaken && !evenTaken)) continue;
            if (b.Def.StartPeople.Length > 0) return b;
            if (b.Def.IsStorage) store ??= b;
        }
        return store;
    }

    private Building? TableOf(byte player) => State.Buildings.FirstOrDefault(b => b.Owner == player && b.Def.Table > 0 && b.Stage == BuildingStage.Done && !b.IsTaken);

    /// <summary>Gårdens färdiga hus, de som ligger på nära håll.</summary>
    private IEnumerable<Building> Mine(Building home) =>
        State.Buildings.Where(b => b.Owner == home.Owner && !b.Def.IsWall && b.Stage == BuildingStage.Done && !b.IsTaken && Apart(b.Entrance, home.Entrance) <= Yard);

    /// <summary>Tomten: rutan runt husen och en och en halv ruta till, i rutor.</summary>
    private Rect2 YardOf(Building home)
    {
        var yard = new Rect2(home.Origin.X, home.Origin.Y, home.Def.Width, home.Def.Height);
        // Skogshuggarna och stenröjaren bor för sig. Dit går han inte varje dag.
        foreach (var b in Mine(home).Where(b => b.Def.Gather is null && Apart(b.Entrance, home.Entrance) <= 13)) yard = yard.Merge(new Rect2(b.Origin.X, b.Origin.Y, b.Def.Width, b.Def.Height));
        return yard.Grow(1.5f);
    }

    /// <summary>En upptrampad ruta på gården, inte utanför någons dörr.</summary>
    private TilePoint? PathSpot(Building home, ref TileRandom random)
    {
        TilePoint? spot = null;
        int seen = 0;
        for (int y = home.Entrance.Y - 12; y <= home.Entrance.Y + 12; y++)
        for (int x = home.Entrance.X - Yard; x <= home.Entrance.X + Yard; x++)
        {
            var p = new TilePoint(x, y);
            if (!_map.Inside(p) || !_map.IsTrodden(p) || _map.OwnerAt(p) != home.Owner || Apart(p, home.Entrance) < 5) continue;
            if (y == 0 || _map.OccupantAt(new TilePoint(x, y - 1)) != 0) continue;
            if (random.Next() * ++seen < 1) spot = p;
        }
        return spot;
    }

    /// <summary>Var gården ligger, i rutor. Den som bara skickar folk räknas från där de kommer in på kartan.</summary>
    private Vector2 Base(byte player)
    {
        if (Home(player, evenTaken: true) is { } home) return new Vector2(home.Entrance.X, home.Entrance.Y);
        var from = State.Mission?.Mission.Events.SelectMany(e => e.Wave).Select(w => new Vector2(w.At.X, w.At.Y)).ToList();
        if (from is { Count: > 0 }) return from.Aggregate((a, b) => a + b) / from.Count;
        return new Vector2(_map.Width - 4, _map.Height / 2f);
    }

    private TilePoint Clamp(Vector2 p) => new(Math.Clamp((int)p.X, 1, _map.Width - 2), Math.Clamp((int)p.Y, 1, _map.Height - 2));

    private static Vector2 Middle(Building b) => new Vector2(b.Origin.X + b.Def.Width / 2f, b.Origin.Y + b.Def.Height / 2f) * T;

    private static int Apart(TilePoint a, TilePoint b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));

    /// <summary>Rutor mellan huset och platsen; noll intill väggen.</summary>
    private static int Apart(Building b, TilePoint p) => Math.Max(0, Math.Max(
        Math.Max(b.Origin.X - p.X, p.X - (b.Origin.X + b.Def.Width - 1)),
        Math.Max(b.Origin.Y - p.Y, p.Y - (b.Origin.Y + b.Def.Height - 1))));

    /// <summary>En ruta där man ser den som sitter: gräs eller äng, och inget som står på den.</summary>
    private static bool IsLawn(GameMap map, TilePoint p) =>
        map.Inside(p) && map.IsWalkable(p, MoveClass.Foot) && (map.TerrainAt(p) is Terrain.Clearing or Terrain.Meadow or Terrain.Road) && !IsHidden(map, p);

    /// <summary>Står det något högt framför?</summary>
    private static bool IsHidden(GameMap map, TilePoint p)
    {
        for (int i = 1; i <= 2; i++)
            if (new TilePoint(p.X, p.Y + i) is var q && map.Inside(q) && (map.TerrainAt(q) is Terrain.Forest or Terrain.PlumTree || map.OccupantAt(q) != 0)) return true;
        return false;
    }

    /// <summary>Närmaste lediga ruta på gräset, högst within bort, sökt i ringar i fast ordning.</summary>
    public static TilePoint? NearestFree(GameMap map, TilePoint p, int within)
    {
        for (int r = 0; r <= within; r++)
        for (int dy = -r; dy <= r; dy++)
        for (int dx = -r; dx <= r; dx++)
        {
            if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r) continue;
            var q = new TilePoint(p.X + dx, p.Y + dy);
            if (IsLawn(map, q)) return q;
        }
        return null;
    }
}
