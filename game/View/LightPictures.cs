using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// Lätta bilder, för en surfplatta: allt som ritas på kartan läses i halva upplösningen och tar en fjärdedel av minnet.
///
/// Godots bildfil (.ctex) har bilden i alla storlekar, var och en packad för sig: full, halv, fjärdedel och så vidare. Här läses
/// filen från den halva och nedåt, så den största packas aldrig upp. Det finns bara en uppsättning bilder i spelet, och de är
/// precis likadana. För resten av spelet är bilden dessutom lika stor som förut (SetSizeOverride): alla mått i husmatt.json,
/// riggarna och arken gäller. Bara en skuggare som frågar textureSize får det riktiga svaret, så den ska få måttet av den som
/// ger den bilden (BuildSite, HousePart).
///
/// På datorn är det avstängt, och då används ingenting härifrån. --latta-bilder slår på det, och --latta-bilder=nej av.
/// </summary>
public static class LightPictures
{
    /// <summary>Det som ritas på kartan. Gränssnittet, berättelsen och varornas ikoner är till för att läsas och är inte många.</summary>
    private static readonly string[] Folders = { "buildings", "terrain", "people", "animals", "gomt", "liv", "effekter", "effects", "vilt" };

    public static bool On { get; private set; }

    /// <summary>Bestäms en gång, innan den första bilden läses. Den som ändrar inställningen får starta om spelet.</summary>
    public static void Decide(Dictionary<string, string> args, bool setting) =>
        On = args.TryGetValue("latta-bilder", out var wanted) ? wanted != "nej" : setting;

    /// <summary>Ska filen läsas lätt? Tidkartorna och bruset är siffror och inga bilder, och de går inte att halvera.</summary>
    public static bool Covers(string path) =>
        On && !path.EndsWith("_tid.png", StringComparison.Ordinal) && !path.EndsWith("mark_brus.png", StringComparison.Ordinal)
        && Folders.Any(f => path.StartsWith($"res://art/{f}/", StringComparison.Ordinal));

    /// <summary>En bild på väg in: det som är målat, och hur stor den är för den som frågar.</summary>
    public sealed record Half(Image Image, Vector2I Size);

    /// <summary>Börjar läsa filen på en annan tråd.</summary>
    public static Task<Half?> Begin(string path) => Background.Run(() => Read(path, 1));

    /// <summary>Ett lager i en bildstapel (GroundPatterns), lätt eller fullt.</summary>
    public static Task<Half?> BeginLayer(string path) => Background.Run(() => Read(path, On ? 1 : 0));

    /// <summary>Hela bilden utan de mindre storlekarna, för den som ska räkna om den till en ikon.</summary>
    public static Task<Half?> BeginWhole(string path) => Background.Run(() => Read(path, 0, only: true));

    /// <summary>Gör en bild av det som är läst. På huvudtråden. Null: filen har inga mindre storlekar, och läses som vanligt.</summary>
    public static Texture2D? Finish(Task<Half?> reading)
    {
        if (reading.GetAwaiter().GetResult() is not { } half) return null;
        var texture = ImageTexture.CreateFromImage(half.Image);
        half.Image.Dispose();
        texture.SetSizeOverride(half.Size);
        return texture;
    }

    /// <summary>
    /// Läser Godots bildfil utan de skip största storlekarna. Formatet är CompressedTexture2D i Godot 4.4: GST2, sju tal, och
    /// sedan en WebP per storlek med sin längd före.
    /// </summary>
    private static Half? Read(string path, int skip, bool only = false)
    {
        var import = new ConfigFile();
        if (import.Load(path + ".import") != Error.Ok) return null;
        string packed = import.GetValue("remap", "path", "").AsString();
        using var file = packed == "" ? null : FileAccess.Open(packed, FileAccess.ModeFlags.Read);
        if (file is null || file.Get32() != 0x32545347) return null; // "GST2"
        file.Get32(); // version
        var size = new Vector2I((int)file.Get32(), (int)file.Get32());
        file.Seek(file.GetPosition() + 5 * 4); // flaggorna, gränsen och tre som Godot har sparat åt framtiden
        const uint webP = 2;
        if (file.Get32() != webP) return null;
        int width = file.Get16(), height = file.Get16();
        int smaller = (int)file.Get32();
        file.Get32(); // formatet, som ändå kan ha ändrats när bilden packades
        if (!only && smaller <= skip) return null;

        var parts = new List<byte[]>();
        var format = Image.Format.Max;
        for (int i = 0; i <= smaller; i++)
        {
            uint length = file.Get32();
            if (i < skip)
            {
                file.Seek(file.GetPosition() + length);
                continue;
            }
            var image = new Image();
            if (image.LoadWebpFromBuffer(file.GetBuffer(length)) != Error.Ok) return null;
            if (only) return new Half(image, size);
            // En liten bild kan ha packats utan genomskinlighet när ingen bildpunkt längre är genomskinlig.
            if (format == Image.Format.Max) format = image.GetFormat();
            else if (image.GetFormat() != format) image.Convert(format);
            parts.Add(image.GetData());
            image.Dispose();
        }
        var data = new byte[parts.Sum(p => p.Length)];
        int at = 0;
        foreach (var part in parts)
        {
            part.CopyTo(data, at);
            at += part.Length;
        }
        return new Half(Image.CreateFromData(Math.Max(1, width >> skip), Math.Max(1, height >> skip), true, format, data), size);
    }
}
