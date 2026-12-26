using System.Globalization;

namespace Hallonkriget.Net.Tests;

/// <summary>Inbjudan som klistras in i en chatt, och det som folk faktiskt klistrar tillbaka.</summary>
public class InviteTests
{
    private static readonly string[] Three = { "81.224.13.7", "192.168.1.10", "100.101.7.3" };

    [Fact]
    public void ACodeSurvivesTheChat()
    {
        string code = Invite.Write(Three, 7958);
        Assert.StartsWith(Invite.Start, code);
        Assert.True(code.Length <= 40, code);
        var wanted = Three.Select(a => new Place(a, 7958)).ToArray();
        foreach (string text in new[]
        {
            code, code.ToLowerInvariant(), $"  {code}\n", $"Hallonkriget: {code}", $"kom hit då! {code} :)", $"\"{code}\"", $"{code}.", $"[20:14] Aron: {code} (skynda)",
            code.Replace('0', 'O').Replace('1', 'l'), code.Replace("-", "").Replace("HALLON", "HALLON-"),
        })
        {
            var (places, problem) = Invite.Read(text);
            Assert.Equal(InviteProblem.None, problem);
            Assert.Equal(wanted, places);
        }
        Assert.Equal(new[] { new Place("81.224.13.7", 7977) }, Invite.Read(Invite.Write(new[] { "81.224.13.7", "fe80::1", "81.224.13.7", "inte en adress" }, 7977)).Places);
        Assert.Equal("", Invite.Write(new[] { "::1" }, 7958));
    }

    /// <summary>En inbjudan från en svensk dator går att läsa på en engelsk och tvärtom, och koden är densamma. På turkiska är i och I inte samma bokstav.</summary>
    [Fact]
    public void ACodeIsTheSameInEveryLanguage()
    {
        var before = CultureInfo.CurrentCulture;
        Assert.Equal("\u22121", $"{-1}");
        var wanted = Three.Select(a => new Place(a, 7960)).ToArray();
        string code = Invite.Write(Three, 7960);
        try
        {
            foreach (string language in new[] { "", "en-US", "tr-TR", "th-TH", "fa-IR" })
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(language);
                Assert.Equal(code, Invite.Write(Three, 7960));
                Assert.Equal(wanted, Invite.Read(code).Places);
                Assert.Equal(wanted, Invite.Read(code.ToLowerInvariant()).Places);
                Assert.Equal(new[] { new Place("81.2.3.4", 7960) }, Invite.Read(new Place("81.2.3.4", 7960).ToString()).Places);
            }
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    [Fact]
    public void AMistypedCodeIsNoticed()
    {
        string code = Invite.Write(Three, 7958);
        for (int i = Invite.Start.Length; i < code.Length; i++)
        {
            if (code[i] == '-') continue;
            foreach (char other in "2K9")
            {
                if (other == code[i]) continue;
                var (places, problem) = Invite.Read(code[..i] + other + code[(i + 1)..]);
                // De sista bitarna i den sista bokstaven betyder ingenting.
                if (problem == InviteProblem.None) Assert.True(i == code.Length - 1 && places.Count == 3);
            }
            if (i < code.Length - 1) Assert.NotEqual(InviteProblem.None, Invite.Read(code[..i]).Problem);
        }
        Assert.Equal(InviteProblem.Newer, Invite.Read("HALLON-ZZZZZ-ZZZZZ-ZZZZZ").Problem);
        Assert.Equal(InviteProblem.Broken, Invite.Read("HALLON-").Problem);
        Assert.Equal(InviteProblem.Nothing, Invite.Read("vad ska jag skriva här").Problem);
        Assert.Equal(InviteProblem.Nothing, Invite.Read("   ").Problem);
    }

    [Theory]
    [InlineData("192.168.1.10", "192.168.1.10", 7958)]
    [InlineData(" 81.2.3.4:7977 ", "81.2.3.4", 7977)]
    [InlineData("min.dator.se", "min.dator.se", 7958)]
    [InlineData("lillstugan", "lillstugan", 7958)]
    [InlineData("adressen är 81.2.3.4:7960.", "81.2.3.4", 7960)]
    [InlineData("2001:db8::7", "2001:db8::7", 7958)]
    [InlineData("[2001:db8::7]:7960", "2001:db8::7", 7960)]
    [InlineData("81.2.3.4:99999", "81.2.3.4:99999", 7958)]
    public void AnAddressWorksToo(string text, string address, int port) => Assert.Equal(new[] { new Place(address, port) }, Invite.Read(text).Places);

    [Theory]
    [InlineData("192.168.1.10", AddressKind.Home)]
    [InlineData("10.0.0.7", AddressKind.Home)]
    [InlineData("172.20.1.1", AddressKind.Home)]
    [InlineData("172.32.1.1", AddressKind.Public)]
    [InlineData("100.64.0.1", AddressKind.Shared)]
    [InlineData("100.128.0.1", AddressKind.Public)]
    [InlineData("127.0.0.1", AddressKind.Self)]
    [InlineData("::ffff:192.168.1.10", AddressKind.Home)]
    [InlineData("81.2.3.4", AddressKind.Public)]
    [InlineData("min.dator.se", AddressKind.Public)]
    public void AnAddressSaysWhereItWorks(string address, AddressKind kind) => Assert.Equal(kind, Addresses.KindOf(address));
}
