using Godot;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.View;

/// <summary>
/// Överblicken: det som är annorlunda när kameran står långt ut. Där är en figur några få punkter hög, och då visar kartan i stället ett
/// tecken för varje grupp (Ui/GroupTokens.cs), och kameran får gå så långt ut att hela kartan ryms.
///
/// Medan tecknen inte är framme (ShowsTokens) är allt som det alltid har varit. Mellan Usual och kartans egen gräns ritas mindre av det som ändå inte syns (Standing).
/// </summary>
public static class Overview
{
    /// <summary>
    /// Under den första inzoomningen tar tecknen över, och över den andra går de undan. På datorn och plattan är det där kameran
    /// stannade förut (Usual): så långt ut som det alltid har gått att se ett slag ser man folket och inga tecken, och tecknen hör
    /// till det nya, där hela kartan ryms. Aron, 31 december 2026: tecknen fick inte ta "det episka och vackra i att se slaget
    /// utzoomat". En telefon är så liten att figurerna slutar gå att läsa tidigare: där är gränsen 0,30, som Aron valde
    /// efter ett ark med samma slag på 0,40, 0,36 och 0,30 (docs/granskning/slutgranskning/bilder/overblicken_telefonens_grans.jpg).
    /// </summary>
    private static readonly float Below = Phone.IsOn ? 0.30f : Usual, Above = Phone.IsOn ? 0.315f : Usual + 0.01f;

    /// <summary>Så långt ut gick kameran på varje karta innan överblicken fanns.</summary>
    public const float Usual = 0.2f;

    /// <summary>
    /// Hur mycket av det lilla som gallras bort, 0 till 4. Bortom den gamla gränsen ryms så mycket i en bild att den blir för dyr, och
    /// annars är det bara några punkter högt.
    /// </summary>
    public static int Thinning(float zoom) => zoom >= 0.15f ? 0 : zoom >= 0.105f ? 1 : zoom >= 0.07f ? 2 : zoom >= 0.052f ? 3 : 4;

    /// <summary>
    /// Mellan de här inzoomningarna löses det minsta upp: först gårdens folk, djuren, varuhögarna, röken och småsakerna vid husen, och sist
    /// förbanden, som då bara är sina tecken. Gränserna ligger så att ingen karta för två stannar mitt i: slagfältet slutar på 0,087 och
    /// gårdarna för två på 0,08, och där står förbanden kvar.
    /// </summary>
    public const float Fades = 0.12f, Faded = 0.088f, TroopsFade = 0.076f, TroopsFaded = 0.056f;

    /// <summary>
    /// Ritas den här av de små? En figur är då tio punkter hög eller mindre. Var och en försvinner vid sin egen inzoomning, som id bestämmer, så att det tunnas ut i stället för att slockna på en gång.
    /// </summary>
    public static bool Draws(float zoom, int id, bool troops = false)
    {
        var (from, to) = troops ? (TroopsFade, TroopsFaded) : (Fades, Faded);
        return zoom >= from || zoom > to && (uint)(id * 61) % 100 < (zoom - to) / (from - to) * 100;
    }

    /// <summary>
    /// Låter bli att rita noden, eller ritar den igen. Lagret används, för Visible betyder redan något för var och en av dem. Skuggan
    /// frågar IsLeftOut.
    /// </summary>
    public static void Leave(CanvasItem node, bool draws)
    {
        uint layer = draws ? 1u : 0;
        if (node.VisibilityLayer != layer) node.VisibilityLayer = layer;
    }

    /// <summary>Är noden utelämnad? Närmare än överblicken är svaret alltid nej, och då frågas inte motorn.</summary>
    public static bool IsLeftOut(CanvasItem? node) => Klippdocka.Tiny && node is { VisibilityLayer: 0 };

    /// <summary>Ska grupperna visas som tecken? now är om de gör det redan: den som stannar mitt på gränsen ska inte få dem att blinka.</summary>
    public static bool ShowsTokens(float zoom, bool now) => zoom < (now ? Above : Below);

    /// <summary>Så långt ut går kameran: hela kartan med lite av skogen runt om ryms i room, som är det fria på skärmen. Aldrig närmare än förut.</summary>
    public static float Farthest(GameMap map, Vector2 room)
    {
        const float edge = 0.6f;
        return Mathf.Min(Usual, Mathf.Min(room.X / (map.Width + 2 * edge), room.Y / (map.Height + 2 * edge)) / WorldView.Tile);
    }
}
