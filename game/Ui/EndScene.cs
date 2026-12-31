using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Hallonkriget.Game.View;
using Hallonkriget.Game.Net;
using Hallonkriget.Net;
using Hallonkriget.Sim;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Slutscenen, designdokumentet (Seger och förlust): de två gubbarna på gärdsgården och en termos, där förloraren
/// serverar den som vann, eller den egna gubben sitter med tom kopp medan grannen häller upp. En kopp för varje man
/// som vinnaren har kvar, ett fat för varje fågel, och berättaren som sammanfattar kriget. Därefter dagboken
/// (DiaryPage), och matchens statistik (bladet Hela gården, FarmPage). Den visas när matchen har en vinnare, och matchen står stilla. Med fler än två gårdar visas
/// den också för den som är ute medan de andra håller på (Undecided), och då går det att titta på resten.
/// </summary>
public partial class EndScene : CanvasLayer
{
    /// <summary>I stället för en vinnare: spelaren är ute men kriget är inte slut.</summary>
    public const int Undecided = 255;

    private readonly Hud _hud;
    private readonly NarratorLines _lines;
    private readonly byte _winner;
    private readonly SheetPlace _place = new();
    private Button? _lobby;
    private Label? _lobbyLine;

    public EndScene(Hud hud, NarratorLines lines, byte winner)
    {
        (_hud, _lines, _winner) = (hud, lines, winner);
        Layer = 20;
    }

    public bool Decided => _winner != Undecided;

    /// <summary>Vann vi, eller laget vi var med i?</summary>
    private bool Won => Decided && !_hud.State.AreEnemies(_winner, _hud.Me);

    public override void _Ready()
    {
        var root = new Control { Theme = Style.Build() };
        root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(root);
        var shade = new ColorRect { Color = new Color(Style.Ink, 0.55f), MouseFilter = Control.MouseFilterEnum.Ignore };
        shade.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _place.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        root.With(shade, _place, new KeyFocus());
        ShowPicture();
    }

    /// <summary>Ligger dagboken eller statistiken framme, i stället för bilden?</summary>
    private bool _onPage;

    /// <summary>Statistiken handlar om husen och varorna, så efter ett slagfält finns den inte.</summary>
    private (string, Action)? Statistics => _hud.IsField ? null : ("Statistik", ShowFarm);

    /// <summary>Statistiken: bladet Hela gården, för den som vill se i lugn och ro hur det gick till.</summary>
    private void ShowFarm()
    {
        _onPage = true;
        // Lobbyns knapp försvinner med bladet.
        (_lobby, _lobbyLine) = (null, null);
        _place.Clear();
        _place.AddChild(new FarmPage(_hud, ShowPicture, over: true));
    }

    /// <summary>Escape, och telefonens bakåt: från dagboken eller statistiken till bilden.</summary>
    public void PutAwayPage()
    {
        if (_onPage) ShowPicture();
    }

    private void ShowPicture()
    {
        _onPage = false;
        var left = EndPicture.Left.Of(_hud.State, Decided ? _winner : -1);
        _place.Clear();
        if (Phone.IsOn)
        {
            LayBeside(new EndPicture(_hud.Faction, !Decided ? null : Won, left), Story(left));
            return;
        }
        var text = Style.Wrapped(Style.Tale(Story(left)), EndPicture.Wide);
        text.HorizontalAlignment = HorizontalAlignment.Center;

        var rows = new VBoxContainer();
        rows.AddThemeConstantOverride("separation", 12);
        _place.AddChild(new PanelContainer().With(rows));
        rows.With(new EndPicture(_hud.Faction, !Decided ? null : Won, left), text);
        if (WhatDecided(EndPicture.Wide - 120) is { } word) rows.AddChild(word);
        rows.AddChild(Buttons(("Dagboken", ShowDiary), Statistics));
    }

