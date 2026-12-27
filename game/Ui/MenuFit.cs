using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Så glest står huvudmenyns rader på en dator och en platta. Får allt plats står de som de är ritade. Annars går mellanrummen ihop
/// först, sedan blir knapparna lägre och sist skylten, så att Avsluta och versionen längst ner alltid syns. Hur många raderna är
/// skiftar: Fortsätt finns när det finns en match, och raden om en ny version kommer när GitHub har svarat. Telefonen har sina egna
/// mått i MainMenu. Provet är Menyprov.cs.
/// </summary>
public static class MenuFit
{
    /// <summary>Mellanrummet, knapparnas höjd, skyltens och luften under den.</summary>
    private readonly record struct Spacing(int Gap, float Button, float Sign, float Air);

    /// <summary>Med stort gränssnitt är fönstret lågt, och då börjar raderna här. Står före Steps, som läser den.</summary>
    private static readonly Spacing Low = new(3, 36, 78, 14);

    private static readonly Spacing[] Steps =
    {
        new(8, 44, 78, 14), new(7, 44, 78, 14), new(6, 44, 78, 14), new(5, 43, 78, 14), new(5, 41, 78, 14), new(4, 40, 78, 14), new(4, 38, 78, 14),
        Low, new(3, 34, 66, 8), new(3, 32, 60, 4), new(2, 30, 52, 0),
    };

    /// <summary>Håller raderna i fönstret, också när det blir fler av dem. sign är skylten överst och air luften under den.</summary>
    public static void Keep(Control window, Control panel, VBoxContainer rows, Control sign, Control air, ICollection<Button> buttons)
    {
        Spacing? now = null;
        void Fit()
        {
            // Höjden räknas ut för varje steg i stället för att prövas: då blir svaret detsamma vilket steg som än gäller nu.
            float frame = panel.GetCombinedMinimumSize().Y - rows.GetCombinedMinimumSize().Y;
            var seen = rows.GetChildren().OfType<Control>().Where(c => c.Visible).ToList();
            float Height(Spacing s) => frame + s.Gap * (seen.Count - 1) + seen.Sum(c =>
                c == sign ? s.Sign : c == air ? s.Air : c is Button b && buttons.Contains(b) ? Mathf.Max(s.Button, b.GetMinimumSize().Y) : c.GetCombinedMinimumSize().Y);
            var from = window.Size.Y < 640 ? Steps.SkipWhile(s => s != Low) : Steps;
            var best = from.FirstOrDefault(s => Height(s) <= window.Size.Y, Steps[^1]);
            if (best == now) return;
            now = best;
            rows.AddThemeConstantOverride("separation", best.Gap);
            (sign.CustomMinimumSize, air.CustomMinimumSize) = (sign.CustomMinimumSize with { Y = best.Sign }, new Vector2(0, best.Air));
            foreach (var button in buttons) button.CustomMinimumSize = button.CustomMinimumSize with { Y = best.Button };
        }
        window.Resized += Fit;
        rows.MinimumSizeChanged += Fit;
        Fit();
    }
}
