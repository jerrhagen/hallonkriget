using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.Net;
using Hallonkriget.Game.View;
using Hallonkriget.Net;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Vilka som är med i en match mot andra, uppe till höger: en rad per spelare med färgen, namnet och det som är fel med
/// förbindelsen. Det egna laget står först. Avgörs matchen också vid hallonsnåret står läget där på samma rader (annars gör
/// ThicketNote det), och ett lag har det gemensamt, på lagets första rad.
///
/// Ett klick på namnet flyttar kameran till gården, och på snåret dit. Bredvid en lagkamrat sitter knappen som skickar varor
/// (GiftBox).
/// </summary>
public partial class PlayersNote : PanelContainer
{
    private const float Corner = 8;

    /// <summary>Den som svarar så här långsamt får det sagt på raden.</summary>
    private const int SlowMs = 350;

    private sealed record Row(byte Player, Control Color, Label Name, Label State, Label? Jars, ThicketNote.ClockLine? Line, Label? Time);

    private readonly Hud _hud;
    private readonly GiftBox _gift;
    private readonly GridContainer _grid = new() { MouseFilter = MouseFilterEnum.Ignore };
    private readonly List<Row> _farms = new();
    private GameState? _shown;

    /// <summary>Musen är på snårets del: då visas platsen på kartan.</summary>
    public bool IsPointedAt { get; private set; }

    public PlayersNote(Hud hud, GiftBox gift)
    {
        (_hud, _gift) = (hud, gift);
        Visible = false;
        (AnchorLeft, AnchorRight) = (1, 1);
        GrowHorizontal = GrowDirection.Begin;
        MinimumSizeChanged += Fit;
    }

    private GameState State => _hud.State;

    public override void _Ready()
    {
        AddThemeStyleboxOverride("panel", Style.Nine("pratbubbla"));
        _grid.AddThemeConstantOverride("h_separation", 7);
        _grid.AddThemeConstantOverride("v_separation", 1);
        AddChild(_grid);
    }

    /// <summary>Det egna laget först, och där vi själva. Sedan de andra lagen var för sig.</summary>
    public static IEnumerable<Player> InOrder(Hud hud) => hud.State.Players
        .OrderBy(p => p.Id != hud.Me).ThenBy(p => hud.State.AreEnemies(p.Id, hud.Me)).ThenBy(p => p.Team == 0 ? 100 + p.Id : p.Team).ThenBy(p => p.Id);

    private void Build()
    {
        _grid.Clear();
        _farms.Clear();
        bool thicket = State.HasThicketVictory, mates = State.Players.Any(p => State.AreTeammates(p.Id, _hud.Me)) && _hud.Match is NetMatch;
        _grid.Columns = 3 + (mates ? 1 : 0) + (thicket ? 4 : 0);
        Player? before = null;
        foreach (var p in InOrder(_hud))
        {
            bool first = before is null || State.AreEnemies(before.Id, p.Id);
            // Lite luft mellan lagen.
            if (before is not null && first && State.Players.Any(q => q.Team > 0))
                for (int i = 0; i < _grid.Columns; i++) _grid.AddChild(new Control { CustomMinimumSize = new Vector2(0, 5), MouseFilter = MouseFilterEnum.Ignore });
            before = p;
            byte id = p.Id;
            var color = new ColorRect { Color = Minimap.ColorOf(id, _hud.Me, State.Players.Count), CustomMinimumSize = new Vector2(6, 20), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };
            var name = Style.Text(_hud.Called(id));
            name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            // Ett långt namn kortas, men lappen är inte bredare än den behöver.
            name.CustomMinimumSize = new Vector2(Mathf.Min(116, name.GetThemeDefaultFont().GetStringSize(name.Text, HorizontalAlignment.Left, -1, Style.TextSize).X + 2), 26);
            name.MouseFilter = MouseFilterEnum.Stop;
            name.MouseDefaultCursorShape = CursorShape.PointingHand;
            name.GuiInput += e => { if (IsClick(e)) LookAtFarm(id); };
            _hud.Card.Explain(name, c => Explain(c, id));
            var state = Style.Small("");
            _grid.With(color, name, state);
            if (mates)
            {
                if (State.AreTeammates(id, _hud.Me))
                {
                    var give = new IconButton(Icons.Symbol("forrad"), Tablet.IsOn ? 38 : 28) { IconSize = Tablet.IsOn ? 28 : 20 };
                    give.OnPress(() => _gift.Toggle(id));
                    _hud.Card.Explain(give, c => c.Title($"Skicka varor till {_hud.Called(id)}"));
                    _grid.AddChild(give);
                }
                else _grid.AddChild(new Control { MouseFilter = MouseFilterEnum.Ignore });
            }
            var row = new Row(id, color, name, state, null, null, null);
            if (thicket)
            {
                // Laget har ett läge vid snåret, så det står en gång.
                if (first)
                {
                    var jam = new IconView(Icons.Good(_hud.Data, _hud.Data.GoodIndex("sylt")), 24) { MouseFilter = MouseFilterEnum.Pass };
                    row = row with { Jars = Number(38), Line = new ThicketNote.ClockLine(color.Color), Time = Number(40) };
                    foreach (var part in new Control[] { jam, row.Jars!, row.Line!, row.Time! })
                    {
                        part.MouseFilter = MouseFilterEnum.Stop;
                        part.MouseDefaultCursorShape = CursorShape.PointingHand;
                        part.GuiInput += e => { if (IsClick(e)) LookAtThicket(); };
                        part.MouseEntered += () => IsPointedAt = true;
                        part.MouseExited += () => IsPointedAt = false;
                        _hud.Card.Explain(part, c => ThicketNote.Explain(_hud, c));
                        _grid.AddChild(part);
                    }
                }
                else for (int i = 0; i < 4; i++) _grid.AddChild(new Control { MouseFilter = MouseFilterEnum.Ignore });
            }
            _farms.Add(row);
        }
        Fit();

        static Label Number(float width)
        {
            var label = Style.Text("");
            label.HorizontalAlignment = HorizontalAlignment.Right;
            label.CustomMinimumSize = new Vector2(width, 0);
            return label;
        }
    }

