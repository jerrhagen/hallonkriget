using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using Hallonkriget.Game.Net;
using Hallonkriget.Game.Ui;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game;

/// <summary>
/// En match på gården: kartan, kameran, gränssnittet och tangenterna. Spel.cs skapar den med ett val från
/// menyn, en laddad match, matchen från lobbyn (NetGame.TakeNext) eller argumenten på kommandoraden.
///
/// Styrning: pilar, WASD eller musen mot skärmens kant flyttar kartan, mellersta musknappen drar den och
/// hjulet zoomar mot muspekaren. H visar den egna gården. Vänsterklick väljer och bygger, ett drag väljer
/// alla grupper i rutan, och högerklick ger de valda grupperna order eller avbryter. Escape avbryter och
/// öppnar menyn när inget är valt. Q är stigverktyget, G grusvägen, F1–F4 flikarna och F6 logen. Mellanslag pausar, F växlar mellan vanlig och
/// dubbel fart, och plus och minus zoomar. F5 sparar och F9 laddar snabbsparet. Siffrorna, Tab, R och tangenterna för gruppens order står i GroupKeys.cs. Mot andra: Enter skriver, och E (eller Alt och ett klick) pekar på kartan.
///
/// Från kommandoraden, efter "--": --karta=hemmanet (grannarna: mot datorn), --svarighet=latt|normal|svar,
/// --uppdrag=midsommar spelar ett uppdrag i kampanjen (och då spelar --byggordning dess spelplan), --lager=storgarden, --fro=1958, --byggordning=namn spelar en byggordning åt spelaren, --grannar=1 ger färre grannar än kartan
/// rymmer, --dator låter datorn spela alla gårdarna, --lag=1,2,1,2 ger varje gård ett lag, --snabbstart ger alla en färdig gård, --bara-bodarna stänger av snåret som ett sätt att vinna, --platser lägger ut platserna som gubbarna tar, --spola=minuter spolar fram, --zoom=0.5 och --kamera=x,y (rutor) ställer kameran, --hastighet=2, --utan-papper, --provspara.
/// För skärmbilder: --flik=bygg|forrad|folk|arme öppnar en flik, --valj=lillstugan (eller byggnadsnummer) öppnar
/// en byggnad, --folj=sixten|major låter kameran följa den och skriver ut vad den gör (--gor=ved väljer åt den, se Mascots.Wish, och --gor=varv går runt huset), --grupp=0 väljer en grupp i armén och tittar på den, --bygga=id och --mus=x,y (rutor) visar en byggnad som ska
/// placeras, --gomt=alg får något gömt att hända och --datum=1224 låtsas att det är julafton (se View/Gomt/Secrets.cs), --verktyg=stig|grus|riv väljer verktyget, --slut=vinst|forlust|ute visar slutscenen och --dagbok statistiken. Resten står i Regi.cs.
/// --textmatt=15 låter en låtsad nybörjare spela så många minuter och räknar texten som kommer av sig själv (TextPressure.cs).
/// --larm=hus,arme,grupp låtsas att de larmen pågår (AlarmBar.cs).
/// --autospar=10 sparar av sig självt var tionde sekund, också när Regi spelar.
/// </summary>
public partial class Gard : Node2D
{
    private IMatch _match = null!;
    private WorldView _world = null!;
    private Camera2D _camera = null!;
    private CameraGlide _glide = null!;
    private Hud _hud = null!;
    private AdvisorCorner _advisor = new() { Name = "Radgivare" };
    private CanvasLayer _paper = null!;
    private AutoSaves? _autoSaves;
    private ulong _lastFrame = Time.GetTicksMsec();
    private bool _dragging, _mouseInside = true, _lost;
    private Vector2 _mouseAt;
    private (Vector2 At, Vector2 Zoom) _cameraAt;

    /// <summary>Gården som visas just nu, eller null i huvudmenyn. Ljudet lyssnar på dess match.</summary>
    public static Gard? Open { get; private set; }

    /// <summary>Hur matchen börjar: valet i menyn, en laddad match, eller argumenten om inget av dem finns.</summary>
    public MatchChoice? Choice { get; init; }
    public LocalMatch? Loaded { get; init; }

    /// <summary>En repris att titta på, och var kameran stod, om vi redan höll på.</summary>
    public ReplayMatch? Watched { get; init; }
    public (Vector2 At, float Zoom, Hud.Tab Tab)? View { get; init; }

    /// <summary>Speldatan som redan är läst. Den ändras aldrig, så alla matcher kan dela på den.</summary>
    public Hallonkriget.Sim.Data.GameData? Data { get; init; }
    public Dictionary<string, string> Args { get; set; } = new();

    public event System.Action? MenuRequested, ReplaysRequested;

    /// <summary>Samma repris vid ett annat tick, eller med någon annans ögon.</summary>
    public event System.Action<int, int>? JumpRequested;
    public event System.Action<MatchChoice>? StartRequested;
    public event System.Action<string>? LoadRequested;

    /// <summary>Till lobbyn igen, med samma grupp. Den ligger då i NetGame.</summary>
    public event System.Action? LobbyRequested;

    /// <summary>Till kampanjens kartbord, från uppdraget med det här id:t.</summary>
    public event System.Action<string>? TableRequested;

    /// <summary>Uppdraget är klarat och berättelsen går vidare.</summary>
    public event System.Action<string>? StoryRequested;

    /// <summary>Det rådgivaren och berättaren säger, för den som spelar genom Regi.cs.</summary>
    public event System.Action<string>? Spoken;

    public IMatch Match => _match;
    public WorldView World => _world;
    public Camera2D Camera => _camera;

