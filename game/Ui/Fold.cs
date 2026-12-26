using System;
using Godot;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// En lapp uppe till höger som på en telefon är en enda rad: det som gäller just nu. Ett tryck fäller ut hela lappen en stund, och först
/// då gör ett tryck till det som ett klick gör på en dator. En liten pil i lappens kant säger att det finns mer.
///
/// På en dator och en platta är lappen alltid utfälld, och då finns inget som räknar tiden: bara telefonen får en nod i trädet.
/// </summary>
internal sealed partial class Fold
{
    /// <summary>Så länge är lappen utfälld efter det senaste trycket, i sekunder.</summary>
    private const double OpenSeconds = 10;

    private readonly Action _refresh;
    private double _left;

    private Fold(Action refresh) => _refresh = refresh;

    /// <summary>refresh ritar om lappen när den fälls ihop av sig själv, på en telefon.</summary>
    public static Fold On(Control note, Action refresh)
    {
        var fold = new Fold(refresh);
        if (!Phone.IsOn) return fold;
        note.AddChild(new Clock { Fold = fold });
        note.Draw += () => fold.DrawMark(note);
        return fold;
    }

    public bool IsOpen => !Phone.IsOn || _left > 0;

    /// <summary>Ett tryck på lappen. Svarar true om det fällde ut den, och då gör trycket inget mer.</summary>
    public bool Press()
    {
        bool opens = !IsOpen;
        KeepOpen();
        return opens;
    }

    /// <summary>Håller lappen utfälld en stund till, medan något som hör till den är framme.</summary>
    public void KeepOpen() => _left = OpenSeconds;

    public void Close() => _left = 0;

    private void Wait(double delta)
    {
        if (_left <= 0) return;
        _left -= delta;
        if (_left <= 0) _refresh();
    }

    private void DrawMark(Control note)
    {
        if (IsOpen) return;
        var tip = new Vector2(note.Size.X / 2, note.Size.Y - 3);
        note.DrawColoredPolygon(new[] { tip + new Vector2(-6, -5), tip + new Vector2(6, -5), tip }, new Color(Style.Ink, 0.55f));
    }

    /// <summary>Räknar ner tiden tills lappen fälls ihop.</summary>
    private sealed partial class Clock : Node
    {
        public required Fold Fold { get; init; }

        public override void _Process(double delta) => Fold.Wait(delta);
    }
}
