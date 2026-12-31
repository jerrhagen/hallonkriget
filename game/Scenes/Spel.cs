using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Hallonkriget.Game.Net;
using Hallonkriget.Game.Ui;
using Hallonkriget.Game.View;
using Hallonkriget.Sim.Campaign;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Replay;

namespace Hallonkriget.Game;

/// <summary>
/// Där spelet börjar: visar huvudmenyn, eller gården när en match är vald, och byter mellan dem.
///
/// Med argument på kommandoraden (efter "--") hoppar spelet över menyn och startar i en gård; de står i
/// Gard.cs. --meny visar menyn ändå, och --meny=nytt|ladda|flera|repriser|boken|installningar öppnar en av dess
/// sidor, --meny=filmen spelar journalfilmen ovanpå den, och --titta=fil.hkr spelar upp en repris.
/// --meny=kampanj visar kartbordet; --klarade=4 låtsas att så många uppdrag är klarade, och --efter=gassen att man
/// just kommer från ett. --berattelse=gassen visar sidorna kring ett uppdrag, och --sida=fore|efter|tidning en av dem;
/// --berattelse=epilog slutet, med --sida=1 till 4. --resultat=35,2,8,mjölkpallen,boden är det tidningen vet: minuter,
/// egna och grannens hemgångna, ett hus som togs och ett som förlorades.
/// --utgavor=http://127.0.0.1:8000/svar.json frågar någon annan än GitHub om det finns en nyare version (NewVersion.cs).
/// --lobby=vard och --lobby=adress blir värd eller ansluter genast, med --namn=Kalle och --port=7958. --takt=8 låter
/// matchen gå åtta gånger fortare (samma i alla fönster).
/// Argumenten för skärmbilder (Regi.cs) fungerar på båda ställena.
/// --surfplatta låtsas att datorn är en surfplatta (Tablet.cs), och --latta-bilder läser kartans bilder i halva upplösningen.
/// --matare=5 mäter fem sekunder, skriver vad en bildruta kostar och avslutar (Matare.cs).
/// </summary>
public partial class Spel : Node
{
    private GameData _data = null!;
    private Node? _shown;

    // Svarar null så länge matchen räknas.
    private Func<Gard?>? _loading;

    /// <summary>Säger varför filen inte gick att öppna, när det gick fel.</summary>
    private Func<string?>? _whyNot;
    private LoadingSign? _sign;

    /// <summary>Ett sparat spel spelas upp, och det som visas står still så länge.</summary>
    public static bool Loading { get; private set; }

