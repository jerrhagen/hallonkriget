using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Hallonkriget.Game.Ui;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;

namespace Hallonkriget.Game;

/// <summary>
/// Hur mycket text får en ny spelare över sig? --textmatt=15 låter en låtsad nybörjare göra det Sixten säger i femton minuter och skriver
/// hur många texter som kom av sig själva, från vem, hur länge de låg över kartan och hur mycket av den de täckte. Kameran gör som den
/// som är ny: tittar nära på det egna huset, på hela gården och på det som byggs, tjugo sekunder var. Lådan är inskjuten på en telefon,
/// och ingen klickar bort något, så det är mer än en riktig spelare ser av råden och mindre än den ser av det den slår upp själv.
///
/// Varje rad får också sitt slag (Attention): larm, besked eller småprat. Krig är när någon av våra slåss, någon står vid en av våra dörrar
/// eller en armé är på väg hit, och femton sekunder efter det. En match med krig: --snabbstart --textmatt=30, eller --spola=30 --textmatt=45.
///
/// --nara=2 tittar så nära det går på huset (1,3 annars), och med --kamera= står kameran där den står. --hand=25 är en spelare som gör en
/// sak var tjugofemte sekund (6 annars). --textbilder=mapp sparar en bild varje gång en ny text har kommit upp (kräver ett fönster).
///
///     $GODOT --headless --path game --fixed-fps 10 -- --textmatt=15 --telefon --karta=grannarna --peka=800,400
/// </summary>
public partial class TextPressure : Node
{
    private const float Wide = 0.5f, Site = 0.8f;
    private const int Look = 20;

    /// <summary>Så länge efter det sista slaget är det fortfarande krig, i sekunder.</summary>
    private const double WarLasts = 15;

    private sealed record Shown(string By, int From, string Text, Weight Weight, bool War, double Since)
    {
        public double Seconds;
        public float Most;
    }

    private readonly Hud _hud;
    private readonly int _until;
    private readonly float? _close;
    private readonly Vector2 _from;
    private readonly List<string> _said = new();
    private readonly List<Shown> _all = new();
    private readonly Dictionary<string, Shown> _now = new();
    private double _war, _sinceWar = double.MaxValue, _sinceAlarm = double.MaxValue, _warTwo, _alarmed;
    private double _any, _two, _whole, _quiet, _longestQuiet;
    private int _look = -1;
    private readonly string? _pictures;
    private int _picture = -1;
    private string _name = "";

    /// <summary>close är zoomen vid huset, eller null när kameran ska stå still. pictures är mappen som bilderna hamnar i.</summary>
    public TextPressure(Gard farm, Hud hud, float minutes, float? close, string? pictures = null)
    {
        _pictures = pictures;
        (_hud, _until, _close, _from) = (hud, (int)(minutes * 60 * GameState.TicksPerSecond), close, hud.Camera.Position);
        Name = "Textmatt";
        farm.Spoken += _said.Add;
    }

    public override void _Process(double delta)
    {
        var s = _hud.State;
        LookAround(s.TickCount / GameState.TicksPerSecond);
        var screen = _hud.ScreenSize;
        var map = new Rect2(Hud.MapLeft, 0, screen.X - Hud.MapLeft - Phone.Right, screen.Y);
        var view = _hud.World.GetViewport().GetCanvasTransform();
        var seen = _hud.Papers.Concat((_hud.World.Secrets?.Words ?? Array.Empty<(string Name, Rect2 At)>()).Select(w => (w.Name, At: view * w.At)))
            .Select(p => (p.Name, At: p.At.Intersection(map))).Where(p => p.At.HasArea()).ToList();
        _sinceWar = Alarms.IsWar(_hud) ? 0 : _sinceWar + delta;
        bool war = _sinceWar < WarLasts;
        if (war) _war += delta;
        if (war && seen.Count > 1) _warTwo += delta;
        bool alarm = seen.Any(p => _hud.WeightOf(p.Name) == Weight.Alarm);
        // En rad som tar platsen i samma bildruta som larmet försvinner kom efter det, och inte medan det syntes.
        double since = alarm ? _sinceAlarm : _sinceAlarm + delta;
        _sinceAlarm = alarm ? 0 : since;
        if (alarm) _alarmed += delta;
        foreach (var (name, at) in seen)
        {
            string text = TextOf(name);
            if (!_now.TryGetValue(name, out var shown) || shown.Text != text)
            {
                _all.Add(_now[name] = shown = new Shown(name, s.TickCount, text, _hud.WeightOf(name), war, since));
                if (_picture < 0) (_picture, _name) = (5, $"{s.TickCount / 600:00}.{s.TickCount / 10 % 60:00}_{NameOf(shown.Weight)}");
            }
            shown.Seconds += delta;
            shown.Most = Math.Max(shown.Most, at.Area / map.Area);
        }
        foreach (string gone in _now.Keys.Where(k => seen.All(p => p.Name != k)).ToList()) _now.Remove(gone);
        _whole += delta;
        if (seen.Count > 0) _any += delta;
        if (seen.Count > 1) _two += delta;
        _quiet = seen.Count > 0 ? 0 : _quiet + delta;
        _longestQuiet = Math.Max(_longestQuiet, _quiet);
        if (_pictures is not null) TakePicture();
        if (s.TickCount < _until && s.Winner < 0) return;
        Print();
        GetTree().Quit();
    }

