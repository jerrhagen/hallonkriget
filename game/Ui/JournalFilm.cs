using System;
using Godot;
using Hallonkriget.Game.Audio;
using Hallonkriget.Game.View;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Journalfilmen, den korta filmen om spelet, på hela fönstret ovanpå menyn. Den spelas av sig själv första gången spelet startas
/// (inställningen "Filmen vid start") och när man vill från huvudmenyn. Ett klick, en tangent eller ett finger går genast vidare.
///
/// Menyn är redan framme när filmen börjar, så den som hoppar över väntar inte på något. Filen strömmas ur spelets paket och läses
/// aldrig in hel. Den görs av tools/trailer.py kort --spelet och finns inte i plattans paket: där är Exists falskt, och då finns
/// varken knappen, inställningen eller filmen.
/// </summary>
public partial class JournalFilm : CanvasLayer
{
    private const string File = "res://film/journalfilmen.ogv";
    private const float Shape = 16 / 9f;

    private readonly Control _root = new() { Theme = Style.Build(), MouseFilter = Control.MouseFilterEnum.Stop };
    private readonly VideoStreamPlayer _film = new() { Expand = true, MouseFilter = Control.MouseFilterEnum.Ignore };
    private readonly PanelContainer _hint = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
    private double _shown;
    private bool _over;

    /// <summary>Filmen är slut eller överhoppad, och tonar bort över menyn.</summary>
    public event Action? Finished;

    public static bool Exists => !Tablet.IsOn && FileAccess.FileExists(File);

    /// <summary>Ska den visas nu när spelet startar?</summary>
    public static bool IsWanted => Settings.Film switch
    {
        FilmAtStart.Always => Exists,
        FilmAtStart.Once => !Settings.FilmSeen && Exists,
        _ => false,
    };

    public override void _Ready()
    {
        Layer = 60;
        // Sparas när den börjar: kan datorn inte visa den ska nästa start gå rakt till menyn.
        if (!Settings.FilmSeen) Settings.SetFilmSeen();
        // Allt får sina ankare innan det läggs i trädet: där behåller en kontroll annars den storlek den har.
        _root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        var dark = new ColorRect { Color = Colors.Black, MouseFilter = Control.MouseFilterEnum.Ignore };
        dark.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _root.AddChild(dark);
        var frame = new AspectRatioContainer { Ratio = Shape, MouseFilter = Control.MouseFilterEnum.Ignore };
        frame.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _root.AddChild(frame);
        frame.AddChild(_film);

        _hint.AddChild(Style.Small("Klicka för att gå vidare"));
        _hint.SetAnchorsPreset(Control.LayoutPreset.TopRight);
        (_hint.GrowHorizontal, _hint.OffsetTop, _hint.OffsetRight) = (Control.GrowDirection.Begin, 16, -16);
        _root.AddChild(_hint);
        AddChild(_root);

        GameAudio.Instance?.PlayFilm(_film);
        _film.Stream = new VideoStreamTheora { File = File };
        _film.Finished += End;
        _film.Play();
    }

    public override void _ExitTree()
    {
        _film.Finished -= End;
        GameAudio.Instance?.EndFilm();
    }

    public override void _Process(double delta)
    {
        _shown += delta;
        // Raden står kvar så länge den behöver läsas och är sedan borta ur bilden.
        _hint.Modulate = new Color(1, 1, 1, Mathf.Clamp(HintSeconds - (float)_shown, 0, 1));
    }

    private const float HintSeconds = 5;

    public override void _Input(InputEvent e)
    {
        bool on = e switch
        {
            InputEventKey { Pressed: true, Echo: false } key => !IsQuiet(key.Keycode),
            InputEventMouseButton { Pressed: true } or InputEventScreenTouch { Pressed: true } or InputEventJoypadButton { Pressed: true } => true,
            _ => false,
        };
        // Inget av det når menyn, som inte syns. Inte heller medan filmen tonar bort: ett dubbelklick ska inte trycka på en knapp.
        if (e is InputEventKey or InputEventMouseButton or InputEventScreenTouch or InputEventJoypadButton) GetViewport().SetInputAsHandled();
        if (on) End();
    }

    /// <summary>Tangenter som hör till datorn: att byta fönster, höja ljudet eller ta en bild hoppar inte över filmen.</summary>
    private static bool IsQuiet(Key key) => key is Key.Shift or Key.Ctrl or Key.Alt or Key.Meta or Key.Capslock or Key.Numlock or Key.Print
        or Key.Volumeup or Key.Volumedown or Key.Volumemute;

    private void End()
    {
        if (_over) return;
        _over = true;
        _root.MouseFilter = Control.MouseFilterEnum.Ignore;
        const float seconds = 0.25f;
        var away = CreateTween().SetParallel();
        away.TweenProperty(_root, "modulate:a", 0f, seconds);
        away.TweenProperty(_film, "volume_db", -40f, seconds);
        away.Chain().TweenCallback(Callable.From(() => Finished?.Invoke()));
    }
}
