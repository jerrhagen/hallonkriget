using System;
using System.Linq;
using System.Text.Json;
using Godot;
using Hallonkriget.Sim;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Statistiken: en sida i rådgivarens dagbok (art/ui/skylt.py) med en rad per sak och en kolumn per gård.
/// Den som åt flest pannkakor vinner moraliskt, oavsett vem som tog boden.
/// </summary>
public partial class DiaryPage : Control
{
    private const float FirstColumn = 400, SecondColumn = 530;

    private readonly Hud _hud;
    private readonly NarratorLines _lines;
    private readonly byte _winner;
    private readonly float _first, _step, _margin;
    private int _row;

    public DiaryPage(Hud hud, NarratorLines lines, byte winner)
    {
        (_hud, _lines, _winner) = (hud, lines, winner);
        using var doc = JsonDocument.Parse(FileAccess.GetFileAsString("res://art/ui/dagbok.json"));
        var root = doc.RootElement;
        CustomMinimumSize = new Vector2(root.GetProperty("storlek")[0].GetSingle(), root.GetProperty("storlek")[1].GetSingle());
        _first = root.GetProperty("forsta_raden").GetSingle();
        _step = root.GetProperty("radavstand").GetSingle();
        _margin = root.GetProperty("marginal").GetSingle() + 14;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Ready()
    {
        var page = new TextureRect
        {
            Texture = GD.Load<Texture2D>(Icons.Symbol("dagbok")), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, Size = CustomMinimumSize,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        AddChild(page);
        var state = _hud.State;
        var me = _hud.Player;
        var them = state.Players.FirstOrDefault(p => p.Id != me.Id) ?? me;
        bool alone = them == me;
        int tick = state.TickCount;

        string whose = _hud.Faction == Faction.Torpet ? "Sixtens" : "Majors";
        Write(whose + " dagbok", _margin, _first - 38, 20);
        var day = Style.Text(Catalog.Clock(tick).Split(' ')[0], 15, Style.Faded);
        Place(day, SecondColumn + 60, _first - 38, HorizontalAlignment.Right);

        Row(null, "", Catalog.Name(me.Faction), alone ? "" : Catalog.Name(them.Faction));
        void Line(string? icon, string name, Func<Player, int> of) => Row(icon, name, of(me).ToString(), alone ? "" : of(them).ToString());
        int Good(string id) => _hud.Data.GoodIndex(id);
        Line(Icons.Good(_hud.Data, Good("pannkakor")), "Pannkakor ätna", p => p.Eaten[Good("pannkakor")]);
        Line(Icons.Good(_hud.Data, Good("kaffe")), "Koppar kaffe", p => p.Eaten[Good("kaffe")]);
        Line(Icons.Good(_hud.Data, Good("hallon")), "Hallon plockade", p => p.Produced[Good("hallon")]);
        Line(Icons.Symbol("forrad"), "Varor tillverkade", p => p.Produced.Sum());
        Line(Icons.Symbol("bygg"), "Hus som togs", p => p.BuildingsTaken);
        Line(Icons.Symbol("arme"), "Soldater som gick hem", p => p.SoldiersLost - p.AnimalsLost);
        Line(Icons.Good(_hud.Data, Good("hona")), "Fåglar som sprang hem", p => p.AnimalsLost);
        Line(Icons.Symbol("mata"), "Gav upp av hunger", p => p.GaveUp);
        _row++;

        int minutes = tick / (60 * GameState.TicksPerSecond);
        Say($"Det varade i {EndScene.Length(tick)}. Det tog {(minutes == 1 ? "en minut" : $"{minutes} minuter")}.");
        Say(_lines.Say(_winner == me.Id ? "dagbok_vinst" : "dagbok_forlust", 0));
        if (alone) return;
        int ours = me.Eaten[Good("pannkakor")], theirs = them.Eaten[Good("pannkakor")];
        Say(_lines.Say(ours > theirs ? "dagbok_moral_vi" : ours < theirs ? "dagbok_moral_de" : "dagbok_moral_lika", 0));
    }

    private float Baseline => _first + _row * _step;

    private void Say(string text)
    {
        Write(text, _margin, Baseline, 15);
        _row++;
    }

    private void Row(string? icon, string name, string mine, string theirs)
    {
        if (icon is not null)
        {
            var view = new IconView(icon, 26) { Position = new Vector2(_margin - 2, Baseline - 27), Size = new Vector2(26, 26) };
            AddChild(view);
        }
        if (name != "") Write(name, _margin + 34, Baseline, 15);
        bool head = icon is null;
        Place(Style.Text(mine, head ? 13 : 16, head ? Style.Faded : Style.Ink), FirstColumn, Baseline, HorizontalAlignment.Right);
        Place(Style.Text(theirs, head ? 13 : 16, head ? Style.Faded : Style.Ink), SecondColumn, Baseline, HorizontalAlignment.Right);
        _row++;
    }

    private void Write(string text, float x, float baseline, int size) => Place(Style.Text(text, size), x, baseline, HorizontalAlignment.Left);

    /// <summary>Texten står på linjen, med vänster eller höger kant i x.</summary>
    private void Place(Label label, float x, float baseline, HorizontalAlignment align)
    {
        AddChild(label);
        var font = label.GetThemeFont("font");
        int size = label.GetThemeFontSize("font_size");
        label.Size = label.GetCombinedMinimumSize();
        float top = baseline - 4 - font.GetAscent(size);
        label.Position = new Vector2(align == HorizontalAlignment.Right ? x - label.Size.X : x, top);
    }
}
