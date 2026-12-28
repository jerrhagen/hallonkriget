using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Hallonkriget.Game;

/// <summary>
/// Tar spelet varje grepp? Hundratals tryck och drag på kartan, med ett och två fingrar, där fingrarnas händelser delas upp på
/// bildrutorna på slumpade sätt: från 60 bilder i sekunden till en bildruta på sex sekunder, som i en emulator utan grafikkort. Kartan
/// ska ha gått lika långt som fingrarna varje gång. Ett grepp som inte gör någonting märks annars bara som "ibland tar den inte".
///
/// python tools/slumpklick.py grepp kör det (steget grepp:400*1 i Regi.cs: hur många, och slumpens frö). Kartan ska rulla ut som i en
/// riktig match, så det går inte med --spela.
/// </summary>
public sealed partial class GripTrial : Node
{
    private static readonly double[] Frames = { 1 / 60.0, 1 / 30.0, 0.1, 0.3, 1, 3, 6 };

    /// <summary>Så ofta säger en vanlig pekskärm till.</summary>
    private const double Beat = 0.016;

    /// <summary>Så långt från fingrarnas väg får kartan stå efteråt. Ett snabbt drag rullar ut en bit, men aldrig en halv skärm.</summary>
    private const float Slack = 100;

    private readonly Random _chance;
    private readonly IEnumerator<double> _run;
    private readonly int _times;

    public GripTrial(int times, int seed)
    {
        (_times, _chance, ProcessPriority) = (times, new Random(seed), -100);
        _run = Run().GetEnumerator();
    }

    /// <summary>Varje svar är hur lång nästa bildruta ska vara. Spelet körs med --fixed-fps 60.</summary>
    public override void _Process(double delta)
    {
        if (_run.MoveNext()) Engine.TimeScale = _run.Current * 60;
        else GetTree().Quit();
    }

    private float In(float least, float most) => least + (float)_chance.NextDouble() * (most - least);

    private IEnumerable<double> Run()
    {
        // Gården läggs ut och visar sig först.
        for (int i = 0; i < 400; i++) yield return 1 / 60.0;
        if (Gard.Open is not { } farm) yield break;
        var camera = GetViewport().GetCamera2D();
        var home = camera.Position;
        var size = GetViewport().GetVisibleRect().Size;
        int done = 0, lost = 0, off = 0;
        for (; done < _times; done++)
        {
            double frame = Frames[_chance.Next(Frames.Length)];
            var kind = (Kind)_chance.Next(5);
            farm.StopMap();
            farm.ChosenHouse = -1;
            // Lappen om snåret är utfälld tio sekunder efter ett tryck, och på en smal telefon når den då ner till stugan.
            if (GetTree().Root.FindChild("Snaret", true, false) is Ui.ThicketNote open) open.FoldUp();
            // Dragen görs ute på ängen, så långt från kartans kant att den aldrig tar emot.
            (camera.Zoom, camera.Position) = (Vector2.One, kind == Kind.Tap ? home : home + new Vector2(1100, 0));
            for (int i = 0; i < 4; i++) yield return 1 / 60.0;
            if (kind == Kind.TwoAfterMenu)
            {
                // Bakåtknappen kan ha något annat att stänga först.
                for (int i = 0; i < 4 && farm.TakesFingers; i++)
                {
                    Back();
                    for (int k = 0; k < 3; k++) yield return frame;
                }
                Back();
                for (int k = 0; k < 2; k++) yield return frame;
            }
            if (kind == Kind.OnNote && GetTree().Root.FindChild("Snaret", true, false) is Control note)
            {
                foreach (bool down in new[] { true, false }) Input.ParseInputEvent(Touch(0, note.GetGlobalRect().GetCenter(), down));
                for (int k = 0; k < 6; k++) yield return 1 / 60.0;
            }
            if (!farm.TakesFingers)
            {
                GD.Print("Matchen är slut, så provet slutar här.");
                break;
            }

            var way = kind == Kind.Tap ? Vector2.Zero : new Vector2(In(90, 200) * (_chance.Next(2) * 2 - 1), In(60, 110) * (_chance.Next(2) * 2 - 1));
            var from = Places(kind, size);
            // På en telefon visar lappen ingen ruta när man trycker på den, och då börjar draget på lappen själv.
            if (kind == Kind.OnNote && GetTree().Root.FindChild("Snaret", true, false) is Control under) from[0] = (farm.Card is { Visible: true } card ? card : under).GetGlobalRect().GetCenter();
            var events = Events(from, way);
            var start = camera.Position;
            string there = "";
            double now = -In(0, (float)frame);
            while (events.Count > 0)
            {
                double next = frame * In(0.7f, 1.3f);
                now += next;
                while (events.Count > 0 && events.Peek().At <= now) Input.ParseInputEvent(events.Dequeue().What);
                yield return next;
                if (there == "" && GetViewport().GuiGetHoveredControl() is { } box) there = $", som låg på {GetPathTo(box)} {box.GetGlobalRect()}";
            }
            for (int i = 0; i < 4; i++) yield return frame;
            for (int i = 0; i < 60; i++) yield return 1 / 30.0;

            var went = start - camera.Position;
            bool missed = kind == Kind.Tap ? farm.ChosenHouse < 0 : went.Dot(way) < way.LengthSquared() * 2 / 3, astray = !missed && (went - way).Length() > Slack;
            if (missed) lost++;
            if (astray) off++;
            if (missed || astray)
                GD.Print($"Greppet {(missed ? "tappades" : "gick fel")}: {Called(kind)} från {string.Join(" och ", from)}{there}, {frame:0.000} s per bildruta. Fingrarna gick {way}, kartan {went}");
        }
        GD.Print($"Grepp: {done} gjorda, {lost} tappade, {off} där kartan stod fel");
    }

