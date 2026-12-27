using System;
using System.Collections.Generic;
using Godot;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// En sida i panelen. Kontrollerna byggs bara om när Shape ändras (ett annat hus, en ny grupp). Tal,
/// mätare och lås uppdateras på plats av det som lagts in med Live, så att en knapp aldrig byts ut
/// under muspekaren.
/// </summary>
public abstract partial class Page : VBoxContainer
{
    protected readonly Hud Hud;
    private readonly List<Action> _live = new();
    private string? _shape;
    private float _finger;

    protected Page(Hud hud)
    {
        Hud = hud;
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        AddThemeConstantOverride("separation", 8);
    }

    /// <summary>Det som avgör vilka kontroller sidan har.</summary>
    protected abstract string Shape();

    protected abstract void Build();

    /// <summary>Bygg om vid nästa uppdatering, när matchen har bytts ut.</summary>
    public void Reset() => _shape = null;

    public void Refresh()
    {
        string shape = Shape();
        // På telefonen är knapparna olika höga med olika storlek på gränssnittet. På en dator är det alltid noll.
        float finger = Phone.Tall(0);
        if (shape != _shape || finger != _finger)
        {
            (_shape, _finger) = (shape, finger);
            _live.Clear();
            this.Clear();
            Build();
        }
        foreach (var update in _live) update();
    }

    /// <summary>Körs vid varje uppdatering, fem gånger i sekunden.</summary>
    protected void Live(Action update) => _live.Add(update);

    protected static GridContainer Grid(int columns) => new() { Columns = columns };

    protected static HBoxContainer Row(int separation = 4)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", separation);
        return row;
    }
}
