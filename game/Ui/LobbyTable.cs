using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.View;
using Hallonkriget.Net;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.Ui;

/// <summary>Bordets delar. På en telefon ligger de i var sin flik (LobbyPage.Phone.cs).</summary>
[Flags]
public enum LobbyPart { Map = 1, Rules = 2, Seats = 4, All = Map | Rules | Seats }

/// <summary>
/// Bordet i lobbyn, likadant hos alla: kartan, starten, och en rad per gård med färg, namn, läger, lag och om spelaren är
/// klar. Var och en ändrar sin egen rad, och värden allt annat. Den som delar någons gård står på en egen rad under den.
/// Byggs om när lobbyn ändras.
/// </summary>
public partial class LobbyTable : VBoxContainer
{
    private readonly NetSession _session;
    private readonly HostSession? _host;
    private readonly List<(int Seat, Label Cell)> _links = new();

    private LobbyUpdate Lobby => _session.Lobby;

    /// <summary>Platserna som har en egen gård, i lobbyns ordning.</summary>
    private List<int> Owners => Enumerable.Range(0, Lobby.Slots.Count).Where(i => Lobby.Slots[i].Shares < 0).ToList();

    public LobbyTable(NetSession session, LobbyPart parts = LobbyPart.All)
    {
        (_session, _host) = (session, session as HostSession);
        AddThemeConstantOverride("separation", 10);
        if (parts.HasFlag(LobbyPart.Map)) BuildMap();
        if (parts.HasFlag(LobbyPart.Rules)) BuildRules();
        if (parts.HasFlag(LobbyPart.Seats)) BuildSeats();
    }

    /// <summary>Ett streck mellan delarna.</summary>
    private void Divide()
    {
        if (GetChildCount() > 0) AddChild(Style.Divider());
    }

    private void BuildMap()
    {
        var lobby = Lobby;
        // Nålarna på kartan står där var och en hamnar.
        var farms = LobbyUpdate.Farms(lobby.Slots);
        var pins = farms.Select(i => Paint.Palette[lobby.Slots[i].Color % Paint.Palette.Length]).ToList();
        int own = farms.FindIndex(i => LobbyUpdate.FarmOf(lobby.Slots, i) == LobbyUpdate.FarmOf(lobby.Slots, lobby.You));
        Action<MapInfo>? pick = _host is null ? null : info => _host.SetMap(info.Map);
        this.With(new MapPicker(lobby.MapId, pick, own, Math.Max(2, farms.Count), pins));
    }

    private void BuildRules()
    {
        var lobby = Lobby;
        bool field = MapInfo.IsField(lobby.MapId);
        Divide();
        Control start = _host is not null ? new Choice<MatchStart>(lobby.Start, _host.SetStart, 105, (MatchStart.Normal, "Vanlig"), (MatchStart.Quick, "Snabbstart"))
            : Style.Text(lobby.Start == MatchStart.Quick ? "Snabbstart" : "Vanlig");
        Control victory = _host is not null ? new Choice<VictoryRule>(lobby.Victory, _host.SetVictory, 108, (VictoryRule.ThicketOrStores, "Med hallonen"), (VictoryRule.StoresOnly, "Bara bodarna"))
            : Style.Text(lobby.Victory == VictoryRule.StoresOnly ? "Bara bodarna" : "Med hallonen");
        var meaning = Style.Small((lobby.Start == MatchStart.Quick ? "Alla får en färdig gård. Ungefär fyrtio minuter. " : "Från en stuga och två hus. Ungefär en timme. ")
            + (lobby.Victory == VictoryRule.StoresOnly ? "Ta alla fiendernas förråd." : "Ta fiendernas förråd, eller håll snåret och koka sylt."));
        var rules = new VBoxContainer();
        rules.AddThemeConstantOverride("separation", 4);
        if (_host is null)
        {
            if (field)
            {
                AddChild(rules.With(new HBoxContainer().With(MenuParts.Line("Sikt", Style.Text(Catalog.Name(lobby.Sight)), 38).Fill(), MenuParts.Line("Vinna", Style.Text("Sista man"), 54).Fill()), Style.Small(Catalog.OnTheFieldShort)));
                if (lobby.Sight == SightRule.Seen) rules.AddChild(Style.Small(Catalog.Describe(lobby.Sight)));
                return;
            }
            // Gästen väljer inget, så allt får plats på en rad. På telefonen hade den nästa hamnat nedanför skärmen.
            AddChild(rules.With(new HBoxContainer().With(MenuParts.Line("Start", start, 50).Fill(), MenuParts.Line("Sikt", Style.Text(Catalog.Name(lobby.Sight)), 38).Fill(), MenuParts.Line("Vinna", victory, 54).Fill(), MenuParts.Line("Platser", Style.Text(lobby.Places == PlaceRule.Places ? "Med" : "Utan"), 54)), meaning));
            string more = $"{(lobby.Sight == SightRule.Seen ? Catalog.Describe(lobby.Sight) : "")} {Catalog.Short(lobby.Places)}".Trim();
            if (more != "") rules.AddChild(Style.Small(more));
            return;
        }
        var sight = new Choice<SightRule>(lobby.Sight, _host.SetSight, 134, (SightRule.All, Catalog.Name(SightRule.All)), (SightRule.Seen, Catalog.Name(SightRule.Seen)));
        var places = new Choice<PlaceRule>(lobby.Places, _host.SetPlaces, 108, (PlaceRule.Places, Catalog.Name(PlaceRule.Places)), (PlaceRule.None, Catalog.Name(PlaceRule.None)));
        // Förklaringen har plats för den längsta, så att bladet ligger still när man väljer.
        var seen = new ChoiceLine<SightRule>(352, new[] { SightRule.All, SightRule.Seen }.Select(s => (s, Catalog.Describe(s)))) { Chosen = lobby.Sight }.Fill();
        var taken = new ChoiceLine<PlaceRule>(Phone.IsOn ? 283 : 250, new[] { PlaceRule.Places, PlaceRule.None }.Select(p => (p, Catalog.Short(p)))) { Chosen = lobby.Places };
        // På ett slagfält är det bara sikten som gäller. De andra valen är kvar till nästa karta, och deras plats också.
        Covered Unless(Control rule, string instead = "") => new(rule, "", instead) { IsCovered = field };
        this.With(rules.With(Unless(new HBoxContainer().With(MenuParts.Line("Start", start, 50).Fill(), MenuParts.Line("Vinna", victory, 54)), Catalog.OnTheFieldShort),
            new HBoxContainer().With(MenuParts.Line("Sikt", sight, 50).Fill(), Unless(MenuParts.Line("Platser", places, 54))), Unless(meaning), new HBoxContainer().With(seen, Unless(taken))));
    }

