using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Hallonkriget.Sim;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Det tidningen vet om hur ett uppdrag gick: tiden, hur många som gick hem på var sida, och husen som bytte ägare och
/// inte togs tillbaka, som man säger dem i löpande text ("mjölkpallen").
/// </summary>
public sealed record MissionResult(int Minutes, int Home, int TheirHome, string[] Took, string[] Lost)
{
    public static MissionResult Of(GameState state, MatchMemory memory)
    {
        int tick = state.Mission is { EndedAt: > 0 } m ? m.EndedAt : state.TickCount;
        string[] Houses(Func<HouseTaken, bool> which) => memory.Taken.Where(t => which(t) && state.Buildings[t.Building].IsTaken)
            .Select(t => NarratorLines.Small(t.Name)).Distinct().ToArray();
        return new MissionResult(Math.Max(1, tick / (60 * GameState.TicksPerSecond)), state.Players[memory.Me].SoldiersLost,
            state.Players.Where(p => p.Id != memory.Me).Sum(p => p.SoldiersLost), Houses(t => t.By == memory.Me), Houses(t => t.Owner == memory.Me));
    }
}

public sealed record Advert(string Title, string Text);

/// <summary>En förstasida, färdig att sättas.</summary>
public sealed record FrontPage(string Name, string Motto, string Price, string Date, int Number, string Headline, string[] Story, string Caption,
    string Letter, string Signed, string Weather, Advert[] Adverts);

/// <summary>
/// Redaktionen på Tre Socknars Allehanda. Numren och annonserna står i data/tidningen.json: varje uppdrag har sitt
/// nummer med fyra egna småannonser, och efter hur det gick byts de sista mot högst två om det som hände. Vet
/// tidningen ingenting, som när uppdraget klarades innan den fanns, är det bara de egna.
///
/// Utan Godot, så att den provas av sim.tests (Campaign).
/// </summary>
public sealed class NewspaperWriter
{
    /// <summary>Så många annonser ryms, och så många av dem får handla om hur det gick.</summary>
    public const int Adverts = 4, AboutResult = 2;

    /// <summary>Så många hemgångna är många, och så många av grannens är värda en annons.</summary>
    private const int Many = 10, Notable = 5;

    private sealed record Issue(string Date, int Number, int Fast, int Slow, string Headline, string[] Story, string Caption, string Letter, string Signed, string Weather, Advert[] Own);

    private readonly string _name, _motto, _price;
    private readonly Dictionary<string, Issue> _issues = new();
    private readonly Dictionary<string, Advert[]> _about = new();

    public NewspaperWriter(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        (_name, _motto, _price) = (Text(root, "namn"), Text(root, "undertitel"), Text(root, "pris"));
        foreach (var e in root.GetProperty("nummer").EnumerateObject())
        {
            var n = e.Value;
            var letter = n.GetProperty("ordet");
            _issues[e.Name] = new Issue(Text(n, "datum"), n.GetProperty("nr").GetInt32(), n.GetProperty("snabbt").GetInt32(), n.GetProperty("langsamt").GetInt32(), Text(n, "rubrik"),
                n.GetProperty("notis").EnumerateArray().Select(s => s.GetString()!).ToArray(), Text(n, "bildtext"), Text(letter, "text"), Text(letter, "fran"), Text(n, "vader"), Ads(n.GetProperty("annonser")));
        }
        foreach (var e in root.GetProperty("annonser").EnumerateObject()) _about[e.Name] = Ads(e.Value);
    }

    private static string Text(JsonElement e, string name) => e.GetProperty(name).GetString()!;

    private static Advert[] Ads(JsonElement list) => list.EnumerateArray().Select(a => new Advert(a[0].GetString()!, a[1].GetString()!)).ToArray();

    /// <param name="war">Hade uppdraget en granne att slåss mot? Annars gick ingen hem, och det är ingen nyhet.</param>
    public FrontPage Write(string mission, MissionResult? result, bool war)
    {
        var i = _issues[mission];
        var about = result is null ? new List<Advert>() : About(i, result, war).Take(AboutResult).ToList();
        return new FrontPage(_name, _motto, _price, i.Date, i.Number, i.Headline, i.Story, i.Caption, i.Letter, i.Signed, i.Weather,
            i.Own.Take(Adverts - about.Count).Concat(about).ToArray());
    }

    /// <summary>Det som är värt en annons, det viktigaste först.</summary>
    private IEnumerable<Advert> About(Issue issue, MissionResult r, bool war)
    {
        string time = r.Minutes == 1 ? "en minut" : $"{NarratorLines.Word(r.Minutes)} minuter";
        Advert Pick(string kind, int count = 0, string house = "")
        {
            // De turas om från nummer till nummer, så att samma skämt aldrig står i två tidningar i rad.
            var lines = _about[kind];
            var ad = lines[_issues.Values.Count(i => i.Number < issue.Number) % lines.Length];
            string text = ad.Text;
            foreach (var (name, value) in new[] { ("tid", time), ("antal", NarratorLines.Word(count)), ("huset", house) })
                text = text.Replace($"{{{name}}}", value).Replace($"{{{NarratorLines.Capital(name)}}}", NarratorLines.Capital(value));
            return ad with { Text = text };
        }

        if (r.Lost.Length > 0) yield return Pick("forlorade", house: r.Lost[^1]);
        if (r.Took.Length > 0) yield return Pick("tog", house: r.Took[^1]);
        if (war) yield return Pick(r.Home switch { 0 => "ingen_hem", 1 => "en_hem", < Many => "nagra_hem", _ => "manga_hem" }, r.Home);
        if (r.Minutes <= issue.Fast) yield return Pick("snabbt");
        if (issue.Slow > 0 && r.Minutes >= issue.Slow) yield return Pick("langsamt");
        if (r.TheirHome >= Notable) yield return Pick("deras_hem", r.TheirHome);
    }
}