    /// <summary>Det som syns just nu, för den som ska se samma ställe i en annan del av reprisen.</summary>
    public (Vector2 At, float Zoom, Hud.Tab Tab) Seen => (_camera.Position, _camera.Zoom.X, _hud.Current);

    // Filen där matchen ligger som repris, eller tomt när den var för kort.
    private string? _replay;

    // Och där den hamnar, redan medan den spelas i en match mot andra.
    private readonly string _replayFile = ReplayFiles.Fresh;

    /// <summary>Matchen är just avgjord och kameran är på väg dit.</summary>
    public bool IsDeciding => _hud.IsDeciding;

    public override void _Ready()
    {
        // Kommer vi från lobbyn ligger matchen färdig. Byggordning och spolning finns bara i en egen match.
        var net = NetGame.TakeNext();
        if (net is null && Loaded is null && Watched is null && Choice is null && Args.Count == 0) Args = Arguments.Parse();
        var data = net?.Data ?? Loaded?.Data ?? Watched?.Data ?? Data ?? GameFiles.LoadData();
        var local = net is not null || Watched is not null ? null : Loaded ?? Choice?.Begin(data) ?? (Args.ContainsKey("dator") || Args.ContainsKey("lag") ? FromArgs().StartPosed(data, Args.ContainsKey("dator"), Teams()) : FromArgs().Begin(data));
        _match = (IMatch?)net ?? (IMatch?)Watched ?? local!;
        Icons.Begin(BuildPage.Pictures(data, _match.State, _match.LocalPlayer));

        if (local is not null && Args.TryGetValue("byggordning", out var order))
        {
            if (local.State.Mission is { } mission) local.MissionPilot = new Hallonkriget.Sim.Campaign.MissionPlanPlayer(GameFiles.LoadMissionPlan(mission.Mission.Id, data));
            else local.Autopilot = new Hallonkriget.Sim.Ai.BuildOrderPlayer(GameFiles.LoadBuildOrder(order, data), 0);
        }
        if (local is not null && Args.ContainsKey("textmatt"))
            local.Newcomer = new Hallonkriget.Sim.Ai.AdvicePlayer(data, GameFiles.ReadText("radgivare.json"), local.State.Players[0].Faction, 0, local.State.Start, local.State.HasThicketVictory, places: local.State.PlaceRule)
                { Hand = int.Parse(Args.GetValueOrDefault("hand", "6")) * GameState.TicksPerSecond, Breath = Phone.IsOn ? Hallonkriget.Sim.Advice.Advisor.PhoneBreath : 0 };
        if (Advises) _advisor.Attach(_match);
        if (local is not null && Args.TryGetValue("spola", out var minutes))
            local.FastForward((int)(float.Parse(minutes, CultureInfo.InvariantCulture) * 60 * GameState.TicksPerSecond));
        if (local is not null) Motiv.From(Args)?.Await(local);

        _world = new WorldView { Name = "Varld" };
        AddChild(_world);
        _world.Attach(_match);

        _camera = new Camera2D { Name = "Kamera" };
        AddChild(_camera);
        // På ett slagfält börjar man längre ut, så att flera led syns på en gång.
        _camera.Zoom = Vector2.One * (View?.Zoom ?? (_match.State.IsBattlefield ? 0.25f : 0.5f));
        ShowHome();
        if (View is { } view) _camera.Position = view.At;
        if (Args.TryGetValue("kamera", out var cam))
        {
            var xy = cam.Split(',');
            _camera.Position = Lay.Point(new Vector2(float.Parse(xy[0], CultureInfo.InvariantCulture),
                float.Parse(xy[1], CultureInfo.InvariantCulture)) * WorldView.Tile);
        }
        if (Args.TryGetValue("zoom", out var z))
        {
            _camera.Zoom = Vector2.One * float.Parse(z, CultureInfo.InvariantCulture);
            if (cam is null) ShowHome();
        }

        _glide = new CameraGlide(_camera) { AtOnce = Regi.Active };

        _hud = new Hud { Name = "Hud" };
        AddChild(_hud);
        _hud.Attach(_match, _world, _camera);
        // Först av allt: vad som än går sönder längre ner ska det gå att spara, komma till huvudmenyn och avsluta.
        _hud.Spoken += line => Spoken?.Invoke(line);
        _hud.SaveRequested = path => Save(path);
        _hud.LoadRequested = path => LoadRequested?.Invoke(path);
        _hud.ViewRequested = (factor, at, aside) => _glide.Move(factor, at - GetViewportRect().Size / 2, aside);
        _hud.JumpRequested = tick => JumpRequested?.Invoke(tick, _match.Viewer);
        _hud.EyesRequested = player => JumpRequested?.Invoke(_match.State.TickCount, player);
        _hud.LeaveRequested = () => { SaveOnLeaving(); LeaveNoMark(); MenuRequested?.Invoke(); };
        _hud.ReplaysRequested = () => ReplaysRequested?.Invoke();
        _hud.QuitRequested = () => { SaveOnLeaving(); GetTree().Quit(); };
        _hud.LobbyRequested = () => LobbyRequested?.Invoke();
        _hud.TableRequested = () => { SaveOnLeaving(); LeaveNoMark(); TableRequested?.Invoke(_match.Replay.MissionId); };
        _hud.StoryRequested = () => { SaveOnLeaving(); LeaveNoMark(); StoryRequested?.Invoke(_match.Replay.MissionId); };
        _hud.AgainRequested = () => StartRequested?.Invoke(MatchChoice.Again(_match.Replay));
        if (View is { } shown) _hud.ShowTab(shown.Tab);
        _advisor.Card = _hud.Card;
        _advisor.Covered = () => _hud.Blocked || Phone.IsOn && _hud.Card.Visible;
        _advisor.Away = () => _hud.Reading || _hud.MapOpen || _hud.GiftCoversCorner || _hud.CornerNoteReaches(_advisor.Bubble);
        _advisor.Busy = () => _hud.SeesFight;
        _advisor.Fights = () => _hud.Fights;
        _advisor.Crowded = () => _hud.Papers.Any();
        _advisor.Commands = () => Phone.IsOn && _hud.SelectedGroups.Count > 0;
        (_advisor.Order, _advisor.Missed) = (() => _hud.Order, _hud.Missed);
        _advisor.Pointed = () => _hud.Hand is { } hand ? AdvisedPlace.OnScreen(_hud, _advisor).Concat(hand.Taken) : AdvisedPlace.OnScreen(_hud, _advisor);
        _hud.Advice = () => _advisor.Advice;
        // I en repris finns inget hörn att hålla sig undan. Utan den skillnaden blev raden vid musen stående där den först kom upp.
        if (Advises) (_hud.Taken, _hud.Bubble, _hud.BubbleWeight, _hud.BubbleText) = (() => _advisor.Taken, () => _advisor.Bubble, () => _advisor.Shown, () => _advisor.Text);
        _advisor.Picked = _hud.SelectScout;
        _advisor.IsPicked = () => _hud.ScoutSelected;
        _advisor.Dropped = _hud.DropScout;
        _advisor.Sought = () => { if (_hud.Pet is { } pet) _hud.LookAt(pet.Position); };
        _advisor.HasPet = () => _hud.Pet is not null && !_hud.Blocked && !_hud.IsOpening && !_hud.Tools.HasHouse;
        _advisor.CanPick = () => _match.State.CanSendScout(_match.LocalPlayer);
        _advisor.Refused = _hud.PetIsAway;
        _hud.Warns = () => _advisor.Warning;
        _hud.WarnsAbout = () => _advisor.WarnedHouse;
        _world.Mascots.Advice = () => AdvisedPlace.Of(_hud, _advisor);
        _world.Mascots.Wish = Args.GetValueOrDefault("gor");
        AddSecrets();
        if (Advises) AddChild(_advisor);
        _advisor.Spoken += line => Spoken?.Invoke(line);
        if (Args.TryGetValue("valj", out var sel)) Choose(sel);
        if (Args.TryGetValue("flik", out var tab))
            _hud.OpenTab(tab switch { "forrad" => Hud.Tab.Stock, "folk" => Hud.Tab.People, "arme" => Hud.Tab.Army, _ => Hud.Tab.Build });
        if (Args.TryGetValue("grupp", out var grp))
        {
            _hud.SelectGroup(int.Parse(grp));
            if (cam is null) _hud.LookAt(WorldView.TileCenter(_match.State.GroupCenter(_match.State.Groups[int.Parse(grp)])));
        }
        if (Args.TryGetValue("bygga", out var place)) _hud.Tools.Place(data.Building(place));
        if (Args.TryGetValue("verktyg", out var tool))
            _hud.Tools.Use(tool switch { "grus" => MapTools.Tool.Gravel, "riv" => MapTools.Tool.Demolish, _ => MapTools.Tool.Path });
        if (Args.TryGetValue("mus", out var mouse))
        {
            var xy = mouse.Split(',');
            _hud.Tools.MouseMoved(WorldView.TileCenter(new TilePoint(int.Parse(xy[0]), int.Parse(xy[1]))), 0);
        }

        if (Args.ContainsKey("provspara")) TrySaveAndLoad();
        if (Args.TryGetValue("textmatt", out var measured))
            AddChild(new TextPressure(this, _hud, float.Parse(measured, CultureInfo.InvariantCulture), cam is null ? float.Parse(Args.GetValueOrDefault("nara", "1.3"), CultureInfo.InvariantCulture) : null, Args.GetValueOrDefault("textbilder")));
        // Skärmbilder och prov ska inte lämna sparfiler efter sig.
        if (Arguments.Parse().TryGetValue("autospar", out var often)) StartAutoSaves(double.Parse(often, CultureInfo.InvariantCulture));
        else if (!Regi.Active) StartAutoSaves(AutoSaves.Every);

        AddPaper();
        _paper.Visible = !Args.ContainsKey("utan-papper");
        if (Args.TryGetValue("hastighet", out var speed)) _match.Speed = int.Parse(speed);
        if (Args.TryGetValue("slut", out var end)) _hud.ShowEnd(end switch { "forlust" => 1, "ute" => EndScene.Undecided, _ => 0 });
        if (Args.ContainsKey("dagbok")) _hud.ShowDiary();
        if (Args.TryGetValue("larm", out var alarms)) _hud.PretendAlarms(alarms.Split(','));
        if (Args.TryGetValue("bok", out var page)) _hud.OpenBook(BookTopic.Named(data, BookPage.Read(data), page));
        Open = this;
        SaveFiles.Photograph = TakePicture;
        // Bara en match som just börjar från menyn: inte en laddad, inte en repris och inte ett prov.
        if ((Choice is not null || Args.ContainsKey("oppning")) && OpeningView.For(_match, _camera, GetViewportRect().Size) is { } opening)
        {
            _hud.Opening = opening;
            AddChild(opening);
        }
        _camera.ForceUpdateScroll();
        _world.ShowFirst();
    }

