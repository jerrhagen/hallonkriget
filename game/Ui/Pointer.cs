using System.Collections.Generic;
using Godot;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Muspekaren, som visar vad ett klick skulle göra: handen väljer, spaden bygger och trampar stigar, kofoten river och räfsan
/// anfaller. Bilderna ritas av art/ui/pekare.py. Pekaren är datorns egen med vår bild, så den rör sig lika fort som alltid.
/// </summary>
public static class Pointer
{
    public enum Kind { Hand, Spade, Rake, Crowbar }

    /// <summary>Sidan i enheter, och bildens sida i de mått som spetsen är angiven i.</summary>
    private const float Side = 36, Drawn = 128;

    /// <summary>Bilden, och punkten i den som gäller.</summary>
    private static readonly Dictionary<Kind, (string Picture, Vector2 Tip)> Kinds = new()
    {
        [Kind.Hand] = ("pekare_hand", new Vector2(9, 7)),
        [Kind.Spade] = ("pekare_spade", new Vector2(8, 8)),
        [Kind.Rake] = ("pekare_rafsa", new Vector2(36, 36)),
        [Kind.Crowbar] = ("pekare_kofot", new Vector2(10, 18)),
    };

    private static Kind? _shown;
    private static int _pixels;

    /// <summary>Tillbaka till datorns egen. Bilden måste släppas innan motorn stängs.</summary>
    public static void Forget()
    {
        if (_shown is null) return;
        _shown = null;
        foreach (var shape in Shapes) Input.SetCustomMouseCursor(null, shape);
    }

    private static readonly Input.CursorShape[] Shapes = { Input.CursorShape.Arrow, Input.CursorShape.PointingHand };

    /// <summary>Byter pekare. scale är skärmens punkter per enhet.</summary>
    public static void Show(Kind kind, float scale)
    {
        // Datorn tar inte emot hur stora pekare som helst.
        int pixels = Mathf.Clamp(Mathf.RoundToInt(Side * scale), 24, 96);
        if (_shown == kind && _pixels == pixels || DisplayServer.GetName() == "headless") return;
        (_shown, _pixels) = (kind, pixels);
        var (name, tip) = Kinds[kind];
        var image = (Image)GD.Load<Texture2D>($"res://art/ui/{name}.png").GetImage().Duplicate();
        image.Resize(pixels, pixels, Image.Interpolation.Lanczos);
        var picture = ImageTexture.CreateFromImage(image);
        foreach (var shape in Shapes)
            Input.SetCustomMouseCursor(picture, shape, tip * pixels / Drawn);
    }
}