    /// <summary>
    /// På en telefon ryms inte bilden, texten och knapparna under varandra så att texten går att läsa och knapparna att träffa. Där
    /// ligger knapparna under bilden, och texten står bredvid och rullar om den är lång.
    /// </summary>
    private void LayBeside(EndPicture picture, string story)
    {
        const float apart = 16, under = 10, share = 0.61f;
        var panel = new PanelContainer();
        _place.AddChild(panel);
        var room = PhoneRoom() - panel.GetThemeStylebox("panel").GetMinimumSize();
        var buttons = Buttons(("Dagboken", ShowDiary), Statistics);
        var needed = buttons.GetCombinedMinimumSize();
        var size = picture.CustomMinimumSize;
        float wide = Mathf.Min(Mathf.Max(room.X * share, needed.X), (room.Y - under - Phone.Finger) * size.X / size.Y);
        var side = new VBoxContainer();
        side.AddThemeConstantOverride("separation", (int)under);
        side.With(Shrunk(picture, wide / size.X), buttons);

        float read = room.X - Mathf.Max(wide, needed.X) - apart;
        var text = new VBoxContainer();
        text.AddThemeConstantOverride("separation", (int)under);
        text.AddChild(Style.Wrapped(Style.Tale(story), read - ControlExtensions.BarWidth - 3));
        if (WhatDecided(read - ControlExtensions.BarWidth - 3, HorizontalAlignment.Left) is { } word) text.AddChild(word);
        var columns = new HBoxContainer();
        columns.AddThemeConstantOverride("separation", (int)apart);
        panel.AddChild(columns.With(side, new ScrollContainer
        {
            CustomMinimumSize = new Vector2(read, 0), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        }.Rolling(text)));
    }

    /// <summary>Det som ryms bredvid telefonens kamera, med luften som SheetPlace lägger runt ett blad.</summary>
    private Vector2 PhoneRoom()
    {
        var window = GetViewport().GetVisibleRect().Size;
        return new Vector2(window.X - Phone.Left - Phone.Right, window.Y) - Vector2.One * 12;
    }

    /// <summary>En bild med fasta mått, i en annan storlek.</summary>
    private static Control Shrunk(Control picture, float scale)
    {
        picture.Scale = Vector2.One * scale;
        return new Control { CustomMinimumSize = picture.CustomMinimumSize * scale, MouseFilter = Control.MouseFilterEnum.Pass }.With(picture);
    }

    /// <summary>
    /// Efter en förlust vid hallonsnåret säger Sixten eller Major en sak om vad som avgjorde, ur det matchens minne vet. Under
    /// femte speltestet stod där bara "Spela igen", och ingen visste vad man skulle göra annorlunda.
    /// </summary>
    private Label? WhatDecided(float width, HorizontalAlignment align = HorizontalAlignment.Center)
    {
        if (!Decided || Won || !_hud.State.WonAtThicket) return null;
        var voice = NarratorLines.Parse(GameFiles.ReadText("radgivare.json"), _hud.Faction == Faction.Torpet ? "sixten" : "major");
        var said = Style.Wrapped(Style.Text($"{voice.Say("namn", 0)}: ”{BattleReport.LastWord(voice, _hud.State, _hud.Match.Memory)}”"), width);
        said.HorizontalAlignment = align;
        return said;
    }

    public void ShowDiary()
    {
        _onPage = true;
        // Lobbyns knapp försvinner med bilden, och dagboken får en egen.
        (_lobby, _lobbyLine) = (null, null);
        _place.Clear();
        var rows = new VBoxContainer();
        rows.AddThemeConstantOverride("separation", 10);
        _place.AddChild(rows);
        var (diary, buttons) = (new DiaryPage(_hud, _lines, _winner), Buttons(("Tillbaka", ShowPicture), null, onDark: true));
        if (Phone.IsOn) rows.With(Rolled(diary, buttons), buttons);
        else rows.With(diary, buttons);
    }

