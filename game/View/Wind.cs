using System.Collections.Generic;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// Vinden över gården. Byarna går över kartan som en våg, och allt som rör sig i den frågar samma formel:
/// träden, säden och tyget i Shaders/vind.gdshaderinc, och röken, flöjeln och kvarnen här. Ändras den ena
/// ska den andra ändras likadant. Bara utseende; simuleringen vet inget om vinden.
/// </summary>
public static class Wind
{
    private static readonly Vector2 Heading = new(0.943f, 0.333f);

    /// <summary>Speltiden vinden har blåst. Står still när spelet är pausat.</summary>
    public static float Time { get; private set; }

    private static float _shown = -1;

    public static void Advance(float seconds)
    {
        // Varvas efter en timme, så att talen inte blir så stora att rörelsen hackar.
        Time = (Time + seconds) % 3600;
        // Att byta ett globalt tal kostar en halv millisekund. Trettio gånger i sekunden räcker för det som gungar.
        if (Mathf.Abs(Time - _shown) < 1 / 31f) return;
        _shown = Time;
        RenderingServer.GlobalShaderParameterSet("vind_tid", Time);
    }

    /// <summary>Vindens styrka i en punkt på kartan: 0,2 i lä till ungefär 1 mitt i en by.</summary>
    public static float At(Vector2 p)
    {
        float ahead = p.Dot(Heading), across = p.Dot(new Vector2(-Heading.Y, Heading.X));
        float wave = 0.5f + 0.5f * Mathf.Sin(ahead / 330 - Time * 1.15f + 0.6f * Mathf.Sin(across / 420 + Time * 0.13f));
        float calm = 0.62f + 0.38f * Mathf.Sin(ahead / 1450 - Time * 0.31f + across / 900);
        return 0.20f + 0.80f * wave * wave * wave * calm;
    }

    // ---- Materialen för det som växer ----

    private static readonly Dictionary<string, ShaderMaterial> Plants = new();

    /// <summary>
    /// Materialet för något som står på sin fot. Alla granar delar ett, så att de går att rita i ett svep. Det som inte rör
    /// sig, som stenar och stubbar, får ett eget, så att de lyses som träden.
    /// </summary>
    public static ShaderMaterial PlantMaterial(string sprite)
    {
        (float Bends, float Pace, float Leaves) h =
            sprite.Contains("_stubbe") ? default
            : IsTree(sprite) ? (0.050f, 1.7f, 0.9f)
            : sprite.StartsWith("torrtall") ? (0.026f, 1.5f, 0)
            : sprite.StartsWith("plommon") || sprite.StartsWith("hallon") ? (0.055f, 2.1f, 2.0f)
            : sprite.StartsWith("aker_sad") || sprite.StartsWith("aker_vaxande") ? (0.30f, 2.6f, 0)
            : sprite.StartsWith("aker_potatis") ? (0.09f, 2.6f, 0)
            : sprite.StartsWith("hogt_gras") || sprite.StartsWith("vass") || sprite.StartsWith("hundkex") || sprite.StartsWith("lupin") ? (0.21f, 2.5f, 0)
            : default;
        string key = $"{h.Bends}|{h.Pace}|{h.Leaves}";
        if (Plants.TryGetValue(key, out var known) && GodotObject.IsInstanceValid(known)) return known;
        var material = new ShaderMaterial { Shader = GD.Load<Shader>(h.Leaves > 0 ? "res://Shaders/vaxt_lov.gdshader" : "res://Shaders/vaxt.gdshader") };
        material.SetShaderParameter("bojer", h.Bends);
        material.SetShaderParameter("takt", h.Pace);
        if (h.Leaves > 0) material.SetShaderParameter("lov", h.Leaves);
        return Plants[key] = material;
    }

    /// <summary>Allt som står i skogen och på backarna har granens material: då ritas en blandskog i samma svep som en granskog.</summary>
    private static bool IsTree(string sprite) =>
        sprite.StartsWith("gran_") || sprite.StartsWith("bjork_") || sprite.StartsWith("asp_") || sprite.StartsWith("ronn_") || sprite.StartsWith("tall_")
        || sprite.StartsWith("buske_") || sprite.StartsWith("en_") || sprite.StartsWith("ek_");

    /// <summary>Är det något som inte växer: en sten, en stubbe, en skrothög?</summary>
    public static bool IsStill(Material? material) => material is null || material == (_still ??= PlantMaterial("block"));

    private static ShaderMaterial? _still;

    /// <summary>Samma växt, men så att bara tuschen kan bli kvar (Undergrowth).</summary>
    public static ShaderMaterial Sketched(ShaderMaterial plant)
    {
        if (Sketches.TryGetValue(plant, out var known) && GodotObject.IsInstanceValid(known)) return known;
        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/vaxt_skiss.gdshader") };
        foreach (string name in new[] { "bojer", "takt", "lov" })
            if (plant.GetShaderParameter(name) is { VariantType: not Variant.Type.Nil } value) material.SetShaderParameter(name, value);
        return Sketches[plant] = material;
    }

    private static readonly Dictionary<ShaderMaterial, ShaderMaterial> Sketches = new();

    /// <summary>Hur mycket överkanten på det som ligger i markens bitar rör sig, 0 till 1.</summary>
    public static float GroundBend(string sprite) =>
        sprite.StartsWith("hogt_gras") || sprite.StartsWith("starr") || sprite.StartsWith("angsull") ? 0.42f
        : sprite.StartsWith("tuva") || sprite.StartsWith("prastkrage") || sprite.StartsWith("blaklocka") || sprite.StartsWith("smorblomma") || sprite.StartsWith("vallmo") || sprite.StartsWith("klover") ? 0.22f
        : sprite.StartsWith("algort") || sprite.StartsWith("mjolkort") ? 0.34f
        : sprite.StartsWith("braken") ? 0.20f : 0;
}
