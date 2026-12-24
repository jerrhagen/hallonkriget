using System.Collections.Generic;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// Gårdarnas färger: flaggorna, benkläderna, nålarna på kartan. Mot andra väljer var och en sin i lobbyn, annars är de
/// i nummerordning. PersonView.PlayerColors är färgerna i matchen som visas.
/// </summary>
public static class Paint
{
    /// <summary>Lika många som HostSession.ColorCount. De fyra första är de som fanns innan det gick att välja.</summary>
    public static readonly Color[] Palette = { new("c8452f"), new("4f77a5"), new("d9a93a"), new("6c7d3a"), new("7d4f7c"), new("3a3230") };

    private static readonly string[] Names = { "röd", "blå", "gul", "grön", "plommon", "svart" };

    public static string NameOf(int color) => Names[color % Names.Length];

    /// <summary>Har spelarna valt själva? Då gäller färgerna på minikartan också när de bara är två.</summary>
    public static bool Chosen { get; private set; }

    /// <summary>Färgerna i matchen som ska visas, en per gård. Tom lista: nummerordningen.</summary>
    public static void Use(IReadOnlyList<byte> colors)
    {
        Chosen = colors.Count > 0;
        for (int i = 0; i < PersonView.PlayerColors.Length; i++) PersonView.PlayerColors[i] = Palette[(i < colors.Count ? colors[i] : i) % Palette.Length];
    }
}
