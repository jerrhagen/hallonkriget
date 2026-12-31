using System;
using System.Linq;
using Godot;
using Hallonkriget.Game.View;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Algot eller Holger och den egna stugan: knappen Hem bland hans andra knappar (HeroTricks), på en dator också V, och raden i
/// arméfliken medan han går hem eller vilar. Då är han inte med i någon grupp, och utan raden ser det ut som om han är borta.
///
/// Knappen ger samma order som ett högerklick på stugans dörr. På ett slagfält finns ingen stuga, och då finns varken knappen eller raden.
/// </summary>
public sealed class HeroHome
{
    public const Key Key = Godot.Key.V;

    private readonly Hud _hud;

    public HeroHome(Hud hud) => _hud = hud;

    private Person? Hero => _hud.State.People.FirstOrDefault(p => p.Owner == _hud.Me && p.Unit >= 0 && _hud.Data.Units[p.Unit].Hero);
    private Building? House => _hud.MyBuildings.FirstOrDefault(b => !b.Def.Buildable && b.Def.IsStorage);
    private string Name => Catalog.HeroName(_hud.Data, _hud.Faction);

    // ---- Knappen ----

    /// <summary>Gruppen han är ensam i, när han är ute och har ett hem att gå till.</summary>
    private Group? Sendable => House is { IsTaken: false } && _hud.State.HeroOf(_hud.Me) is { Group: >= 0 } hero ? _hud.State.Groups[hero.Group] : null;

    /// <summary>Är han på väg hem, också med en order som väntar i paus?</summary>
    private bool IsGoing(Group g) => _hud.Waiting.GoesTo(g) is { } to && House is { } home && Math.Max(Math.Abs(to.X - home.Entrance.X), Math.Abs(to.Y - home.Entrance.Y)) <= _hud.Data.Heroes.HomeRadius;

    /// <summary>Är han redan där, och ingen har skickat honom därifrån?</summary>
    private bool IsThere(Group g) => _hud.State.HeroOf(_hud.Me) is { } hero && _hud.State.IsAtHome(hero) && _hud.Waiting.GoesTo(g) is null && g.Order == GroupOrder.Idle;

    private bool IsOutOfShots => _hud.State.HeroOf(_hud.Me) is { Shots: 0 } hero && _hud.State.TowerOf(hero) is null;

    /// <summary>Det han har som är tomt och fylls hemma: termosen. Null när inget är det.</summary>
    private HeroTrick? Emptied => _hud.Data.Heroes.Abilities.FirstOrDefault(t => t.Faction == _hud.Faction && t.FillAtHome && _hud.State.CanUseAbility(_hud.Me, t.Index) == TrickAnswer.Empty);

    /// <summary>Det som står på knappen: Hem, eller det han behöver göra där.</summary>
    private string Caption(Group? g) => g is not null && IsThere(g) ? IsOutOfShots ? "Laddar" : "Hemma" : IsOutOfShots ? "Ladda om" : Emptied is not null ? "Fyll på" : "Hem";

    private void Explain(Card c)
    {
        string home = House is { } house ? NarratorLines.Small(house.Def.Name) : "stugan";
        c.Title("Hem" + (Tablet.IsOn ? "" : $" ({Key})")).Line($"{Name} går till {home}. Där laddar han om och blir pigg igen.");
        if (House is not { IsTaken: false }) c.Line($"{NarratorLines.Capital(home)} är inte vår just nu.", Style.Red);
        else if (Sendable is { } g && IsThere(g)) c.Line($"{Name} är redan hemma.", Style.Red);
        if (IsOutOfShots) c.Line("Slut på skott.", Style.Red);
        if (Emptied is { } t) c.Line($"{t.Name} är tom.", Style.Red);
    }

    public IconButton Button(Vector2 size, float icon)
    {
        var b = new IconButton(Icons.Symbol("hem"), size.Y, Style.BigButton) { IconSize = icon, CaptionDim = 0.85f, CustomMinimumSize = size, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter }.OnPress(Go);
        b.KeyName = Key.ToString();
        _hud.Card.Explain(b, Explain);
        Refresh(b);
        return b;
    }

    public void Refresh(IconButton b)
    {
        var g = Sendable;
        b.Caption = Caption(g);
        b.Disabled = g is null || IsThere(g);
        b.SetChosen(g is not null && IsGoing(g));
    }

    /// <summary>Skickar hem honom, och ingen av dem som är valda med honom.</summary>
    public void Go()
    {
        if (Sendable is not { } g || House is not { } home || IsThere(g)) return;
        _hud.Tools.Send(g, home.Entrance);
        // På telefonen ligger rutan mitt i striden, som för egenskaperna.
        if (Phone.IsOn) _hud.Card.PutAway();
    }

    // ---- När han vilar ----

    /// <summary>Han som har gett upp, medan han går hem eller vilar.</summary>
    public Person? Away => !_hud.IsField && Hero is { Job: PersonJob.ToHome or PersonJob.Resting } p ? p : null;

    /// <summary>Raden om honom: "Vilar, 2 min kvar".</summary>
    public static string Says(Person p) => p.Job == PersonJob.Resting ? $"Vilar, {RecipeRow.Short(p.Timer)} kvar" : "Går hem";

    public static string Icon(Person p) => Icons.Symbol(p.Job == PersonJob.Resting ? "sang" : "ga");

    /// <summary>Visar huset där han ligger, eller honom på vägen dit, med en skylt om vad han gör.</summary>
    public void Show(Person p)
    {
        TilePoint at = p.Job == PersonJob.Resting && House is { } home ? home.Entrance : p.Tile;
        _hud.LookAt(WorldView.TileCenter(at));
        // Med fingrarna lägger sig rutan annars över huset man ville se.
        if (Tablet.Fingers) _hud.Card.PutAway();
        _hud.PlaceWatch.Show(new PlaceWatch.Sign(p.Id, at, Icon(p), Style.PaperLight) { Text = p.Job == PersonJob.Resting ? "Vilar här" : Says(p) });
    }

    public void Explain(Person p, Card c) => c.Title(Name).Line(PersonTexts.Doing(_hud.State, p)).Line(p.Job == PersonJob.Resting && House is { } home ? $"Klicka för att se {NarratorLines.Small(home.Def.Name)}." : "Klicka för att se honom på kartan.");
}
