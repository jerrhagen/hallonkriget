using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;

namespace Hallonkriget.Game;

/// <summary>
/// Spelar musen och tar skärmbilder, för granskning och prov. Argumenten:
///
/// --skarmbild=fil.png tar en bild och avslutar, efter --vanta=30 bildrutor. --filma=bilder tar i stället en
/// bild var tredje bildruta till fil_000.png och framåt.
/// --klicka=x,y;x,y klickar och --peka=x,y håller musen där (i enheter, fönstret är 720 högt). I listan
/// betyder h före punkten högerklick (h400,300), x,y-x,y ett drag, v90 en väntan på
/// 90 bildrutor och ett ord en tangent (Escape, Space).
/// </summary>
public partial class Regi : Node
{
    private readonly string? _picture;
    private readonly int _film;
    private readonly Queue<string> _script = new();
    private readonly Queue<Action> _steps = new();
    private readonly Vector2? _point;
    private int _wait = 30, _pause, _filmed, _frame, _filmFrame;

    /// <summary>Spelet körs för en bild: musen på riktigt ska inte rulla kartan.</summary>
    public static bool Active { get; private set; }

    public static bool IsWanted(Dictionary<string, string> args) => new[] { "skarmbild", "klicka", "peka" }.Any(args.ContainsKey);

    public Regi(Dictionary<string, string> args)
    {
        Active = args.ContainsKey("skarmbild");
        _picture = args.GetValueOrDefault("skarmbild");
        if (args.TryGetValue("filma", out var film)) _film = int.Parse(film);
        if (args.TryGetValue("vanta", out var wait)) _wait = int.Parse(wait);
        if (args.TryGetValue("klicka", out var clicks))
            foreach (var c in clicks.Split(';')) _script.Enqueue(c);
        if (args.TryGetValue("peka", out var point)) _point = Point(point);
    }

    public override void _Process(double delta)
    {
        PlayMouse();
        if (_picture is null || --_wait > 0) return;
        if (_film == 0)
        {
            Save(_picture);
            GD.Print($"Skärmbild sparad: {_picture}");
            GetTree().Quit();
        }
        else if (_filmFrame++ % 3 == 0)
        {
            Save(_picture.Replace(".png", $"_{_filmed++:D3}.png"));
            if (_filmed >= _film) GetTree().Quit();
        }
    }

    private void Save(string path) => GetViewport().GetTexture().GetImage().SavePng(path);

    /// <summary>Ett steg var femte bildruta, så att spelet hinner svara emellan. Sedan musen dit den ska stå.</summary>
    private void PlayMouse()
    {
        if (_pause > 0 && --_pause > 0) return;
        if (++_frame % 5 != 0) return;
        if (_steps.Count == 0 && _script.Count > 0) Prepare(_script.Dequeue());
        if (_steps.Count > 0) _steps.Dequeue()();
        else if (_point is { } point) Move(point);
    }

    private void Prepare(string step)
    {
        if (step[0] == 'v' && int.TryParse(step[1..], out int frames))
        {
            _steps.Enqueue(() => _pause = frames);
            return;
        }
        if (char.IsLetter(step[0]) && !(step[0] == 'h' && step.Length > 1 && char.IsDigit(step[1])))
        {
            var key = OS.FindKeycodeFromString(step);
            _steps.Enqueue(() =>
            {
                foreach (bool down in new[] { true, false }) Input.ParseInputEvent(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = down });
            });
            return;
        }
        var button = step[0] == 'h' ? MouseButton.Right : MouseButton.Left;
        var points = step.TrimStart('h').Split('-').Select(Point).ToArray();
        _steps.Enqueue(() => { Move(points[0]); Press(points[0], button, true); });
        if (points.Length > 1)
        {
            _steps.Enqueue(() => Move(points[0].Lerp(points[1], 0.5f), button));
            _steps.Enqueue(() => Move(points[1], button));
        }
        _steps.Enqueue(() => Press(points[^1], button, false));
    }

    private void Press(Vector2 at, MouseButton button, bool down) =>
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = button, Pressed = down, Position = ToWindow(at), GlobalPosition = ToWindow(at) });

    private void Move(Vector2 at, MouseButton held = MouseButton.None) => Input.ParseInputEvent(new InputEventMouseMotion
    {
        Position = ToWindow(at), GlobalPosition = ToWindow(at),
        ButtonMask = held switch { MouseButton.Left => MouseButtonMask.Left, MouseButton.Right => MouseButtonMask.Right, _ => 0 },
    });

    private Vector2 ToWindow(Vector2 at) => GetViewport().GetFinalTransform() * at;

    private static Vector2 Point(string text)
    {
        var xy = text.Split(',');
        return new Vector2(float.Parse(xy[0], CultureInfo.InvariantCulture), float.Parse(xy[1], CultureInfo.InvariantCulture));
    }
}
