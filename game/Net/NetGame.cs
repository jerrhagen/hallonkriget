using System;
using Godot;
using Hallonkriget.Game.Ui;
using Hallonkriget.Net;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Replay;

namespace Hallonkriget.Game.Net;

/// <summary>Vägen in i multiplayer för gränssnittet: bli värd eller anslut, och håll sessionen igång.</summary>
public static class NetGame
{
    /// <summary>Så länge i taget får spelet räkna ikapp innan bilden ritas om.</summary>
    private const ulong CatchUpMs = 40;

    private static NetMatch? _next;

    /// <summary>
    /// Lobbyn lämnar över matchen hit innan den byter till spelscenen, som hämtar den med TakeNext.
    /// </summary>
    public static void SetNext(NetMatch match) => _next = match;

    /// <summary>Matchen från lobbyn, en gång. Null om spelscenen ska köra en egen match.</summary>
    public static NetMatch? TakeNext()
    {
        var match = _next;
        _next = null;
        return match;
    }

    /// <summary>Öppnar porten och en lobby. Kastar InvalidOperationException om porten är upptagen.</summary>
    public static HostSession Host(GameData data, string name, MapDef map, Faction faction = Faction.Torpet, int port = NetSession.DefaultPort) =>
        new(EnetTransport.Host(port), data, name, map, faction);

    /// <summary>Ansluter till en värd. Adressen är ett ip-nummer eller ett namn, och kan sluta med ":port".</summary>
    public static ClientSession Join(GameData data, string name, string address)
    {
        var (host, port) = ParseAddress(address);
        return new ClientSession(EnetTransport.Client(host, port), data, name, new EnetHeirs(port));
    }

    /// <summary>Porten i adressen, eller den vanliga.</summary>
    public static int PortOf(string address) => ParseAddress(address).Port;

    internal static (string Host, int Port) ParseAddress(string address)
    {
        address = address.Trim();
        int colon = address.IndexOf(':');
        // Fler än ett kolon är ett ip-nummer av den nya sorten, utan port.
        if (colon >= 0 && colon == address.LastIndexOf(':') && int.TryParse(address[(colon + 1)..], out int port) && port is > 0 and < 65536)
            return (address[..colon], port);
        return (address, NetSession.DefaultPort);
    }

    /// <summary>Anropas varje bildruta från det att sessionen finns, i lobbyn också. NetMatch gör det själv.</summary>
    public static void Update(NetSession session, Func<long>? clock = null)
    {
        clock ??= () => (long)Time.GetTicksMsec();
        ulong until = Time.GetTicksMsec() + CatchUpMs;
        do session.Update(clock());
        while (session.CatchingUp && Time.GetTicksMsec() < until);
    }

    /// <summary>Varför det tog slut, som text till spelaren. hostVersion är värdens version av spelet, om den är en annan och går att veta.</summary>
    public static string Explain(GoodbyeReason reason, string hostVersion = "") => reason switch
    {
        GoodbyeReason.OtherProtocol or GoodbyeReason.OtherVersion => VersionTexts.ForGuest(hostVersion, GameVersion.Current),
        // Samma version men byggda vid olika tillfällen. Händer bara den som bygger spelet själv.
        GoodbyeReason.OtherRules or GoodbyeReason.OtherData => $"Värdens version {GameVersion.Current} har andra regler än din. Hämta spelet på nytt, båda två.",
        GoodbyeReason.LobbyFull => "Kartan är full.",
        GoodbyeReason.MatchRunning => "Matchen har redan börjat.",
        GoodbyeReason.TakenOver => "Datorn har tagit över gården.",
        GoodbyeReason.HostLeft => "Värden har avslutat spelet.",
        GoodbyeReason.Removed => "Värden tog bort dig ur lobbyn.",
        GoodbyeReason.BadMessage => "Förbindelsen stängdes efter ett trasigt meddelande.",
        GoodbyeReason.LostContact => "Förbindelsen med värden bröts.",
        GoodbyeReason.MatchStopped => "Matchen har stannat för att spelen gick isär.",
        GoodbyeReason.None => "",
        _ => "Värden stängde förbindelsen.",
    };
}