    /// <summary>
    /// Märket tas bort innan menyn visas. Menyn läser det när den skapas, och det är före _ExitTree här: annars stod det
    /// "Spelet stängdes oväntat" efter en match som lämnades som den ska, om märket låg kvar från en krasch.
    /// </summary>
    private void LeaveNoMark()
    {
        if (!_lost) _autoSaves?.Finish();
    }

    public override void _ExitTree()
    {
        if (Open == this) (Open, SaveFiles.Photograph) = (null, null);
        // Gick det inte att spara när man lämnade ska det som sparades av sig självt erbjudas i stället.
        if (!_lost) _autoSaves?.Finish();
        // En match mot andra går att titta på också om den inte blev avgjord.
        if (_replay is null && _match.IsNetwork && !Regi.Posed) ReplayFiles.Keep(_match, _replayFile);
        // Så att de andra slipper vänta på den som har gått.
        (_match as NetMatch)?.Dispose();
        // I en repris och på ett slagfält läggs rådgivaren aldrig ut, och då städas han inte bort med gården.
        if (_advisor.GetParent() is null) _advisor.QueueFree();
    }

    /// <summary>--lag=1,2,1,2: laget för varje gård, i startplatsernas ordning.</summary>
    private byte[] Teams() => Args.TryGetValue("lag", out var teams) ? teams.Split(',').Select(byte.Parse).ToArray() : System.Array.Empty<byte>();

