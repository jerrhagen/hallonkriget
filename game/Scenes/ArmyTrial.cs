using System.Linq;
using System.Reflection;
using Godot;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game;

/// <summary>
/// En armé att prova arméfliken och orderna vid tummen med, utan att vänta på logen (stegen trupp och valda i Regi.cs):
/// --klicka="trupp:rafsbrigaden,8,30,20;trupp:rafsbrigaden,6,36,20,1;f400,200;valda;slut". Enheten, hur många, rutan och vems (den egna gårdens om
/// inget sägs). valda skriver vad som är valt och om lådan är ute.
/// </summary>
public static class ArmyTrial
{
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

    public static void Do(string step)
    {
        if (Gard.Open is not { } farm) return;
        var state = farm.Match.State;
        if (step == "valda")
        {
            var groups = farm.SelectedGroups.Select(id => state.Groups[id]).Select(g => $"{g.Members.Count} {state.Data.Units[g.Unit].Id} ({g.Order} {g.Anchor.X},{g.Anchor.Y})").ToList();
            GD.Print($"Valda: {(groups.Count == 0 ? "ingen" : string.Join(", ", groups))}. Lådan är {(farm.DrawerOpen ? "ute" : "inne")}.");
            return;
        }
        var parts = step["trupp:".Length..].Split(',');
        var unit = state.Data.Unit(parts[0]);
        int owner = parts.Length > 4 ? int.Parse(parts[4]) : farm.Match.LocalPlayer, count = int.Parse(parts[1]);
        var group = typeof(GameState).GetMethod("NewGroupForTest", Hidden)!.Invoke(state, new object[] { (byte)owner, unit, new TilePoint(int.Parse(parts[2]), int.Parse(parts[3])), 4, System.Math.Min(count, 5) })!;
        for (int i = 0; i < count; i++) typeof(GameState).GetMethod("SpawnSoldierIn", Hidden)!.Invoke(state, new[] { group, unit });
    }
}