    private enum Kind { Tap, One, OnNote, Two, TwoAfterMenu }

    private static string Called(Kind kind) => kind switch
    {
        Kind.Tap => "ett tryck på stugan",
        Kind.One => "ett finger",
        Kind.OnNote => "ett finger på lappen om snåret eller rutan om den",
        Kind.Two => "två fingrar",
        _ => "två fingrar när menyn just har stängts",
    };

    /// <summary>Där fingrarna sätts ned. Två fingrar tar kartan också när de ligger på panelen.</summary>
    private List<Vector2> Places(Kind kind, Vector2 size)
    {
        // Hemknappen ställer gården mitt på det som syns bredvid panelen.
        if (kind == Kind.Tap) return new() { new((size.X + Ui.Hud.MapLeft) / 2, size.Y / 2) };
        if (kind is Kind.One or Kind.OnNote) return new() { new(In(Ui.Hud.MapLeft + 50, size.X * 0.68f), In(size.Y * 0.25f, size.Y * 0.6f)) };
        Vector2 Any() => new(In(20, size.X - 20), In(20, size.Y - 20));
        var first = Any();
        var second = Any();
        while (first.DistanceTo(second) < 60) second = Any();
        return new() { first, second };
    }

    /// <summary>Det en pekskärm säger: fingrarna darrar, kommer ner och lyfts ett i taget, och ligger stilla en stund innan de släpper.</summary>
    private Queue<(double At, InputEvent What)> Events(List<Vector2> from, Vector2 way)
    {
        var events = new Queue<(double At, InputEvent What)>();
        double at = 0;
        void Slides(int fingers, float part)
        {
            for (int f = 0; f < fingers; f++) events.Enqueue((at, Slide(f, from[f] + way * part + new Vector2(In(-1.5f, 1.5f), In(-1.5f, 1.5f)))));
            at += Beat;
        }
        for (int f = 0; f < from.Count; f++)
        {
            events.Enqueue((at, Touch(f, from[f], true)));
            at += Beat;
            for (int rest = _chance.Next(6); rest > 0; rest--) Slides(f + 1, 0);
        }
        if (way != Vector2.Zero)
        {
            int steps = _chance.Next(8, 31);
            for (int k = 1; k <= steps; k++) Slides(from.Count, k / (float)steps);
            for (int still = _chance.Next(6, 14); still > 0; still--) Slides(from.Count, 1);
        }
        foreach (int f in Enumerable.Range(0, from.Count).OrderBy(_ => _chance.Next()).ToList())
        {
            events.Enqueue((at, Touch(f, from[f] + way, false)));
            at += Beat;
        }
        return events;
    }

    private static void Back()
    {
        foreach (bool down in new[] { true, false }) Input.ParseInputEvent(new InputEventKey { Keycode = Key.Escape, PhysicalKeycode = Key.Escape, Pressed = down });
    }

    private InputEventScreenTouch Touch(int finger, Vector2 at, bool down) => new() { Index = finger, Position = GetViewport().GetFinalTransform() * at, Pressed = down };

    private InputEventScreenDrag Slide(int finger, Vector2 at) => new() { Index = finger, Position = GetViewport().GetFinalTransform() * at };
}
