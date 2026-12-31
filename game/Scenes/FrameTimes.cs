using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using Godot;

namespace Hallonkriget.Game;

/// <summary>
/// Vad en bildruta kostar medan någon spelar: stegen tider:namn i --klicka börjar en ny mätning och skriver den förra, och tider:slut
/// skriver den sista (Regi.cs). Matare.cs mäter en gård som får vara i fred; den här mäter ett drag, ett släpp eller en trängsel.
///
///     godot --path game --fixed-fps 60 -- --karta=grannarna --fro=1958 --spola=30 --kamera=20,36 --zoom=0.55 --tatt \
///         --klicka="v150;Q;tider:drag 40;dra:@13,33-@32,33-@32,35-@13,35*240;tider:slut;slut"
///
/// "kod" är allas _Process, "ihop" är hela bildrutan utan grafikkortets del: ritandet är avstängt medan det mäts, som i Matare.
/// Tre tal är medel, 99:e percentilen och den sämsta. "tick" är medel av de bildrutor där simuleringen gick ett steg, "mellan" av de andra.
/// tider:rita:namn mäter i stället med ritandet på, och säger hur många ting och ritanrop det blev.
/// </summary>
public sealed partial class FrameTimes : Node
{
    private readonly List<double> _code = new(), _whole = new();
    private readonly List<bool> _ticked = new();
    private string _name = "";
    private long _begins, _ends, _allocated;
    private int _collected, _tick;
    private TimeSpan _paused;
    private double _things, _calls;
    private bool _draws, _first;

    private static FrameTimes? _open;

    /// <summary>Börjar en mätning med det namnet, och skriver den som pågår.</summary>
    public static void Start(Node root, string name)
    {
        _open?.Print();
        if (name == "slut")
        {
            _open?.QueueFree();
            _open = null;
            RenderingServer.RenderLoopEnabled = true;
            return;
        }
        if (_open is null) root.AddChild(_open = new FrameTimes());
        _open.Begin(name);
    }

    private FrameTimes()
    {
        Name = "Bildrutornas_tid";
        ProcessPriority = int.MinValue; // först av alla
        ProcessMode = ProcessModeEnum.Always;
    }

    public override void _Ready()
    {
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        AddChild(new Last { ProcessPriority = int.MaxValue, Seen = () =>
        {
            // Kullarna och skuggorna läggs ut strax innan bilden ritas. Ritas den inte får de signalen härifrån, som i Matare.
            if (!RenderingServer.RenderLoopEnabled) RenderingServer.Singleton.EmitSignal(RenderingServer.SignalName.FramePreDraw);
            _ends = Stopwatch.GetTimestamp();
        } });
    }

    private void Begin(string name)
    {
        _draws = name.StartsWith("rita:");
        _name = name;
        foreach (var list in new[] { _code, _whole }) list.Clear();
        _ticked.Clear();
        (_first, _things, _calls) = (true, 0, 0);
        RenderingServer.RenderLoopEnabled = _draws;
    }

    public override void _Process(double delta)
    {
        long now = Stopwatch.GetTimestamp();
        int tick = Gard.Open?.Match.State.TickCount ?? 0;
        if (_first)
        {
            _first = false;
            _allocated = GC.GetAllocatedBytesForCurrentThread();
            _collected = GC.CollectionCount(0);
            _paused = GC.GetTotalPauseDuration();
        }
        else
        {
            _code.Add(Milli(_ends - _begins));
            _whole.Add(Milli(now - _begins));
            _ticked.Add(tick != _tick);
            _things = Math.Max(_things, Performance.GetMonitor(Performance.Monitor.RenderTotalObjectsInFrame));
            _calls = Math.Max(_calls, Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame));
        }
        _tick = tick;
        _begins = Stopwatch.GetTimestamp();
    }

    private static double Milli(long ticks) => ticks * 1000.0 / Stopwatch.Frequency;

    private void Print()
    {
        if (_whole.Count == 0) return;
        static string Spread(List<double> values)
        {
            var sorted = values.Order().ToList();
            return string.Create(CultureInfo.InvariantCulture, $"{sorted.Average():F2}/{sorted[(int)((sorted.Count - 1) * 0.99)]:F1}/{sorted[^1]:F1}");
        }
        double Mean(bool ticked) => _whole.Where((_, i) => _ticked[i] == ticked).DefaultIfEmpty(0).Average();
        double garbage = (GC.GetAllocatedBytesForCurrentThread() - _allocated) / 1024.0 / _whole.Count;
        GD.Print(string.Create(CultureInfo.InvariantCulture,
            $"TIDER {_name}: bildrutor {_whole.Count}; kod {Spread(_code)} ms; ihop {Spread(_whole)} ms; tick {Mean(true):F2} ms; mellan {Mean(false):F2} ms; skräp {garbage:F0} kB/bild; städningar {GC.CollectionCount(0) - _collected} på {(GC.GetTotalPauseDuration() - _paused).TotalMilliseconds:F1} ms")
            + (_draws ? string.Create(CultureInfo.InvariantCulture, $"; ting {_things}; ritanrop {_calls}") : ""));
    }

    private sealed partial class Last : Node
    {
        public Action Seen = null!;
        public override void _Process(double delta) => Seen();
    }
}