    private MatchChoice FromArgs() => new(
        Args.GetValueOrDefault("karta", "hemmanet"),
        Args.GetValueOrDefault("lager") == "storgarden" ? Faction.Storgarden : Faction.Torpet,
        Args.GetValueOrDefault("svarighet") switch
        {
            "latt" => Difficulty.Easy,
            "svar" => Difficulty.Hard,
            _ => Difficulty.Normal,
        },
        Args.TryGetValue("fro", out var seed) ? ulong.Parse(seed) : 1958_07_14UL,
        Args.TryGetValue("grannar", out var others) ? int.Parse(others) : MatchChoice.Everyone)
    {
        Mission = Args.GetValueOrDefault("uppdrag"),
        Start = Args.ContainsKey("snabbstart") ? MatchStart.Quick : MatchStart.Normal,
        Victory = Args.ContainsKey("bara-bodarna") ? VictoryRule.StoresOnly : VictoryRule.ThicketOrStores,
        Sight = Args.GetValueOrDefault("sikt") == "ser" ? SightRule.Seen : SightRule.All,
        Places = Args.ContainsKey("platser") ? PlaceRule.Places : PlaceRule.None,
    };

    /// <summary>Byter till en annan match på plats, för --provspara.</summary>
    public void Replace(IMatch match)
    {
        _match = match;
        _world.Attach(match);
        _hud.Attach(match, _world, _camera);
        if (Advises) _advisor.Attach(match);
        _world.Mascots.Advice = () => AdvisedPlace.Of(_hud, _advisor);
        AddSecrets();
        _world.ShowFirst();
    }

    /// <summary>Det gömda (View/Gomt/). Läggs på när gränssnittet finns, som det lånar loggen och raden vid musen av.</summary>
    private void AddSecrets()
    {
        _world.Secrets = Ornaments.Lay("gomt", _world, () => new Secrets(_world, _hud, Args));
    }

    /// <summary>Öppnar ett hus efter namn eller nummer, för skärmbilder och Regi.cs. Finns det flera är det egna först.</summary>
    public void Choose(string house)
    {
        if (house.StartsWith("person:") || house.StartsWith("folk:"))
        {
            if (Everyone(house).FirstOrDefault() is { } found) _hud.SelectPerson(found.Id);
            return;
        }
        // Helst vårt eget. Med ! före grannens.
        bool mine = !house.StartsWith('!');
        if (int.TryParse(house, out int id)) _hud.SelectBuilding(id);
        else if (_match.State.Buildings.Where(b => b.Def.Id == house.TrimStart('!') && !b.Demolished).OrderBy(b => b.Owner == _match.LocalPlayer == mine ? 0 : 1).FirstOrDefault() is { } found) _hud.SelectBuilding(found.Id);
    }

    /// <summary>Den med numret, eller alla med yrket eller enheten: person:12, folk:barare, folk:rafsbrigaden. Grannens med ! före.</summary>
    public IEnumerable<Sim.People.Person> Everyone(string wanted)
    {
        string who = wanted.Split(':')[1].TrimStart('!');
        bool ours = !wanted.Contains('!');
        return _match.State.People.Where(p => int.TryParse(who, out int number) ? p.Id == number
            : (p.Owner == _match.LocalPlayer) == ours && (p.Unit >= 0 ? _match.Data.Units[p.Unit].Id == who
                : p.Profession == who || who == (p.Role switch { Sim.People.PersonRole.Carrier => "barare", Sim.People.PersonRole.Laborer => "hantlangare", Sim.People.PersonRole.Recruit => "rekryt", _ => "" })));
    }

    private void StartAutoSaves(double seconds)
    {
        _autoSaves = new AutoSaves(GameFiles.SaveDir, seconds, _match.IsNetwork ? _replayFile : null);
        _autoSaves.Failed += why =>
        {
            GD.PrintErr($"Kunde inte spara av sig självt: {why}");
            _hud.Notify("Spelet kan inte spara av sig självt. Är disken full?");
        };
    }

    /// <summary>Matchen är inte avgjord än.</summary>
    private bool Going => _match.State.Mission is { } mission ? mission.Outcome == Hallonkriget.Sim.Campaign.MissionOutcome.Ongoing : _match.State.Winner < 0;

    private bool IsWon => _match.State.Mission is { } mission ? mission.Outcome == Hallonkriget.Sim.Campaign.MissionOutcome.Won : _match.State.HasWon(_match.LocalPlayer);

