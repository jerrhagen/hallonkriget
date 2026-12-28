using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Hallonkriget.Game.Net;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Replay;
using SimReplay = Hallonkriget.Sim.Replay.Replay;

namespace Hallonkriget.Game.Ui;

/// <summary>En sparfil: vad det är för match, hur långt den har kommit, och varför den inte går att öppna om den inte gör det. I listan över repriser är Clock hur lång matchen är.</summary>
public sealed record SaveFile(string Path, DateTime Saved, string Title, int Clock, string? Problem)
{
    public string Progress => Catalog.Clock(Clock);

    /// <summary>Matchen är vunnen sedan den sparades (WonMatches).</summary>
    public bool IsWon { get; init; }

    public bool IsAutomatic => System.IO.Path.GetFileName(Path).StartsWith(AutoSaves.SavePrefix);

    /// <summary>Hur det kom sig att den sparades, när det inte var med Spara i menyn. Annars tomt.</summary>
    public string How => Path == SaveFiles.Quick ? "snabbsparat" : Path == SaveFiles.Left ? "sparat när du lämnade" : IsAutomatic ? "sparat av sig självt" : "";
}

/// <summary>
/// Sparfilerna i user://spara/. Snabbsparet (F5) och det som sparas när man lämnar en match har var sin fil som skrivs
/// över; Spara i menyn gör en ny fil varje gång. Under matchen sparar AutoSaves var femte minut.
/// </summary>
public static class SaveFiles
{
    public static string Quick => Path.Combine(GameFiles.SaveDir, "snabbspar.hkr");
    public static string Left => Path.Combine(GameFiles.SaveDir, "lamnad.hkr");
    public static string Fresh => Path.Combine(GameFiles.SaveDir, $"{DateTime.Now:yyyyMMdd_HHmmss}.hkr");

    /// <summary>Bildens bredd i punkter, och bredden mot höjden. Den visas i halva måttet eller mindre.</summary>
    public const int PictureWidth = 256;
    public const float PictureShape = 1.6f;

    /// <summary>
    /// Tar bilden av gården som visas, och svarar med det som lägger den bredvid sparfilen. Det senare får ske på en annan
    /// tråd. Sätts av scenen; utan den sparas ingen bild.
    /// </summary>
    public static Func<Action<string>?>? Photograph { get; set; }

    /// <summary>Bilden ligger bredvid sparfilen och är bara till för listan.</summary>
    public static string PictureOf(string path) => path + AutoSaves.Picture;

    public static Godot.Texture2D? Picture(string path)
    {
        if (!File.Exists(PictureOf(path))) return null;
        var image = new Godot.Image();
        return image.LoadJpgFromBuffer(File.ReadAllBytes(PictureOf(path))) == Godot.Error.Ok ? Godot.ImageTexture.CreateFromImage(image) : null;
    }

    /// <summary>Tar bort sparfilen och bilden. trash lägger dem i papperskorgen.</summary>
    public static void Remove(string path, bool trash)
    {
        foreach (var file in new[] { path, PictureOf(path) })
            if (!File.Exists(file)) continue;
            else if (trash) Godot.OS.MoveToTrash(file);
            else File.Delete(file);
    }

    /// <summary>
    /// Alla sparfiler, nyast först. En fil från en annan version av speldatan eller reglerna går inte att
    /// spela upp, men finns med i listan så att man ser vart den tog vägen och varför.
    /// </summary>
    public static List<SaveFile> All(GameData data) => In(GameFiles.SaveDir, data, replay => TitleOf(replay, data), replay => ClockAt(replay, data));

    /// <summary>Vad klockan var i matchen när den sparades. Ett uppdrag börjar på sin egen veckodag.</summary>
    private static int ClockAt(SimReplay replay, GameData data) => (data.Campaign.Find(replay.MissionId)?.ClockStart ?? GameClock.At(0, GameClock.StartHour)) + replay.EndTick;

