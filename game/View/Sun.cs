using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// Ljuset över gården: varifrån det kommer, vilken färg det har och hur mörk skuggan är. Det här är det enda stället
/// där ljusets riktning och färg sätts. Marken skuggas efter det (mark.gdshader får värdena genom Apply, varje
/// bildruta), minikartan läser riktningen (MapSheet.Shade), och allt annat som vill lysas likadant läser härifrån.
///
/// I dag står solen stilla i sydväst, snett framifrån vänster i bilden. Då ligger den sida av en kulle som vetter mot
/// betraktaren i ljus och baksidan i skugga, och husen, som är målade med ljuset från vänster, stämmer med marken.
/// Dygnets ljus, molnskuggor och väder (F15) ändrar värdena här: sätt Direction, Lit, Shaded och Strength när klockan
/// går, så följer marken med utan att något annat behöver röras.
/// </summary>
public static class Sun
{
    /// <summary>
    /// Riktningen mot ljuset: x åt höger på kartan, y nedåt på kartan och z rakt upp ur marken. Behöver inte
    /// vara normerad. Lägre z ger längre skuggor och starkare skillnad mellan kullens sidor.
    /// </summary>
    public static Vector3 Direction { get; set; } = new(-0.80f, 0.38f, 0.80f);

    /// <summary>Det marken multipliceras med där den vetter rakt mot ljuset: varmt och lite ljusare.</summary>
    public static Color Lit { get; set; } = new(1.20f, 1.17f, 0.99f);

    /// <summary>Det marken multipliceras med där den vetter bort från ljuset: svalt och mörkare, som en lavering i blått.</summary>
    public static Color Shaded { get; set; } = new(0.66f, 0.72f, 0.86f);

    /// <summary>Hur mycket lutningen syns, 0 till 1. Vid 0 är marken lika ljus överallt.</summary>
    public static float Strength { get; set; } = 1;

    /// <summary>
    /// Hur brant marken ritas för ljuset jämfört med hur den lyfts på skärmen. Över 1 gör också flacka kullar
    /// tydliga utan att de ser högre ut.
    /// </summary>
    public static float Relief { get; set; } = 3f;

    /// <summary>Ger markens material ljuset som det är just nu.</summary>
    public static void Apply(ShaderMaterial ground)
    {
        ground.SetShaderParameter("ljus", Direction.Normalized());
        ground.SetShaderParameter("ljus_farg", new Vector3(Lit.R, Lit.G, Lit.B));
        ground.SetShaderParameter("skugg_farg", new Vector3(Shaded.R, Shaded.G, Shaded.B));
        ground.SetShaderParameter("ljus_styrka", Strength);
        ground.SetShaderParameter("ljus_relief", Relief * Hallonkriget.Game.View.Relief.StepPixels / WorldView.Tile);
    }
}