    private void BuildSeats()
    {
        var lobby = Lobby;
        Divide();
        var seats = new VBoxContainer();
        seats.AddThemeConstantOverride("separation", 4);
        var owners = Owners;
        foreach (int owner in owners)
        {
            seats.AddChild(Seat(owner));
            for (int i = 0; i < lobby.Slots.Count; i++)
                if (lobby.Slots[i].Shares == owner) seats.AddChild(Sharer(i));
        }
        for (int i = owners.Count; i < lobby.MaxPlayers; i++) seats.AddChild(FreeSeat());
        AddChild(seats);
    }

    // ---- Att dela gård ----

    /// <summary>Raden för den som delar gården ovanför. Den har gårdens färg, läger och lag, så här står bara vem det är och om den är klar.</summary>
    private HBoxContainer Sharer(int index)
    {
        var slot = Lobby.Slots[index];
        var row = new HBoxContainer { CustomMinimumSize = new Vector2(0, Phone.Tall(30)) };
        row.AddThemeConstantOverride("separation", 8);
        var name = Style.Text(slot.Name);
        name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        name.CustomMinimumSize = new Vector2(Mathf.Min(170, name.GetThemeDefaultFont().GetStringSize(slot.Name, HorizontalAlignment.Left, -1, Style.TextSize).X + 2), 0);
        // På den egna gården står det i svart: där är det viktigt vem som är med och styr.
        int ours = LobbyUpdate.FarmOf(Lobby.Slots, Lobby.You);
        var with = Style.Text($"delar gård med {(slot.Shares == Lobby.You ? "dig" : Lobby.Slots[slot.Shares].Name)}", Style.SmallSize, slot.Shares == ours ? Style.Ink : Style.Faded).Fill();
        with.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        // Namnet står en bit in, under namnet på den som har gården.
        row.With(Middle(new ColorSwatch(Paint.Palette[slot.Color % Paint.Palette.Length], false)), new Control { CustomMinimumSize = new Vector2(48, 0) }, name, with);
        // Är kartan full men inte den största byter värden till en med plats, som när någon kommer.
        if (index == Lobby.You && Owners.Count < MapInfo.ForMatch().Max(m => m.Map.Starts.Length)) row.AddChild(Sit("Egen gård", ""));
        return row.With(ReadyCell(index), Remover(index));
    }

    /// <summary>Knappen på raden för någon annans gård, eller på den egna raden för den som delar. En dators gård går inte att dela.</summary>
    private Control Sit(string text, string name)
    {
        var b = MenuParts.Button(text, Phone.Tall(34));
        b.CustomMinimumSize = new Vector2(b.GetThemeDefaultFont().GetStringSize(text, HorizontalAlignment.Left, -1, Style.TextSize).X + 24, Phone.Tall(34));
        return Middle(b.OnPress(() => _session.Sit(name)));
    }

