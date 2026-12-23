using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Hallonkriget.Game.Net;
using Hallonkriget.Game.Ui;
using Hallonkriget.Game.View;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Replay;

namespace Hallonkriget.Game;

/// <summary>
/// Där spelet börjar: visar huvudmenyn, eller gården när en match är vald, och byter mellan dem.
///
/// Med argument på kommandoraden (efter "--") hoppar spelet över menyn och startar i en gård; de står i
/// Gard.cs. --meny visar menyn ändå, och --meny=nytt|ladda|flera|repriser|installningar öppnar en av dess
/// sidor, och --titta=fil.hkr spelar upp en repris.
/// --meny=kampanj visar kartbordet; --klarade=4 låtsas att så många uppdrag är klarade, och --efter=gassen att man
/// just kommer från ett.
/// --utgavor=http://127.0.0.1:8000/svar.json frågar någon annan än GitHub om det finns en nyare version (NewVersion.cs).
/// --lobby=vard och --lobby=adress blir värd eller ansluter genast, med --namn=Kalle och --port=7958. --takt=8 låter
/// matchen gå åtta gånger fortare (samma i alla fönster).
/// Argumenten för skärmbilder (Regi.cs) fungerar på båda ställena.
/// </summary>
public partial class Spel : Node
{
    private GameData _data = null!;
    private Node? _shown;

    // Svarar null så länge matchen räknas.
    private Func<Gard?>? _loading;
    private LoadingSign? _sign;

    /// <summary>Ett sparat spel spelas upp, och det som visas står still så länge.</summary>
    public static bool Loading { get; private set; }

    public override void _Ready()
    {
        var args = Arguments.Parse();
        // Först i loggen, för den som letar efter ett fel och för tools/provstart.py.
        GD.Print($"Hallonkriget {GameVersion.Current}");
        bool staged = Regi.IsWanted(args);
        if (args.TryGetValue("takt", out var pace)) NetGame.Pace = int.Parse(pace);
        // Före allt annat: på en skärmbild frågas ingen router, och inga riktiga adresser visas.
        var regi = staged ? new Regi(args) { Name = "Regi" } : null;
        // På en skärmbild bestämmer kommandoraden fönstrets storlek, inte spelarens inställningar. Den som provspelar
        // med --spela har egna inställningar, och de ska gå att prova.
        Settings.Load(staged && !args.ContainsKey("spela") ? null : GetWindow());
        if (args.TryGetValue("storlek", out var scale)) GetWindow().ContentScaleFactor = int.Parse(scale) / 100f;
        _data = GameFiles.LoadData();

        // Bara när någon spelar på riktigt: skärmbilder, prov och matcher från kommandoraden frågar inte.
        if (args.TryGetValue("utgavor", out var question)) AddChild(new NewVersion(question));
        else if (args.Count == 0 && Settings.NewVersions) AddChild(new NewVersion());

        if (args.TryGetValue("klarade", out var done)) CampaignProgress.Pretend(_data, int.Parse(done));
        if (args.GetValueOrDefault("meny") == "kampanj") ShowTable(args.GetValueOrDefault("efter", ""));
        else if (args.Count == 0 || args.ContainsKey("meny") || args.ContainsKey("lobby")) ShowMenu(args.GetValueOrDefault("meny", args.ContainsKey("lobby") ? "flera" : ""));
        else if (args.TryGetValue("titta", out var film)) Watch(() => ReplayMatch.Load(film, _data).At(args.TryGetValue("spola", out var to) ? (int)(float.Parse(to, System.Globalization.CultureInfo.InvariantCulture) * 60 * Hallonkriget.Sim.GameState.TicksPerSecond) : 0), null);
        else ShowFarm(new Gard { Name = "Gard", Args = args });
        if (regi is not null) AddChild(regi);
    }

    /// <summary>Porten i värdens router stängs innan spelet gör det.</summary>
    public override void _ExitTree() => RouterPort.Finish();

    private void Show(Node node)
    {
        _shown?.QueueFree();
        _shown = node;
        AddChild(node);
    }

    private void ShowMenu(string page = "")
    {
        var menu = new MainMenu(_data, page) { Name = "Huvudmeny" };
        menu.StartRequested += choice => ShowFarm(new Gard { Name = "Gard", Choice = choice });
        menu.LoadRequested += Load;
        menu.WatchRequested += path => Watch(() => ReplayMatch.Load(path, _data), null);
        menu.CampaignRequested += () => ShowTable();
        // Lobbyn har lagt matchen i NetGame, där gården hämtar den.
        menu.NetMatchStarted += () => ShowFarm(new Gard { Name = "Gard" });
        Show(menu);
    }

    /// <summary>Kampanjens kartbord. after är uppdraget man kommer från, om man gör det.</summary>
    private void ShowTable(string after = "")
    {
        var table = new CampaignTable(_data, after) { Name = "Kartbord" };
        table.StartRequested += id => ShowFarm(new Gard { Name = "Gard", Choice = MatchChoice.ForMission(id) });
        table.MenuRequested += () => ShowMenu();
        Show(table);
    }

    private void ShowFarm(Gard farm)
    {
        farm.TableRequested += ShowTable;
        farm.MenuRequested += () => ShowMenu();
        farm.LobbyRequested += () => ShowMenu("flera");
        farm.StartRequested += choice => ShowFarm(new Gard { Name = "Gard", Choice = choice });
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
    /// Att ladda är att spela upp matchen från början, vilket tar några sekunder för en lång match. Det görs
    /// vid sidan av, så att fönstret inte fryser. Det man kom ifrån ligger kvar tills matchen är klar.
    /// </summary>
    private void Load(string path) => Prepare(() =>
    {
        var match = LocalMatch.Load(path, _data);
        // Man får se var man är innan det fortsätter.
        match.Speed = 0;
        return match;
    }, match => new Gard { Name = "Gard", Loaded = match });

    /// <summary>En repris från början, eller samma repris någon annanstans i matchen.</summary>
    private void Watch(Func<ReplayMatch> open, (Vector2, float, Hud.Tab)? view) => Prepare(open, match => new Gard { Name = "Gard", Watched = match, View = view });

    private void Prepare<T>(Func<T> count, Func<T, Gard> show)
    {
        if (_loading is not null) return;
        Loading = true;
        AddChild(_sign = new LoadingSign());
        var counting = Task.Run(count);
        // Gården själv görs i spelets egen tråd.
        _loading = () => counting.IsCompleted ? show(counting.GetAwaiter().GetResult()) : null;
        if (_shown is not null) _shown.ProcessMode = ProcessModeEnum.Disabled;
    }

    public override void _Process(double delta)
    {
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
        (_shown as MainMenu)?.LoadFailed();
        (_shown as Gard)?.LoadFailed();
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