    private bool Save(string path)
    {
        // Det som är klickat i paus finns inte i reprisen än. Ett enda tick, så kommer det med.
        if (_match is LocalMatch local && _hud.Waiting.Any) local.Step();
        try
        {
            SaveFiles.Save(_match, path);
            _hud.Notify("Sparat.");
            return true;
        }
        catch (System.Exception ex) when (ex is System.IO.IOException or System.UnauthorizedAccessException)
        {
            GD.PrintErr($"Kunde inte spara {path}: {ex.Message}");
            _hud.Notify("Det gick inte att spara.");
            return false;
        }
    }

    /// <summary>
    /// Bilden av gården till sparlistan: det som syns mitt på kartan just nu, utan panelerna runt om. Med menyn öppen är det
    /// bilden från innan den öppnades.
    /// </summary>
    private System.Action<string>? TakePicture()
    {
        if ((_hud.BeforeMenu ?? Screen()) is not { } image) return null;
        // Raden överst, panelen till vänster och rådgivaren i hörnet ska inte vara med.
        float scale = image.GetHeight() / GetViewportRect().Size.Y;
        var room = new Rect2(Hud.MapLeft + 20, 70, GetViewportRect().Size.X - Hud.MapLeft - 330, GetViewportRect().Size.Y - 110);
        var size = new Vector2(room.Size.Y * SaveFiles.PictureShape, room.Size.Y);
        if (size.X > room.Size.X) size = new Vector2(room.Size.X, room.Size.X / SaveFiles.PictureShape);
        return path =>
        {
            var part = image.GetRegion((Rect2I)new Rect2((room.GetCenter() - size / 2) * scale, size * scale));
            part.Resize(SaveFiles.PictureWidth, Mathf.RoundToInt(SaveFiles.PictureWidth / SaveFiles.PictureShape), Image.Interpolation.Lanczos);
            part.SaveJpg(SaveFiles.PictureOf(path), 0.85f);
        };
    }

    /// <summary>Den senast ritade bilden, eller null utan fönster.</summary>
    public Image? Screen() => DisplayServer.GetName() == "headless" ? null : GetViewport().GetTexture().GetImage();

    /// <summary>
    /// Den som lämnar en match mitt i kan fortsätta den från menyn. En avgjord match sparas inte, och en match
    /// mot andra går inte att fortsätta ensam.
    /// </summary>
    private void SaveOnLeaving()
    {
        if (_match is LocalMatch && Going) _lost = !Save(SaveFiles.Left);
    }

    /// <summary>Den laddade filen gick inte att spela upp.</summary>
    public void LoadFailed(string? why) => _hud.Notify(why is null ? "Det gick inte att ladda." : $"Det gick inte att ladda. {why}");

    /// <summary>--provspara: sparar, laddar och jämför kontrollsumman. Skriver resultatet.</summary>
    private void TrySaveAndLoad()
    {
        ulong before = _match.State.Hash();
        int tick = _match.State.TickCount;
        SaveFiles.Save(_match, SaveFiles.Quick);
        Replace(LocalMatch.Load(SaveFiles.Quick, _match.Data));
        GD.Print(_match.State.Hash() == before && _match.State.TickCount == tick
            ? $"Provsparning: samma tillstånd efter laddning, tick {tick}"
            : "Provsparning: FEL, tillståndet skiljer sig efter laddning");
    }

    public override void _Process(double delta)
    {
        _match.Update(delta);
        // Vi har varit borta så länge att matchen räknas om från början.
        if (_match is NetMatch { Next: { } again }) Replace(again);
        SaveByItself();
        if (Advises) _advisor.Visible = !_hud.IsDeciding;
        if (_replay is null && _match.State.Winner >= 0 && !Regi.Posed) _replay = ReplayFiles.Keep(_match, _replayFile) ?? "";

        var pan = Vector2.Zero;
        // Den som skriver till de andra flyttar inte kartan.
        if (GetViewport().GuiGetFocusOwner() is not LineEdit)
        {
            if (Input.IsKeyPressed(Key.Left) || Input.IsKeyPressed(Key.A)) pan.X -= 1;
            if (Input.IsKeyPressed(Key.Right) || Input.IsKeyPressed(Key.D)) pan.X += 1;
            if (Input.IsKeyPressed(Key.Up) || Input.IsKeyPressed(Key.W)) pan.Y -= 1;
            if (Input.IsKeyPressed(Key.Down) || Input.IsKeyPressed(Key.S)) pan.Y += 1;
        }
        if (!Regi.Active && Settings.EdgeScroll) pan += EdgePan();
        pan += FingerPush;
        FollowMascot();
        // Den som flyttar kartan själv har slutat följa.
        if (pan != Vector2.Zero || _dragging)
        {
            _hud.Follow(null);
            _hud.LetMapBe();
        }
        _hud.KeepUp(delta);
        // På telefonen räknas det utan lådan, så att det inte ändras när den öppnas.
        _glide.Farthest = Overview.Farthest(_match.State.Map, GetViewportRect().Size - new Vector2(Phone.IsOn ? Phone.Left + Phone.Right : Hud.MapLeft, 0));
        _glide.Advance((float)delta, pan, 7 * Settings.MapSpeed);
        var free = _camera.Position;
        // Stängs lådan på telefonen glider kartans kant tillbaka i stället för att hoppa.
        _left = Phone.IsOn && _left > Hud.MapLeft + 1 ? Mathf.Lerp(Hud.MapLeft, _left, Mathf.Exp(-9 * (float)delta)) : Hud.MapLeft;
        ClampCamera();
        _glide.Settle(_camera.Position - free);
        // Rullar kartan under en stilla mus pekar den på en ny ruta: huset som ska placeras följer med.
        if ((_camera.Position, _camera.Zoom) != _cameraAt && _mouseAt != Vector2.Zero && !Tablet.Fingers) _hud.Tools.MouseMoved(Lay.Ground(_camera.Position + (_mouseAt - GetViewportRect().Size / 2) / _camera.Zoom.X), Input.GetMouseButtonMask());
        _cameraAt = (_camera.Position, _camera.Zoom);
    }

