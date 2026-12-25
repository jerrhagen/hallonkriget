using System;
using System.Collections.Generic;
using System.Linq;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game;

/// <summary>
/// Folk som märker vad som händer (Notices och PersonView.Marker.cs):
///
///     --visa=marker_regn       en skur drar över folket från båda gårdarna: några står, och några går förbi
///     --visa=marker_strid      tre mot tre (--zoom=1.55 --flytta=1.5,0) med folk från båda gårdarna runt omkring, tills den ena sidan går hem
///     --visa=marker_taget      grannen tar boden medan folket ser på (--zoom=1.4 --flytta=3,-2.2)
///
/// --smasaker skriver ut varje gest. Bygget som blir färdigt finns i Vyprov (--scen=bygge).
/// </summary>
public partial class Stridsprov
{
    private bool _showers;
    private readonly List<(Person Who, TilePoint A, TilePoint B)> _passers = new();

    private bool NoticeScene(string name)
    {
        if (!name.StartsWith("marker_")) return false;
        Ground(Terrain.Meadow, -14, -9, 14, 9);
        switch (name)
        {
            case "marker_regn":
                _showers = true;
                Daylight.FixedRain = 0;
                Bystander(0, -2, -1, "bagare");
                Bystander(0, -1, 0, "ladugardspiga");
                Bystander(0, 0, -1);
                Bystander(1, 1, 0);
                Bystander(1, 1, -1, "kokerska");
                Bystander(1, 2, 0, "smed");
                PassBy(0, -5, 1, 5, 1);
                PassBy(1, 5, 1, -5, 1);
                break;
            case "marker_strid":
                Duel(("rafsbrigaden", 3, 3), ("rafsbrigaden", 3, 3), mood: 45);
                // Närmare än så, och den som vinner ger sig på dem också
                Bystander(0, -1, -1, "kokerska");
                Bystander(0, -1, 1);
                Bystander(0, -2, 0, "bagare");
                Bystander(1, 4, -1, "smed");
                Bystander(1, 5, 0, "kokerska");
                Bystander(1, 4, 1);
                PassBy(0, -5, -2, 6, -2);
                break;
            case "marker_taget":
                Capture(taker: 1);
                // Ett par rutor bort: den som står i vägen för soldaterna blir hemjagad
                Bystander(0, 4, -3, "kokerska");
                Bystander(0, 5, -2);
                Bystander(0, -5, -2, "smed");
                break;
            default: return false;
        }
        return true;
    }

    /// <summary>En hantlangare, eller någon med ett yrke som inte har något hus att arbeta i. Bärarna på Torpet skulle ha gett sig av efter varor.</summary>
    private Person Bystander(byte owner, int x, int y, string trade = "")
    {
        var role = trade switch { "" => PersonRole.Laborer, "barare" => PersonRole.Carrier, _ => PersonRole.Worker };
        var p = (Person)Call(State, "SpawnPerson", owner, role, At(x, y), role == PersonRole.Worker ? trade : "")!;
        Set(p, nameof(Person.Mood), 90);
        return p;
    }

    /// <summary>En dräng som går fram och tillbaka, som till ett förråd.</summary>
    private void PassBy(byte owner, int x, int y, int x2, int y2) => _passers.Add((Bystander(owner, x, y, "barare"), At(x, y), At(x2, y2)));

    private void PlayNotices()
    {
        foreach (var (who, a, b) in _passers)
            if (who.Job == PersonJob.Idle && !who.IsMoving) Call(State, "WalkTo", who, who.Tile == a ? b : a);
        if (!_showers) return;
        // Fyra sekunder sol, en skur som växer och drar förbi på arton, och sedan torrt
        float t = State.TickCount / (float)GameState.TicksPerSecond;
        Daylight.FixedRain = 0.85f * Math.Clamp((t - 4) / 4, 0, 1) * Math.Clamp((22 - t) / 3, 0, 1);
    }
}
