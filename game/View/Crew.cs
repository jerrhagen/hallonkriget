using System.Collections.Generic;
using Godot;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.View;

/// <summary>
/// Hantlangarna på ett bygge. Simuleringen säger bara att de bygger, och har dem stående vid dörren hela tiden. Här går
/// de runt på tomten till det som BuildSite säger att de gör, klättrar uppför stegen och kliver ner igen när de är klara.
/// Den som väntar på virke, eller på att få plats, går åt sidan: bredvid tomten, vänd mot bygget, med stöd av spaden.
/// Är virket slut på gården tillverkar de det för hand vid förrådet (GameState.HandWork), var och en vid sin egen trave.
/// </summary>
public sealed class Crew
{
    /// <summary>Världspixlar per tick: en hantlangare går lugnt mellan sysslorna och klättrar långsammare.</summary>
    private const float Walk = 7.5f, Climb = 5;

    /// <summary>Så många tick står de kvar och ser på det färdiga huset, om de inte har något annat att göra: de hinner räta på ryggen.</summary>
    private const int Proud = 46;

    private sealed class Builder
    {
        public Vector2 At;
        public float Lift, Before;
        public string? Motion;
        public int Side = 1, SeenAt, Admires;
        public int Site;
        public bool Fresh;

        /// <summary>När hen tog i på bygget, eller -1. Den som var där först behåller sin plats när nästa kommer.</summary>
        public int Started = -1;

        /// <summary>Håller inne med slaget till och med det här ticket, för att någon gick förbi.</summary>
        public int Holds = -1;

        /// <summary>Bygget hen väntar vid, eller -1, sedan när, och platsen bredvid tomten.</summary>
        public int Waits = -1, Since, Turn;
        public Vector2 Aside;

        /// <summary>Förrådet där hen tillverkar något för hand, eller -1, när hen gjorde det senast, och traven framför sig.</summary>
        public int Hand = -1, HandAt;
        public GoodsPile? Stack;
        public bool Stone;
    }

    private readonly WorldView _world;
    private readonly Dictionary<int, Builder> _builders = new();
    private readonly List<int> _gone = new();
    private readonly Node2D _objects;

    /// <summary>objects är lagret där folk och hus sorteras efter hur långt fram de står.</summary>
    public Crew(WorldView world, Node2D objects) => (_world, _objects) = (world, objects);

    /// <summary>Det här bygget blev klart: de som arbetade där tittar på det en stund.</summary>
    public void Finished(int building, int tick)
    {
        foreach (var b in _builders.Values)
            if (b.Site == building) b.Admires = tick + Proud;
    }

