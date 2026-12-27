using System;
using System.Linq;
using System.Text.Json;
using Godot;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Dagboken efter matchen: ett uppslag (art/ui/skylt.py) med det som hände till vänster, skrivet av rådgivaren
/// (DiaryWriter), och siffrorna till höger: en rad per sak och en kolumn per gård, den egna först. Är de fler än två
/// har varje gård sin färg från kartan över kolumnen. En sak som ingen har gjort får ingen rad.
/// Den som åt flest pannkakor vinner moraliskt, oavsett vem som tog boden.
/// </summary>
public partial class DiaryPage : Control
{
    /// <summary>Dagboken är skriven för hand. Bara siffrorna till höger står i gränssnittets typsnitt, så att de går att jämföra.</summary>
    private const string Kind = Style.Hand;
    private const int TextSize = Style.HandSize;

    private readonly Hud _hud;
    private readonly DiaryWriter _writer;
    private readonly float _first, _step;
    private readonly int _rowsOnPage;

    /// <summary>Var texten börjar och slutar på vänster och höger sida.</summary>
    private readonly Vector2 _leftPage, _rightPage;
    private Vector2 _page;
    private int _row;
    private float _last, _apart;

    public DiaryPage(Hud hud, NarratorLines lines, byte winner)
    {
        _hud = hud;
        _writer = new DiaryWriter(hud.State, hud.Match.Memory, GameFiles.ReadText("dagboken.json"), lines, winner == EndScene.Undecided ? -1 : winner, AgainstPeople(hud));
        using var doc = JsonDocument.Parse(FileAccess.GetFileAsString("res://art/ui/dagbok.json"));
        var root = doc.RootElement;
        Vector2 Pair(string name) => new(root.GetProperty(name)[0].GetSingle(), root.GetProperty(name)[1].GetSingle());
        CustomMinimumSize = Pair("storlek");
        (_leftPage, _rightPage) = (Pair("vanster"), Pair("hoger"));
        _first = root.GetProperty("forsta_raden").GetSingle();
        _step = root.GetProperty("radavstand").GetSingle();
        _rowsOnPage = (int)((root.GetProperty("sista_raden").GetSingle() - _first) / _step) + 1;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Ready()
    {
        AddChild(new TextureRect
        {
            Texture = HousePictures.For(this, Icons.Symbol("dagbok")), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, Size = CustomMinimumSize,
            MouseFilter = MouseFilterEnum.Ignore,
        });
        WriteStory();
        WriteNumbers();
    }

    /// <summary>Vänster sida: det som hände, och sist hur det gick.</summary>
    private void WriteStory()
    {
        _page = _leftPage;
        _row = 0;
        Write(_writer.Title, _page.X, _first - 36, Style.HandSize + 5);
        Place(Style.Text(Catalog.Clock(_hud.State.Clock).Split(' ')[0], Style.HandSize, Style.Faded, Kind), _page.Y, _first - 36, HorizontalAlignment.Right);
        string verdict = _writer.Verdict;
        foreach (string line in _writer.Choose(RowsOf, _rowsOnPage - RowsOf(verdict) - 1)) Say(line);
        _row++;
        Say(verdict);
    }

    private void WriteNumbers()
    {
        _page = _rightPage;
        // Kolumnernas namn står ovanför den första linjen.
        _row = -1;
        var state = _hud.State;
        var me = _hud.Player;
        // Mot andra står det egna laget först, och namnen över kolumnerna.
        var farms = PlayersNote.InOrder(_hud).ToList();
        (_last, _apart) = farms.Count > 2 ? (_page.Y, 64) : (_page.Y - 20, 110);

        if (farms.Count > 2 || _hud.NameOf(0) is not null)
            for (int i = 0; i < farms.Count; i++) AddChild(new ColorRect
            {
                Color = Minimap.ColorOf(farms[i].Id, me.Id, farms.Count), MouseFilter = MouseFilterEnum.Ignore,
                Position = new Vector2(ColumnAt(i, farms.Count) - (farms.Count > 2 ? 40 : 60), Baseline - 28), Size = new Vector2(farms.Count > 2 ? 40 : 60, 7),
            });
        Row(null, "", farms.Select(p => _hud.NameOf(p.Id) is { } name ? Fitting(p.Id, name, _apart - 8, farms.Count > 2 ? 11 : 13) : Catalog.Name(p.Faction)).ToArray());
        void Line(string? icon, string name, Func<Player, int> of)
        {
            if (farms.Any(p => of(p) > 0)) Row(icon, name, farms.Select(p => of(p).ToString()).ToArray());
        }
        int Good(string id) => _hud.Data.GoodIndex(id);
        Line(Icons.Good(_hud.Data, Good("pannkakor")), "Pannkakor ätna", p => p.Eaten[Good("pannkakor")]);
        Line(Icons.Good(_hud.Data, Good("kaffe")), "Koppar kaffe", p => p.Eaten[Good("kaffe")]);
        Line(Icons.Good(_hud.Data, Good("hallon")), "Hallon plockade", p => p.Produced[Good("hallon")]);
        if (state.HasThicketVictory) Line(Icons.Good(_hud.Data, Good("sylt")), "Burkar sylt", p => p.Produced[Good("sylt")]);
        Line(Icons.Symbol("forrad"), "Varor tillverkade", p => p.Produced.Sum());
        Line(Icons.Symbol("bygg"), "Hus som togs", p => p.BuildingsTaken);
        Line(Icons.Symbol("arme"), "Soldater som gick hem", p => p.SoldiersLost - p.AnimalsLost);
        Line(Icons.Good(_hud.Data, Good("hona")), "Fåglar som sprang hem", p => p.AnimalsLost);
        Line(Icons.Symbol("mata"), "Andra som gav upp", p => p.GaveUp - p.SoldiersLost);
        _row++;
        Say(_writer.Length());
        if (_writer.Moral() is { Length: > 0 } moral) Say(moral);
    }

    /// <summary>Satt det en människa på någon av de andra sidornas gårdar? Två som delar gård spelar oftast mot datorn.</summary>
    private static bool AgainstPeople(Hud hud) =>
        hud.NameOf(0) is not null && hud.State.Players.Any(p => hud.State.AreEnemies(p.Id, hud.Me) && !hud.Match.Replay.Players[p.Id].IsComputer);

    /// <summary>Delar flera gården, och ryms de inte alla, står den första och att de var flera.</summary>
    private string Fitting(int farm, string name, float room, int size)
    {
        var people = Farms.PeopleOn(_hud.Match.Replay, farm);
        if (people.Count < 2 || GetThemeDefaultFont().GetStringSize(name, HorizontalAlignment.Left, -1, size).X <= room) return Shortened(name, room, size);
        const string more = " m.fl.";
        return Shortened(people[0], room - GetThemeDefaultFont().GetStringSize(more, HorizontalAlignment.Left, -1, size).X, size) + more;
    }

    /// <summary>Ett långt namn får inte gå in i kolumnen bredvid.</summary>
    private string Shortened(string name, float room, int size)
    {
        var font = GetThemeDefaultFont();
        string text = name;
        while (text.Length > 1 && font.GetStringSize(text == name ? text : text + "…", HorizontalAlignment.Left, -1, size).X > room) text = text[..^1].TrimEnd();
        return text == name ? name : text + "…";
    }

    private float Baseline => _first + _row * _step;

    /// <summary>Hur många av sidans rader en text tar.</summary>
    private int RowsOf(string text)
    {
        var font = GetThemeFont("font", Kind);
        float height = font.GetMultilineStringSize(text, HorizontalAlignment.Left, _page.Y - _page.X, TextSize).Y;
        return Mathf.RoundToInt(height / font.GetHeight(TextSize));
    }

    /// <summary>En text på sidans linjer, så många rader som den behöver.</summary>
    private void Say(string text)
    {
        var label = Style.Text(text, TextSize, kind: Kind);
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.VerticalAlignment = VerticalAlignment.Top;
        AddChild(label);
        var font = label.GetThemeFont("font");
        label.AddThemeConstantOverride("line_spacing", Mathf.RoundToInt(_step - font.GetHeight(TextSize)));
        label.Position = new Vector2(_page.X, Baseline - 4 - font.GetAscent(TextSize));
        label.Size = new Vector2(_page.Y - _page.X, 0);
        _row += RowsOf(text);
    }

    /// <summary>Kolumnens högerkant. En ensam gård står där den första av två brukar stå.</summary>
    private float ColumnAt(int column, int columns) => _last - (Math.Max(columns, 2) - 1 - column) * _apart;

    private void Row(string? icon, string name, string[] values)
    {
        if (icon is not null)
        {
            var view = new IconView(icon, 26) { Position = new Vector2(_page.X - 2, Baseline - 27), Size = new Vector2(26, 26) };
            AddChild(view);
        }
        if (name != "") Write(name, _page.X + 34, Baseline, TextSize);
        bool head = icon is null;
        for (int i = 0; i < values.Length; i++)
            Place(Style.Text(values[i], !head ? Style.TextSize + 1 : values.Length > 2 ? 13 : Style.SmallSize, head ? Style.Faded : Style.Ink), ColumnAt(i, values.Length), Baseline, HorizontalAlignment.Right);
        _row++;
    }

    private void Write(string text, float x, float baseline, int size) => Place(Style.Text(text, size, kind: Kind), x, baseline, HorizontalAlignment.Left);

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
