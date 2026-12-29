using System.Globalization;
using System.Runtime.CompilerServices;

namespace Hallonkriget.Game;

/// <summary>
/// Siffrorna i spelets texter och filnamn skrivs likadant på alla datorer, vilket språk de än står på. .NET följer annars datorns språk,
/// och på svenska är minustecknet − och inte -: bilden bil_-36 letades upp som bil_−36, fanns inte, och hela gården blev utan rådgivare,
/// fingrar och sparknapp (docs/beslut.md, 26 december 2026).
///
/// Det görs innan något annat i spelet körs, och gäller alla trådar. Orden är svenska ändå: de står i spelet och i data/.
/// </summary>
public static class Language
{
    /// <summary>Språket som datorn eller plattan står på, för loggen och mätaren.</summary>
    public static string OfDevice { get; private set; } = "";

#pragma warning disable CA2255 // Varningen gäller bibliotek som andra använder. Det här är spelet självt, och Godot har ingen Main att lägga det i.
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Settle()
    {
        OfDevice = CultureInfo.CurrentCulture.Name;
        CultureInfo.CurrentCulture = CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
    }
}
