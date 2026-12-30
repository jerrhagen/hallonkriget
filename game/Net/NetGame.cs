using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.Ui;
using Hallonkriget.Net;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Replay;

namespace Hallonkriget.Game.Net;

/// <summary>
/// Vägen in i multiplayer för gränssnittet: bli värd eller anslut, håll sessionen igång, och förklara vad som gick fel.
/// Här ligger också det som följer gruppen mellan lobbyn och matcherna: porten i routern och det som har sagts.
/// </summary>
public static class NetGame
{
    /// <summary>Så länge i taget får spelet räkna ikapp innan bilden ritas om.</summary>
    private const ulong CatchUpMs = 40;

    /// <summary>--takt=8: nätmatchens klocka går så många gånger fortare, för prov och bilder. Alla fönstren ska ha samma.</summary>
    public static int Pace { get; set; } = 1;

    private static NetMatch? _next;
    private static NetSession? _lobby;
    private static bool _retry;
    private static string _lastName = "";
    private static ulong _lastToken;

    /// <summary>Porten i värdens router. Null hos en gäst.</summary>
    public static RouterPort? Router { get; private set; }

    public static Talk Talk { get; private set; } = new();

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

    /// <summary>Efter matchen: gruppen är kvar, och lobbyn i huvudmenyn hämtar sessionen med TakeLobby.</summary>
    public static void SetLobby(NetSession session) => _lobby = session;

    public static NetSession? TakeLobby()
    {
        var session = _lobby;
        _lobby = null;
        return session;
    }

    /// <summary>Öppnar porten och en lobby. Kastar InvalidOperationException om porten är upptagen.</summary>
    /// <param name="router">Be routern släppa in de andra. Inte i proven, som går på en enda dator.</param>
    public static HostSession Host(GameData data, string name, MapDef map, Faction faction = Faction.Torpet, int port = NetSession.DefaultPort, bool router = false)
    {
        var transport = EnetTransport.Host(port);
        Router = Regi.Active ? RouterPort.Pretend(Regi.Router, "81.224.13.7") : router ? RouterPort.Open(port) : null;
        transport.Along = Router;
        HostSession? room = null;
        room = new HostSession(transport, data, name, map, faction)
        {
            // Den som har valt ett slagfält får ett större slagfält, och den som har valt en karta med gårdar får en med gårdar.
            RoomFor = farms => Ui.MapInfo.ForMatch().Where(m => m.Map.Starts.Length >= farms)
                .OrderBy(m => m.Map.IsBattlefield != Ui.MapInfo.IsField(room?.Lobby.MapId)).ThenBy(m => m.Map.Starts.Length).FirstOrDefault()?.Map,
        };
        return Begin(room);
    }

    /// <summary>Ansluter till en värd. Finns det flera platser provas alla på en gång, och den som svarar först gäller.</summary>
    /// <param name="token">Numret från en match vi har varit med i, för den som vill tillbaka dit.</param>
    public static ClientSession Join(GameData data, string name, IReadOnlyList<Place> places, ulong token = 0)
    {
        Router = null;
        (LastPlaces, _lastName, _lastToken) = (places, name, token);
        return Begin(new ClientSession(EnetTransport.Client(places), data, name, new EnetHeirs(places[0].Port), token));
    }

    // ---- Tillbaka till en match som vi tappade ----

    /// <summary>Var värden fanns senast vi anslöt.</summary>
    public static IReadOnlyList<Place> LastPlaces { get; private set; } = Array.Empty<Place>();

    /// <summary>Var vi med i en match, så att det finns en gård att komma tillbaka till?</summary>
    public static bool CanRejoin => _lastToken != 0 && LastPlaces.Count > 0;

    /// <summary>Minns vem vi var i matchen, när förbindelsen är slut men de andra kanske spelar vidare.</summary>
    public static void Remember(ClientSession session) => _lastToken = session.EndReason == GoodbyeReason.LostContact ? session.Token : 0;

    public static ClientSession Rejoin(GameData data) => Join(data, _lastName, LastPlaces, _lastToken);

    /// <summary>Nästa gång lobbysidan öppnas ansluter den genast till samma värd igen.</summary>
    public static void SetRetry() => _retry = true;

    public static bool TakeRetry()
    {
        bool retry = _retry && CanRejoin;
        _retry = false;
        return retry;
    }

    private static T Begin<T>(T session) where T : NetSession
    {
        Talk = new Talk();
        Talk.Listen(session);
        return session;
    }

    /// <summary>Gick namnet i adressen inte att slå upp?</summary>
    public static bool NameUnknown(this NetSession session) => session is ClientSession { LooksUp: EnetTransport { Unknown: true } };

