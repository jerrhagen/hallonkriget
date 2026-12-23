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

/// <summary>En sparfil: vad det är för match, hur långt den har kommit, och varför den inte går att öppna om den inte gör det.</summary>
public sealed record SaveFile(string Path, DateTime Saved, string Title, int Tick, string? Problem)
{
    public string Progress => Catalog.Clock(Tick);

    /// <summary>Hur den kom till, när det inte var med Spara i menyn: "snabbsparat" eller "när du gick".</summary>
    public string How => Path == SaveFiles.Quick ? "snabbsparat" : Path == SaveFiles.Auto ? "när du gick" : "";
}

/// <summary>
/// Sparfilerna i user://spara/. Snabbsparet (F5) och det som sparas av sig självt när man lämnar en match har
/// var sin fil som skrivs över; Spara i menyn gör en ny fil varje gång.
/// </summary>
public static class SaveFiles
{
    public static string Quick => Path.Combine(GameFiles.SaveDir, "snabbspar.hkr");
    public static string Auto => Path.Combine(GameFiles.SaveDir, "lamnad.hkr");
    public static string Fresh => Path.Combine(GameFiles.SaveDir, $"{DateTime.Now:yyyyMMdd_HHmmss}.hkr");

    /// <summary>Bildens bredd i punkter, och bredden mot höjden. Den visas i halva måttet eller mindre.</summary>
    public const int PictureWidth = 256;
    public const float PictureShape = 1.6f;

    /// <summary>Tar bilden av gården som visas. Sätts av scenen; utan den sparas ingen bild.</summary>
    public static Func<Godot.Image?>? Photograph { get; set; }

    /// <summary>Bilden ligger bredvid sparfilen och är bara till för listan.</summary>
    private static string PictureOf(string path) => path + ".jpg";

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
    public static List<SaveFile> All(GameData data)
    {
        var list = new List<SaveFile>();
        foreach (var path in Directory.GetFiles(GameFiles.SaveDir, "*.hkr"))
        {
            // Nätspelet lägger matcher som gått isär här, för felsökning. De är inga sparade spel.
            if (Path.GetFileName(path) is var file && (file.StartsWith("avvikelse_") || file.StartsWith("avbruten_"))) continue;
            var bytes = Array.Empty<byte>();
            try
            {
                bytes = File.ReadAllBytes(path);
                var replay = SimReplay.FromBytes(bytes);
                var header = new ReplayHeader(SimReplay.FormatVersion, replay.Rules, replay.Version);
                string name = replay.MissionId.Length == 0 ? $"{MapInfo.NameOf(replay.Map.Id)}, {Catalog.Name(replay.Players[0].Faction)}{(replay.Start == Hallonkriget.Sim.MatchStart.Quick ? ", snabbstart" : "")}{(replay.Victory == Hallonkriget.Sim.VictoryRule.StoresOnly && replay.Map.Thicket is not null ? ", bara bodarna" : "")}"
                    : data.Campaign.Find(replay.MissionId) is { } m ? $"Uppdrag {m.Number}, {m.Name}" : "Ett uppdrag i kampanjen";
                list.Add(new SaveFile(path, File.GetLastWriteTime(path), name, replay.EndTick, VersionTexts.SaveProblem(header, replay.Fits(data), GameVersion.Current)));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException or OverflowException)
            {
                Godot.GD.PrintErr($"Sparfilen {path} går inte att läsa: {ex.Message}");
                list.Add(new SaveFile(path, File.GetLastWriteTime(path), "Ett sparat spel", 0, WhyUnreadable(bytes)));
            }
        }
        return list.OrderByDescending(f => f.Saved).ToList();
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

    /// <summary>Den senaste som går att spela vidare.</summary>
    public static SaveFile? Latest(GameData data) => All(data).FirstOrDefault(f => f.Problem is null);

    /// <summary>Skriver först till en tillfällig fil, så att ett avbrott inte förstör det förra sparet.</summary>
    public static void Save(IMatch match, string path)
    {
        string half = path + ".ny";
        match.Save(half);
        File.Move(half, path, overwrite: true);
        // Sparet är det viktiga. Går bilden inte att skriva står raden utan.
        if (Photograph?.Invoke() is { } picture) picture.SaveJpg(PictureOf(path), 0.85f);
        else File.Delete(PictureOf(path));
        Godot.GD.Print($"Sparat: {path}");
    }
}
