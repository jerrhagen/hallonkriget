using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using Godot;

namespace Hallonkriget.Game;

/// <summary>
/// Vad spelet kostar medan det visas: tiden till första bilden, tiden per bildruta och minnet. Skriver en rad och avslutar.
///
///     godot --path game -- --meny --matare=5
///     godot --path game -- --karta=hallonbacken --dator --spola=120 --zoom=0.5 --matare=5
///
/// --matare=5 mäter i fem sekunder. tools/matspelet.py kör menyn, en ny match och en lång, och skriver en tabell.
///
/// "kod" är allas _Process: ett tick när det är dags, och figurerna, husen och panelen. "omritning" är allas _Draw, och motorns
/// egna sysslor tills den börjar rita. "ritning" är motorn och grafikkortet ihop, och utan grafikkort (xvfb) säger den bara
/// något om förhållandet mellan två mätningar. Tre tal är medel, 99:e percentilen och den sämsta bildrutan.
/// </summary>
public partial class Matare : Node
{
    /// <summary>Så många bildrutor får gå först (--uppvarmning=300): marken byggs en bit i taget efter starten, och det ska inte räknas.</summary>
    private readonly int _warmUp;

    private readonly double _seconds;
    private readonly List<double> _code = new(), _repaint = new(), _drawing = new();
    private long _begins, _ends, _draws, _until, _allocated, _allocatedAtStart;
    private double _firstFrame = -1;
    private int _frames;

    public Matare(Dictionary<string, string> args)
    {
        _seconds = double.TryParse(args["matare"], CultureInfo.InvariantCulture, out double s) ? s : 5;
        _warmUp = int.Parse(args.GetValueOrDefault("uppvarmning", "300"));
        Name = "Matare";
        ProcessPriority = int.MinValue; // först av alla
        ProcessMode = ProcessModeEnum.Always;
    }

    public override void _Ready()
    {
        AddChild(new Last { ProcessPriority = int.MaxValue, Seen = () => _ends = Stopwatch.GetTimestamp() });
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        RenderingServer.FramePreDraw += OnDraw;
        RenderingServer.FramePostDraw += OnDrawn;
    }

    public override void _ExitTree()
    {
        RenderingServer.FramePreDraw -= OnDraw;
        RenderingServer.FramePostDraw -= OnDrawn;
    }

    public override void _Process(double delta)
    {
        _begins = Stopwatch.GetTimestamp();
        _allocated = GC.GetAllocatedBytesForCurrentThread();
        if (_frames == _warmUp)
        {
            _until = _begins + (long)(_seconds * Stopwatch.Frequency);
            _allocatedAtStart = _allocated;
        }
        else if (_frames > _warmUp && _begins > _until)
        {
            Report();
            GetTree().Quit();
        }
    }

    private void OnDraw() => _draws = Stopwatch.GetTimestamp();

    private void OnDrawn()
    {
        long now = Stopwatch.GetTimestamp();
        // Sedan motorn startade, med allt som lästes in på vägen.
        if (_firstFrame < 0) _firstFrame = Time.GetTicksMsec();
        if (_frames >= _warmUp && _begins > 0)
        {
            _code.Add(Milli(_ends - _begins));
            _repaint.Add(Milli(_draws - _ends));
            _drawing.Add(Milli(now - _draws));
        }
        _frames++;
    }

    private static double Milli(long ticks) => ticks * 1000.0 / Stopwatch.Frequency;

    private void Report()
    {
        static string Spread(List<double> values)
        {
            var sorted = values.Order().ToList();
            return $"{sorted.Average():F2}/{sorted[(int)((sorted.Count - 1) * 0.99)]:F1}/{sorted[^1]:F1}";
        }
        double Monitor(Performance.Monitor m) => Performance.GetMonitor(m);
        long perFrame = (_allocated - _allocatedAtStart) / Math.Max(1, _code.Count);
        long managed = GC.GetTotalMemory(true);
        GD.Print(string.Create(CultureInfo.InvariantCulture,
            $"MATARE första bilden {_firstFrame:F0} ms; bildrutor {_code.Count}; kod {Spread(_code)} ms; omritning {Spread(_repaint)} ms; ritning {Spread(_drawing)} ms; skräp {perFrame / 1024.0:F1} kB/bild; noder {Monitor(Performance.Monitor.ObjectNodeCount)}; ritanrop {Monitor(Performance.Monitor.RenderTotalDrawCallsInFrame)}; föremål {Monitor(Performance.Monitor.RenderTotalObjectsInFrame)}; bilder {Monitor(Performance.Monitor.RenderTextureMemUsed) / 1e6:F0} MB; C# {managed / 1e6:F0} MB; motorn {Monitor(Performance.Monitor.MemoryStatic) / 1e6:F0} MB; hela programmet {System.Environment.WorkingSet / 1e6:F0} MB"));
    }

    /// <summary>Den sista nodens _Process i varje bildruta.</summary>
    private sealed partial class Last : Node
    {
        public System.Action Seen = null!;
        public override void _Process(double delta) => Seen();
    }
}
