using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// Ljuset över gården: varifrån det kommer, vilken färg det har och hur mörk skuggan är. Marken skuggas efter det
/// (mark.gdshader får värdena genom Apply), slagskuggorna faller efter Cast, och allt annat som vill lysas likadant läser
/// härifrån eller ur dygn.gdshaderinc.
///
/// Klockan sätter värdena (Daylight). Solen går upp till höger, står mitt framför betraktaren mitt på dagen och går ner till
/// vänster: norr är uppåt på kartan. Den som vill ha samma ljus jämt, som minikartan, läser Standing.
/// </summary>
public static class Sun
{
    /// <summary>
    /// Ljuset som husen och träden är målade i: snett framifrån vänster. Så står solen när dygnets ljus är avstängt,
    /// och på minikartan.
    /// </summary>
    public static readonly Vector3 Standing = new(-0.80f, 0.38f, 0.80f);

    /// <summary>
    /// Riktningen mot ljuset: x åt höger på kartan, y nedåt på kartan och z rakt upp ur marken. Behöver inte
    /// vara normerad. Lägre z ger starkare skillnad mellan kullens sidor.
    /// </summary>
    public static Vector3 Direction { get; private set; } = Standing;

    /// <summary>Var skuggan av något som är en världspixel högt faller, i världspixlar på marken.</summary>
    public static Vector2 Cast { get; private set; } = CastOf(Standing);

    /// <summary>Det marken multipliceras med där den vetter rakt mot ljuset: varmt och lite ljusare.</summary>
    public static Color Lit { get; private set; } = new(1.20f, 1.17f, 0.99f);

    /// <summary>Det marken multipliceras med där den vetter bort från ljuset: svalt och mörkare, som en lavering i blått.</summary>
    public static Color Shaded { get; private set; } = new(0.66f, 0.72f, 0.86f);

    /// <summary>Hur mycket lutningen syns, 0 till 1. Vid 0 är marken lika ljus överallt.</summary>
    public static float Strength { get; private set; } = 1;

    /// <summary>
    /// Hur brant marken ritas för ljuset jämfört med hur den lyfts på skärmen. Över 1 gör också flacka kullar
    /// tydliga utan att de ser högre ut.
    /// </summary>
    public const float Relief = 3f;

    /// <summary>Ändras varje gång ljuset har ändrats.</summary>
    public static int Version { get; private set; }

    /// <summary>Skuggans längd för ett ljus: som i naturen när det står högt, men aldrig längre än två och en halv gång höjden.</summary>
    public static Vector2 CastOf(Vector3 light)
    {
        var flat = new Vector2(light.X, light.Y);
        float length = flat.Length() / Mathf.Max(light.Z, 0.05f);
        return flat.LengthSquared() < 1e-6f ? Vector2.Zero : -flat.Normalized() * 2.5f * Mathf.Tanh(length / 2.5f);
    }

    /// <summary>
    /// Ställer ljuset. light är riktningen mot solen. Marken får en något högre sol än den som skuggorna faller efter: med
    /// solen vid horisonten blir annars varje tuva i backen svart.
    /// </summary>
    public static void Set(Vector3 light, Color lit, Color shaded, float strength)
    {
        var flat = new Vector2(light.X, light.Y);
        light = light.Normalized();
        Cast = CastOf(light);
        float z = Mathf.Max(light.Z, 0.64f);
        flat = flat.Normalized() * Mathf.Sqrt(1 - z * z);
        Direction = new Vector3(flat.X, flat.Y, z);
        (Lit, Shaded, Strength) = (lit, shaded, strength);
        Version++;
    }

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
