using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Reflection;
using Godot;

namespace Hallonkriget.Game;

/// <summary>
/// Vad spelet kostar medan det visas: tiden till första bilden, tiden per bildruta och minnet. Skriver en rad och avslutar.
///
///     godot --path game --fixed-fps 60 -- --meny --matare=5
///     godot --path game --fixed-fps 60 -- --karta=hallonbacken --dator --spola=60 --zoomar=1.7,1,0.2 --matare=5
///
/// --matare=5 mäter fem sekunder speltid i 60 bilder per sekund, och --zoomar gör det i var och en av inzoomningarna, i samma
/// match och med en rad för varje. tools/matspelet.py kör menyn, en ny match och en lång, och skriver en tabell.
///
/// "kod" är allas _Process: ett tick i var sjätte bildruta, och figurerna, husen och panelen. "omritning" är allas _Draw och
/// motorns egna sysslor. "ihop" är de två i samma bildruta: det måste rymmas i 16,7 ms tillsammans med ritningen. De mäts med
/// ritandet avstängt. "ritning" är motorn och grafikkortet i några bilder före det, och utan grafikkort (xvfb) säger den bara
/// något om förhållandet mellan två mätningar. Tre tal är medel, 99:e percentilen och den sämsta bildrutan.
/// </summary>
public partial class Matare : Node
{
    /// <summary>Så många bildrutor ritas och mäts med allt på.</summary>
    private const int Drawn = 15;

    /// <summary>Så många bildrutor får gå först (--uppvarmning=120): marken byggs en bit i taget efter starten, och det ska inte räknas.</summary>
    private readonly int _warmUp;

    private readonly int _wanted;
    private readonly Queue<float> _zooms = new();
    private readonly List<double> _code = new(), _repaint = new(), _whole = new(), _drawing = new();
    private long _begins, _ends, _draws, _allocated;
    private double _firstFrame = -1, _calls, _objects;
    private int _frame;

    public Matare(Dictionary<string, string> args)
    {
        _wanted = (int)(60 * (double.TryParse(args["matare"], CultureInfo.InvariantCulture, out double s) ? s : 5));
        _warmUp = int.Parse(args.GetValueOrDefault("uppvarmning", "120"));
        foreach (var z in args.GetValueOrDefault("zoomar", "").Split(',', StringSplitOptions.RemoveEmptyEntries)) _zooms.Enqueue(float.Parse(z, CultureInfo.InvariantCulture));
        Name = "Matare";
        ProcessPriority = int.MinValue; // först av alla
        ProcessMode = ProcessModeEnum.Always;
    }

    public override void _Ready()
    {
        AddChild(new Last { ProcessPriority = int.MaxValue, Seen = () =>
        {
            // Kullarna lyfter noderna och skuggorna läggs ut strax innan bilden ritas. Ritas den inte får de signalen härifrån,
            // annars syns inte vad det kostar.
            if (!RenderingServer.RenderLoopEnabled) RenderingServer.Singleton.EmitSignal(RenderingServer.SignalName.FramePreDraw);
            _ends = Stopwatch.GetTimestamp();
        } });
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        RenderingServer.FramePreDraw += OnDraw;
        RenderingServer.FramePostDraw += OnDrawn;
    }

    public override void _ExitTree()
    {
        RenderingServer.FramePreDraw -= OnDraw;
        RenderingServer.FramePostDraw -= OnDrawn;
    }

    /// <summary>Nästa inzoomning, eller false när alla är mätta.</summary>
    private bool Next()
    {
        if (!_zooms.TryDequeue(out float zoom)) return false;
        if (GetViewport().GetCamera2D() is { } camera) camera.Zoom = Vector2.One * zoom;
        _frame = 0;
        foreach (var list in new[] { _code, _repaint, _whole, _drawing }) list.Clear();
        return true;
    }

