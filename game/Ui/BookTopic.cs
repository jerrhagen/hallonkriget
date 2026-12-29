using System;
using System.Collections.Generic;
using System.Linq;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Handbook;

namespace Hallonkriget.Game.Ui;

public enum BookTab { Houses, Goods, Folk, Army, Advice }

/// <summary>
/// En sida i Gårdsboken. Index är husets, varans, yrkets eller enhetens nummer i datan. Under Råd är det platsen bland
/// Pages: de tre som bara finns där, och sedan handbokens avsnitt.
/// </summary>
public readonly record struct BookTopic(BookTab Tab, int Index)
{
    public const int Steps = 0, Tips = 1, Keys = 2, FirstChapter = 3;

    public static BookTopic Of(BuildingDef def) => new(BookTab.Houses, def.Index);
    public static BookTopic Of(GoodDef good) => new(BookTab.Goods, good.Index);
    public static BookTopic Of(ProfessionDef profession) => new(BookTab.Folk, profession.Index);
    public static BookTopic Of(UnitDef unit) => new(BookTab.Army, unit.Index);

    /// <summary>Avsnittet om hur man vinner. Det står direkt efter råden, där en ny spelare ser det, och --bok=snaret hittar också dit.</summary>
    private const string Winning = "vinna";

    // Avsnitten om fingrarna. Det om telefonen har fått ett eget, för en platta ser ut som en dator.
    private const string OnTablet = "platta", OnPhone = "telefonen";

    /// <summary>
    /// Sidorna under Råd, i ordning: råden, hur man vinner och greppen, och sedan resten. Den som spelar på en platta eller en telefon har avsnitten om den överst. På en dator ligger det om
    /// plattan sist, och telefonens läser man på telefonen eller i häftet, så att listan inte blir längre än den behöver.
    /// </summary>
    public static IEnumerable<(BookTopic Topic, string Title)> Pages(Book book)
    {
        yield return (new(BookTab.Advice, Steps), "De första tio minuterna");
        yield return (new(BookTab.Advice, Tips), "Tio råd från Sixten");
        for (int i = 0; i < book.Chapters.Count; i++)
            if (book.Chapters[i].Id == Winning) yield return (new(BookTab.Advice, FirstChapter + i), book.Chapters[i].Title);
        yield return (new(BookTab.Advice, Keys), Tablet.Point("Tangenter och klick", "Med fingrarna"));
        var chapters = Enumerable.Range(0, book.Chapters.Count).Where(i => book.Chapters[i].Id != Winning && (Phone.IsOn || book.Chapters[i].Id != OnPhone));
        if (Tablet.IsOn) chapters = chapters.OrderBy(i => book.Chapters[i].Id is OnTablet or OnPhone ? 0 : 1);
        foreach (int i in chapters) yield return (new(BookTab.Advice, FirstChapter + i), book.Chapters[i].Title);
    }

    /// <summary>Sidan om det som har id:t i datan, för --bok=bagarstugan, eller null.</summary>
    public static BookTopic? Named(GameData data, Book book, string id)
    {
        foreach (var b in data.Buildings) if (b.Id == id) return Of(b);
        foreach (var g in data.Goods) if (g.Id == id) return Of(g);
        foreach (var p in data.Professions) if (p.Id == id) return Of(p);
        foreach (var u in data.Units) if (u.Id == id) return Of(u);
        for (int i = 0; i < book.Chapters.Count; i++) if (book.Chapters[i].Id == id) return new(BookTab.Advice, FirstChapter + i);
        return id switch
        {
            "snaret" => Named(data, book, Winning),
            "steg" => new(BookTab.Advice, Steps),
            "rad" => new(BookTab.Advice, Tips),
            "tangenter" => new(BookTab.Advice, Keys),
            _ => null,
        };
    }
}
