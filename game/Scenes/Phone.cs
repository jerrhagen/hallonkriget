using System;
using Godot;

namespace Hallonkriget.Game;

/// <summary>
/// Telefonen: allt som är annorlunda på en skärm på omkring sex tum frågar här. En telefon är också en surfplatta (Tablet.IsOn): fingrarna,
/// de lätta bilderna och texterna är desamma. Det som skiljer är platsen. Allt måste vara större för att gå att träffa, och då ryms inte
/// panelen bredvid kartan (Ui/Hud.Phone.cs).
///
/// På en dator och på en platta är IsOn falskt. --telefon låtsas på datorn, gärna med --resolution 2424x1080, och
/// --kanter=173,0 låtsas att en kamera tar så många punkter till vänster och till höger. Det är måtten på en Pixel 9.
/// </summary>
public static class Phone
{
    /// <summary>Androids egen gräns: är skärmens kortsida mindre än så här många dp (160 på en tum) är det en telefon.</summary>
    public const int SmallestTablet = 600;

    public static bool IsOn { get; } = Arguments.Parse().ContainsKey("telefon") || OS.HasFeature("android") && ShortSide() is > 0 and < SmallestTablet;

    /// <summary>
    /// Så stort är ett finger, i gränssnittets enheter: drygt 7 mm. Det man trycker på ska vara minst så högt. Med storleken Liten är en
    /// enhet mindre, och då är det fler av dem. Fråga varje gång och spara det inte: storleken går att byta mitt i en match.
    /// </summary>
    public static float Finger => 44 * Math.Max(1, 1.8f / ((SceneTree)Engine.GetMainLoop()).Root.ContentScaleFactor);

    /// <summary>Höjden på något man trycker på: other på en dator och en platta, och minst ett finger på en telefon.</summary>
    public static float Tall(float other) => IsOn ? Math.Max(other, Finger) : other;

    /// <summary>
    /// Så många rutor får plats i bredd, högst most: på en telefon ska var och en vara ett finger bred, på en tredjedels millimeter när.
    /// Med storleken Liten är det färre. På en dator och en platta är det alltid most.
    /// </summary>
    public static int Abreast(float width, int most) => IsOn ? Math.Clamp((int)(width / (Finger * 0.95f)), 1, most) : most;

    /// <summary>Så mycket av skärmen, i gränssnittets enheter, tar kameran och hörnen till vänster och till höger. Noll på allt utom en telefon.</summary>
    public static float Left { get; private set; }
    public static float Right { get; private set; }

    /// <summary>Spelet ligger alltid ner, men på en telefon åt det håll man håller den, så att sladden och kameran hamnar där man vill. Plattan är låst åt ett håll.</summary>
    public static void TurnWithTheHand()
    {
        if (IsOn && OS.HasFeature("android")) DisplayServer.ScreenSetOrientation(DisplayServer.ScreenOrientation.SensorLandscape);
    }

    /// <summary>Kortsidan i dp, som inte beror på hur många punkter skärmen har.</summary>
    public static float ShortSide()
    {
        var size = DisplayServer.ScreenGetSize();
        return Math.Min(size.X, size.Y) * 160f / Math.Max(1, DisplayServer.ScreenGetDpi());
    }

    /// <summary>Mäter kanterna på nytt. De byter sida när man vänder på telefonen, och det märks inte på fönstrets storlek. Svarar true när de har ändrats.</summary>
    public static bool Measure(Viewport viewport)
    {
        if (!IsOn) return false;
        float left = 0, right = 0;
        if (Arguments.Parse().TryGetValue("kanter", out var pretended))
        {
            var sides = pretended.Split(',');
            (left, right) = (float.Parse(sides[0]), float.Parse(sides[^1]));
        }
        else if (DisplayServer.GetDisplaySafeArea() is { Size.X: > 0 } safe && OS.HasFeature("android"))
            (left, right) = (Math.Max(0, safe.Position.X), Math.Max(0, DisplayServer.WindowGetSize().X - safe.End.X));
        float scale = viewport.GetFinalTransform().X.X;
        (left, right) = (left / scale, right / scale);
        if (Mathf.IsEqualApprox(left, Left) && Mathf.IsEqualApprox(right, Right)) return false;
        (Left, Right) = (left, right);
        return true;
    }
}