    /// <summary>På telefonen är uppslaget så brett som skärmen är, för annars går handstilen inte att läsa, och rullar under fingret.</summary>
    private ScrollContainer Rolled(DiaryPage diary, Control buttons)
    {
        var room = PhoneRoom();
        var spread = Shrunk(diary, (room.X - ControlExtensions.BarWidth - 3) / diary.CustomMinimumSize.X);
        return new ScrollContainer
        {
            CustomMinimumSize = new Vector2(room.X, Mathf.Min(spread.CustomMinimumSize.Y, room.Y - 10 - buttons.GetCombinedMinimumSize().Y)),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        }.Rolling(spread);
    }

    /// <summary>
    /// Knapparna längst ner. Dagboken har inget papper bakom dem, och raden under måste vara ljus. På telefonen delar de på bredden
    /// under bilden, för där behöver texten bredvid all plats som blir över.
    /// </summary>
    private Control Buttons((string Text, Action Press) first, (string Text, Action Press)? second, bool onDark = false)
    {
        var row = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter };
        row.AddThemeConstantOverride("separation", 8);
        var again = ("Spela igen", (Action)(() => _hud.AgainRequested?.Invoke()));
        var leave = ("Till huvudmenyn", (Action)(() => _hud.LeaveRequested?.Invoke()));
        var watch = ("Titta på", (Action)_hud.WatchOn);
        var all = new List<(string, Action)> { first };
        if (second is { } more) all.Add(more);
        int before = all.Count;
        if (!Decided) all.Add(watch);
        else if (!_hud.Match.IsNetwork) all.Add(again);
        all.Add(leave);
        bool shared = Phone.IsOn && !onDark;
        if (shared) row.Fill();
        Button Sized(string text)
        {
            var b = MenuParts.Button(text);
            b.CustomMinimumSize = new Vector2(shared ? 104 : Phone.IsOn ? 150 : 168, Phone.Tall(40));
            return shared ? b.Fill() : b;
        }
        foreach (var (text, press) in all) row.AddChild(Sized(text).OnPress(press));
        if (!Decided || _hud.Match is not NetMatch) return row;

