using System.Globalization;
using System.Runtime.CompilerServices;

namespace Hallonkriget.Tests;

/// <summary>
/// Testerna körs alltid på svenska, var de än körs. På svenska är minustecknet − och decimaltecknet ett komma, och det stoppade en gång
/// hela gården på varje surfplatta (docs/beslut.md, 26 december 2026). Ingen test såg det, för de hade inget språk alls: därför har
/// testprojekten InvariantGlobalization avslagen, till skillnad från resten.
///
/// Spelet självt väljer ett språk för siffror när det startar (game/Scenes/Language.cs), men sim/ och net/ körs också utan det, i sim.cli.
/// De ska klara sig på alla språk. LanguageTests jämför några som är olika på var sitt sätt. Filen delas med net.tests.
/// </summary>
internal static class Swedish
{
    public static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("sv-SE");

    [ModuleInitializer]
    internal static void Speak() => CultureInfo.CurrentCulture = CultureInfo.DefaultThreadCurrentCulture = Culture;
}
