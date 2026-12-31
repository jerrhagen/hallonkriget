using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.Net;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.People;
using Hallonkriget.Sim.Places;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Knapparna för det Algot och Holger kan göra: egenskaperna och saken i fickan (sim/Military/GameState.Tricks.cs). De ligger i
/// arméfliken när gubben är vald, med fingrarna vid tummen (HandBar), och på Z, X och C. Går en inte att använda står det på knappen
/// vad som fattas.
///
/// Raden läses ur reglerna: en egenskap som inte är byggd finns inte där, och utan platser på kartan finns ingen ficka.
/// </summary>
public sealed class HeroTricks
{
    /// <summary>Tangenterna, i knapparnas ordning. Fickan har alltid den sista.</summary>
    public static readonly Key[] Keys = { Key.Z, Key.X, Key.C };

    /// <summary>Så länge står det på knappen att den inte tog på någon, i tusendelar.</summary>
    private const ulong MissedMs = 2500;

    /// <summary>Kortare namn, som får plats på en knapp.</summary>
    private static readonly Dictionary<string, string> Short = new() { ["rokt_abborre"] = "Abborren", ["smallare"] = "Smällarna" };

    /// <summary>En knapp. Index är platsen i HeroRules.Abilities, eller -1 för fickan, som har olika saker.</summary>
    public readonly record struct Slot(int Index)
    {
        public bool IsPocket => Index < 0;
    }

    private readonly Hud _hud;
    private readonly HashSet<Slot> _given = new();
    private readonly Dictionary<Slot, ulong> _missed = new();
    private IMatch? _match;

    public HeroTricks(Hud hud) => _hud = hud;

    private GameState State => _hud.State;
    private HeroRules Rules => _hud.Data.Heroes;

    /// <summary>Efter Waiting.Attach: den ska ha räknat bort det som har körts innan vi frågar.</summary>
    public void Attach(IMatch match)
    {
        if (_match is not null) _match.Ticked -= OnTick;
        _match = match;
        _given.Clear();
        _missed.Clear();
        Slots = Rules.Abilities.Where(t => t.Faction == _hud.Faction).Select(t => new Slot(t.Index)).ToList();
        if (match.State.Places.Count > 0) Slots.Add(new Slot(-1));
        match.Ticked += OnTick;
    }

    /// <summary>Knapparna i den här matchen, alltid lika många.</summary>
    public List<Slot> Slots { get; private set; } = new();

    /// <summary>Knappen som musen eller fingret är på: då visar kartan hur långt den når.</summary>
    public Slot? Pointed { get; private set; }

    // ---- Läget ----

    /// <summary>Det knappen gör just nu, eller null när fickan är tom.</summary>
    public HeroTrick? TrickOf(Slot slot) =>
        !slot.IsPocket ? Rules.Abilities[slot.Index] : State.Players[_hud.Me].Pocket is >= 0 and var thing ? Rules.Pocket[thing] : null;

    private TrickAnswer AnswerOf(Slot slot) => slot.IsPocket ? State.CanUsePocket(_hud.Me) : State.CanUseAbility(_hud.Me, slot.Index);

    private static string NameOf(HeroTrick trick) => Short.GetValueOrDefault(trick.Id, trick.Name);

    /// <summary>Det som står på knappen: namnet, eller vad som fattas.</summary>
    private string CaptionOf(Slot slot)
    {
        if (TrickOf(slot) is not { } trick) return "Tom ficka";
        return AnswerOf(slot) switch
        {
            TrickAnswer.Cooling => $"{SecondsLeft(slot)} s",
            TrickAnswer.Empty => _hud.IsField ? "Använd" : "Fylls hemma",
            TrickAnswer.CannotPay => $"Fattas {Lacks(trick)}",
            TrickAnswer.HeroAway => "Vilar",
            TrickAnswer.FoeTooNear => "Fiende intill",
            TrickAnswer.InLine => "På led",
            TrickAnswer.NobodyNear when _missed.TryGetValue(slot, out ulong at) && Time.GetTicksMsec() - at < MissedMs => NoUse(trick),
            // Att ingen är nära är det vanliga: då står namnet kvar, och ett tryck säger varför knappen är blek.
            _ => NameOf(trick),
        };
    }

    /// <summary>Varför den inte gör någon nytta här och nu, kort nog för knappen.</summary>
    private static string NoUse(HeroTrick trick) => trick.Kind switch { TrickKind.Eat => "Inte trött", TrickKind.Cheer => "Ingen är trött", _ => "Ingen nära" };