    /// <summary>
    /// Var femte minut medan matchen går. När den är avgjord finns det inget att fortsätta. Tiden tas från klockan: Godot
    /// kortar delta när datorn inte hinner med, och då skulle den som har en långsam dator få vänta längst.
    /// </summary>
    private void SaveByItself()
    {
        ulong now = Time.GetTicksMsec();
        double seconds = (now - _lastFrame) / 1000.0;
        _lastFrame = now;
        if (_autoSaves is null) return;
        if (Going) _autoSaves.Update(_match.Speed == 0 ? 0 : seconds, _match.Pack, TakePicture);
        else
        {
            _autoSaves.Finish();
            _autoSaves = null;
            if (_match is LocalMatch && IsWon) WonMatches.Note(GameFiles.SaveDir, _match.Replay, System.DateTime.Now);
        }
    }

    /// <summary>--folj=sixten eller major: kameran följer den, och det den gör skrivs ut.</summary>
    private void FollowMascot()
    {
        if (!Args.TryGetValue("folj", out var who) || _world.Mascots.All.FirstOrDefault(m => m.IsCat == (who == "sixten")) is not { Post: not null } pet) return;
        _hud.LookAt(pet.Position);
        if (_followed == pet.Doing) return;
        _followed = pet.Doing;
        GD.Print($"{Catalog.ShortClock(_match.State.Clock)} {_match.State.TickCount / 10} s @{pet.Tile.X},{pet.Tile.Y} {pet.Called}: {pet.Doing}");
    }

    private string _followed = "";

    private void LoadQuick()
    {
        if (_match is LocalMatch && System.IO.File.Exists(SaveFiles.Quick)) LoadRequested?.Invoke(SaveFiles.Quick);
    }

    public override void _UnhandledInput(InputEvent e)
    {
        // Fingrarnas mus är till för gränssnittet. Kartan får veta vad fingrarna gör av Fingers.cs.
        if (Tablet.IsOn && e is InputEventMouse { Device: Fingers.Made }) return;
        if (e is InputEventKey { Pressed: true, Echo: false } key)
        {
            if (_hud.Blocked)
            {
                if (key.Keycode == Key.Escape) _hud.Escape();
                // Efter slutet är det här man vill tillbaka till snabbsparet.
                if (key.Keycode == Key.F9 && _hud.Ended) LoadQuick();
                return;
            }
            if (key.Keycode == Key.Space) _hud.TogglePause();
            if (_match is ReplayMatch && key.Keycode is >= Key.Key1 and <= Key.Key4) _match.Speed = 1 << (int)(key.Keycode - Key.Key1);
            if (key.Keycode is Key.Plus or Key.KpAdd or Key.Equal) ZoomBy(1.25f);
            if (key.Keycode is Key.Minus or Key.KpSubtract) ZoomBy(0.8f);
            // Den som skriver till de andra menar tecknet.
            if (GetViewport().GuiGetFocusOwner() is not (LineEdit or TextEdit))
            {
                _hud.Keys.Press(key);
                // Fältet tar inte hand om de här själv, och panelen ska inte byta sida under den som skriver.
                if (key.Keycode is >= Key.F1 and <= Key.F4) _hud.OpenTab((Hud.Tab)(key.Keycode - Key.F1));
                if (key.Keycode == ArmyPage.LodgeKey) _hud.OpenLodge();
            }
            if (key.Keycode == Key.F12) _paper.Visible = !_paper.Visible;
            if (key.Keycode == Key.Escape) _hud.Escape();
            if (key.Keycode == Key.H) ShowHome();
            if (key.Keycode == Key.B) _hud.OpenBook(_hud.PointedTopic());
            if (key.Keycode == Key.Q) _hud.Tools.Toggle(MapTools.Tool.Path);
            if (key.Keycode == Key.G && _match.State.IsGravelUnlocked(_match.LocalPlayer)) _hud.Tools.Toggle(MapTools.Tool.Gravel);
            _hud.Tricks.Press(key.Keycode);
            if (key.Keycode == HeroHome.Key) _hud.Home.Go();
            if (_match.IsNetwork && key.Keycode is Key.Enter or Key.KpEnter) _hud.OpenChat();
            if (_match.IsNetwork && key.Keycode == Key.E) _hud.Tools.Toggle(MapTools.Tool.Point);
            if (key.Keycode == Key.F5 && _match is LocalMatch) Save(SaveFiles.Quick);
            if (key.Keycode == Key.F9) LoadQuick();
        }
        if (e is InputEventMouseButton mb)
        {
            if (mb.Pressed && mb.ButtonIndex == MouseButton.WheelUp) ZoomBy(1.1f, mb.Position);
            if (mb.Pressed && mb.ButtonIndex == MouseButton.WheelDown) ZoomBy(1 / 1.1f, mb.Position);
            if (mb.ButtonIndex == MouseButton.Middle) _glide.Hold(_dragging = mb.Pressed);
            if (mb is { ButtonIndex: MouseButton.Left, Pressed: true, AltPressed: true } && _match.IsNetwork) _hud.Tools.Use(MapTools.Tool.Point);
            if (mb.ButtonIndex == MouseButton.Left) LeftClick(mb);
            if (mb.ButtonIndex == MouseButton.Right) _hud.Tools.Right(mb.Pressed, ToWorld(mb), mb.ShiftPressed);
        }
        if (e is InputEventMouseMotion motion)
        {
            if (_dragging) _glide.Drag(motion.Relative);
            _mouseAt = motion.Position;
            _hud.Tools.MouseMoved(ToWorld(motion), motion.ButtonMask);
        }
    }

