using Godot;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.View;

/// <summary>
/// Överblicken: det som är annorlunda när kameran står långt ut. Där är en figur några få punkter hög, och då visar kartan i stället ett
/// tecken för varje grupp (Ui/GroupTokens.cs), och kameran får gå så långt ut att hela kartan ryms.
///
/// Närmare än From är allt som det alltid har varit. Mellan Usual och kartans egen gräns ritas mindre av det som ändå inte syns (Standing).
/// </summary>
public static class Overview
{
    /// <summary>
    /// Vid den första inzoomningen börjar tecknen synas, och vid den andra har de tagit över. Vid 0,33 är en räfsa en streckgubbe på en
    /// dutt, och ett slagfält börjar på 0,25. En telefon är så liten att figurerna slutar gå att läsa tidigare.
    /// </summary>
    public static readonly float From = Phone.IsOn ? 0.40f : 0.33f, Full = Phone.IsOn ? 0.32f : 0.26f;

    /// <summary>Så långt ut gick kameran på varje karta innan överblicken fanns.</summary>
    public const float Usual = 0.2f;

    /// <summary>
    /// Hur mycket av det lilla som gallras bort, 0 till 3. Bortom den gamla gränsen ryms så mycket i en bild att den blir för dyr, och
    /// annars är det bara några punkter högt.
    /// </summary>
    public static int Thinning(float zoom) => zoom >= 0.15f ? 0 : zoom >= 0.105f ? 1 : zoom >= 0.07f ? 2 : 3;

    /// <summary>Hur mycket tecknen har tagit över, 0 till 1.</summary>
    public static float Share(float zoom) => Mathf.SmoothStep(0, 1, Mathf.Clamp((From - zoom) / (From - Full), 0, 1));

    /// <summary>Så långt ut går kameran: hela kartan med lite av skogen runt om ryms i room, som är det fria på skärmen. Aldrig närmare än förut.</summary>
    public static float Farthest(GameMap map, Vector2 room)
    {
        const float edge = 0.6f;
        return Mathf.Min(Usual, Mathf.Min(room.X / (map.Width + 2 * edge), room.Y / (map.Height + 2 * edge)) / WorldView.Tile);
    }
}
