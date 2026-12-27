using System;
using System.Text;
using Godot;
using Hallonkriget.Sim.Replay;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Frågar GitHub en gång, när spelet startar, vilken utgåva som är den senaste. Är den nyare än den här visar huvudmenyn
/// en rad om det, med en knapp som öppnar sidan. Ingenting hämtas eller installeras av sig självt.
///
/// Frågan är öppen för alla och har ingenting om spelaren eller datorn i sig. Går den inte fram, eller tar den mer än tio
/// sekunder, händer ingenting alls: spelet väntar aldrig på svaret. Det går att stänga av i inställningarna.
/// </summary>
public partial class NewVersion : Node
{
    /// <summary>Sidan med den senaste utgåvan. Knappen öppnar alltid den här, aldrig en adress ur svaret.</summary>
    public const string Page = "https://github.com/jerrhagen/hallonkriget/releases/latest";

    /// <summary>Samma sak för en platta eller telefon: webbsidan har en stor knapp för Android, och på GitHub är filerna små rader långt ner.</summary>
    public const string TabletPage = "https://jerrhagen.github.io/hallonkriget/";
    private const string Question = "https://api.github.com/repos/jerrhagen/hallonkriget/releases/latest";

    private readonly string _question;

    /// <summary>Den nyare versionen, eller null.</summary>
    public static string? Found { get; private set; }

    public static event Action? Changed;

    /// <summary>question är en annan adress att fråga, för prov: --utgavor=http://127.0.0.1:8000/svar.json.</summary>
    public NewVersion(string? question = null) => _question = question ?? Question;

    public override void _Ready()
    {
        var http = new HttpRequest { UseThreads = true, Timeout = 10, BodySizeLimit = 1 << 20 };
        AddChild(http);
        http.RequestCompleted += Answered;
        // GitHub kräver ett namn på den som frågar. Godot skulle annars skicka sitt eget, med operativsystemet i.
        if (http.Request(_question, new[] { "User-Agent: Hallonkriget", "Accept: application/vnd.github+json" }) != Error.Ok) QueueFree();
    }

    private void Answered(long result, long status, string[] headers, byte[] body)
    {
        if (result == (long)HttpRequest.Result.Success && status == 200) Found = VersionTexts.NewerIn(Encoding.UTF8.GetString(body), GameVersion.Current, Tablet.IsOn ? "-android.apk" : "");
        // Till exportens prov och den som läser plattans logg: på en platta går det inte att se varför raden inte kom.
        if (Tablet.IsOn) GD.Print($"Nya versioner: {(HttpRequest.Result)result} {status}, {(Found is null ? "inget nytt" : Found + " finns")}.");
        if (Found is not null) Changed?.Invoke();
        QueueFree();
    }

    public static void OpenPage()
    {
        // Ingen webbläsare när spelet tar skärmbilder eller provspelas.
        if (!Regi.Active) OS.ShellOpen(Tablet.IsOn ? TabletPage : Page);
    }
}