        // Mot andra börjar en ny match i lobbyn, med samma grupp. Värden öppnar den, och de andra ser när det är gjort.
        _lobby = Sized("Spela igen");
        row.AddChild(_lobby.OnPress(_hud.ToLobby));
        row.MoveChild(_lobby, before);
        _lobbyLine = Style.Text("", Style.SmallSize, onDark ? Style.PaperLight : Style.Faded);
        _lobbyLine.HorizontalAlignment = HorizontalAlignment.Center;
        var rows = new VBoxContainer();
        rows.With(row, _lobbyLine);
        ShowLobby();
        return rows;
    }

    public override void _Process(double delta)
    {
        ShowLobby();
        if (Phone.IsOn) (_place.OffsetLeft, _place.OffsetRight) = (Phone.Left, -Phone.Right);
    }

    private void ShowLobby()
    {
        if (_lobby is null || !IsInstanceValid(_lobby) || _hud.Match is not NetMatch net) return;
        bool open = net.InLobby || net.CanOpenLobby, over = net.Session.Phase == SessionPhase.Ended;
        _lobby.Disabled = !open;
        string host = net.NameOf(net.Session.HostSeat);
        _lobbyLine!.Text = over ? $"{NetGame.Explain(net.Session).What}" : net.InLobby && !net.Session.IsHost ? $"{host} har öppnat lobbyn igen." : open ? "Samma grupp, i din lobby." : $"Vill ni spela igen öppnar {host} lobbyn.";
    }

    /// <summary>Alla som var emot oss. Delar några gård räknas de upp med komma, så att det inte står "och" två gånger.</summary>
    private string EnemyNames(IEnumerable<int> farms)
    {
        var who = farms.Select(f => Farms.PeopleOn(_hud.Match.Replay, f)).ToList();
        return who.All(w => w.Count == 1) ? string.Join(" och ", who.Select(w => w[0]).Distinct()) : Farms.Listed(who.SelectMany(w => w).Distinct().ToList());
    }

    /// <summary>Förlusterna i journalfilmston: hur länge det varade, vilka som gick hem och vilka som stod kvar, fåglarna också.</summary>
    private string Story(EndPicture.Left left)
    {
        var state = _hud.State;
        if (!Decided) return _lines.Say(_hud.IsField ? "slut_falt_ute" : "slut_ute", 0, ("tid_slut", DiaryWriter.LengthOf(_hud.Player.Defeated ? _hud.Player.DefeatedAt : state.TickCount)));
        bool won = Won;
        // Med flera grannar räcker inte lägret som namn: två av dem kan ha samma som vi. Mot andra har de riktiga namn.
        string other = state.Players.Count == 2 ? _hud.NameOf(1 - _hud.Me) ?? Catalog.Name(state.Players[1 - _hud.Me].Faction)
            : _hud.NameOf(0) is null ? "" : EnemyNames(state.Players.Where(p => state.AreEnemies(p.Id, _hud.Me) && (won || !state.AreEnemies(p.Id, _winner))).Select(p => (int)p.Id));
        int animals = state.Players.Sum(p => p.AnimalsLost), men = state.Players.Sum(p => p.SoldiersLost) - animals;
        string side = won ? "_vinst" : "_forlust";
        int berries = _hud.Data.GoodIndex("hallon");
        var parts = new[]
        {
            _lines.Say((_hud.IsField ? "slut_falt" : state.WonAtThicket ? "slut_snaret" : "slut") + side, 0, ("tid_slut", DiaryWriter.LengthOf(state.TickCount)), ("fiende", other == "" ? "grannarna" : other), ("fiendens", other == "" ? "grannens" : Farms.Genitive(other)),
                ("burkar", NarratorLines.Word(state.JarsMade(_winner)))),
            _lines.Count("slut_hem", men),
            _lines.Count("slut_djur", animals),
            left.Men.Count == 0 && left.Birds > 0 ? _lines.Count("slut_bara_faglar" + side, left.Birds) : _lines.Count("slut_koppar" + side, left.Men.Count),
            left.Men.Count > 0 ? _lines.Count("slut_faglar" + side, left.Birds) : "",
            // På ett slagfält växer inga hallon.
            _hud.IsField ? "" : _lines.Say(state.WonAtThicket ? "slut_sist_snaret" : state.Players.Any(p => p.Produced[berries] > 0) ? "slut_sist" : "slut_sist_kvar", 0),
        };
        return string.Join(" ", parts.Where(p => p != ""));
    }
}

/// <summary>
/// Bilden (art/ui/slutscen.py), lagd i lager: himlen (dag efter en vinst, kväll efter en förlust), vinnarens folk på
/// ängen, den som serverar bakom muren, muren, kopparna, den som sitter, Sixten och Major, och fåglarna vid sina fat.
/// Platserna står i slutscen.json. Är vi ute medan de andra håller på sitter den egna gubben ensam vid termosen.
/// </summary>
public partial class EndPicture : Control
{
    /// <summary>De som vinnaren har kvar: männens enheter, och hur många fåglar av varje slag.</summary>
    public sealed record Left(IReadOnlyList<string> Men, int Geese, int Hens)
    {
        public int Birds => Geese + Hens;

        /// <summary>Gubben och hans gäng dricker sitt kaffe hemma i köket, och de som sitter i vedtraven och hundkojan är inte där.</summary>
        public static Left Of(GameState state, int winner)
        {
            var units = state.People.Where(p => winner >= 0 && !state.AreEnemies(p.Owner, winner) && p.Role == PersonRole.Soldier && p.Unit >= 0).Select(p => state.Data.Units[p.Unit]).Where(u => !u.Household && u.Speed > 0).ToList();
            return new Left(units.Where(u => u.Recruits > 0).Select(u => u.Id).ToList(), units.Count(u => u.Recruits == 0 && !u.Timid), units.Count(u => u.Recruits == 0 && u.Timid));
        }
    }

    public const float Wide = 800;

