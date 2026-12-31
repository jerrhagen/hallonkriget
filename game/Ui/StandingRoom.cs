using System;
using System.Collections.Generic;
using System.Linq;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Var flera grupper ställer sig när de skickas till samma ruta. Uppställningen är Lineup. Är någons plats ett träd, ett hus eller vatten
/// får gruppen den närmaste rutan som går att stå på, för sig själv och utan att gå förbi dem bredvid. Förut fick den rutan man klickade
/// på, och där stod det redan någon. Finns det ingen är det så fortfarande.
///
/// Bara räknande, utan Godot: MapTools frågar och skickar vanliga order, en per grupp (sim.tests/Military/StandingRoomTests.cs).
/// </summary>
public static class StandingRoom
{
    /// <summary>Så långt från sin plats i ledet får en grupp hamna, i rutor. Längre bort hör den inte ihop med de andra.</summary>
    private const int Astray = 8;

    /// <summary>Grupperna från vänster till höger, som i Lineup.Arrange, och rutan där var och en ska stå. Toward är hållet de ska stå åt.</summary>
    public static TilePoint[] For(GameMap map, TilePoint to, int toward, IReadOnlyList<(int Width, int Depth, bool Back)> groups)
    {
        var places = Lineup.Arrange(groups);
        var (fx, fy) = Group.Directions[toward];
        bool CanStand(TilePoint t) => map.Inside(t) && map.IsWalkable(t, MoveClass.Foot);

        var wanted = places.Select(p => new TilePoint(to.X - p.Along * fy - p.Behind * fx, to.Y + p.Along * fx - p.Behind * fy)).ToArray();
        // En ensam grupp går dit man säger.
        if (groups.Count < 2) return groups.Select(_ => to).ToArray();
        var tiles = new TilePoint?[groups.Count];
        for (int i = 0; i < tiles.Length; i++) tiles[i] = CanStand(wanted[i]) ? wanted[i] : null;
        if (tiles.All(t => t is not null)) return wanted;

        // Bara det man går till därifrån: på andra sidan en bäck är närmast ändå fel.
        var start = CanStand(to) ? to : tiles.FirstOrDefault(t => t is not null) ?? to;
        var near = Around(start, wanted.Max(w => Distance(w, start)) + Astray, CanStand);
        for (int i = 0; i < tiles.Length; i++)
        {
            if (tiles[i] is not null) continue;
            var best = near.Where(t => Distance(t, wanted[i]) <= Astray && Fits(i, t))
                .OrderBy(t => Square(t.X - wanted[i].X) + Square(t.Y - wanted[i].Y)).ThenBy(t => t.Y).ThenBy(t => t.X).Select(t => (TilePoint?)t).FirstOrDefault();
            tiles[i] = best;
        }
        return tiles.Select(t => t ?? to).ToArray();

        // Räknat i halva rutor, för snett över rutorna hamnar man mitt emellan två.
        (int Along, int Behind) Place(TilePoint t)
        {
            int along = -(t.X - to.X) * fy + (t.Y - to.Y) * fx, behind = -(t.X - to.X) * fx - (t.Y - to.Y) * fy;
            return fx != 0 && fy != 0 ? (along, behind) : (2 * along, 2 * behind);
        }

        bool Fits(int i, TilePoint t)
        {
            var (along, behind) = Place(t);
            int left = along - (groups[i].Width - 1) / 2 * 2, right = left + 2 * groups[i].Width;
            for (int j = 0; j < tiles.Length; j++)
            {
                if (tiles[j] is not { } other) continue;
                var (otherAlong, otherBehind) = Place(other);
                if (places[i].Behind == places[j].Behind && (i < j ? along >= otherAlong : along <= otherAlong)) return false;
                int otherLeft = otherAlong - (groups[j].Width - 1) / 2 * 2, otherRight = otherLeft + 2 * groups[j].Width;
                if (left < otherRight && otherLeft < right && behind < otherBehind + 2 * groups[j].Depth && otherBehind < behind + 2 * groups[i].Depth) return false;
            }
            return true;
        }
    }

    /// <summary>Rutorna man kommer till från start utan att gå längre bort än reach.</summary>
    private static List<TilePoint> Around(TilePoint start, int reach, Func<TilePoint, bool> canStand)
    {
        var found = new List<TilePoint>();
        if (!canStand(start)) return found;
        var seen = new HashSet<TilePoint> { start };
        found.Add(start);
        for (int i = 0; i < found.Count; i++)
            foreach (var (dx, dy) in new[] { (0, -1), (1, 0), (0, 1), (-1, 0) })
            {
                var next = new TilePoint(found[i].X + dx, found[i].Y + dy);
                if (Distance(next, start) <= reach && canStand(next) && seen.Add(next)) found.Add(next);
            }
        return found;
    }

    private static int Distance(TilePoint a, TilePoint b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));
    private static int Square(int n) => n * n;
}