    /// <summary>Anropas varje bildruta från det att sessionen finns, i lobbyn också. NetMatch gör det själv.</summary>
    public static void Update(NetSession session, Func<long>? clock = null)
    {
        clock ??= () => (long)Time.GetTicksMsec() * Pace;
        if (Router is { Answer: RouterPort.Reply.Open } router && session is HostSession host) host.PublicAddress = router.Address;
        ulong until = Time.GetTicksMsec() + CatchUpMs;
        do session.Update(clock());
        while (session.CatchingUp && Time.GetTicksMsec() < until);
    }

    // ---- Det som gick fel, som text till spelaren ----

    /// <summary>Varför det tog slut, och vad man gör åt det.</summary>
    public static (string What, string Advice) Explain(NetSession session) => session.EndReason switch
    {
        GoodbyeReason.OtherProtocol or GoodbyeReason.OtherVersion => (VersionTexts.ForGuest(HostVersion(session), GameVersion.Current), ""),
        // Samma version men byggda vid olika tillfällen. Händer bara den som bygger spelet själv.
        GoodbyeReason.OtherRules or GoodbyeReason.OtherData => ($"Värdens version {GameVersion.Current} har andra regler än din.", "Hämta spelet på nytt, båda två."),
        GoodbyeReason.LobbyFull => ("Alla platser är tagna.", "Åtta är det mesta som går, med datorerna. Är någon av dem en dator kan värden ta bort den."),
        GoodbyeReason.MatchRunning => ("Matchen har redan börjat.", "Du kan vara med i nästa. Var du redan med i den här: anslut med samma namn som förut."),
        GoodbyeReason.TakenOver => ("Datorn har tagit över gården.", ""),
        GoodbyeReason.HostLeft => ("Värden har avslutat spelet.", ""),
        GoodbyeReason.Removed => ("Värden tog bort dig ur lobbyn.", ""),
        GoodbyeReason.BadMessage => ("Förbindelsen stängdes efter ett trasigt meddelande.", "Kontrollera att ni har samma version av spelet, och försök igen."),
        GoodbyeReason.LostContact => ("Förbindelsen med värden bröts.", "Fungerar ditt internet? Anslut igen med samma namn, så får du tillbaka din gård."),
        GoodbyeReason.MatchStopped => ("Matchen har stannat för att spelen gick isär.", "Vänta tills värden har öppnat lobbyn igen."),
        GoodbyeReason.Diverged => ("Ditt spel räknar inte som de andras.", "Kontrollera att ni har hämtat samma version av spelet."),
        _ => ("", ""),
    };

    private static string HostVersion(NetSession session) => (session as ClientSession)?.HostVersion ?? "";

    /// <summary>Har värden en nyare version, så att den som fick nej ska hämta den?</summary>
    public static bool ShouldFetch(NetSession session) => GameVersion.IsNewer(HostVersion(session), GameVersion.Current);

    /// <summary>Ingen svarade alls: det vanligaste felet första gången. Adressen säger ofta varför.</summary>
    public static (string What, string Advice) NobodyThere(IReadOnlyList<Place> places, bool unknown)
    {
        if (unknown) return ($"Det finns ingen dator som heter {places[0].Address}.", "Se efter att adressen är rätt skriven, eller be värden om en inbjudan och klistra in den.");
        string port = $"port {places[0].Port} (UDP)";
        var own = OwnAddresses.Find();
        bool elsewhere = places.All(p => Addresses.KindOf(p.Address) == AddressKind.Home && !own.Any(o => Addresses.SameNetwork(o.Address, p.Address)));
        if (elsewhere) return ("Adressen gäller bara hemma hos värden.", "Sitter du någon annanstans måste värden skicka en inbjudan som fungerar utifrån. Den får värden i sin lobby när vägen in är öppen.");
        if (places.All(p => Addresses.KindOf(p.Address) == AddressKind.Shared) && own.All(o => o.Network != OwnAddresses.Network.Tailscale))
            return ("Det är en adress i Tailscale, och det är inte igång på den här datorn.", "Starta Tailscale, logga in och försök igen.");
        if (places.All(p => Addresses.KindOf(p.Address) == AddressKind.Home))
            return ("Ingen svarade på adressen, som bara gäller hemma hos värden.", "Sitter ni i samma hem: är båda på samma nät, har värden lobbyn öppen, och svarade värden ja när datorn frågade om spelet får ta emot anslutningar? Sitter ni i var sitt måste vägen in vara öppen hos värden. Det står i värdens lobby.");
        return ("Ingen svarade hos värden.", $"Har värden lobbyn öppen, och står det där att vägen in är öppen? Annars stoppas ni av värdens router, som behöver släppa in {port}.");
    }
}
