using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Hallonkriget.Game.Ui;

/// <summary>Texten som ligger över kartan: vad som kommer av sig självt, och vad det gömda (View/Gomt/) inte får lägga sig på.</summary>
public partial class Hud
{
    /// <summary>Rådgivarens bubbla medan han säger något, eller null. Sätts av gården.</summary>
    public System.Func<Rect2?>? Bubble;

    /// <summary>Lapparna som kommer av sig själva och går igen, med vem som har skrivit dem.</summary>
    public IEnumerable<(string Name, Rect2 At)> Papers
    {
        get
        {
            if (!_overMap.IsVisibleInTree()) yield break;
            if (_alarms.Visible) yield return ("larm", _alarms.GetGlobalRect());
            if (_narrator.Visible) yield return ("berättaren", _narrator.GetGlobalRect());
            if (_notice.Visible) yield return ("besked", _notice.GetGlobalRect());
            if (Bubble?.Invoke() is { } said) yield return ("rådgivaren", said);
        }
    }

    /// <summary>Hur bråttom det är med det som står på en av lapparna. Sätts av gården för rådgivarens del.</summary>
    public Weight WeightOf(string paper) => paper switch { "berättaren" => _narrator.Shown, "rådgivaren" => BubbleWeight?.Invoke() ?? Weight.News, "larm" => Weight.Alarm, _ => Weight.News };

    public System.Func<Weight>? BubbleWeight;

    /// <summary>Det som står i bubblan nu.</summary>
    public System.Func<string>? BubbleText;

    /// <summary>Finns det något att läsa just nu: en lapp, loggen, en ruta, Gårdsboken eller menyn?</summary>
    public bool HasWords => Blocked || Reading || IsOpening || NewsOpen || Card.Visible || MapOpen || Papers.Any();

    /// <summary>Har spelaren något valt eller ett verktyg i handen, eller lådan framme på en telefon?</summary>
    public bool HasHandsFull => Tools.Current != MapTools.Tool.None || SelectedBuilding >= 0 || SelectedPerson is not null || ScoutSelected || _selectedGroups.Count > 0 || Phone.IsOn && DrawerOpen;

    /// <summary>Huset eller personen vars sida ligger uppe, eller null.</summary>
    public object? Opened => !DrawerOpen ? null : SelectedBuilding >= 0 ? SelectedBuilding : SelectedPerson;

    /// <summary>Det som täcker kartan just nu, i skärmens enheter: raden överst, lapparna, knapparna, porträttet och bubblan.</summary>
    public IEnumerable<Rect2> OverMap => _overMap.GetChildren().OfType<Control>().Where(c => c != Hand).Append(Card).Where(c => c.Visible).Select(c => c.GetGlobalRect())
        .Concat(Hand?.Taken ?? Enumerable.Empty<Rect2>()).Concat(Taken?.Invoke() ?? Enumerable.Empty<Rect2>());

    /// <summary>Raderna i loggen, också de som bara står där.</summary>
    public IReadOnlyList<NewsItem> News => _narrator.News;
}