    public override void _Ready()
    {
        var args = Arguments.Parse();
        // Först i loggen, för den som letar efter ett fel och för tools/provstart.py.
        GD.Print($"Hallonkriget {GameVersion.Current}, bygge {Tablet.Build}. {Tablet.Mode}. Språk {Language.OfDevice}.");
        LightPictures.Decide(args, Settings.ReadLightPictures());
        if (Tablet.IsOn) GD.Print($"Kartans bilder är {LightPictures.Named}.");
        View.WarmStart.Begin();
        bool staged = Regi.IsWanted(args);
        if (args.TryGetValue("takt", out var pace)) NetGame.Pace = int.Parse(pace);
        // Före allt annat: på en skärmbild frågas ingen router, och inga riktiga adresser visas.
        var regi = staged ? new Regi(args) { Name = "Regi" } : null;
        // På en skärmbild bestämmer kommandoraden fönstrets storlek, inte spelarens inställningar. Den som provspelar
        // med --spela har egna inställningar, och de ska gå att prova.
        Settings.Load(staged && !args.ContainsKey("spela") ? null : GetWindow());
        View.Daylight.Read(args);
        if (args.TryGetValue("storlek", out var scale)) GetWindow().ContentScaleFactor = int.Parse(scale) / 100f;
        else if (Phone.IsOn) GetWindow().ContentScaleFactor = Settings.Scale / 100f;
        Phone.TurnWithTheHand();
        Style.Fit(GetTree().Root);
        GetTree().Root.SizeChanged += OnScale;
        Settings.Changed += OnScale;
        _data = GameFiles.LoadData();
        if (Tablet.IsOn)
        {
            // Plattans bakåtknapp är Escape (_Notification) och stänger inte spelet.
            GetTree().QuitOnGoBack = false;
            AddChild(new Fingers());
            AddChild(new FrameMeter());
            WeightTrials.Read(args);
            AddChild(new ScreenKeyboard());
        }

        // Bara när någon spelar på riktigt: skärmbilder, prov och matcher från kommandoraden frågar inte.
        if (args.TryGetValue("utgavor", out var question)) AddChild(new NewVersion(question));
        else if (args.Count == 0 && Settings.NewVersions) AddChild(new NewVersion());

        if (args.TryGetValue("klarade", out var done)) CampaignProgress.Pretend(_data, int.Parse(done));
        if (args.TryGetValue("berattelse", out var story)) ShowStaged(story, args);
        else if (args.GetValueOrDefault("meny") == "kampanj") ShowTable(args.GetValueOrDefault("efter", ""));
        else if (args.Count == 0 || args.ContainsKey("meny") || args.ContainsKey("lobby")) ShowMenu(args.GetValueOrDefault("meny", args.ContainsKey("lobby") ? "flera" : ""));
        else if (args.TryGetValue("titta", out var film)) Watch(() => ReplayMatch.Load(film, _data).At(args.TryGetValue("spola", out var to) ? (int)(float.Parse(to, System.Globalization.CultureInfo.InvariantCulture) * 60 * Hallonkriget.Sim.GameState.TicksPerSecond) : 0), null);
        else ShowFarm(new Gard { Name = "Gard", Data = _data, Args = args });
        // Menyn är redan framme bakom filmen. Bara den som startar spelet på riktigt får se den av sig själv.
        if (args.GetValueOrDefault("meny") == "filmen" || args.Count == 0 && JournalFilm.IsWanted) ShowFilm();
        if (args.TryGetValue("ladda", out var file)) GetTree().CreateTimer(3).Timeout += () => LoadTimed(file);
        if (regi is not null) AddChild(regi);
        if (args.ContainsKey("matare")) AddChild(new Matare(args));
    }

    /// <summary>
    /// --meny --ladda=fil.hkr gör som Fortsätt när menyn har stått i tre sekunder, och säger hur lång tid det tog tills gården syntes.
    /// </summary>
    private void LoadTimed(string file)
    {
        long asked = Stopwatch.GetTimestamp();
        Load(file);
        RenderingServer.FramePostDraw += Seen;
        void Seen()
        {
            if (_shown is not Gard) return;
            RenderingServer.FramePostDraw -= Seen;
            GD.Print($"Gården syns {Stopwatch.GetElapsedTime(asked).TotalMilliseconds:F0} ms efter Fortsätt");
        }
    }

    public override void _ExitTree()
    {
        // Porten i värdens router stängs innan spelet gör det.
        RouterPort.Finish();
        Pointer.Forget();
        GetTree().Root.SizeChanged -= OnScale;
        Settings.Changed -= OnScale;
    }

    public override void _Notification(int what)
    {
        if (what != NotificationWMGoBackRequest || !Tablet.IsOn) return;
        foreach (bool down in new[] { true, false }) Input.ParseInputEvent(new InputEventKey { Keycode = Key.Escape, PhysicalKeycode = Key.Escape, Pressed = down });
    }

    /// <summary>Materialen i gränssnittet räknas om till skärmens punkter när fönstret eller gränssnittet byter storlek.</summary>
    private void OnScale() => Style.Fit(GetTree().Root);