    /// <summary>
    /// Var hantlangaren står efter det här ticket, räknat från sim, eller null när hen inte bygger och är nere på marken.
    /// </summary>
    public Vector2? Step(Person p, GameState state, Vector2 sim, Vector2 now)
    {
        bool works = p.Job == PersonJob.Building && !p.IsMoving && _world.HouseOf(p.Target)?.Site is not null;
        _builders.TryGetValue(p.Id, out var b);
        bool byHand = !p.IsMoving && (p.Job == PersonJob.Repairing && state.Buildings[p.Target].Def.IsStorage
            || b is { Hand: >= 0 } && p.Job is PersonJob.Idle or PersonJob.ToRepair && state.TickCount - b.HandAt < 2 * GameState.TicksPerSecond);
        var waits = works || byHand ? null : WaitsAt(p, state, b);
        if (b is null)
        {
            if (!works && !byHand && waits is null) return null;
            // När en match laddas finns ingen plats att komma från: då står hen redan där hen ska.
            bool fresh = now.DistanceTo(sim) > 4 * WorldView.Tile;
            _builders[p.Id] = b = new Builder { At = fresh ? sim : now, Fresh = fresh };
        }
        b.SeenAt = state.TickCount;
        b.Before = b.Lift;
        if (byHand && b.Lift <= 0) return MakeByHand(p, b, state) - sim;
        PutAway(b);
        if (!works)
        {
            // Klar, eller på väg till något annat: först ner från taket
            (b.Motion, b.Started) = (null, -1);
            if (b.Lift > 0)
            {
                b.Lift = Mathf.Max(0, b.Lift - Climb * 1.6f);
                b.Motion = "stampa";
                return b.At - sim;
            }
            if (state.TickCount < b.Admires && p.Job == PersonJob.Idle) return b.At - sim;
            // Virket kom: tar i på nästa tick, och går inte till dörren först.
            if (p.Job == PersonJob.ToSite && !p.IsMoving) return b.At - sim;
            if (waits is not null) return Wait(p, b, waits, state) - sim;
            _builders.Remove(p.Id);
            return null;
        }

        b.Waits = -1;
        var site = _world.HouseOf(p.Target)!.Site!;
        if (b.Started < 0 || b.Site != p.Target) (b.Site, b.Started) = (p.Target, state.TickCount);
        int index = 0;
        foreach (var q in state.People)
        {
            if (q.Id == p.Id || q.Target != p.Target || q.Job != PersonJob.Building || q.IsMoving) continue;
            int started = _builders.TryGetValue(q.Id, out var other) && other.Started >= 0 && other.Site == p.Target ? other.Started : state.TickCount;
            if (started < b.Started || started == b.Started && q.Id < p.Id) index++;
        }
        var (at, lift, motion, side) = site.Place(index, state.TickCount);
        b.Side = side;
        bool up = b.Lift > 1, high = lift > 1;
        if (high && !up)
        {
            // Till stegen och upp
            var foot = site.LadderFoot ?? at;
            if (Go(b, foot)) b.Lift = Mathf.Min(lift, b.Lift + Climb);
            b.Motion = "stampa";
        }
        else if (up && !high)
        {
            var foot = site.LadderFoot ?? at;
            if (Go(b, new Vector2(foot.X, b.At.Y))) b.Lift = Mathf.Max(0, b.Lift - Climb);
            b.Motion = "stampa";
        }
        else if (up)
        {
            // Uppe på stegen först till rätt höjd, sedan i sidled
            float off = lift - b.Lift;
            b.Lift += Mathf.Clamp(off, -Climb, Climb);
            bool there = Mathf.Abs(off) < Climb * 3 && Go(b, at);
            b.Motion = there ? motion : "stampa";
        }
        else b.Motion = Go(b, at) ? motion : null;
        if (b.Motion == motion && Swinging(motion) && Passed(b, state.TickCount)) b.Motion = null;
        if (b.Lift > 0) site.Climbed(state.TickCount);
        if (b.Motion == motion && state.TickCount % 7 == p.Id % 7) site.WorkDust(b.At, b.Lift, motion, side);
        return b.At - sim;
    }

    private static bool Swinging(string? motion) => motion is "hamra" or "grava" or "kapa";

    /// <summary>Går någon förbi alldeles framför? Då håller man inne med hammaren så länge, och en halv sekund till: figuren i bild ligger lite efter.</summary>
    private bool Passed(Builder b, int tick)
    {
        foreach (var o in _builders.Values)
        {
            if (o == b) continue;
            var to = o.At - new Vector2(0, o.Lift) - (b.At - new Vector2(0, b.Lift));
            // Snävare än BuildSite.Clear, så att två som har sina platser aldrig hindrar varandra
            if (to.X * b.Side is > -36 and < 62 && Mathf.Abs(to.Y) < 42) b.Holds = tick + 6;
        }
        return tick <= b.Holds;
    }

    // ---- För hand vid förrådet ----

    /// <summary>Halva platsen den behöver som sågar eller hugger: ingen ska stå inom räckhåll.</summary>
    private const float Elbows = 36;

