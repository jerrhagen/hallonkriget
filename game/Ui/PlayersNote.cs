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
/// ThicketNote det), och ett lag har det gemensamt, på lagets första rad. Delar flera en gård har var och en sin rad, under samma
/// färg.
///
/// Ett klick på namnet flyttar kameran till gården, och på snåret dit. Bredvid en lagkamrat sitter knappen som skickar varor
/// (GiftBox).
///
/// På en telefon står bara vår egen rad, den som håller på att vinna vid snåret och den som det är något fel med, tills man trycker på
/// lappen (Fold).
/// </summary>
public partial class PlayersNote : PanelContainer
{
    private const float Corner = 8;

    /// <summary>Den som svarar så här långsamt får det sagt på raden.</summary>
    private const int SlowMs = 350;

    /// <param name="Player">Gården.</param>
    /// <param name="Seat">Den som sitter där. I en repris, där det inte finns några platser, är den -1.</param>
    /// <param name="First">Gårdens första rad: där står det som gäller gården.</param>
    private sealed record Row(byte Player, int Seat, bool First, Control Color, Label Name, Label State, Label? Jars, ThicketNote.ClockLine? Line, Label? Time)
    {
        /// <summary>Allt på raden, i rutnätets ordning.</summary>
        public List<Control> Cells { get; } = new();
    }

    private readonly Hud _hud;
    private readonly GiftBox _gift;
    private readonly GridContainer _grid = new() { MouseFilter = MouseFilterEnum.Ignore };
    private readonly List<Row> _farms = new();
    private readonly List<Control> _gaps = new();
    private readonly Fold _fold;
    private int _columns;
    private GameState? _shown;

    /// <summary>Musen är på snårets del: då visas platsen på kartan.</summary>
    public bool IsPointedAt { get; private set; }

