using Godot;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.View;

/// <summary>Något att titta på. Up är sant för det som är på himlen: då lyfter den som står stilla blicken.</summary>
public readonly record struct Sight(Vector2 At, bool Up);

/// <summary>Det en ledig person har för sig: var hen står i världen, rörelsen om det är en egen, och åt vilket håll (-1, 1, eller 0 som hen går).</summary>
public sealed record Pastime(Vector2 At, string? Motion = null, int Look = 0);

/// <summary>
/// En gömd sak. Den lever i vyn och läser bara tillståndet: inget av det den gör får synas i spelets regler, i reprisen eller
/// hos den man spelar mot. När den händer bestäms av matchens frö och ticket (Secrets.Dice), eller av vad spelaren tittar och
/// klickar på. Listan står i docs/gomt.md.
/// </summary>
public abstract class Secret
{
    protected const float T = WorldView.Tile;
    protected const int Second = GameState.TicksPerSecond, Minute = 60 * Second;

    protected Secret(Secrets all) => All = all;

    protected Secrets All { get; }
    protected WorldView World => All.World;
    protected GameState State => All.State;
    protected GameMap Map => All.State.Map;
    protected int Now => All.State.TickCount;

    /// <summary>Namnet på kommandoraden: --gomt=alg.</summary>
    public abstract string Name { get; }

    /// <summary>Efter varje tick.</summary>
    public virtual void Tick() { }

    /// <summary>Varje bildruta. seconds är speltid och står still i paus.</summary>
    public virtual void Show(float seconds) { }

    /// <summary>Ett klick på kartan, utan verktyg i handen. Huset under musen öppnas ändå.</summary>
    public virtual void Click(Vector2 at) { }

    /// <summary>Raden vid musen: en nyckel i vid i data/gomt.json, eller null.</summary>
    public virtual string? HintAt(Vector2 at) => null;

    /// <summary>Det den som står på from ser och måste titta på. fights: hen slåss, och då ska det mer till.</summary>
    public virtual Sight? SightFrom(Vector2 from, bool fights) => null;

    /// <summary>Texten den visar just nu, i bild, eller null. Det som står på en vimpel räknas också.</summary>
    public virtual Rect2? Words => null;

    /// <summary>Var det som folk på gården vinkar åt är just nu, eller null.</summary>
    public virtual Vector2? Greeted => null;

    /// <summary>Får det att hända nu, mitt i bilden. För skärmbilder, filmer och prov.</summary>
    public virtual void Force() { }
}
