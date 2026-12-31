using System.Collections.Generic;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Data;

namespace Hallonkriget.Game.View;

/// <summary>
/// Klippdockorna för enheterna. Samma enhet ser olika ut på Torpet och på Storgården, och har flera utseenden: det står
/// i data/units.json (camps), och här väljs vem som ser ut hur.
/// </summary>
public static class UnitArt
{
    /// <summary>Enhetens första utseende i lägret: ikonen, och den som visar upp den.</summary>
    public static string FigureOf(UnitDef unit, Faction faction) => Drawn(unit.LookOf(faction).Figure, faction);

    /// <summary>Utseendet för en viss person. Samma person ser alltid likadan ut, och grannen i ledet oftast annorlunda.</summary>
    public static string FigureOf(UnitDef unit, Faction faction, int person)
    {
        var look = unit.LookOf(faction);
        // Gänget kommer ut genom dörren en i taget och har nummer i följd: var och en är sig själv.
        string figure = look.FigureOf(unit.Gang ? person : (int)(new TileRandom(person, 11, 79).Next() * look.Looks));
        return DollLibrary.Has(figure) ? figure : Drawn(look.Figure, faction);
    }

    /// <summary>En enhet som inte är ritad än får gå som bärare.</summary>
    private static string Drawn(string figure, Faction faction) => DollLibrary.Has(figure) ? figure : faction == Faction.Torpet ? "t_barare" : "s_barare";

    /// <summary>
    /// Soldaterna med räfsa eller högaffel visas framifrån som ikon: då syns hela räfsan, plåten på bröstet och skölden, och
    /// det är de som skiljer lägren åt. De andra är tydligast från sidan.
    /// </summary>
    public static bool ShowsFront(UnitDef unit, Faction faction) => DollLibrary.Get(FigureOf(unit, faction)).Hold == "vapen";

    /// <summary>
    /// Det som blir liggande när någon får nog och går hem: räfsan, dörren, den stora kaffepannan. Ryttarens lans ligger
    /// också kvar. Djuren och maskinerna lämnar inget löst efter sig.
    /// </summary>
    public static IEnumerable<DollPart> LeftBehind(UnitDef unit, Faction faction, int person)
    {
        if (unit.Recruits == 0 || unit.GroupMax == 1) yield break;
        var doll = DollLibrary.Get(FigureOf(unit, faction, person));
        if (doll.Children.Count > 0) doll = DollLibrary.Get(doll.Children[0].Figure);
        var pieces = doll.Pieces[0]!;
        if (pieces.TryGetValue("verktyg", out var tool)) yield return tool.Part;
        // Skölden, och det soldaten har på ryggen. En arbetares mes hör inte hit.
        if (pieces.TryGetValue(doll.Hold == "bar" ? "rygg" : "andra", out var other)) yield return other.Part;
    }
}
