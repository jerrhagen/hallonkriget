using System.Collections.Generic;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim;

/// <summary>
/// Marschen: grupper som skickas tillsammans (JoinMarch) går samma väg, och de som ska till samma plats ställer
/// upp sig med det tunga i mitten och djuren ytterst, ett par steg bakom. Utan det tar en del landsvägen och en
/// del åkern, de kommer fram var för sig, och gässen står först i ledet. Till ett anfall går de i bredd med samma
/// ordning: i ett led på vägen når bara de första fram till fienden, och resten blir skrämda och slagna i ryggen.
/// </summary>
public sealed partial class GameState
{
    /// <summary>Så glest står rutorna på den gemensamma vägen, och så långt före målet tar den slut.</summary>
    private const int RouteStep = 8, RouteEnd = 12;

    /// <summary>Så långt ifrån varandra får platserna ligga för att räknas som en uppställning.</summary>
    private const int LineWidth = 24;

    /// <summary>Så många steg bakom de tunga ställer sig djuren.</summary>
    private const int AnimalsBehind = 3;

    /// <summary>
    /// Ställer upp de marscher som har fått sin order sedan förra gången. Datorn och uppdragen ger order sist i ett tick
    /// och spelaren först i nästa, så allt som gavs på en gång är med.
    /// </summary>
    private void FormMarches()
    {
        foreach (var first in _groups)
        {
            if (!first.IsNewOrder) continue;
            var march = new List<Group>();
            foreach (var g in _groups)
            {
                if (!g.IsNewOrder || g.March != first.March) continue;
                g.IsNewOrder = false;
                if (!g.IsEmpty && g.Order != GroupOrder.Idle) march.Add(g);
            }
            if (march.Count < 2) continue;
            if (first.Order == GroupOrder.Move) PutTheHeavyInTheMiddle(march);
            ShareRoute(march);
        }
    }

    /// <summary>
    /// De som slåss på nära håll byter platser med varandra så att de med mest humör får mitten. Lika tunga behåller sin
    /// ordning från vänster till höger. De som skjuter och kaffedrängen står där de har fått order att stå.
    /// </summary>
    private void PutTheHeavyInTheMiddle(List<Group> march)
    {
        var line = new List<Group>();
        foreach (var g in march)
            if (Data.Units[g.Unit] is { IsRanged: false, Server: false }) line.Add(g);
        if (line.Count < 2) return;
        bool differ = false;
        int x = 0, y = 0;
        foreach (var g in line)
        {
            differ |= g.Unit != line[0].Unit;
            foreach (var o in line)
                if (Chebyshev(g.Anchor, o.Anchor) > LineWidth) return;
            x += g.Anchor.X;
            y += g.Anchor.Y;
        }
        if (!differ) return;

        var (fx, fy) = Group.Directions[line[0].Facing];
        int Side(TilePoint p) => -p.X * fy + p.Y * fx;
        // Räknat i antalet gånger större rutor, så att mitten blir exakt.
        int FromMiddle(TilePoint p) => IntMath.Abs(p.X * line.Count - x) + IntMath.Abs(p.Y * line.Count - y);

        var spots = new List<TilePoint>();
        foreach (var g in line) InsertSorted(spots, g.Anchor, (a, b) => FromMiddle(a) - FromMiddle(b));
        var heavy = new List<Group>();
        foreach (var g in line) InsertSorted(heavy, g, (a, b) => Data.Units[b.Unit].Mood - Data.Units[a.Unit].Mood);
        for (int from = 0, to; from < heavy.Count; from = to)
        {
            int mood = Data.Units[heavy[from].Unit].Mood;
            for (to = from; to < heavy.Count && Data.Units[heavy[to].Unit].Mood == mood;) to++;
            var groups = new List<Group>();
            var places = new List<TilePoint>();
            for (int i = from; i < to; i++)
            {
                InsertSorted(groups, heavy[i], (a, b) => Side(a.Anchor) - Side(b.Anchor));
                InsertSorted(places, spots[i], (a, b) => Side(a) - Side(b));
            }
            for (int i = 0; i < groups.Count; i++) groups[i].Anchor = places[i];
        }
        foreach (var g in line)
        {
            if (Data.Units[g.Unit] is { Recruits: > 0 } or { Retinue: true }) continue;
            var behind = new TilePoint(g.Anchor.X - AnimalsBehind * fx, g.Anchor.Y - AnimalsBehind * fy);
            if (Map.Inside(behind) && Map.IsWalkable(behind, MoveClass.Foot)) g.Anchor = behind;
        }
    }

    /// <summary>Stabil: lika hamnar i den ordning de kom. List.Sort är inte det.</summary>
    private static void InsertSorted<T>(List<T> list, T item, System.Comparison<T> compare)
    {
        int i = list.Count;
        while (i > 0 && compare(list[i - 1], item) > 0) i--;
        list.Insert(i, item);
    }

