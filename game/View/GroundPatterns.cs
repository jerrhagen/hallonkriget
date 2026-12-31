using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// Markens nio mönster: gräset, ängen, skogsmarken och de andra. På en dator är de nio bilder som markens skuggare läser var för
/// sig. En surfplatta behöver inte klara fler än sexton bilder i en skuggare (GLES 3), och med fälten, bruset, höjderna,
/// ljuskartan och motorns egen blev det sjutton: marken syntes inte alls. Där ligger mönstren i stället som nio lager i en enda.
/// </summary>
public static class GroundPatterns
{
    /// <summary>I den ordning som mark.gdshader numrerar lagren.</summary>
    private static readonly string[] Names = { "gras", "ang", "skog", "myr", "vatten", "grus", "sten", "berg", "jord" };

    private static Task<LightPictures.Half?>[]? _reading;
    private static Texture2DArray? _stack;

    private static string PathOf(string name) => $"res://art/terrain/mark_{name}@2x.png";

    /// <summary>Är filen ett av mönstren, som plattan inte ska läsa för sig?</summary>
    public static bool Holds(string path) => Tablet.IsOn && Names.Any(n => path == PathOf(n));

    /// <summary>Börjar läsa lagren vid sidan av. På en dator läser WarmStart bilderna som alla andra.</summary>
    public static void Begin()
    {
        if (Tablet.IsOn) _reading ??= Array.ConvertAll(Names, n => LightPictures.BeginLayer(PathOf(n)));
    }

    /// <summary>Markens material, med mönstren. also är orden som ska vara satta i skuggaren, för den målade marken (PaintedGround).</summary>
    public static ShaderMaterial Material(params string[] also)
    {
        var shader = Pictures.Shader("mark");
        var set = Tablet.IsOn ? also.Prepend("STAPEL") : also;
        // Samma fil med orden påslagna. Den nya skuggaren har ingen egen plats, så det den tar in måste få hela sökvägen.
        if (set.Any())
            shader = new Shader { Code = shader.Code.Replace("shader_type canvas_item;", "shader_type canvas_item;" + string.Concat(set.Select(w => "\n#define " + w))).Replace("#include \"", "#include \"res://Shaders/") };
        var material = new ShaderMaterial { Shader = shader };
        if (Tablet.IsOn) material.SetShaderParameter("monster", _stack ??= Stack());
        else foreach (string name in Names) material.SetShaderParameter(name, Pictures.Get(PathOf(name)));
        return material;
    }

    private static Texture2DArray Stack()
    {
        Begin();
        var layers = Array.ConvertAll(_reading!, r => r.GetAwaiter().GetResult()?.Image ?? throw new InvalidOperationException("Markens mönster går inte att läsa."));
        var stack = new Texture2DArray();
        var list = new Godot.Collections.Array<Image>(layers);
        stack.CreateFromImages(list);
        // Listan släpper lagren här och nu. Gör skräpsamlarens städare det på sin tråd medan lagren avslutas dör spelet.
        ((Godot.Collections.Array)list).Dispose();
        foreach (var layer in layers) layer.Dispose();
        _reading = null;
        return stack;
    }
}
