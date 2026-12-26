using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using Hallonkriget.Net;

namespace Hallonkriget.Game.Net;

/// <summary>
/// Ber hemmets router om att släppa in de andra på värdens port, med UPnP. Det görs vid sidan av och tar ett par sekunder.
/// Porten stängs igen när värden slutar. Skulle spelet krascha gör routern det själv inom en timme.
///
/// Frågan går bara till routern i det egna nätet. Det är också den som berättar vilken adress hemmet har utifrån.
/// </summary>
public sealed class RouterPort : IDisposable
{
    public enum Reply
    {
        Asking,

        /// <summary>Porten är öppen, och Address är vägen hit utifrån.</summary>
        Open,

        /// <summary>
        /// Routerns egen adress gäller inte på internet. Oftast har bredbandsleverantören en router till som delas av flera
        /// kunder, ibland står det två i hemmet. Den yttre går inte att be om något.
        /// </summary>
        Shared,

        /// <summary>Ingen router svarade på frågan. UPnP är ofta avstängt.</summary>
        Silent,

        /// <summary>Routern svarade men sa nej.</summary>
        Refused,
    }

    private const int DiscoverMs = 2_000, LeaseSeconds = 3_600, RenewMs = 1_500_000;
    private static readonly List<Task> Working = new();

    private readonly CancellationTokenSource _closing = new();
    private readonly int _port;
    private bool _cutOff;

    public Reply Answer { get; private set; } = Reply.Asking;

    /// <summary>Adressen utifrån, om routern berättade den.</summary>
    public string Address { get; private set; } = "";

    /// <summary>Den här datorns adress i hemnätet, enligt routern.</summary>
    public string HomeAddress { get; private set; } = "";

    /// <summary>Blir sant när något har ändrats. Den som läser det ställer tillbaka.</summary>
    public bool Changed { get; set; }

    private RouterPort(int port) => _port = port;

    public static RouterPort Open(int port)
    {
        var router = new RouterPort(port);
        lock (Working)
        {
            Working.RemoveAll(t => t.IsCompleted);
            Working.Add(Background.Run(router.Work));
        }
        return router;
    }

    /// <summary>Ett svar utan att fråga, för skärmbilder.</summary>
    public static RouterPort Pretend(Reply answer, string address) => new(0) { Answer = answer, Address = address, Changed = true };

    private void Work()
    {
        try
        {
            using var upnp = new Upnp();
            var door = Find(upnp);
            if (door is null)
            {
                Say(_cutOff ? Reply.Shared : Reply.Silent);
                return;
            }
            HomeAddress = door.IgdOurAddr;
            Address = door.QueryExternalAddress();
            bool isOutside = IPAddress.TryParse(Address, out var ip) && !ip.Equals(IPAddress.Any) && Addresses.KindOf(Address) == AddressKind.Public;
            // En del routrar kan bara öppna för alltid. Då stänger vi själva.
            int lease = LeaseSeconds;
            bool Ask() => door.AddPortMapping(_port, _port, "Hallonkriget", "UDP", lease) == (int)Upnp.UpnpResult.Success;
            if (!Ask())
            {
                lease = 0;
                if (!Ask())
                {
                    // En del routrar säger nej redan för att de själva inte når ut.
                    Say(isOutside ? Reply.Refused : Reply.Shared);
                    return;
                }
            }
            Say(isOutside ? Reply.Open : Reply.Shared);
            while (!_closing.Token.WaitHandle.WaitOne(RenewMs))
                if (lease > 0) Ask();
            door.DeletePortMapping(_port, "UDP");
        }
        catch (Exception e)
        {
            // Något i routerns svar som ingen har räknat med. Det går att spela ändå, så det räcker att det står i loggen.
            GD.PrintErr($"Routern: {e.Message}");
            if (Answer == Reply.Asking) Say(Reply.Silent);
        }
    }

    private UpnpDevice? Find(Upnp upnp)
    {
        // Frågan ropas ut i hemnätet, och ett rop kan försvinna.
        for (int attempt = 0; attempt < 2 && !_closing.IsCancellationRequested; attempt++)
        {
            if (upnp.Discover(DiscoverMs, 2) != (int)Upnp.UpnpResult.Success) continue;
            if (upnp.GetGateway() is { } gateway && gateway.IsValidGateway()) return gateway;
            for (int i = 0; i < upnp.GetDeviceCount(); i++)
                switch (upnp.GetDevice(i))
                {
                    case { IgdControlUrl.Length: > 0 } device:
                        return device;
                    // En router som svarar men säger att den inte är på internet: dess egen adress är någon annans hemnät.
                    case { IgdStatus: UpnpDevice.IgdStatusEnum.Disconnected }:
                        _cutOff = true;
                        break;
                }
        }
        return null;
    }

    private void Say(Reply answer)
    {
        Answer = answer;
        Changed = true;
        GD.Print($"Routern: {answer} {Address} (port {_port})");
    }

    /// <summary>Stänger porten i routern, vid sidan av.</summary>
    public void Dispose() => _closing.Cancel();

    /// <summary>När hela spelet stängs: ge routern en stund att hinna stänga.</summary>
    public static void Finish()
    {
        Task[] left;
        lock (Working) left = Working.Where(t => !t.IsCompleted).ToArray();
        if (left.Length > 0) Task.WaitAll(left, 1_500);
    }
}