    /// <summary>En väg för hela marschen, från gruppen närmast mitten av dem till målet. Den ska gå att rida om någon rider.</summary>
    private void ShareRoute(List<Group> march)
    {
        int x = 0, y = 0;
        var move = MoveClass.Foot;
        foreach (var g in march)
        {
            var at = GroupMiddle(g);
            x += at.X;
            y += at.Y;
            if (Data.Units[g.Unit].Vehicle) move = MoveClass.Vehicle;
        }
        var middle = new TilePoint(x / march.Count, y / march.Count);
        var lead = march[0];
        foreach (var g in march)
            if (Distance(GroupCenter(g), middle) < Distance(GroupCenter(lead), middle)) lead = g;

        var path = new List<TilePoint>();
        if (!Paths.FindPath(GroupCenter(lead), lead.Anchor, move, path, IsInTheEast(lead.Owner))) return;
        var route = new List<TilePoint>();
        for (int i = RouteStep; i < path.Count - RouteEnd; i += RouteStep) route.Add(path[i]);
        if (route.Count == 0) return;
        var heavy = new List<Group>();
        foreach (var g in march) InsertSorted(heavy, g, (a, b) => Data.Units[b.Unit].Mood - Data.Units[a.Unit].Mood);
        // Mitten till den tyngsta, sedan den närmaste lediga platsen på den sida där gruppen redan är.
        var front = new List<int>();
        var back = new List<int>();
        foreach (var g in heavy)
        {
            var from = GroupMiddle(g);
            int nearest = 0;
            for (int i = 1; i < route.Count; i++)
                if (Distance(from, route[i]) < Distance(from, route[nearest])) nearest = i;
            g.Route = route;
            g.RouteAt = nearest;
            g.RouteSince = TickCount;
            TurnAlongRoute(g);
            if (g.Order == GroupOrder.Move) continue;
            bool behind = Data.Units[g.Unit] is { IsRanged: true } or { Recruits: 0, Retinue: false };
            var taken = behind ? back : front;
            var (fx, fy) = Group.Directions[g.Facing];
            int right = (from.Y - middle.Y) * fx - (from.X - middle.X) * fy;
            int side = right > 0 || (right == 0 && !g.Mirrored) ? RouteWidth : -RouteWidth;
            int aside = 0;
            for (int k = 1; taken.Contains(aside); k++) aside = (k + 1) / 2 * (k % 2 == 1 ? side : -side);
            taken.Add(aside);
            g.RouteSide = aside;
            g.RouteBack = behind ? AnimalsBehind : 0;
        }
    }

    /// <summary>Så många rutor får varje grupp i bredd på väg till ett anfall, och så länge väntar de andra på den som är efter.</summary>
    private const int RouteWidth = 6, RouteWaitTicks = 15 * TicksPerSecond;

    /// <summary>Den som går till anfall vänder sig åt det håll vägen går. Annars gäller hållet som spelaren pekade ut.</summary>
    private static void TurnAlongRoute(Group g)
    {
        if (g.Order != GroupOrder.Move && g.NextOnRoute is { } next) g.Facing = Group.DirectionTo(g.RouteAt > 0 ? g.Route[g.RouteAt - 1] : next, next, g.Facing);
    }

    /// <summary>Soldatens plats medan gruppen följer marschens väg, eller null när den är slut.</summary>
    private TilePoint? PlaceOnRoute(Group g, Person p)
    {
        if (g.NextOnRoute is not { } next) return null;
        if (g.Order == GroupOrder.Move) return next;
        var slot = g.SlotOnRoute(g.Members.IndexOf(p.Id), next);
        if (Map.Inside(slot) && CanStand(slot, p)) return slot;
        return NearestTile(slot, 2, t => CanStand(t, p), IsInTheEast(p.Owner)) ?? next;
    }

    /// <summary>Är halva gruppen framme vid sina platser vid nästa ruta på vägen?</summary>
    private bool IsAtNextOnRoute(Group g)
    {
        // Till ett anfall ska de också ha hunnit ut i bredd, annars går alla i samma led ändå.
        int there = 0, close = g.Order == GroupOrder.Move ? RouteStep / 2 : 2;
        foreach (int m in g.Members)
            if (FindPerson(m) is { } p && Chebyshev(p.Tile, PlaceOnRoute(g, p) ?? p.Tile) <= close) there++;
        return there * 2 >= g.Members.Count;
    }

    /// <summary>Är någon i marschen efter, och inte i strid? Då väntar de andra, men inte hur länge som helst.</summary>
    private bool WaitsForOthers(Group g)
    {
        if (TickCount >= g.RouteSince + RouteWaitTicks) return false;
        foreach (var o in _groups)
        {
            if (o == g || o.IsEmpty || o.March != g.March || o.Owner != g.Owner || o.Route != g.Route || o.RouteAt > g.RouteAt || (o.RouteAt == g.RouteAt && IsAtNextOnRoute(o))) continue;
            bool fights = false;
            foreach (int m in o.Members) fights |= FindPerson(m) is { Foe: >= 0 };
            if (!fights) return true;
        }
        return false;
    }

    private static void DropRoute(Group g)
    {
        g.Route = System.Array.Empty<TilePoint>();
        g.RouteAt = g.RouteSide = g.RouteBack = g.RouteSince = 0;
    }

    /// <summary>Nästa ruta på vägen när halva gruppen är framme vid den förra. Flyttar sig fienden långt från vägens slut går gruppen rakt på.</summary>
    private void FollowRoute(Group g)
    {
        if (g.NextOnRoute is null) return;
        if (g.Order == GroupOrder.AttackGroup && Chebyshev(g.Anchor, g.Route[^1]) > 2 * RouteEnd)
        {
            DropRoute(g);
            return;
        }
        while (g.NextOnRoute is not null)
        {
            if (!IsAtNextOnRoute(g) || (g.Order != GroupOrder.Move && WaitsForOthers(g))) return;
            g.RouteAt++;
            g.RouteSince = TickCount;
            TurnAlongRoute(g);
            if (g.NextOnRoute is null && g.Order != GroupOrder.Move) AimAtTarget(g);
        }
    }
}