    /// <summary>back: bladet vänds åt andra hållet, för den som går tillbaka till menyn.</summary>
    private void Show(Node node, bool back = false)
    {
        if (_shown is not null) PageTurn.Away(this, back);
        // Efter en lång match är husens bilder 180 MB, och menyn behöver dem inte. De släpps när gårdens noder är borta (Sweep).
        if (_shown is Gard) HouseArt.ForgetAll();
        _shown?.QueueFree();
        _shown = node;
        AddChild(node);
        Pointer.Show(Pointer.Kind.Hand, GetViewport().GetFinalTransform().X.X);
    }

    private void ShowMenu(string page = "")
    {
        var menu = new MainMenu(_data, page) { Name = "Huvudmeny", BookTopicWanted = Arguments.Parse().TryGetValue("bok", out var topic) ? BookTopic.Named(_data, BookPage.Read(_data), topic) : null };
        menu.StartRequested += choice => ShowFarm(new Gard { Name = "Gard", Data = _data, Choice = choice });
        menu.LoadRequested += Load;
        menu.WatchRequested += path => Watch(() => ReplayMatch.Load(path, _data), null);
        menu.CampaignRequested += () => ShowTable();
        menu.FilmRequested += ShowFilm;
        // Lobbyn har lagt matchen i NetGame, där gården hämtar den.
        menu.NetMatchStarted += () => ShowFarm(new Gard { Name = "Gard" });
        Show(menu, back: true);
    }

    /// <summary>Journalfilmen ovanpå menyn, som är kvar när den är slut.</summary>
    private void ShowFilm()
    {
        if (HasNode("Journalfilm") || !JournalFilm.Exists) return;
        var film = new JournalFilm { Name = "Journalfilm" };
        film.Finished += film.QueueFree;
        AddChild(film);
    }

    /// <summary>Kampanjens kartbord. after är uppdraget man just har spelat, och at det man har läst om.</summary>
    private void ShowTable(string after = "", string at = "")
    {
        var table = new CampaignTable(_data, after, at) { Name = "Kartbord" };
        table.StartRequested += m => ShowStory(new[] { Storybook.Before(m) }, "Till gården", () => ShowFarm(new Gard { Name = "Gard", Data = _data, Choice = MatchChoice.ForMission(m.Id) }));
        table.ReadRequested += (m, pages) => ShowStory(pages, "Till kartbordet", () => ShowTable(at: m.Id));
        table.MenuRequested += () => ShowMenu();
        Show(table);
    }

    /// <summary>Slår upp bilderboken, och går vidare när den är läst eller hoppad över.</summary>
    private void ShowStory(IEnumerable<Func<Control>> pages, string last, Action then)
    {
        var book = new Storybook(pages, last) { Name = "Berattelse" };
        bool closed = false;
        book.Finished += () =>
        {
            // Två tryck i samma bildruta ska inte starta två gårdar.
            if (closed) return;
            closed = true;
            then();
        };
        Show(book);
    }

    /// <summary>Sidorna direkt från kommandoraden.</summary>
    private void ShowStaged(string id, Dictionary<string, string> args)
    {
        List<Func<Control>> pages;
        string page = args.GetValueOrDefault("sida", "");
        if (_data.Campaign.Find(id) is not { } mission)
        {
            pages = Storybook.Epilogue(_data.Campaign).ToList();
            if (int.TryParse(page, out int number)) pages = pages.GetRange(number - 1, 1);
        }
        else
        {
            if (args.TryGetValue("resultat", out var result))
            {
                var r = result.Split(',').Concat(new[] { "", "", "", "", "" }).ToArray();
                static int Number(string s) => s == "" ? 0 : int.Parse(s);
                static string[] House(string s) => s == "" ? Array.Empty<string>() : new[] { s };
                CampaignLog.Pretend(id, new MissionResult(Number(r[0]), Number(r[1]), Number(r[2]), House(r[3]), House(r[4])));
            }
            pages = page switch
            {
                "fore" => new() { Storybook.Before(mission) },
                "efter" => new() { Storybook.After(mission) },
                "tidning" => new() { Storybook.Paper(mission) },
                _ => Storybook.Following(_data, mission).Prepend(Storybook.Before(mission)).ToList(),
            };
        }
        ShowStory(pages, "Till kartbordet", () => ShowTable(at: id));
    }

