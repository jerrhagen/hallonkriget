using System;
using Godot;
using Hallonkriget.Sim.Replay;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Raderna längst ner som säger hur det går på en surfplatta: bilder i sekunden, den sämsta bildrutan den senaste minuten, och
/// minnet. Slås på under Inställningar, för den som ska berätta hur spelet går på en platta som ingen annan har. En gång i minuten
/// skrivs samma sak i plattans logg, vare sig de syns eller inte (tools/surfplatta_prov.py läser den). Därunder står
/// vilket läge spelet är i och varför, och vilket bygge det är.
/// </summary>
public sealed partial class FrameMeter : CanvasLayer
{
    private readonly Label _text = Style.Small("");
    private readonly PanelContainer _strip = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
    private readonly double[] _worst = new double[60];
    private ulong _last = Time.GetTicksUsec(), _told = Time.GetTicksUsec();
    private double _second;
    private int _frames, _at, _all;

    public override void _Ready()
    {
        Name = "Matare";
        Layer = 90;
        ProcessMode = ProcessModeEnum.Always;
        _strip.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = new Color(Style.PaperLight, 0.86f), ContentMarginLeft = 10, ContentMarginRight = 10, ContentMarginTop = 2, ContentMarginBottom = 3 });
        (_strip.AnchorLeft, _strip.AnchorRight, _strip.AnchorTop, _strip.AnchorBottom) = (0.5f, 0.5f, 1, 1);
        (_strip.GrowHorizontal, _strip.GrowVertical) = (Control.GrowDirection.Both, Control.GrowDirection.Begin);
        AddChild(_strip.With(_text));
    }

    public override void _Process(double delta)
    {
        // Klockan och inte delta: Godot kortar delta när bildrutan har tagit för lång tid, och det är just den man vill se.
        ulong now = Time.GetTicksUsec();
        double took = (now - _last) / 1e6;
        _last = now;
        Visible = Settings.Meter;
        _frames++;
        _second += took;
        _worst[_at] = Math.Max(_worst[_at], took);
        if (_second < 1) return;
        double worst = 0;
        foreach (double w in _worst) worst = Math.Max(worst, w);
        _all += _frames;
        string memory = $"Bilder {Performance.GetMonitor(Performance.Monitor.RenderTextureMemUsed) / 1e6:F0} MB, hela spelet {System.Environment.WorkingSet / 1e6:F0} MB.";
        if (Visible) _text.Text = $"{_frames / _second:F0} bilder i sekunden, den sämsta senaste minuten {worst * 1000:F0} ms. {memory}\n{About("\n")}";
        if (now - _told > 60_000_000)
        {
            GD.Print($"Mätare: {_all * 1e6 / (now - _told):F1} bilder i sekunden, den sämsta {worst * 1000:F0} ms. {memory} {About(" ")}");
            (_told, _all) = (now, 0);
        }
        (_frames, _second) = (0, 0);
        _at = (_at + 1) % _worst.Length;
        _worst[_at] = 0;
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
