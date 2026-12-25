using System;
using System.Collections.Generic;
using System.Linq;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game;

/// <summary>
/// Förbanden med djur och hjul från alla håll, i den riktiga simuleringen:
///
///     res://Scenes/Stridsprov.tscn -- --visa=nya_runt      vart och ett går varv på varv i en fyrkant, så att de syns åt alla håll och i svängarna
///                                     --visa=nya_lodrat    Torpet nerifrån mot Storgården uppifrån, så att de slår och skjuter rakt upp och rakt ner
/// </summary>
public partial class Stridsprov
{
    private sealed record Lap(Group Group, TilePoint[] Corners)
    {
        public int Next { get; set; }
    }

    private readonly List<Lap> _laps = new();

    private bool Around(string scene)
    {
        switch (scene)
        {
            case "nya_runt":
                // Alla på samma sida, annars börjar de slåss. Var och en börjar i sitt eget hörn, så att alla håll syns på en gång.
                (string Unit, int Count)[] units =
                {
                    ("rosa", 1), ("vedkatapulten", 1), ("angpiskan", 1), ("honschocktruppen", 4), ("flaskkavalleriet", 2), ("cykelkaren", 2), ("traktorn", 1), ("hoskrindan", 1),
                };
                for (int i = 0; i < units.Length; i++)
                {
                    var at = At(-6 + i % 4 * 3, i < 4 ? -3 : 1);
                    var corners = new[] { at, new TilePoint(at.X + 2, at.Y), new TilePoint(at.X + 2, at.Y + 2), new TilePoint(at.X, at.Y + 2) };
                    int first = (i + i / 4 * 2) % 4;
                    var (unit, count) = units[i];
                    _laps.Add(new Lap(Squad(0, unit, count, corners[first], (first * 2 + 2) % 8, Math.Min(count, 2)), corners) { Next = (first + 1) % 4 });
                }
                Fuel();
                return true;
            case "nya_lodrat":
                Meet(new()
                {
                    Squad(0, "rosa", 1, At(-4, 3), North, 1), Squad(0, "vedkatapulten", 1, At(-1, 4), North, 1), Squad(0, "angpiskan", 1, At(1, 3), North, 1), Squad(0, "honschocktruppen", 6, At(4, 3), North, 3),
                }, new()
                {
                    Squad(1, "flaskkavalleriet", 3, At(-4, -3), South, 3), Squad(1, "cykelkaren", 4, At(-1, -3), South, 4), Squad(1, "traktorn", 1, At(1, -3), South, 1), Squad(1, "hoskrindan", 1, At(4, -4), South, 1),
                });
                Fuel();
                return true;
        }
        return false;
    }

    private void Fuel()
    {
        foreach (var p in State.People.Where(p => p.Unit >= 0 && Data.Units[p.Unit].Fuel is not null)) Set(p, nameof(Person.Fuel), 6000);
    }

    /// <summary>Den som är framme i ett hörn får gå till nästa.</summary>
    private void OrderLaps()
    {
        foreach (var lap in _laps)
        {
            var goal = lap.Corners[lap.Next];
            var first = State.People.FirstOrDefault(p => p.Group == lap.Group.Id);
            if (first is null) continue;
            if (Math.Abs(first.Tile.X - goal.X) + Math.Abs(first.Tile.Y - goal.Y) <= 0) lap.Next = (lap.Next + 1) % 4;
            else if (lap.Group.Order == GroupOrder.Move) continue;
            Call(State, "MoveGroup", lap.Group.Owner, lap.Group.Id, lap.Corners[lap.Next]);
        }
    }
}
