using Hallonkriget.Game.Net;

namespace Hallonkriget.Net.Tests;

/// <summary>Ropet som en platta skickar för att hitta en värd i samma hem, jämfört med det ENet i Godot 4.4.1 själv skickar och svarar.</summary>
public class EnetCallTests
{
    private const uint Number = 0xB1E56DA7;

    /// <summary>Ett riktigt svar från en värd, på ett rop med numret ovan.</summary>
    private static readonly byte[] Answer = Convert.FromHexString("800007ea83ff0001000000000000057000010000000000020000000000000000000013880000000200000002a76de5b1");

    [Fact]
    public void TheCallIsTheOneEnetMakes()
    {
        // Klockan (de två efter de första) är inte densamma två gånger.
        string made = Convert.ToHexString(EnetCall.Write(Number)).ToLowerInvariant();
        Assert.Equal("8fff" + "0000" + "82ff00010000ffff00000570000100000000000200000000000000000000138800000002" + "00000002" + "a76de5b1" + "00000000", made);
    }

    [Fact]
    public void AHostsAnswerIsRecognised() => Assert.True(EnetCall.IsAnswer(Answer, EnetCall.Write(Number)));

    [Fact]
    public void AnAnswerToSomeoneElseIsNot() => Assert.False(EnetCall.IsAnswer(Answer, EnetCall.Write(Number + 1)));

    /// <summary>Vem som helst i hemnätet kan skicka vad som helst hit.</summary>
    [Fact]
    public void RubbishIsNotAnAnswer()
    {
        var call = EnetCall.Write(Number);
        for (int length = 0; length < Answer.Length; length++) Assert.False(EnetCall.IsAnswer(Answer.AsSpan(0, length), call));
        Assert.False(EnetCall.IsAnswer(call, call));
        Assert.False(EnetCall.IsAnswer(new byte[2000], call));
    }
}