    /// <summary>Ändrar raden: sin egen, eller en datorspelares för värden. Null när man inte får.</summary>
    private Action<LobbySlot>? Changer(int index)
    {
        var slot = Lobby.Slots[index];
        if (index == Lobby.You)
            return _host is not null ? to => _host.SetOwn(to.Faction, to.Team, to.Color) : to => ((ClientSession)_session).Choose(to.Faction, slot.Ready, to.Team, to.Color);
        if (_host is not null && slot.Kind == SlotKind.Computer) return to => _host.SetComputer(index, to.Faction, to.Difficulty, to.Team, to.Color);
        return null;
    }

    private Control Seat(int index)
    {
        var slot = Lobby.Slots[index];
        var change = Changer(index);
        bool computer = slot.Kind == SlotKind.Computer;
        var row = new HBoxContainer { CustomMinimumSize = new Vector2(0, Phone.Tall(40)) };
        row.AddThemeConstantOverride("separation", 8);

        var swatch = new ColorSwatch(Paint.Palette[slot.Color % Paint.Palette.Length], change is not null) { TooltipText = "" };
        if (change is not null) swatch.OnPress(() => change(slot with { Color = NextColor(slot.Color) }));
        row.AddChild(Middle(swatch));
        row.AddChild(new DollIcon(slot.Faction == Faction.Torpet ? "t_gubben" : "s_gubben", 38));
        var name = Style.Text(slot.Name).Fill();
        name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        row.AddChild(name);
        if (!computer && LobbyUpdate.FarmOf(Lobby.Slots, Lobby.You) != index) row.AddChild(Sit("Dela gård", slot.Name));

        // Ett klick går till nästa: lägret, laget, och hur bra datorn är.
        row.AddChild(Turner(Catalog.Name(slot.Faction), 112, change is null ? null : () => change(slot with { Faction = slot.Faction == Faction.Torpet ? Faction.Storgarden : Faction.Torpet })));
        if (Lobby.MaxPlayers > 2)
            row.AddChild(Turner(slot.Team == 0 ? "Eget lag" : $"Lag {slot.Team}", 84, change is null ? null : () => change(slot with { Team = (byte)((slot.Team + 1) % (HostSession.TeamCount + 1)) })));
        if (computer) row.AddChild(Turner(Level(slot.Difficulty), 104, change is null ? null : () => change(slot with { Difficulty = (Difficulty)(((int)slot.Difficulty + 1) % 3) })));
        else row.AddChild(ReadyCell(index));
        return row.With(Remover(index));
    }

    private Label ReadyCell(int index)
    {
        bool ready = Lobby.Slots[index].Ready;
        var cell = Cell(ready ? "Klar" : "Väljer", 104, ready ? Style.Green : Style.Faded);
        _links.Add((index, cell));
        return cell;
    }

    /// <summary>Värdens kryss, som tar bort någon ur lobbyn.</summary>
    private Control Remover(int index)
    {
        if (_host is null || index == 0) return new Control { CustomMinimumSize = new Vector2(Phone.Tall(32), 0) };
        var remove = new IconButton(Icons.Symbol("stang"), Phone.Tall(32)) { IconSize = 18 };
        remove.OnPress(() => _host.Remove(index));
        return Middle(remove);
    }

    /// <summary>Nästa färg som ingen annan har.</summary>
    private byte NextColor(byte color)
    {
        do color = (byte)((color + 1) % HostSession.ColorCount);
        while (Lobby.Slots.Any(s => s.Color == color) && Owners.Count < HostSession.ColorCount);
        return color;
    }

    private Control FreeSeat()
    {
        var row = new HBoxContainer { CustomMinimumSize = new Vector2(0, Phone.Tall(40)) };
        row.AddThemeConstantOverride("separation", 8);
        row.With(new Control { CustomMinimumSize = new Vector2(42 + Phone.Tall(28), 0) }, Style.Text("Ledig plats", color: Style.Faded).Fill());
        if (_host is null) return row;
        var add = MenuParts.Button("Låt datorn spela");
        add.CustomMinimumSize = new Vector2(160, Phone.Tall(34));
        // Lägret som färst har, och vid lika det som värden inte har. Spelar man i lag fylls det minsta på.
        var slots = Owners.Select(i => Lobby.Slots[i]).ToList();
        int torpet = slots.Count(s => s.Faction == Faction.Torpet), storgarden = slots.Count - torpet;
        var faction = torpet != storgarden ? (torpet < storgarden ? Faction.Torpet : Faction.Storgarden) : slots[0].Faction == Faction.Torpet ? Faction.Storgarden : Faction.Torpet;
        byte team = slots.All(s => s.Team == 0) ? (byte)0 : (byte)(slots.Count(s => s.Team == 1) <= slots.Count(s => s.Team == 2) ? 1 : 2);
        add.Disabled = Lobby.Slots.Count >= Lockstep.MaxSeats;
        return row.With(Middle(add.OnPress(() => _host.AddComputer(faction, Difficulty.Normal, team))), new Control { CustomMinimumSize = new Vector2(Phone.Tall(32), 0) });
    }

