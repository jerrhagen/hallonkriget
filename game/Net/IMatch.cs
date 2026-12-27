using System;
using Hallonkriget.Game.Ui;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;

namespace Hallonkriget.Game.Net;

/// <summary>
/// En match som spelscenen, vyn och gränssnittet kan köra: LocalMatch på den här datorn eller NetMatch
/// mot andra. De läser State och ger kommandon med Submit, och behöver inte veta vilken det är.
/// </summary>
public interface IMatch
{
    GameState State { get; }
    GameData Data { get; }

    /// <summary>Allt som har körts. Sparfilen är reprisen.</summary>
    Sim.Replay.Replay Replay { get; }

    /// <summary>Spelaren vid den här datorn. I multiplayer är det inte alltid 0.</summary>
    byte LocalPlayer { get; }

    /// <summary>Den vars ögon man ser matchen med när var och en bara ser det den ser (View/Eyesight), eller -1 för den som ser allt.</summary>
    int Viewer => LocalPlayer;

    /// <summary>Mot andra spelare går det inte att pausa, byta hastighet eller ladda ett sparat spel.</summary>
    bool IsNetwork { get; }

    /// <summary>0 är paus, 1 normal och 2 dubbel hastighet. Mot andra: 1 när spelet går och 0 när det står still, och går inte att ändra.</summary>
    int Speed { get; set; }

    /// <summary>Hur långt mot nästa tick vi har kommit, 0–1. Vyn ritar mittemellan.</summary>
    float Alpha { get; }

    /// <summary>Det spelaren behöver veta om förbindelsen just nu, till exempel "Väntar på Kalle", annars null.</summary>
    string? Notice { get; }

    /// <summary>Det som har hänt den egna gården hittills, för dagboken och slutet. Följer med från början också i ett laddat spel.</summary>
    MatchMemory Memory { get; }

    /// <summary>Efter varje tick.</summary>
    event Action? Ticked;

    /// <summary>Ett kommando från spelaren.</summary>
    void Submit(CommandType type, int a = 0, int b = 0, int c = 0);

    /// <summary>Kör de tick som hunnit gå. Anropas varje bildruta.</summary>
    void Update(double delta);

    /// <summary>
    /// Matchen som sparfil. Den skrivs av genast; att packa ihop den (det som kommer tillbaka) får göras på en annan tråd medan
    /// matchen fortsätter.
    /// </summary>
    Func<byte[]> Pack();
}
