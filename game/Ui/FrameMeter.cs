using System;
using Godot;
using Hallonkriget.Game.View;
using Hallonkriget.Sim.Replay;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Raderna längst ner som säger hur det går på en surfplatta: bilder i sekunden, den sämsta bildrutan den senaste minuten, och
/// minnet. Slås på under Inställningar, för den som ska berätta hur spelet går på en platta som ingen annan har. En gång i minuten
/// skrivs samma sak i plattans logg, vare sig de syns eller inte (tools/surfplatta_prov.py läser den). Därunder står
/// vilket läge spelet är i och varför, och vilket bygge det är.
///
/// Raden om bildrutan säger var tiden går: i spelets egen kod, i ritningen på processorn (motorn går igenom allt som syns och ger
/// drivrutinen sina anrop), och resten, då processorn väntar på att grafikkretsen eller skärmen ska bli färdig. Är väntan lång fast
/// bilderna är få är det grafikkretsen som är för långsam. Den tiden går inte att fråga efter på Android, bara att räkna ut så.
/// </summary>
public sealed partial class FrameMeter : CanvasLayer
{
    private readonly Label _text = Style.Small("");
    private readonly PanelContainer _strip = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
    private readonly double[] _worst = new double[60];
    private ulong _last = Time.GetTicksUsec(), _told = Time.GetTicksUsec();
    private double _second;
    private int _frames, _at, _all;
    private ulong _began, _drew;
    private double _code, _drawing, _map;
    private Rid _measured;