    /// <summary>Sågar brädor eller hugger sten på sin egen plats framför förrådet. Mellan två brädor står hen kvar.</summary>
    private Vector2 MakeByHand(Person p, Builder b, GameState state)
    {
        bool works = p.Job == PersonJob.Repairing;
        if (works) b.HandAt = state.TickCount;
        if (b.Hand < 0)
        {
            (b.Hand, b.Waits) = (p.Target, -1);
            var store = state.Buildings[p.Target];
            var middle = store.Origin.CornerOf(store.Def.Height) + new Vector2(store.Def.Width * WorldView.Tile / 2f, 0);
            // På gräset på var sin sida om gången till dörren
            int before = 0;
            foreach (var o in _builders.Values) if (o != b && o.Hand == b.Hand) before++;
            var wish = middle + new Vector2(before % 2 == 0 ? -190 : 190, 70 + before / 2 * 64);
            b.Aside = _world.Places.Stand(p.Id, wish, Elbows, 56, inRank: false);
            b.Side = b.Aside.X < middle.X ? 1 : -1;
        }
        b.Motion = null;
        if (!Go(b, b.Aside) || !works) return b.At;
        if (b.Stack is null)
        {
            int good = state.MissingMaterial(p.Owner);
            string id = good >= 0 ? state.Data.Goods[good].Id : "brador";
            b.Stone = id == "sten";
            bool tall = state.Players[p.Owner].Faction == Faction.Storgarden;
            _objects.AddChild(b.Stack = new GoodsPile(id, b.Aside + new Vector2(b.Side * (tall ? 31 : 25), 2)) { Scale = Vector2.One * (tall ? 1.1f : 0.75f) });
            b.Stack.SetCount(1);
        }
        if (Passed(b, state.TickCount)) return b.At;
        b.Motion = b.Stone ? "hamra" : "kapa";
        if (state.TickCount % 7 != p.Id % 7) return b.At;
        if (b.Stone) _world.Effects.Chips(b.At + new Vector2(b.Side * 20, 2), 12, -b.Side, 1);
        else _world.Effects.Sawdust(b.At + new Vector2(b.Side * 24, 2), 13, b.Side, 2);
        return b.At;
    }

    private static void PutAway(Builder b)
    {
        b.Hand = -1;
        b.Stack?.QueueFree();
        b.Stack = null;
    }

    // ---- Väntan ----

    /// <summary>Bygget som en ledig hantlangare hör till: hen står vid dess dörr, och det är inte klart. Null när hen inte väntar vid något.</summary>
    private static Building? WaitsAt(Person p, GameState state, Builder? b)
    {
        if (p.Job != PersonJob.Idle || p.IsMoving || p.Inside || p.Carrying >= 0) return null;
        if (b is { Waits: >= 0 } && IsBy(state.Buildings[b.Waits])) return state.Buildings[b.Waits];
        foreach (var site in state.Buildings)
            if (IsBy(site)) return site;
        return null;

        bool IsBy(Building s) => s.Owner == p.Owner && s.Stage == BuildingStage.Construction && !s.Def.IsWall
            && Mathf.Max(Mathf.Abs(s.Entrance.X - p.Tile.X), Mathf.Abs(s.Entrance.Y - p.Tile.Y)) <= 1;
    }

    /// <summary>Så många tick står man kvar innan man går åt sidan, stöder sig på spaden och sätter sig: ofta är nästa planka på väg.</summary>
    private const int Lingers = 12, Leans = 30, Sits = 150;

