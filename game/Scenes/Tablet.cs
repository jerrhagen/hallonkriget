using System.Reflection;
using Godot;

namespace Hallonkriget.Game;

/// <summary>
/// Surfplattan: allt som är annorlunda när spelet körs på Android frågar här. På en dator är IsOn falskt, och då är spelet precis
/// som förut. --surfplatta låtsas på datorn att det är en platta, för prov och skärmbilder (gärna med --resolution 2000x1200).
///
/// Det som hör till: fingrarna (Fingers.cs), bakåtknappen (Spel), de lätta bilderna (View/LightPictures.cs), inställningarna man
/// börjar med (Ui/Settings.cs), mätaren (Ui/FrameMeter.cs) och texterna som annars talar om tangenter.
/// </summary>
public static class Tablet
{
    public static bool IsOn { get; } = OS.HasFeature("android") || Arguments.Parse().ContainsKey("surfplatta") || Phone.IsOn;

    /// <summary>Vad spelet tar skärmen för, och varför. Det står i loggen när spelet startar och i mätaren, så att den som sitter med plattan kan läsa upp det.</summary>
    public static string Mode { get; } = !IsOn ? "Dator: det här är inte Android"
        : !OS.HasFeature("android") ? Phone.IsOn ? "Telefon: startat med --telefon" : "Platta: startat med --surfplatta"
        : $"{(Phone.IsOn ? "Telefon" : "Platta")}: Android, och skärmens kortsida är {Phone.ShortSide():F0} dp ({(Phone.IsOn ? "under" : "minst")} {Phone.SmallestTablet})";

    /// <summary>Vilken commit spelet är byggt ur, åtta tecken. Versionen är densamma i många byggen. Tomt om det byggdes utan git.</summary>
    public static string Build { get; } = typeof(Tablet).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+') is [_, { Length: >= 8 } commit] ? commit[..8] : "";

    /// <summary>
    /// Kartans upplösning som ingen har valt själv, i procent av skärmens punkter åt vart håll (Settings.WorldShares). En dator har alltid
    /// alla. Plattans och telefonens tal står här och bara här.
    /// </summary>
    public static int WorldPoints => !IsOn ? 100 : Phone.IsOn ? 100 : 100;

    /// <summary>Det senaste som pekade var en mus och inget finger. Bara en mus kan ligga mot kanten och rulla kartan.</summary>
    public static bool HasMouse { get; set; }

    /// <summary>Spelas det med fingrarna just nu? Falskt på en dator, och på en platta så länge det senaste som pekade var en mus.</summary>
    public static bool Fingers => IsOn && !HasMouse;

    /// <summary>En text som är skriven för en mus, omskriven när man spelar med fingrarna (Ui/FingerWords.cs). På en dator är den som den är.</summary>
    public static string Words(string text) => Fingers ? Ui.FingerWords.Of(text) : text;

    /// <summary>En text som skiljer sig: datorns, eller plattans som inte har några tangenter.</summary>
    public static string Say(string computer, string tablet) => IsOn ? tablet : computer;

    /// <summary>En text om hur man pekar: med en mus, också en som är kopplad till plattan, eller med fingrarna.</summary>
    public static string Point(string mouse, string fingers) => Fingers ? fingers : mouse;
}