    public override void _Ready()
    {
        Name = "Matare";
        Layer = 90;
        ProcessMode = ProcessModeEnum.Always;
        _strip.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = new Color(Style.PaperLight, 0.86f), ContentMarginLeft = 10, ContentMarginRight = 10, ContentMarginTop = 2, ContentMarginBottom = 3 });
        (_strip.AnchorLeft, _strip.AnchorRight, _strip.AnchorTop, _strip.AnchorBottom) = (0.5f, 0.5f, 1, 1);
        (_strip.GrowHorizontal, _strip.GrowVertical) = (Control.GrowDirection.Both, Control.GrowDirection.Begin);
        AddChild(_strip.With(_text));
        GetTree().ProcessFrame += Begin;
        RenderingServer.FramePreDraw += Draw;
        RenderingServer.FramePostDraw += End;
    }

    public override void _ExitTree()
    {
        GetTree().ProcessFrame -= Begin;
        RenderingServer.FramePreDraw -= Draw;
        RenderingServer.FramePostDraw -= End;
    }

    private void Begin() => _began = Time.GetTicksUsec();

    private void Draw()
    {
        _drew = Time.GetTicksUsec();
        if (_began > 0) _code += (_drew - _began) / 1000.0;
    }

    private void End()
    {
        if (_drew == 0) return;
        _drawing += (Time.GetTicksUsec() - _drew) / 1000.0;
        if (_measured.IsValid && _measured == LightMap.Open) _map += RenderingServer.ViewportGetMeasuredRenderTimeCpu(_measured);
    }

    /// <summary>Var tiden går i en bildruta, hur mycket som ritas, och på vad.</summary>
    private string Where(double seconds)
    {
        double whole = seconds * 1000 / _frames, code = _code / _frames, drawing = _drawing / _frames;
        var size = GetWindow().Size;
        string world = WorldSurface.Points is { X: > 0 } points ? $", och kartan i {points.X} x {points.Y}" : "";
        double Of(Performance.Monitor m) => Performance.GetMonitor(m);
        string map = _map > 0 ? $" (ljuskartan {_map / _frames:F0})" : "";
        double gpu = RenderingServer.ViewportGetMeasuredRenderTimeGpu(GetViewport().GetViewportRid());
        if (WorldSurface.Open.IsValid) gpu += RenderingServer.ViewportGetMeasuredRenderTimeGpu(WorldSurface.Open);
        if (_measured.IsValid && _measured == LightMap.Open) gpu += RenderingServer.ViewportGetMeasuredRenderTimeGpu(_measured);
        return $"En bildruta {whole:F0} ms: spelets kod {code:F0}, ritning på processorn {drawing:F0}{map}, väntan {Math.Max(0, whole - code - drawing):F0}.{(gpu > 0 ? $" Grafikkretsen {gpu:F0}." : "")}\n"
            + $"Ritar {size.X} x {size.Y} punkter{world}, {Of(Performance.Monitor.RenderTotalObjectsInFrame):F0} ting i {Of(Performance.Monitor.RenderTotalDrawCallsInFrame):F0} anrop. {RenderingServer.GetVideoAdapterName()}, {RenderingServer.GetVideoAdapterApiVersion()}."
            + (WeightTrials.Named is { Length: > 0 } tried ? $"\nProv: {tried}." : "");
    }

    /// <summary>Motorn mäter ritningen av ljuskartan, kartans yta och rotvyn så länge mätaren syns. En gård som öppnas har en ny ljuskarta.</summary>
    private void MeasureViews()
    {
        // Sist i kön igen, så att det gården gör strax före ritningen räknas till koden.
        RenderingServer.FramePreDraw -= Draw;
        RenderingServer.FramePreDraw += Draw;
        RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(), Visible);
        if (Visible && LightMap.Open.IsValid) RenderingServer.ViewportSetMeasureRenderTime(LightMap.Open, true);
        if (WorldSurface.Open.IsValid) RenderingServer.ViewportSetMeasureRenderTime(WorldSurface.Open, Visible);
        _measured = Visible ? LightMap.Open : default;
    }

    public override void _Process(double delta)
    {
        // Klockan och inte delta: Godot kortar delta när bildrutan har tagit för lång tid, och det är just den man vill se.
        ulong now = Time.GetTicksUsec();
        double took = (now - _last) / 1e6;
        _last = now;
        Visible = Settings.Meter || WeightTrials.Any;
        _frames++;
        _second += took;
        _worst[_at] = Math.Max(_worst[_at], took);
        if (_second < 1) return;
        double worst = 0;
        foreach (double w in _worst) worst = Math.Max(worst, w);
        _all += _frames;
        string memory = $"Bilder {Performance.GetMonitor(Performance.Monitor.RenderTextureMemUsed) / 1e6:F0} MB, hela spelet {System.Environment.WorkingSet / 1e6:F0} MB.";
        string where = Where(_second);
        string pace = $"{_frames / _second:F0} bilder i sekunden, den sämsta senaste minuten {worst * 1000:F0} ms.";
        bool cramped = Visible && Phone.IsOn && !StepAside();
        if (Visible) _text.Text = cramped ? $"{pace}{(WeightTrials.Any ? $"\nProv: {WeightTrials.Named}." : "")}" : $"{pace} {memory}\n{where}\n{About("\n")}";
        if (now - _told > 60_000_000)
        {
            GD.Print($"Mätare: {_all * 1e6 / (now - _told):F1} bilder i sekunden, den sämsta {worst * 1000:F0} ms. {memory} {where.Replace('\n', ' ')} {About(" ")}");
            (_told, _all) = (now, 0);
        }
        (_frames, _second, _code, _drawing, _map) = (0, 0, 0, 0, 0);
        MeasureViews();
        _at = (_at + 1) % _worst.Length;
        _worst[_at] = 0;
    }

    /// <summary>
    /// På en telefon når raderna över hela bredden och täckte det rådgivaren säger. Där bryts de i stället, så att de får plats mellan
    /// flikarna och bubblan i hörnet. I menyn finns ingen bubbla, och där ligger de mitt på. Svarar false när lådan är öppen och det bara
    /// finns plats för det viktigaste: takten och proven.
    /// </summary>
    private bool StepAside()
    {
        if (Gard.Open is null)
        {
            (_strip.AnchorLeft, _strip.AnchorRight, _strip.OffsetLeft, _strip.OffsetRight, _strip.GrowHorizontal) = (0.5f, 0.5f, 0, 0, Control.GrowDirection.Both);
            (_text.AutowrapMode, _text.CustomMinimumSize) = (TextServer.AutowrapMode.Off, Vector2.Zero);
            return true;
        }
        float left = Hud.MapLeft + 4, room = GetViewport().GetVisibleRect().Size.X - Phone.Right - AdvisorCorner.Width - left;
        (_strip.AnchorLeft, _strip.AnchorRight, _strip.OffsetLeft, _strip.OffsetRight, _strip.GrowHorizontal) = (0, 0, left, left, Control.GrowDirection.End);
        Style.Wrapped(_text, Math.Max(120, room - 28));
        return room > 300;
    }

    /// <summary>Vilket läge spelet är i och varför, vad som styr, och vilket bygge det är: det som behövs för att hitta ett fel på en apparat som ingen annan har.</summary>
    private static string About(string between) => $"{Tablet.Mode}. {(Tablet.Fingers ? "Fingrarna" : "Musen")} styr. Bilderna är {View.LightPictures.Named}, kartan har {Settings.WorldPoints} % av punkterna åt vart håll. Språk {Language.OfDevice}.{between}Version {GameVersion.Current}, bygge {Tablet.Build}.{Edges()}";

    /// <summary>Hur mycket av skärmen som en kamera eller ett runt hörn tar, om något. Telefonens gränssnitt räknar med det (Phone.cs).</summary>
    private static string Edges()
    {
        if (!OS.HasFeature("android")) return "";
        var (safe, size) = (DisplayServer.GetDisplaySafeArea(), DisplayServer.WindowGetSize());
        int left = Math.Max(0, safe.Position.X), top = Math.Max(0, safe.Position.Y), right = Math.Max(0, size.X - safe.End.X), bottom = Math.Max(0, size.Y - safe.End.Y);
        return safe.Size.X <= 0 || left + top + right + bottom == 0 ? "" : $" Kanter: {left} till vänster, {right} till höger, {top} uppe, {bottom} nere.";
    }
}