    private static string TitleOf(SimReplay replay, GameData data) =>
        replay.MissionId.Length == 0 ? $"{MapInfo.NameOf(replay.Map.Id)}, {Catalog.Name(replay.Players[0].Faction)}{(replay.Start == Hallonkriget.Sim.MatchStart.Quick ? ", snabbstart" : "")}{(replay.Victory == Hallonkriget.Sim.VictoryRule.StoresOnly && replay.Map.Thicket is not null ? ", bara bodarna" : "")}{(replay.Sight == Hallonkriget.Sim.SightRule.Seen ? ", bara det man ser" : "")}{(replay.Places == Hallonkriget.Sim.PlaceRule.Places ? ", platser" : "")}"
            : data.Campaign.Find(replay.MissionId) is { } m ? $"Uppdrag {m.Number}, {m.Name}" : "Ett uppdrag i kampanjen";

    /// <summary>Filerna i en mapp, nyast först. Repriserna (ReplayFiles) är samma slags filer i en annan mapp. at är tiden som listan ska visa.</summary>
    public static List<SaveFile> In(string folder, GameData data, Func<SimReplay, string> title, Func<SimReplay, int> at)
    {
        var list = new List<SaveFile>();
        foreach (var path in Directory.GetFiles(folder, "*.hkr"))
        {
            // Nätspelet lägger sina repriser här. De är inga sparade spel.
            if (Path.GetFileName(path) is var file && (file.StartsWith("avvikelse_") || file.StartsWith("avbruten_"))) continue;
            list.Add(Look(path, data, title, at));
        }
        return list.OrderByDescending(f => f.Saved).ToList();
    }

    /// <summary>Varför filen inte går att öppna, för den som just försökte (F9). Null när det inte syns på filen.</summary>
    public static string? ProblemWith(string path, GameData data) => Look(path, data, _ => "", _ => 0).Problem;

    private static SaveFile Look(string path, GameData data, Func<SimReplay, string> title, Func<SimReplay, int> at)
    {
        var bytes = Array.Empty<byte>();
        try
        {
            bytes = File.ReadAllBytes(path);
            var replay = SimReplay.FromBytes(bytes);
            var header = new ReplayHeader(SimReplay.FormatVersion, replay.Rules, replay.Version);
            var saved = File.GetLastWriteTime(path);
            return new SaveFile(path, saved, title(replay), at(replay), VersionTexts.SaveProblem(header, replay.Fits(data), GameVersion.Current)) { IsWon = WonMatches.Includes(Path.GetDirectoryName(path)!, replay, saved) };
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException or OverflowException)
        {
            Godot.GD.PrintErr($"Sparfilen {path} går inte att läsa: {ex.Message}");
            return new SaveFile(path, File.GetLastWriteTime(path), "Ett sparat spel", 0, WhyUnreadable(bytes));
        }
    }

    /// <summary>En nyare version av spelet kan skriva filen på ett sätt som den här inte förstår, men början går att läsa. Annars är filen trasig.</summary>
    private static string WhyUnreadable(byte[] bytes)
    {
        const string broken = "Filen är trasig och går inte att öppna.";
        try
        {
            var header = SimReplay.ReadHeader(new MemoryStream(bytes));
            return header.Format > SimReplay.FormatVersion ? VersionTexts.SaveProblem(header, false, GameVersion.Current)! : broken;
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException)
        {
            return broken;
        }
    }

    /// <summary>
    /// Den senaste som går att spela vidare. Det som sparades av sig självt räknas bara om spelet stängdes oväntat
    /// (interrupted): annars är matchen avgjord eller sparad när man lämnade den. Det som är vunnet sedan dess finns det inget kvar av.
    /// </summary>
    public static SaveFile? Latest(GameData data, bool interrupted) => All(data).FirstOrDefault(f => f.Problem is null && !f.IsWon && (interrupted || !f.IsAutomatic));

    /// <summary>Skriver först till en tillfällig fil, så att ett avbrott inte förstör det förra sparet.</summary>
    public static void Save(IMatch match, string path)
    {
        AutoSaves.WriteSafely(path, match.Pack()());
        // Sparet är det viktiga. Går bilden inte att skriva står raden utan.
        if (Photograph?.Invoke() is { } picture) picture(path);
        else File.Delete(PictureOf(path));
        Godot.GD.Print($"Sparat: {path}");
    }
}
