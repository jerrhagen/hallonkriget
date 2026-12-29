using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.Net;
using Hallonkriget.Net;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Matcherna i samma hem, överst på plattans sida Flera spelare: en knapp för var och en, så att ingen behöver klistra in en rad.
/// HomeSearch letar så länge sidan syns.
/// </summary>
public partial class HomeMatches : VBoxContainer
{
    private const int Most = 3;

    private readonly HomeSearch _search;
    private readonly Action<Place> _join;
    private IReadOnlyList<Place>? _shown;
    private bool _named;

    /// <summary>Har spelaren skrivit ett namn? Utan det går det inte att vara med.</summary>
    public Func<bool> HasName { get; init; } = () => true;

    public HomeMatches(int port, Action<Place> join)
    {
        (_search, _join) = (new HomeSearch(port), join);
        AddThemeConstantOverride("separation", 8);
    }

    public override void _ExitTree() => _search.Dispose();

    public override void _Process(double delta)
    {
        _search.Update();
        if (_shown == _search.Found && _named == HasName()) return;
        (_shown, _named) = (_search.Found, HasName());
        this.Clear();
        if (_shown.Count == 0) AddChild(Style.Wrapped(Style.Small("Letar efter en match i samma hem. När någon har blivit värd syns den här."), Phone.IsOn ? 0 : 540));
        foreach (var place in _shown.Take(Most))
        {
            // Vad värden heter vet man först i lobbyn. Adressen behövs bara när det finns flera att välja på.
            string name = _shown.Count == 1 ? "Det finns en match i samma hem." : $"En match i samma hem, på {place}.";
            var go = MenuParts.Button("Gå med");
            (go.CustomMinimumSize, go.SizeFlagsHorizontal, go.Disabled) = (new Vector2(170, Phone.Tall(44)), SizeFlags.ShrinkEnd, !_named);
            var line = Style.Text(_named ? name : $"{name} Skriv ditt namn först.");
            line.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            AddChild(new HBoxContainer().With(line.Fill(), go.OnPress(() => _join(place))));
        }
    }
}