    private int SecondsLeft(Slot slot) => (State.AbilityTicksLeft(_hud.Me, slot.Index) + GameState.TicksPerSecond - 1) / GameState.TicksPerSecond;

    /// <summary>Den första varan som förrådet har för lite av.</summary>
    private string Lacks(HeroTrick trick) =>
        trick.Cost.Where(c => _hud.InStorage(c.Good) < c.Count).Select(c => _hud.Data.Goods[c.Good].Name.ToLowerInvariant()).FirstOrDefault("varor");

    private string CostOf(HeroTrick trick) => string.Join(" och ", trick.Cost.Select(c => PersonTexts.Amount(_hud.Data.Goods[c.Good], c.Count)));

    private void Explain(Slot slot, Card c)
    {
        string key = Tablet.IsOn ? "" : $" ({Keys[KeyOf(slot)]})", hero = Catalog.HeroName(_hud.Data, _hud.Faction);
        if (TrickOf(slot) is not { } trick)
        {
            c.Title("Fickan" + key).Line($"Tom. {hero} får något i fickan om han står vid en av våra platser när den ger sin gåva.");
            return;
        }
        c.Title(trick.Name + key).Line(Describe(trick, hero, _hud.State.OnField(trick.Mood)));
        if (slot.IsPocket || _hud.IsField && (trick.FillAtHome || trick.Cost.Length > 0)) c.Line("Räcker en gång.");
        else if (trick.FillAtHome) c.Line($"Räcker en gång. Fylls på hemma och kostar {CostOf(trick)}.");
        else if (trick.Cost.Length > 0) c.Line($"Kostar {CostOf(trick)}.");
        else if (trick.CooldownTicks > 0) c.Line($"Går att använda var {trick.CooldownTicks / GameState.TicksPerSecond}:e sekund.");
        switch (AnswerOf(slot))
        {
            case TrickAnswer.Cooling: c.Line($"{NarratorLines.Capital(GroupStatus.Seconds(SecondsLeft(slot)))} kvar.", Style.Red); break;
            case TrickAnswer.Empty: c.Line(_hud.IsField ? "Är redan använd." : $"Tom. {hero} behöver gå hem.", Style.Red); break;
            case TrickAnswer.CannotPay: c.Line($"Det fattas {Lacks(trick)} i förrådet.", Style.Red); break;
            case TrickAnswer.HeroAway: c.Line(_hud.IsField ? $"{hero} har gett upp." : $"{hero} är hemma och vilar.", Style.Red); break;
            case TrickAnswer.NobodyNear: c.Line(NoUseInWords(trick, hero), Style.Red); break;
            case TrickAnswer.FoeTooNear: c.Line("En fiende står intill och skulle välta den.", Style.Red); break;
            case TrickAnswer.InLine: c.Line($"{hero} står på led för grannens skolklocka.", Style.Red); break;
        }
    }

    private static string NoUseInWords(HeroTrick t, string hero) => t.Kind switch
    {
        TrickKind.LineUp => "Ingen av grannens soldater är så nära.",
        TrickKind.Charge => "Ingen av vårt folk har en fiende att storma mot.",
        TrickKind.Cheer => "Ingen så nära är trött.",
        TrickKind.Eat => $"{hero} är inte trött.",
        TrickKind.Scare => "Det finns ingen att skrämma så nära.",
        _ => "Ingen av vårt folk är så nära.",
    };

    private static string Describe(HeroTrick t, string hero, int mood)
    {
        string near = $"inom {NarratorLines.Word(t.Radius)} rutor", time = $"{(t.Ticks / GameState.TicksPerSecond is <= 12 and var few ? NarratorLines.Word(few) : t.Ticks / GameState.TicksPerSecond)} sekunder";
        return t.Kind switch
        {
            TrickKind.LineUp => $"Grannens soldater {near} slutar slåss och ställer upp på led i {time}. Under tiden slår vårt folk fritt. Gäss och höns bryr sig inte.",
            TrickKind.Sling => $"{hero} bygger en stor mangel på stället. Den skjuter ut vedträn på soldater {near} i {time}, eller tills någon välter den.",
            TrickKind.Charge => $"Vårt folk {near} stormar, och ingen blir andfådd efteråt. Major och hundarna springer med.",
            TrickKind.Cheer => $"Vårt folk {near} får {mood} i humör.",
            TrickKind.Eat => $"{hero} får {mood} i humör.",
            TrickKind.Scare => $"Djuren {near} blir skrämda, och den som stormar stannar.",
            _ => $"Vårt folk {near} går fortare i {time}.",
        };
    }