    /// <summary>Ett klick utan verktyg och utan drag når också det gömda.</summary>
    private void LeftClick(InputEventMouseButton mb)
    {
        bool free = _hud.Tools.Current == MapTools.Tool.None && !_hud.Blocked;
        if (mb.Pressed) _pressedAt = free ? mb.Position : null;
        else if (_pressedAt is { } from && free && from.DistanceTo(mb.Position) < 10) _world.Secrets?.Click(ToWorld(mb));
        _hud.Tools.Left(mb.Pressed, ToWorld(mb), mb.ShiftPressed);
    }

    private Vector2? _pressedAt;

    /// <summary>Punkten på marken under pekaren. Marken är lyft efter höjden i bilden, och Lay räknar tillbaka.</summary>
    private Vector2 ToWorld(InputEventMouse e) => Lay.Ground(GetCanvasTransform().AffineInverse() * e.Position);

    /// <summary>Flyttar kameran dit, för den som spelar genom Regi.cs.</summary>
    public new void LookAt(Vector2 world) => _hud.LookAt(world);

    /// <summary>Det som ligger över spelet just nu, för den som spelar genom Regi.cs: ", laddar", ", menyn", ", avgörandet", ", slutet" eller inget.</summary>
    public string Over => Spel.Loading ? ", laddar" : _hud.Ended || _match is ReplayMatch { AtEnd: true } ? ", slutet" : _hud.IsDeciding ? ", avgörandet" : _hud.Blocked ? ", menyn" : "";

    /// <summary>Den egna armén på en rad, det som arméfliken visar, för den som spelar genom Regi.cs. Null utan soldater.</summary>
    public string? Army()
    {
        var s = _match.State;
        byte me = (byte)_match.LocalPlayer;
        var groups = s.Groups.Where(g => g.Owner == me && !g.IsEmpty).Select(g =>
        {
            var men = GroupStatus.Members(_hud, g).ToList();
            var at = men[0].Tile;
            return $"{Catalog.UnitName(_hud.Data.Units[g.Unit], _hud.Faction)} {men.Count} @{at.X},{at.Y} {_hud.MoodPercent(men)} % {GroupStatus.Of(_hud, g).Text}";
        }).ToList();
        if (groups.Count == 0 && s.Players[me].SoldiersLost == 0) return null;
        int waiting = s.People.Count(p => p.Owner == me && p.Role == Sim.People.PersonRole.Recruit);
        return $"Armén: {s.ArmySize(me)} kvar, {s.Players[me].SoldiersLost} förlorade, {waiting} rekryter. " + string.Join("; ", groups);
    }

    // ---- Fingrarna (Fingers.cs) ----

    /// <summary>Går det att ta på kartan, eller ligger menyn, boken eller slutet över den?</summary>
    public bool TakesFingers => !_hud.Blocked && !_hud.Reading && !_hud.IsOpening;

    public MapTools Tools => _hud.Tools;
    public GroupTokens Tokens => _hud.Tokens;
    public Minimap Minimap => _hud.Minimap;
    public void SelectGroup(int id) => _hud.SelectGroup(id);

    /// <summary>Det som ligger över kartan och tar emot tryck.</summary>
    public IEnumerable<Rect2> Papers => _hud.OverMap;
    public bool HasAlarms => _hud.AlarmBottom > 0;
    public float CoverBottom(Rect2 box) => _hud.CoverBottom(box.Position.X, box.End.X);
    public bool ScoutSelected => _hud.ScoutSelected;
    public void DropScout() => _hud.DropScout();
    public HeroHome Home => _hud.Home;
    public IReadOnlyList<int> SelectedGroups => _hud.SelectedGroups;
    public bool DrawerOpen => _hud.DrawerOpen;
    public HandBar? Hand => _hud.Hand;
    public Card Card => _hud.Card;
    public Rect2? CornerNote => _hud.CornerNote;

    /// <summary>Ett finger tar i kartan: rutan om huset som ska byggas går undan.</summary>
    public void TouchMap() => _hud.TouchMap();

    /// <summary>Huset som är valt, eller -1. Provet av greppen (GripTrial.cs) ser där om ett tryck tog.</summary>
    public int ChosenHouse
    {
        get => _hud.SelectedBuilding;
        set => _hud.SelectBuilding(value);
    }

    /// <summary>Punkten på marken under fingret.</summary>
    public Vector2 GroundAt(Vector2 screen) => _hud.GroundAt(screen);

    /// <summary>Ett tryck på kartan. Väljer det inget nytt och ger ingen order kan det ha träffat något gömt.</summary>
    public void Tap(Vector2 screen)
    {
        var at = GroundAt(screen);
        bool free = !_hud.Tools.HasSomeoneToOrder && _hud.Tools.Current == MapTools.Tool.None;
        var before = _hud.Opened;
        bool took = _hud.Tools.Tap(at);
        if (free && Manners.Reaches(took, before, _hud.Opened)) _world.Secrets?.Click(at);
        // Det som drogs syns ändå, och en ruta till runt det säger inget.
        if (_hud.Tools.Draws) _hud.Tools.IsPointing = false;
    }

