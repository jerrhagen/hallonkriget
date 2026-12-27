using System.Text.RegularExpressions;

namespace Hallonkriget.Sim.Tests.Advice;

/// <summary>
/// Husen heter både "Boden" och "Köket". En rad som böjer ett ord efter husets namn blir därför fel för en del av dem: nionde
/// speltestet hörde "Köket är tom" och "Ängen är tomt på folk". Skriv om raden så att ordet inte behövs ("Det är tomt vid {byggnad}").
/// </summary>
public class HouseWordsTests
{
    // Bara förrådet kan vara fullt, och Stugan, Mangårdsbyggnaden och Boden böjs lika.
    private static readonly Regex Bent = new(@"\{(byggnad|hus|kalla|annat|plats)\} (är|blev|blir|var|står|stod) (tomt?|inbyggd|inbyggt|stängt?|stängd|klart?|byggt?|byggd|rivet|riven|taget|tagen|öppet|öppen|låst|upptaget|upptagen)\b",
        RegexOptions.IgnoreCase);

    [Theory]
    [InlineData("radgivare.json")]
    [InlineData("berattaren.json")]
    [InlineData("dagboken.json")]
    [InlineData("tidningen.json")]
    [InlineData("grannens_hus.json")]
    public void NoLineBendsAWordAfterTheNameOfAHouse(string file) =>
        Assert.Empty(Bent.Matches(TestData.Read(file)).Select(m => m.Value));
}