    private Vector2 Wait(Person p, Builder b, Building site, GameState state)
    {
        if (b.Waits != site.Id)
        {
            b.Turn = 0;
            while (Taken(b.Turn)) b.Turn++;
            (b.Waits, b.Since) = (site.Id, state.TickCount);
            b.Aside = FindAside(p, site, b.Turn);
        }
        int waited = state.TickCount - b.Since;
        b.Motion = null;
        if (waited < Lingers || !Go(b, b.Aside)) return b.At;
        b.Side = b.At.X < WorldView.Tile * (site.Origin.X + site.Def.Width / 2f) ? 1 : -1;
        // Den ena sätter sig till slut, den andra står kvar och spanar efter virket.
        b.Motion = waited < Leans ? null : b.Turn % 2 == 1 && waited > Sits ? "sitta" : "stodja";
        return b.At;

        bool Taken(int turn)
        {
            foreach (var o in _builders.Values) if (o != b && o.Waits == site.Id && o.Turn == turn) return true;
            return false;
        }
    }

    /// <summary>Två och två bredvid tomten, först till vänster där virket ligger. Är det upptaget där, av ett hus eller en stig, provas andra sidan.</summary>
    private Vector2 FindAside(Person p, Building site, int turn)
    {
        var corner = site.Origin.CornerOf(site.Def.Height);
        float width = site.Def.Width * WorldView.Tile, away = 52 + turn / 2 * 46;
        var left = corner + new Vector2(-away, -26 + turn / 2 * 30);
        var right = corner + new Vector2(width + away, -26 + turn / 2 * 30);
        var (wish, other) = turn % 2 == 0 ? (left, right) : (right, left);
        var at = _world.Places.Stand(p.Id, wish, 17, 52, inRank: false);
        if (at.DistanceTo(wish) < 70) return at;
        var second = _world.Places.Stand(p.Id, other, 17, 52, inRank: false);
        return second.DistanceTo(other) < at.DistanceTo(wish) ? second : at;
    }

    private static bool Go(Builder b, Vector2 to)
    {
        b.At = b.Fresh ? to : b.At.MoveToward(to, Walk);
        b.Fresh = false;
        return b.At.DistanceTo(to) < 5;
    }

    /// <summary>Hur högt över marken figuren ritas, mjukt mellan två tick.</summary>
    public float LiftOf(int person, float alpha) => _builders.Count > 0 && _builders.TryGetValue(person, out var b) ? Mathf.Lerp(b.Before, b.Lift, alpha) : 0;

    /// <summary>Rörelsen och åt vilket håll hen tittar, eller null för det vanliga.</summary>
    public (string? Motion, int Side)? Doing(int person) => _builders.TryGetValue(person, out var b) && b.Waits < 0 ? (b.Motion, b.Side) : null;

    /// <summary>Platsen hen har valt bredvid bygget eller vid förrådet, och kanske är på väg till: den är upptagen redan nu.</summary>
    public Vector2? Goal(int person) => _builders.Count > 0 && _builders.TryGetValue(person, out var b) && (b.Waits >= 0 || b.Hand >= 0) ? b.Aside : null;

    /// <summary>Slår, gräver eller sågar hen just nu? Då ska ingen ställa sig intill.</summary>
    public bool Swings(int person) => _builders.Count > 0 && _builders.TryGetValue(person, out var b) && (b.Hand >= 0 || Swinging(b.Motion));

    /// <summary>Den som väntar på sin plats bredvid bygget: hur hen står (null är som vanligt) och åt vilket håll.</summary>
    public (string? Motion, int Side)? Waiting(int person) => _builders.Count > 0 && _builders.TryGetValue(person, out var b) && b.Waits >= 0 ? (b.Motion, b.Side) : null;

    /// <summary>Står hen och ser på sitt färdiga bygge?</summary>
    public bool Admires(int person, int tick) => _builders.TryGetValue(person, out var b) && tick < b.Admires && b.Lift <= 0;

    /// <summary>Glömmer dem som inte finns längre.</summary>
    public void Forget(int tick)
    {
        if (_builders.Count == 0 || tick % 50 != 0) return;
        _gone.Clear();
        foreach (var (id, b) in _builders) if (tick - b.SeenAt > 20) _gone.Add(id);
        foreach (int id in _gone)
        {
            PutAway(_builders[id]);
            _builders.Remove(id);
        }
    }
}
