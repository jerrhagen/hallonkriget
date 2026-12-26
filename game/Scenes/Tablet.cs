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