    /// <summary>Hur långt bort var och en är, bredvid Klar. Uppdateras utan att bygga om något.</summary>
    public void RefreshLinks()
    {
        foreach (var (seat, cell) in _links)
        {
            if (seat >= _session.Status.Players.Count || seat >= Lobby.Slots.Count) continue;
            var link = _session.Status.Players[seat];
            string word = Lobby.Slots[seat].Ready ? "Klar" : "Väljer";
            cell.Text = link.State == LinkState.Gone ? "Svarar inte" : link.PingMs > 0 ? $"{word}, {link.PingMs} ms" : word;
        }
    }

    /// <summary>De andra på vår gård.</summary>
    private static List<string> Mates(LobbyUpdate lobby)
    {
        int farm = LobbyUpdate.FarmOf(lobby.Slots, lobby.You);
        return Enumerable.Range(0, lobby.Slots.Count).Where(i => i != lobby.You && LobbyUpdate.FarmOf(lobby.Slots, i) == farm).Select(i => lobby.Slots[i].Name).ToList();
    }

    /// <summary>
    /// Raden bredvid knapparna. Först vem vi delar gård med, så att ingen upptäcker det först i matchen, och sedan vad som återstår
    /// innan den kan börja, så att ingen undrar över en knapp som inte går att trycka på.
    /// </summary>
    /// <param name="placed">Fick vi dela gård för att alla var tagna när vi kom?</param>
    public static string StatusOf(NetSession session, bool placed)
    {
        string shares = Mates(session.Lobby) is not { Count: > 0 } mates ? "" : $"{(placed ? "Alla gårdar är tagna, så du" : "Du")} delar gård med {Farms.Listed(mates)}.";
        return $"{shares} {WaitsFor(session)}".Trim();
    }

    private static string WaitsFor(NetSession session)
    {
        var lobby = session.Lobby;
        string first = lobby.Slots[0].Name;
        if (session is not HostSession host)
        {
            var me = lobby.Slots[lobby.You];
            return me.Ready ? $"Väntar på att {first} startar." : me.Shares >= 0 ? $"Tryck på Klar. {first} startar." : $"Välj läger och tryck på Klar. {first} startar.";
        }
        if (lobby.Slots.Count < 2) return "Väntar på att någon ansluter. Datorn kan också spela.";
        if (host.FarmCount < 2) return "Någon måste vara mot er, till exempel datorn.";
        if (!host.HasEnemies) return "Alla är i samma lag. Någon måste vara mot er.";
        var choosing = lobby.Slots.Where(s => s.Kind != SlotKind.Computer && !s.Ready).Select(s => s.Name).ToList();
        return choosing.Count > 0 ? $"Väntar på att {Farms.Listed(choosing)} trycker på Klar." : "";
    }

    private static T Middle<T>(T control) where T : Control
    {
        control.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        return control;
    }

    /// <summary>En knapp som byter till nästa val, eller bara texten för den som inte får ändra.</summary>
    private static Control Turner(string text, float width, Action? next)
    {
        if (next is null) return Cell(text, width, Style.Ink);
        var b = MenuParts.Button(text);
        b.CustomMinimumSize = new Vector2(width, Phone.Tall(34));
        return Middle(b.OnPress(next));
    }

    private static Label Cell(string text, float width, Color color)
    {
        var label = Style.Text(text, Style.SmallSize + 1, color);
        label.CustomMinimumSize = new Vector2(width, 0);
        label.HorizontalAlignment = HorizontalAlignment.Center;
        return label;
    }

    private static string Level(Difficulty d) => d switch { Difficulty.Easy => "Lätt", Difficulty.Hard => "Svår", _ => "Normal" };
}

/// <summary>Spelarens färg som en liten tygbit. Går den att byta är den en knapp.</summary>
public partial class ColorSwatch : Button
{
    private readonly Color _color;

    public ColorSwatch(Color color, bool pressable)
    {
        _color = color;
        Disabled = !pressable;
        CustomMinimumSize = Vector2.One * Phone.Tall(28);
        FocusMode = FocusModeEnum.None;
        if (!pressable) MouseFilter = MouseFilterEnum.Ignore;
        else MouseDefaultCursorShape = CursorShape.PointingHand;
    }

    public override void _Draw()
    {
        var box = new Rect2(Vector2.One * 6, Size - Vector2.One * 12);
        if (Disabled) box = new Rect2(new Vector2((Size.X - 8) / 2, 2), new Vector2(8, Size.Y - 4));
        DrawRect(box, _color);
        DrawRect(box, Style.Ink, false, 1.4f);
    }
}