    /// <summary>Fingret drar något mot kartans kant, och då rullar den ditåt.</summary>
    public Vector2 FingerPush { get; set; }

    /// <summary>Kartan stannar när man lägger ett finger på den.</summary>
    public void StopMap() => _glide.Stop();

    /// <summary>Ett eller två fingrar tar tag i kartan, eller släpper den så att den rullar ut.</summary>
    public void HoldMap(bool held) => _glide.Hold(_dragging = held && !_hud.Blocked, CameraGlide.Flick);

    /// <summary>Fingrarna har flyttat sig: middle är mitten mellan dem, by hur långt den gick och factor hur mycket längre isär de är.</summary>
    public void PinchMap(Vector2 middle, Vector2 by, float factor)
    {
        if (!_dragging) return;
        _glide.Drag(by);
        if (factor != 1) _glide.Pinch(factor, middle - GetViewportRect().Size / 2);
    }

    /// <summary>
    /// Plattan visar något annat, eller skärmen släcktes. Systemet kan stänga spelet sedan utan att säga till, så matchen sparas
    /// nu, och den står still när man kommer tillbaka. En match mot andra väntar inte: de andra får vänta en stund på oss
    /// (NetMatch), och vi räknar ikapp när vi är tillbaka.
    /// </summary>
    private void PutAside()
    {
        if (_match is not LocalMatch || !Going || Regi.Active) return;
        SaveOnLeaving();
        _match.Speed = 0;
    }

    /// <summary>Råd om vad man borde bygga hör inte hemma i en repris, och på ett slagfält finns inget att bygga.</summary>
    private bool Advises => Watched is null && !_match.State.IsBattlefield;

    /// <summary>Den egna gården mitt i det som syns bredvid panelen. På ett slagfält den egna armén.</summary>
    private void ShowHome()
    {
        Vector2 middle;
        if (_match.State.IsBattlefield) middle = Field.MiddleOf(_match.State, _match.LocalPlayer);
        else
        {
            var home = _match.State.Buildings.First(b => b.Owner == _match.LocalPlayer);
            middle = new Vector2(home.Origin.X + home.Def.Width / 2f, home.Origin.Y + home.Def.Height / 2f) * WorldView.Tile;
        }
        _camera.Position = Lay.Point(middle) - new Vector2(Hud.MapLeft / 2 / _camera.Zoom.X, 0);
    }

    /// <summary>Musen mot fönstrets kant rullar kartan, när fönstret är aktivt och musen är i det.</summary>
    private Vector2 EdgePan()
    {
        const float edge = 3;
        var window = GetWindow();
        if (_dragging || !window.HasFocus() || !_mouseInside || (Tablet.IsOn && !Tablet.HasMouse)) return Vector2.Zero;
        var at = Pointer.At(window);
        var size = GetViewportRect().Size;
        return new Vector2(at.X >= size.X - edge ? 1 : at.X <= edge ? -1 : 0, at.Y >= size.Y - edge ? 1 : at.Y <= edge ? -1 : 0);
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest && !Regi.Active) SaveOnLeaving();
        if (what == NotificationApplicationPaused) PutAside();
        if (what == NotificationWMMouseEnter) _mouseInside = true;
        if (what == NotificationWMMouseExit) _mouseInside = false;
    }

    private void ZoomBy(float factor, Vector2? mouse = null) => _glide.ZoomBy(factor, mouse is { } at ? at - GetViewportRect().Size / 2 : Vector2.Zero);

    /// <summary>Där kartan börjar just nu, för dess kant.</summary>
    private float _left;

    /// <summary>
    /// Kartan fyller det som syns bredvid panelen, med skogen utanför kanten och lite tomt papper bortom den. Är
    /// kartan mindre än så står den mitt i.
    /// </summary>
    private void ClampCamera()
    {
        var map = _match.State.Map;
        var size = new Vector2(map.Width, map.Height) * WorldView.Tile;
        if (Args.ContainsKey("kamera") || Args.ContainsKey("film"))
        {
            // En skärmbild får titta precis dit den vill.
            _camera.Position = _camera.Position.Clamp(Vector2.Zero, size);
            return;
        }
        var half = GetViewportRect().Size / 2 / _camera.Zoom.X;
        float panel = _left / _camera.Zoom.X;
        // Kartans övre kant ligger högre upp på skärmen där marken är hög.
        const float outside = ForestWall.Seen * WorldView.Tile;
        var min = half - new Vector2(panel + outside, outside + Lay.Height(new Vector2(_camera.Position.X, 0)));
        var max = size - half + Vector2.One * outside;
        _camera.Position = new Vector2(
            min.X > max.X ? (min.X + max.X) / 2 : Mathf.Clamp(_camera.Position.X, min.X, max.X),
            min.Y > max.Y ? (min.Y + max.Y) / 2 : Mathf.Clamp(_camera.Position.Y, min.Y, max.Y));
    }

    private void AddPaper()
    {
        // Under gränssnittet: panelens material har sitt eget papper, och texten ska vara lätt att läsa.
        _paper = new CanvasLayer { Name = "Papper", Layer = 4 };
        AddChild(_paper);
        var material = new ShaderMaterial { Shader = Pictures.Shader("papper") };
        material.SetShaderParameter("paper_texture", Pictures.Get("res://art/ui/papper.png"));
        var rect = new ColorRect { Material = material, MouseFilter = Control.MouseFilterEnum.Ignore };
        rect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _paper.AddChild(WeightTrials.AsPaper(rect));
        _world.Paper = _paper;
    }
}