    public override void _Process(double delta)
    {
        long now = Stopwatch.GetTimestamp();
        // Uppvärmningen, bilderna som ritas, och sedan de som bara räknas. Bildrutan innan slutar här.
        int first = _warmUp + Drawn + 1;
        if (_frame > first)
        {
            _code.Add(Milli(_ends - _begins));
            _repaint.Add(Milli(now - _ends));
            _whole.Add(Milli(now - _begins));
        }
        if (_frame == first + _wanted)
        {
            Report();
            RenderingServer.RenderLoopEnabled = true;
            if (!Next()) GetTree().Quit();
        }
        if (_firstFrame < 0 && _frame == 0) Next();
        // Den första bilden ska synas; sedan ritas ingenting förrän det är dags att mäta det.
        RenderingServer.RenderLoopEnabled = _firstFrame < 0 || _frame >= _warmUp && _frame <= _warmUp + Drawn;
        if (_frame == first) _allocated = GC.GetAllocatedBytesForCurrentThread();
        _frame++;
        _begins = Stopwatch.GetTimestamp();
    }

    private void OnDraw() => _draws = Stopwatch.GetTimestamp();

    private void OnDrawn()
    {
        // Sedan motorn startade, med allt som lästes in på vägen.
        if (_firstFrame < 0) _firstFrame = Time.GetTicksMsec();
        if (_frame <= _warmUp + 1) return;
        _drawing.Add(Milli(Stopwatch.GetTimestamp() - _draws));
        _calls = Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame);
        _objects = Performance.GetMonitor(Performance.Monitor.RenderTotalObjectsInFrame);
    }

    private static double Milli(long ticks) => ticks * 1000.0 / Stopwatch.Frequency;

    private void Report()
    {
        static string Spread(List<double> values)
        {
            var sorted = values.Order().ToList();
            return sorted.Count == 0 ? "0/0/0" : $"{sorted.Average():F2}/{sorted[(int)((sorted.Count - 1) * 0.99)]:F1}/{sorted[^1]:F1}";
        }
        double Monitor(Performance.Monitor m) => Performance.GetMonitor(m);
        double perFrame = (GC.GetAllocatedBytesForCurrentThread() - _allocated) / 1024.0 / Math.Max(1, _code.Count);
        long managed = GC.GetTotalMemory(true);
        // Ett bygge som inte är optimerat är ungefär hälften så fort, och det syns inte på talen att det är därför.
        if (typeof(Sim.GameState).Assembly.GetCustomAttribute<DebuggableAttribute>()?.IsJITOptimizerDisabled == true)
            GD.Print("OOPTIMERAT: bygg med dotnet build --no-incremental -p:Optimize=true");
        // Då syns slutscenen, där nästan ingenting rör sig.
        if (GetParent().GetChildren().OfType<Gard>().Any(g => g.Match.State.Winner >= 0))
            GD.Print("MATCHEN ÄR AVGJORD: det är slutscenen som mäts. Välj ett annat frö i tools/matspelet.py.");
        // Når en bildruta precis buffertens storlek kraschar Godot 4.4 (docs/beslut.md, Prestanda). Det ska vara långt dit.
        if (_objects > ProjectSettings.GetSetting("rendering/gl_compatibility/item_buffer_size").AsInt32() / 2)
            GD.Print($"FÖR MÅNGA TING: {_objects} i en bildruta. Rita det som är många i ett svep, som InkBatch.");
        GD.Print(string.Create(CultureInfo.InvariantCulture,
            $"MATARE första bilden {_firstFrame:F0} ms; bildrutor {_code.Count}; kod {Spread(_code)} ms; omritning {Spread(_repaint)} ms; ihop {Spread(_whole)} ms; ritning {Spread(_drawing)} ms; skräp {perFrame:F1} kB/bild; noder {Monitor(Performance.Monitor.ObjectNodeCount)}; ritanrop {_calls}; föremål {_objects}; bilder {Monitor(Performance.Monitor.RenderTextureMemUsed) / 1e6:F0} MB; C# {managed / 1e6:F0} MB; motorn {Monitor(Performance.Monitor.MemoryStatic) / 1e6:F0} MB; hela programmet {System.Environment.WorkingSet / 1e6:F0} MB"));
    }

    /// <summary>Den sista nodens _Process i varje bildruta.</summary>
    private sealed partial class Last : Node
    {
        public System.Action Seen = null!;
        public override void _Process(double delta) => Seen();
    }
}
