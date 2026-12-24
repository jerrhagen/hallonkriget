using System.Collections.Generic;

namespace Hallonkriget.Sim.Military;

/// <summary>En grupps plats i uppställningen: Along är mitten av dess främsta rad, räknat åt höger från rutan man klickade på, och Behind rutor bakom den.</summary>
public readonly record struct LineupPlace(int Along, int Behind);

/// <summary>
/// Hur flera grupper ställer upp sig när de skickas till samma ruta. De står bredvid varandra i den ordning de kommer, med en
/// ruta emellan, och de som ska stå bakom (skyttar och kaffe) i ett eget led. Blir ledet bredare än Widest delas det i flera,
/// så att en hel armé står på ett ställe och inte i en rad tvärs över kartan.
///
/// Bara räknande: vyn frågar och skickar sedan vanliga order, en per grupp.
/// </summary>
public static class Lineup
{
    /// <summary>Så brett får ett led vara, i rutor. Det är ungefär vad som ryms i bild.</summary>
    public const int Widest = 16;

    /// <summary>Grupperna från vänster till höger: hur bred och djup var och en är, och om den ska stå bakom de andra.</summary>
    public static LineupPlace[] Arrange(IReadOnlyList<(int Width, int Depth, bool Back)> groups)
    {
        var places = new LineupPlace[groups.Count];
        var front = new List<int>();
        var back = new List<int>();
        for (int i = 0; i < groups.Count; i++) (groups[i].Back ? back : front).Add(i);
        // Bara skyttar: då är de främst.
        int behind = Ranks(groups, front, places, 0);
        Ranks(groups, back, places, behind);
        return places;
    }

    /// <summary>Ställer grupperna i så få led som det går, och svarar hur långt bakom nästa kan stå.</summary>
    private static int Ranks(IReadOnlyList<(int Width, int Depth, bool Back)> groups, List<int> line, LineupPlace[] places, int behind)
    {
        if (line.Count == 0) return behind;
        for (int count = 1; ; count++)
        {
            var ranks = Share(groups, line, count);
            if (count < line.Count && ranks.Exists(r => Width(groups, r) > Widest)) continue;
            foreach (var rank in ranks)
            {
                int at = -Width(groups, rank) / 2, depth = 0;
                foreach (int i in rank)
                {
                    int wide = groups[i].Width;
                    // Rutan är mitten av främsta raden, och den udda mannen står åt höger.
                    places[i] = new LineupPlace(rank.Count == 1 ? 0 : at + (wide - 1) / 2, behind);
                    at += wide + 1;
                    if (groups[i].Depth > depth) depth = groups[i].Depth;
                }
                behind += depth + 1;
            }
            return behind;
        }
    }

    /// <summary>Var och en i det led som är smalast hittills. Den som kommer från vänster hamnar till vänster i sitt led, så ingen korsar någon.</summary>
    private static List<List<int>> Share(IReadOnlyList<(int Width, int Depth, bool Back)> groups, List<int> line, int count)
    {
        var ranks = new List<List<int>>();
        for (int i = 0; i < count; i++) ranks.Add(new List<int>());
        foreach (int i in line)
        {
            var narrowest = ranks[0];
            foreach (var r in ranks) if (Width(groups, r) < Width(groups, narrowest)) narrowest = r;
            narrowest.Add(i);
        }
        return ranks;
    }

    private static int Width(IReadOnlyList<(int Width, int Depth, bool Back)> groups, List<int> rank)
    {
        int width = rank.Count - 1;
        foreach (int i in rank) width += groups[i].Width;
        return width;
    }
}