    /// <summary>Bilderna i gubbarnas ark och hur länge var och en visas, i sekunder. En klunk, en tom kopp som vänds, och en som häller.</summary>
    private static readonly (int Frame, double Seconds)[]
        Sip = { (0, 4.2), (1, 0.13), (2, 0.13), (3, 0.13), (4, 1.3), (5, 0.16), (2, 0.13), (1, 0.13) },
        Empty = { (8, 2.6), (10, 0.2), (6, 3.4), (7, 1.8) },
        Pour = { (0, 3.6), (1, 0.14), (2, 2.4), (1, 0.14) };

    /// <summary>Kvällsljuset över det som ligger framför bakgrunden, som är målad i det.</summary>
    private static readonly Color Dusk = new(1, 0.94f, 0.86f);

    private readonly JsonDocument _json = JsonDocument.Parse(FileAccess.GetFileAsString("res://art/ui/slutscen.json"));
    private readonly Texture2D _back, _wall, _cup, _stream, _animals, _thermos, _sitter, _server;
    private readonly Texture2D? _folk;
    private readonly bool? _won;

    /// <summary>Algot sitter till vänster och Holger till höger. Platserna är uppmätta för den ena sidan och speglas för den andra.</summary>
    private readonly bool _mineIsLeft, _winnerIsLeft, _serverIsLeft;
    private readonly List<(Vector2 At, int Kind)> _men = new();
    private readonly List<Vector2> _cups = new(), _birds = new();
    private readonly int _geese;
    private readonly Color _light;
    private readonly Vector2 _size;
    private double _clock;
    private (int, int, int) _drawn = (-1, -1, -1);

    private Texture2D Load(string name) => HousePictures.For(this, Icons.Symbol("slutscen_" + name));

    private JsonElement At(string name) => _json.RootElement.GetProperty(name);
    private static Vector2 Pair(JsonElement e) => new(e[0].GetSingle(), e[1].GetSingle());
    private static string Man(bool left) => left ? "algot" : "holger";
    private Vector2 Side(Vector2 at, bool mirrored) => mirrored ? new Vector2(_size.X - at.X, at.Y) : at;

    /// <param name="won">Vann vi? Null när vi är ute men kriget inte är slut.</param>
    public EndPicture(Faction me, bool? won, Left left)
    {
        _won = won;
        _mineIsLeft = me == Faction.Torpet;
        _winnerIsLeft = won == true ? _mineIsLeft : !_mineIsLeft;
        // Efter en vinst serverar grannen, och efter en förlust också. Det är koppen som skiljer.
        _serverIsLeft = !_mineIsLeft;
        _size = Pair(At("storlek"));
        _back = Load(won == true ? "dag" : "kvall");
        (_wall, _cup, _stream, _animals, _thermos) = (Load("mur"), Load("kopp"), Load("strale"), Load("djur"), Load("termos"));
        _light = won == true ? Colors.White : Dusk;
        _sitter = Load(Man(_mineIsLeft));
        _server = Load(Man(_serverIsLeft) + "_haller");
        CustomMinimumSize = _size;
        // Folket längst ut går ut över bildens kant.
        ClipContents = true;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        MouseFilter = MouseFilterEnum.Ignore;
        if (won is null) return;

        // Vinnarens folk syns bakom när det är vårt. Ett av varje slag först, sedan om igen.
        if (won == true)
        {
            string camp = _mineIsLeft ? "t" : "s";
            _folk = Load("folk_" + camp);
            var kinds = At("folk").GetProperty(camp).EnumerateArray().Select(k => k.GetString()!).ToList();
            var mixed = left.Men.GroupBy(m => m).SelectMany(g => g.Select((m, i) => (Unit: m, Turn: i))).OrderBy(m => m.Turn).Select(m => Math.Max(0, kinds.IndexOf(m.Unit)));
            _men.AddRange(At("folkplatser").EnumerateArray().Select(Pair).Zip(mixed, (at, kind) => (Side(at, !_winnerIsLeft), kind)).OrderBy(m => m.Item1.Y));
        }
        // Den första koppen hälls upp också när det inte finns någon att ge den till.
        _cups.AddRange(At("koppar").EnumerateArray().Take(Math.Max(1, left.Men.Count)).Select(c => Side(Pair(c), _serverIsLeft)).OrderBy(c => c.Y).ThenBy(c => c.X));
        _geese = left.Geese;
        _birds.AddRange(At("fagelplatser").EnumerateArray().Take(left.Birds).Select(b => Side(Pair(b), !_winnerIsLeft)));
    }