    // ---- Att använda ----

    public void Use(Slot slot)
    {
        if (AnswerOf(slot) != TrickAnswer.Ready || _hud.Waiting.IsUsing(slot)) return;
        _missed.Remove(slot);
        _hud.Submit(slot.IsPocket ? CommandType.UsePocket : CommandType.UseAbility, Math.Max(0, slot.Index));
        if (!_hud.IsReplay) _given.Add(slot);
        // På telefonen ligger rutan mitt i striden, och skolklockan räcker i sju sekunder. Där kommer den när knappen inte går, och när man håller kvar.
        if (Phone.IsOn) _hud.Card.PutAway();
    }

    private int KeyOf(Slot slot) => slot.IsPocket ? Keys.Length - 1 : Slots.IndexOf(slot);

    /// <summary>En tangent. Är gubben inte vald syns inte knappen, så det som fattas står ovanför honom i stället.</summary>
    public void Press(Key key)
    {
        if (_hud.IsReplay || Slots.FindIndex(s => Keys[KeyOf(s)] == key) is not (>= 0 and var i) || State.HeroOf(_hud.Me) is not { } hero) return;
        var slot = Slots[i];
        if (AnswerOf(slot) == TrickAnswer.Ready) Use(slot);
        else
        {
            Refuse(slot);
            Tell(slot, hero);
        }
    }

    /// <summary>Ett tryck på en knapp som inte gör någon nytta just nu: skälet står på den en stund.</summary>
    private void Refuse(Slot slot)
    {
        if (AnswerOf(slot) == TrickAnswer.NobodyNear) _missed[slot] = Time.GetTicksMsec();
    }

    private void Tell(Slot slot, Person hero) =>
        _hud.PlaceWatch.Show(new PlaceWatch.Sign(hero.Id, hero.Tile, TrickOf(slot) is { } t ? PlaceArt.Icon(_hud.Data, t) : "", Style.PaperLight) { Text = CaptionOf(slot) });

    /// <summary>Den som inte tog på någon kostar inget och ger ingen händelse. Då står det på knappen en stund.</summary>
    private void OnTick()
    {
        if (_given.Count == 0) return;
        foreach (var slot in _given.Where(s => !_hud.Waiting.IsUsing(s)).ToList())
        {
            _given.Remove(slot);
            var kind = slot.IsPocket ? GameEventKind.PocketUsed : GameEventKind.AbilityUsed;
            if (State.Events.Any(e => e.Kind == kind && e.Player == _hud.Me && (slot.IsPocket || e.Trick == slot.Index))) continue;
            _missed[slot] = Time.GetTicksMsec();
            if (!_hud.HeroSelected && State.HeroOf(_hud.Me) is { } hero) Tell(slot, hero);
        }
    }

    // ---- Knapparna ----

    public IconButton Button(Slot slot, Vector2 size, float icon)
    {
        var b = new IconButton(null, size.Y, Style.BigButton) { IconSize = icon, CaptionDim = 0.85f, CustomMinimumSize = size, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter }.OnPress(() => Use(slot));
        b.KeyName = Keys[KeyOf(slot)].ToString();
        _hud.Card.Explain(b, c => Explain(slot, c));
        // En avstängd knapp svarar inte på tryck, men den får veta om dem.
        b.GuiInput += e => { if (b.Disabled && e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true }) Refuse(slot); };
        b.TreeExiting += () => { if (Pointed == slot) Pointed = null; };
        Refresh(b, slot);
        return b;
    }

    public void Refresh(IconButton b, Slot slot)
    {
        var trick = TrickOf(slot);
        b.Path = trick is null ? null : PlaceArt.Icon(_hud.Data, trick);
        b.Caption = CaptionOf(slot);
        b.Disabled = AnswerOf(slot) != TrickAnswer.Ready;
        b.SetChosen(_hud.Waiting.IsUsing(slot));
        // Ett finger som håller på knappen räknas också som att peka, och ringen ligger kvar lika länge som rutan när det lyfts (Fingers).
        bool on = b.IsVisibleInTree() && b.IsHovered();
        if (on) Pointed = slot;
        else if (Pointed == slot) Pointed = null;
    }
}
