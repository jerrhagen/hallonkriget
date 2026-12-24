using Hallonkriget.Sim.Determinism;

namespace Hallonkriget.Sim.Map;

public sealed partial class Pathfinder
{
    /// <summary>
    /// En genomgång av hela kartan från en ruta: för varje ruta den billigaste kostnaden dit, och av alla lika billiga vägar det
    /// minsta antalet utpekade rutor och därefter det minsta antalet steg. FindPath hittar en av de vägarna, så ingen väg den
    /// ger kan vara bättre än så. Med det går det att välja bort de flesta av många mål utan att räkna ut vägen till dem.
    /// </summary>
    internal sealed class Survey
    {
        internal readonly int[] Cost, Marked, Steps;

        internal Survey(int tiles) => (Cost, Marked, Steps) = (new int[tiles], new int[tiles], new int[tiles]);

        internal bool Reaches(int tile) => Cost[tile] >= 0;
    }

    /// <summary>
    /// Fyller i genomgången från rutan from. Baklänges gäller den vägarna till from i stället. marked är rutorna som räknas i
    /// Marked, och from räknas med när den är en av dem.
    /// </summary>
    internal void Explore(TilePoint from, MoveClass move, bool backwards, bool[] marked, Survey survey)
    {
        int home = backwards ? 0 : _map.OccupantAt(from), width = _map.Width, height = _map.Height;
        byte[] steps = _map.Steps(move);
        var (cost, crossed, count) = (survey.Cost, survey.Marked, survey.Steps);
        System.Array.Fill(cost, -1);
        EmptyQueue();
        int start = _map.Index(from);
        (cost[start], crossed[start], count[start]) = (0, marked[start] ? 1 : 0, 0);
        Push(start, 0);

        while (_queued > 0)
        {
            int current = Pop();
            // En ruta som har fått en lägre kostnad ligger kvar i kön med den gamla också. Att gå igenom den igen ändrar inget.
            int cx = current % width, cy = current / width, reached = cost[current];
            // Baklänges är det rutan man kommer från som är målet för steget. Målet får vara stängt.
            int enter = steps[current] != 0 ? steps[current] : _map.StepCost(current, move);
            int open = 0;
            for (int d = 0; d < 8; d++)
            {
                int nx = cx + Dx[d], ny = cy + Dy[d];
                if ((uint)nx >= (uint)width || (uint)ny >= (uint)height) continue;
                int next = ny * width + nx;
                if (steps[next] == 0 && !(home != 0 && IsSameHouse(next, home, move))) continue;
                if (d < 4) open |= 1 << d;
                else if ((open & Corners[d - 4]) != Corners[d - 4]) continue;

                int step = backwards ? enter : steps[next] != 0 ? steps[next] : _map.StepCost(next, move);
                int g = reached + (d >= 4 ? Diagonal : Straight) * step;
                int marks = crossed[current] + (marked[next] ? 1 : 0), n = count[current] + 1;
                if (cost[next] < 0 || g < cost[next])
                {
                    (cost[next], crossed[next], count[next]) = (g, marks, n);
                    Push(next, g);
                }
                else if (g == cost[next] && (marks < crossed[next] || (marks == crossed[next] && n < count[next])))
                    (crossed[next], count[next]) = (marks, n);
            }
        }
    }
}