    public PlayersNote(Hud hud, GiftBox gift)
    {
        (_hud, _gift) = (hud, gift);
        _fold = Fold.On(this, Refresh);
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

    /// <summary>De som sitter på gården, var för sig. På den egna står vi själva först.</summary>
    private List<(int Seat, string Name)> PeopleOn(byte farm) => _hud.Match is NetMatch net
        ? net.SeatsOn(farm).OrderBy(s => s != net.LocalSeat).ThenBy(s => s).Select(s => (s, net.NameOf(s))).ToList()
        : Farms.PeopleOn(_hud.Match.Replay, farm).Select(name => (-1, name)).ToList();

    private void Build()
    {
        _grid.Clear();
        _farms.Clear();
        _gaps.Clear();
        bool thicket = State.HasThicketVictory, mates = State.Players.Any(p => State.AreTeammates(p.Id, _hud.Me)) && _hud.Match is NetMatch && !_hud.IsField;
        _grid.Columns = _columns = 3 + (mates ? 1 : 0) + (thicket ? 4 : 0);
        Player? before = null;
        foreach (var (p, person, onFarm) in InOrder(_hud).SelectMany(p => PeopleOn(p.Id).Select((person, i) => (p, person, i))))
        {
            bool first = onFarm == 0 && (before is null || State.AreEnemies(before.Id, p.Id));
            // Lite luft mellan lagen.
            if (before is not null && first && State.Players.Any(q => q.Team > 0))
                for (int i = 0; i < _grid.Columns; i++) _gaps.Add(Cell(new Control { CustomMinimumSize = new Vector2(0, 5), MouseFilter = MouseFilterEnum.Ignore }));
            before = p;
            int from = _grid.GetChildCount();
            byte id = p.Id;
            var color = new ColorRect { Color = Minimap.ColorOf(id, _hud.Me, State.Players.Count), CustomMinimumSize = new Vector2(6, 20), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };
            var name = Style.Text(person.Name);
            name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            // Ett långt namn kortas, men lappen är inte bredare än den behöver.
            name.CustomMinimumSize = new Vector2(Mathf.Min(116, name.GetThemeDefaultFont().GetStringSize(name.Text, HorizontalAlignment.Left, -1, Style.TextSize).X + 2), 26);
            name.MouseFilter = MouseFilterEnum.Stop;
            name.MouseDefaultCursorShape = CursorShape.PointingHand;
            name.GuiInput += e => { if (IsClick(e) && !Unfolds()) LookAtFarm(id); };
            _hud.Card.Explain(name, c => Explain(c, id, person.Seat, person.Name), onlyHeld: true);
            var state = Style.Small("");
            _grid.With(color, name, state);
            if (mates)
            {
                if (onFarm == 0 && State.AreTeammates(id, _hud.Me))
                {
                    var give = new IconButton(Icons.Symbol("forrad"), Phone.Tall(Tablet.IsOn ? 38 : 28)) { IconSize = Tablet.IsOn ? 28 : 20 };
                    give.OnPress(() => _gift.Toggle(id));
                    _hud.Card.Explain(give, c => c.Title($"Skicka varor till {_hud.Called(id)}"));
                    _grid.AddChild(give);
                }
                else _grid.AddChild(new Control { MouseFilter = MouseFilterEnum.Ignore });
            }
            var row = new Row(id, person.Seat, onFarm == 0, color, name, state, null, null, null);
            if (thicket)
            {
                // Laget har ett läge vid snåret, så det står en gång.
                if (first)
                {
                    var jam = new IconView(Icons.Good(_hud.Data, _hud.Data.GoodIndex("sylt")), 24) { MouseFilter = MouseFilterEnum.Pass };
                    row = row with { Jars = Number(38), Line = new ThicketNote.ClockLine(color.Color), Time = Number(40) };
                    // Knappen för lasset är bredare på en telefon. Med ett kortare streck får lappen ändå plats bredvid raden överst.
                    if (Phone.IsOn && mates) row.Line!.CustomMinimumSize = new Vector2(76, 26);
                    foreach (var part in new Control[] { jam, row.Jars!, row.Line!, row.Time! })
                    {
                        part.MouseFilter = MouseFilterEnum.Stop;
                        part.MouseDefaultCursorShape = CursorShape.PointingHand;
                        part.GuiInput += e => { if (IsClick(e) && !Unfolds()) LookAtThicket(); };
                        part.MouseEntered += () => IsPointedAt = true;
                        part.MouseExited += () => IsPointedAt = false;
                        _hud.Card.Explain(part, c => ThicketNote.Explain(_hud, c), onlyHeld: true);
                        _grid.AddChild(part);
                    }
                }
                else for (int i = 0; i < 4; i++) _grid.AddChild(new Control { MouseFilter = MouseFilterEnum.Ignore });
            }
            for (int i = from; i < _grid.GetChildCount(); i++) row.Cells.Add((Control)_grid.GetChild(i));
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

    private Control Cell(Control cell)
    {
        _grid.AddChild(cell);
        return cell;
    }

    /// <summary>Det första trycket på en telefon fäller bara ut lappen.</summary>
    private bool Unfolds()
    {
        if (!_fold.Press()) return false;
        // Rutan om ett hus ligger ovanpå det som nu fälls ut, och där finns knappen för lasset.
        _hud.Card.PutAway();
        Refresh();
        return true;
    }

    public override void _GuiInput(InputEvent e)
    {
        if (Phone.IsOn && IsClick(e)) Unfolds();
    }

    /// <summary>På en telefon: vilka rader som syns, och strecken bara när lappen är utfälld.</summary>
    private void FoldRows()
    {
        // Rutan med varorna behöver platsen, och har ett eget kryss.
        if (_gift.Visible) _fold.Close();
        bool open = _fold.IsOpen;
        int urgent = State.HasThicketVictory ? ThicketNote.MostUrgent(_hud) : _hud.Me;
        // Ett lag har sitt läge vid snåret på lagets första rad.
        int first = _farms.FindIndex(r => r.Player == urgent || State.AreTeammates(r.Player, (byte)urgent));
        for (int i = 0; i < _farms.Count; i++)
        {
            var row = _farms[i];
            bool shows = open || row.Player == _hud.Me && row.First || i == first || row.State.Text != "" && !State.Players[row.Player].Defeated;
            foreach (var cell in row.Cells) cell.Visible = shows;
        }
        foreach (var gap in _gaps) gap.Visible = open;
        int line = _farms[0].Line is { } own ? _farms[0].Cells.IndexOf(own) : -1;
        if (!open && line >= 0) foreach (var row in _farms) row.Cells[line].Visible = false;
        _grid.Columns = _columns - (!open && line >= 0 ? 1 : 0);
    }

    private static bool IsClick(InputEvent e) => e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true };

    private void Fit()
    {
        var size = GetCombinedMinimumSize();
        float top = _hud.CornerTop(size.X);
        (OffsetLeft, OffsetRight, OffsetTop, OffsetBottom) = (-Corner - size.X, -Corner, top, top + size.Y);
        _gift.Below = OffsetBottom + 4;
    }

    private PlayerLink? LinkOf(int seat) =>
        _hud.Match is NetMatch net && seat >= 0 && seat < net.Session.Status.Players.Count ? net.Session.Status.Players[seat] : null;

    private bool IsUs(int seat) => _hud.Match is NetMatch net && net.LocalSeat == seat;

    /// <summary>Har den som är borta någon kvar på gården, så att datorn inte sköter den?</summary>
    private bool HasKeeper(int farm) => _hud.Match is NetMatch net && net.SeatsOn(farm).Any(s => LinkOf(s) is { State: not LinkState.Computer });

    /// <summary>Det som skiljer sig från att allt är som det ska, i ett ord.</summary>
    private (string Text, Color Color) StateOf(Row row)
    {
        byte player = row.Player;
        if (State.Players[player].Defeated) return (row.First ? "ute" : "", Style.Faded);
        if (LinkOf(row.Seat) is not { } link || IsUs(row.Seat)) return ("", Style.Faded);
        return link.State switch
        {
            LinkState.Gone => ("borta", Style.Red),
            LinkState.CatchingUp => ($"{link.Progress / 10} %", Style.Faded),
            LinkState.Computer when HasKeeper(player) => ("borta", Style.Faded),
            // Den som var datorn från början heter det redan.
            LinkState.Computer when _hud.Called(player) != "Datorn" => ("datorn", Style.Faded),
            LinkState.Here when link.PingMs > SlowMs => ("seg", Style.Faded),
            _ => ("", Style.Faded),
        };
    }

    private void Explain(Card c, byte player, int seat, string name)
    {
        c.Title(name);
        string camp = Catalog.Name(State.Players[player].Faction);
        c.Line(player == _hud.Me ? $"{camp}. {(seat < 0 || IsUs(seat) ? "Det är du." : _hud.IsField ? "Ni delar armé." : "Ni delar gård.")}" : State.AreTeammates(player, _hud.Me) ? $"{camp}. Ni är i samma lag." : $"{camp}.");
        var others = PeopleOn(player).Where(p => p.Name != name).Select(p => p.Name).ToList();
        if (player != _hud.Me && others.Count > 0) c.Line($"Delar {(_hud.IsField ? "armé" : "gård")} med {Farms.Listed(others)}.");
        if (_hud.Match is NetMatch net && LinkOf(seat) is { } link)
        {
            string host = net.Session.HostSeat == seat ? " Värd för matchen." : "";
            if (!IsUs(seat) && link.State == LinkState.Here) c.Line($"Svarar på {link.PingMs} ms.{host}");
            else if (host != "") c.Line(host.Trim());
            if (link.State == LinkState.Gone) c.Line("Har tappat kontakten.", Style.Red);
            if (link.State == LinkState.CatchingUp) c.Line("Är tillbaka och räknar ikapp.");
            if (link.State == LinkState.Computer) c.Line(HasKeeper(player) ? "Är borta." : _hud.IsField ? "Datorn för armén." : "Datorn sköter gården.");
        }
        if (State.Players[player].Defeated) c.Line(_hud.IsField ? "Har ingen kvar på fältet." : "Har inga förråd kvar.");
        c.Line(_hud.IsField ? "Klicka för att se armén." : "Klicka för att se gården.");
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
            var (text, color) = StateOf(row);
            row.State.Text = text;
            row.State.AddThemeColorOverride("font_color", color);
            row.Name.AddThemeColorOverride("font_color", State.Players[row.Player].Defeated ? Style.Faded : Style.Ink);
            if (row.Jars is null) continue;
            ThicketNote.Show(_hud, row.Player, row.Jars, row.Line!, row.Time!);
        }
        if (Phone.IsOn) FoldRows();
    }

    private void LookAtFarm(byte player)
    {
        if (_hud.IsField)
        {
            _hud.LookAt(Field.MiddleOf(State, player, _hud.Eyes.Sees));
            return;
        }
        var home = State.Buildings.FirstOrDefault(b => b.Owner == player && b.Def.IsStorage && b.Stage != BuildingStage.Ruined) ?? State.Buildings.FirstOrDefault(b => b.Owner == player);
        if (home is not null) _hud.LookAt(WorldView.TileCenter(home.Entrance));
    }

    private void LookAtThicket()
    {
        if (State.Thicket is { } a) _hud.LookAt(new Vector2(a.X0 + a.X1 + 1, a.Y0 + a.Y1 + 1) / 2 * WorldView.Tile);
    }
}