    /// <summary>Bara de bildrutor som blir en bild ritas, så att det går fort.</summary>
    private void TakePicture()
    {
        if (_picture == 0) GetViewport().GetTexture().GetImage().SavePng(System.IO.Path.Combine(_pictures!, _name + ".png"));
        if (_picture >= 0) _picture--;
        RenderingServer.RenderLoopEnabled = _picture is >= 0 and <= 3;
    }

    private static string NameOf(Weight w) => w switch { Weight.Alarm => "larm", Weight.News => "besked", _ => "småprat" };

    /// <summary>Det senaste de sade. Radion och vimpeln säger inte till, men var och en av dem är borta en stund mellan texterna.</summary>
    private string TextOf(string name) => name switch
    {
        "berättaren" => _said.FindLast(l => l.Contains("Berättaren:")) ?? "",
        "rådgivaren" => _said.FindLast(l => !l.Contains("Berättaren:") && !l.Contains("Larm:")) ?? "",
        "larm" => _hud.AlarmText,
        _ => _hud.World.Secrets?.Texts is null ? "" : name,
    };

    private void LookAround(int second)
    {
        // Musen i hörnet skjuter annars undan kartan på en dator.
        if (_close is null) _hud.Camera.Position = _from;
        if (_close is not { } close || second / Look == _look) return;
        _look = second / Look;
        var mine = _hud.MyBuildings.Where(b => !b.Def.IsWall).ToList();
        var home = mine.FirstOrDefault(b => b.Def.StartPeople.Length > 0) ?? mine.FirstOrDefault();
        var newest = mine.LastOrDefault(b => b.Stage != BuildingStage.Done) ?? mine.LastOrDefault();
        var (what, zoom) = (_look % 3) switch { 0 => (home, close), 1 => (home, Wide), _ => (newest, Site) };
        if (what is null) return;
        _hud.Camera.Zoom = Vector2.One * zoom;
        _hud.LookAt(WorldView.TileCenter(what.Entrance) - new Vector2(0, WorldView.Tile));
    }

    private void Print()
    {
        static string N(double v, string how = "F0") => v.ToString(how, CultureInfo.InvariantCulture);
        static int Words(string text) => text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
        // "mån 07:12 Sixten: Bygg ..." är inte ord att läsa förrän efter kolonet.
        static string Said(string text) => text.IndexOf(": ", StringComparison.Ordinal) is > 0 and var at ? text[(at + 2)..] : text;
        foreach (var t in _all) GD.Print($"Text: {t.From / 600,2}:{t.From / 10 % 60:00} {t.By} {N(t.Seconds)} s, {N(t.Most * 100)} % av kartan, {NameOf(t.Weight)}{(t.War ? ", krig" : "")}. {Said(t.Text)}");
        static string Bare(Shown t) => string.Concat(Said(t.Text).Where(c => !char.IsDigit(c)));
        double minutes = _whole / 60;
        foreach (var by in _all.GroupBy(t => t.By).OrderByDescending(g => g.Sum(t => t.Seconds)))
            GD.Print($"Texter: {by.Key} {by.Count()} gånger, {N(by.Sum(t => t.Seconds))} s ({N(by.Sum(t => t.Seconds) / _whole * 100)} % av tiden), {N(by.Sum(t => Words(Said(t.Text))))} ord, täcker som mest {N(by.Max(t => t.Most) * 100)} %");
        foreach (bool war in new[] { false, true })
        {
            double time = (war ? _war : _whole - _war) / 60;
            var rows = _all.Where(t => t.War == war).ToList();
            if (time > 0.1) GD.Print($"Texter, {(war ? "krig" : "lugn")}: {rows.Count} på {N(time, "F1")} minuter, {N(rows.Count / time, "F1")} i minuten. " +
                string.Join(", ", new[] { Weight.Alarm, Weight.News, Weight.SmallTalk }.Select(w => $"{NameOf(w)} {rows.Count(t => t.Weight == w)}")) + $". Två på en gång {N(war ? _warTwo : _two - _warTwo)} s.");
        }
        var alarms = _all.Where(t => t.Weight == Weight.Alarm).ToList();
        GD.Print($"Texter, larm: {alarms.Count} rader, något av dem syntes {N(_alarmed)} s. Annat som kom upp medan ett larm syntes: {_all.Count(t => t.Weight != Weight.Alarm && t.Since == 0)}. Småprat inom en halv minut från ett larm: {_all.Count(t => t.Weight == Weight.SmallTalk && t.Since < 30)}. " +
            $"Lika rader inom en minut: {_all.Where((t, i) => _all.Take(i).Any(o => t.From - o.From < 600 && Bare(o) == Bare(t))).Count()}.");
        GD.Print($"Texter, summa: {_all.Count} på {N(minutes, "F1")} minuter. Text över kartan {N(_any / _whole * 100)} % av tiden, två på en gång {N(_two)} s, som längst fritt {N(_longestQuiet)} s. Loggen har {_hud.News.Count} rader.");
        foreach (var line in _hud.News) GD.Print($"Loggen: {line.Tick / 600,2}:{line.Tick / 10 % 60:00} {line.Text}");
    }
}
