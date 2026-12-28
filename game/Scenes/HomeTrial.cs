using System.Linq;
using System.Reflection;
using Godot;
using Hallonkriget.Game.Ui;
using Hallonkriget.Sim;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game;

/// <summary>
/// Algot eller Holger som går hem, för en bild eller ett prov (stegen gubben i Regi.cs). Till exempel med --snabbstart --spola=1:
/// --klicka="@30,20;gubben:tom;gubben;gubben:hem;t40;gubben;gubben:slut;gubben;t60;gubben;t190;gubben;slut". Sist ska han stå hemma igen.
/// </summary>
public static class HomeTrial
{
    public static void Do(string step)
    {
        if (Gard.Open is not { } farm) return;
        var state = farm.Match.State;
        var home = farm.Home;
        if (state.People.FirstOrDefault(p => p.Owner == farm.Match.LocalPlayer && p.Unit >= 0 && state.Data.Units[p.Unit].Hero) is not { } hero) return;
        switch (step)
        {
            case "gubben:tom": Set(hero, nameof(Person.Shots), 0); break;
            case "gubben:hem": home.Go(); break;
            case "gubben:slut": typeof(GameState).GetMethod("GiveUp", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(state, new object[] { hero }); break;
            default:
                var button = home.Button(Vector2.One * 58, 34);
                GD.Print($"Gubben: {hero.Job} på {hero.Tile.X},{hero.Tile.Y}, {hero.Shots} skott. Knappen: {button.Caption}{(button.Disabled ? ", går inte" : button.ButtonPressed ? ", på väg" : "")}. Raden: {(home.Away is { } away ? HeroHome.Says(away) : "ingen")}");
                button.Free();
                break;
        }
    }

    private static void Set(object on, string name, object to) => on.GetType().GetProperty(name)!.SetValue(on, to);
}