    private static bool IsClick(InputEvent e) => e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true };

    private void Fit()
    {
        var size = GetCombinedMinimumSize();
        float top = _hud.CornerTop(size.X);
        (OffsetLeft, OffsetRight, OffsetTop, OffsetBottom) = (-Corner - size.X, -Corner, top, top + size.Y);
        _gift.Below = OffsetBottom + 4;
    }

    private PlayerLink? LinkOf(int player) =>
        _hud.Match is NetMatch net && player < net.Session.Status.Players.Count ? net.Session.Status.Players[player] : null;

    /// <summary>Det som skiljer sig från att allt är som det ska, i ett ord.</summary>
    private (string Text, Color Color) StateOf(byte player)
    {
        if (State.Players[player].Defeated) return ("ute", Style.Faded);
        if (LinkOf(player) is not { } link || player == _hud.Me) return ("", Style.Faded);
        return link.State switch
        {
            LinkState.Gone => ("borta", Style.Red),
            LinkState.CatchingUp => ($"{link.Progress / 10} %", Style.Faded),
            // Den som var datorn från början heter det redan.
            LinkState.Computer when _hud.Called(player) != "Datorn" => ("datorn", Style.Faded),
            LinkState.Here when link.PingMs > SlowMs => ("seg", Style.Faded),
            _ => ("", Style.Faded),
        };
    }

    private void Explain(Card c, byte player)
    {
        c.Title(_hud.Called(player));
        string camp = Catalog.Name(State.Players[player].Faction);
        c.Line(player == _hud.Me ? $"{camp}. Det är du." : State.AreTeammates(player, _hud.Me) ? $"{camp}. Ni är i samma lag." : $"{camp}.");
        if (_hud.Match is NetMatch net && LinkOf(player) is { } link)
        {
            string host = net.Session.HostPlayer == player ? " Värd för matchen." : "";
            if (player != _hud.Me && link.State == LinkState.Here) c.Line($"Svarar på {link.PingMs} ms.{host}");
            else if (host != "") c.Line(host.Trim());
            if (link.State == LinkState.Gone) c.Line("Har tappat kontakten.", Style.Red);
            if (link.State == LinkState.CatchingUp) c.Line("Är tillbaka och räknar ikapp.");
            if (link.State == LinkState.Computer) c.Line("Datorn sköter gården.");
        }
        if (State.Players[player].Defeated) c.Line("Har inga förråd kvar.");
        c.Line("Klicka för att se gården.");
    }

    public void Refresh()
    {
        Visible = _hud.NameOf(0) is not null && _hud.Mission is null;
        if (!Visible) return;
        if (_shown != State)
        {
            _shown = State;
            Build();
        }
        // Raden överst blir smalare när farterna göms, och på en platta avgör det om lappen får plats bredvid.
        else if (Tablet.IsOn) Fit();
        foreach (var row in _farms)
        {
            var (text, color) = StateOf(row.Player);
            row.State.Text = text;
            row.State.AddThemeColorOverride("font_color", color);
            row.Name.AddThemeColorOverride("font_color", State.Players[row.Player].Defeated ? Style.Faded : Style.Ink);
            if (row.Jars is null) continue;
            ThicketNote.Show(_hud, row.Player, row.Jars, row.Line!, row.Time!);
        }
    }

    private void LookAtFarm(byte player)
    {
        var home = State.Buildings.FirstOrDefault(b => b.Owner == player && b.Def.IsStorage && b.Stage != BuildingStage.Ruined) ?? State.Buildings.FirstOrDefault(b => b.Owner == player);
        if (home is not null) _hud.LookAt(WorldView.TileCenter(home.Entrance));
    }

    private void LookAtThicket()
    {
        if (State.Thicket is { } a) _hud.LookAt(new Vector2(a.X0 + a.X1 + 1, a.Y0 + a.Y1 + 1) / 2 * WorldView.Tile);
    }
}