    /// <summary>Den som sitter, den som häller, och vilka fåglar som äter.</summary>
    private (int, int, int) Frames() => (_won == true ? FrameAt(Sip, _clock + 1.5) : FrameAt(Empty, _clock), FrameAt(Pour, _clock), (int)(_clock / 1.3));

    private static int FrameAt((int Frame, double Seconds)[] movement, double clock)
    {
        clock %= movement.Sum(s => s.Seconds);
        foreach (var (frame, seconds) in movement)
        {
            if (clock < seconds) return frame;
            clock -= seconds;
        }
        return movement[0].Frame;
    }

    public override void _Process(double delta)
    {
        _clock += delta;
        if (Frames() != _drawn) QueueRedraw();
    }

    public override void _Draw()
    {
        _drawn = Frames();
        var (sits, pours, pecks) = _drawn;
        DrawTextureRect(_back, new Rect2(Vector2.Zero, _size), false);
        var folkSize = Pair(At("folkruta"));
        var folkFoot = Pair(At("folkfot"));
        // I Storgårdens ark är alla redan spegelvända.
        foreach (var (at, kind) in _men) Sheet(_folk!, kind, folkSize, at - (_winnerIsLeft ? folkFoot : new Vector2(folkSize.X - folkFoot.X, folkFoot.Y)));
        if (_won is not null) Sheet(_server, pours, Pair(At("staruta")), Pair(At(Man(_serverIsLeft) + "_haller")));
        DrawTextureRect(_wall, new Rect2(Vector2.Zero, _size), false, _light);
        foreach (var at in _cups) DrawTextureRect(_cup, new Rect2(at - new Vector2(10, 20), 22, 22), false, _light);
        if (_won is null) DrawTextureRect(_thermos, new Rect2(374, 218, 40, 80), false, _light);
        else if (pours == 0)
        {
            var spout = Pair(At("pip").GetProperty(Man(_serverIsLeft)));
            DrawTextureRect(_stream, new Rect2(spout.X - 4, spout.Y, 8, 285 - spout.Y), false, _light);
        }
        Sheet(_sitter, sits, Pair(At("ruta")), Pair(At(Man(_mineIsLeft))));

        // Vinnarens djur sitter upp. Den andre ligger.
        var frame = Pair(At("djurruta"));
        var foot = Pair(At("djurfot"));
        void Animal(int picture, Vector2 at, bool turned) => Sheet(_animals, picture, frame, at - new Vector2(turned ? frame.X - foot.X : foot.X, foot.Y), turned);
        if (_won is not null || _mineIsLeft) Animal(_won is not null && _winnerIsLeft ? 0 : 1, new Vector2(72, 297), false);
        if (_won is not null || !_mineIsLeft) Animal(_won is not null && !_winnerIsLeft ? 2 : 3, new Vector2(738, 297) + new Vector2(2 * foot.X - frame.X, 0), false);
        for (int i = 0; i < _birds.Count; i++) Animal((i >= _geese ? 6 : _winnerIsLeft ? 4 : 8) + (i * 3 + (pecks + i) / 2) % 2, _birds[i], !_winnerIsLeft);
        DrawRect(new Rect2(Vector2.One * 0.75f, _size - Vector2.One * 1.5f), Style.Ink, false, 1.5f);
    }

    /// <summary>En ruta ur ett ark, med sitt övre vänstra hörn i at. turned: spegelvänd.</summary>
    private void Sheet(Texture2D sheet, int index, Vector2 size, Vector2 at, bool turned = false) =>
        DrawTextureRectRegion(sheet, new Rect2(at, new Vector2(turned ? -size.X : size.X, size.Y)), new Rect2(index * size.X * 2, 0, size * 2), _light);
}