    private void ShowFarm(Gard farm)
    {
        farm.TableRequested += id => ShowTable(id);
        farm.StoryRequested += id => ShowStory(Storybook.Following(_data, _data.Campaign.Find(id)!), "Till kartbordet", () => ShowTable(id));
        farm.MenuRequested += () => ShowMenu();
        farm.LobbyRequested += () => ShowMenu("flera");
        farm.StartRequested += choice => ShowFarm(new Gard { Name = "Gard", Data = _data, Choice = choice });
        farm.LoadRequested += Load;
        farm.ReplaysRequested += () => ShowMenu("repriser");
        farm.JumpRequested += (tick, player) => Watch(() =>
        {
            var match = farm.Watched!.At(tick, part => _sign!.Part = part);
            match.WatchAs(player);
            return match;
        }, farm.Seen);
        Show(farm);
    }

    /// <summary>
    /// Oftast läses ögonblicksbilden i sparfilen, på mindre än en tiondels sekund. Är den från en annan version av spelet
    /// spelas matchen upp från början i stället, och det kan ta många sekunder. Därför görs det vid sidan av, så att
    /// fönstret inte fryser. Det man kom ifrån ligger kvar tills matchen är klar.
    /// </summary>
    private void Load(string path) => Prepare(() =>
    {
        var match = LocalMatch.Load(path, _data);
        // Man får se var man är innan det fortsätter.
        match.Speed = 0;
        return match;
    }, match => new Gard { Name = "Gard", Loaded = match }, () => SaveFiles.ProblemWith(path, _data));

    /// <summary>En repris från början, eller samma repris någon annanstans i matchen.</summary>
    private void Watch(Func<ReplayMatch> open, (Vector2, float, Hud.Tab)? view) => Prepare(open, match => new Gard { Name = "Gard", Watched = match, View = view });

    private void Prepare<T>(Func<T> count, Func<T, Gard> show, Func<string?>? whyNot = null)
    {
        if (_loading is not null) return;
        _whyNot = whyNot;
        Loading = true;
        AddChild(_sign = new LoadingSign());
        var counting = Background.Run(count);
        // Gården själv görs i spelets egen tråd.
        _loading = () => counting.IsCompleted ? show(counting.GetAwaiter().GetResult()) : null;
        if (_shown is not null) _shown.ProcessMode = ProcessModeEnum.Disabled;
    }

    public override void _Process(double delta)
    {
        HousePictures.Sweep();
        if (_loading is null) return;
        Gard? farm = null;
        string? wrong = null;
        try
        {
            farm = _loading();
            if (farm is null) return;
        }
        catch (Exception ex)
        {
            wrong = ex.Message;
        }
        _loading = null;
        Loading = false;
        _sign?.QueueFree();
        _sign = null;
        if (_shown is not null) _shown.ProcessMode = ProcessModeEnum.Inherit;
        if (farm is not null)
        {
            ShowFarm(farm);
            return;
        }
        GD.PrintErr($"Kunde inte ladda: {wrong}");
        // Direkt från kommandoraden finns ingen sida att säga det på.
        if (_shown is null) ShowMenu("repriser");
        string? why = _whyNot?.Invoke();
        (_shown as MainMenu)?.LoadFailed(why);
        (_shown as Gard)?.LoadFailed(why);
    }
}

/// <summary>Argumenten efter "--" på kommandoraden: --namn=värde, eller bara --namn.</summary>
public static class Arguments
{
    public static Dictionary<string, string> Parse()
    {
        var result = new Dictionary<string, string>();
        foreach (var arg in OS.GetCmdlineUserArgs())
        {
            var a = arg.TrimStart('-');
            int eq = a.IndexOf('=');
            if (eq < 0) result[a] = "";
            else result[a[..eq]] = a[(eq + 1)..];
        }
        return result;
    }
}
