using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Net;

namespace Hallonkriget.Game.Net;

/// <summary>Den här datorns adresser, det som de andra ska ansluta till: i hemnätet, och på ett privat nät om ett sådant är igång.</summary>
public static class OwnAddresses
{
    public enum Network { Home, Tailscale, ZeroTier, Internet }

    public readonly record struct Own(string Address, Network Network)
    {
        public string Label => Network switch { Network.Tailscale => "Tailscale", Network.ZeroTier => "ZeroTier", Network.Internet => "Utifrån", _ => "I samma hem" };
    }

    /// <summary>Hemnätet först. Adresser som börjar på 172 hör oftast till virtuella maskiner och räknas bara om det inte finns något annat.</summary>
    public static IReadOnlyList<Own> Find()
    {
        // Ingen riktig adress på en skärmbild.
        if (Regi.Active) return new[] { new Own("192.168.1.10", Network.Home) };
        var all = new List<Own>();
        foreach (var card in IP.GetLocalInterfaces())
        {
            string name = $"{card["name"].AsString()} {card["friendly"].AsString()}".ToLowerInvariant();
            foreach (string address in card["addresses"].AsStringArray())
            {
                if (address.Count(c => c == '.') != 3 || address.StartsWith("169.254.") || Addresses.KindOf(address) is AddressKind.Self) continue;
                var kind = Addresses.KindOf(address);
                all.Add(new Own(address, name.Contains("zerotier") || name.StartsWith("zt") ? Network.ZeroTier
                    : kind == AddressKind.Shared || name.Contains("tailscale") ? Network.Tailscale : kind == AddressKind.Public ? Network.Internet : Network.Home));
            }
        }
        var likely = all.Where(o => o.Network != Network.Home || !o.Address.StartsWith("172.")).ToList();
        return (likely.Count > 0 ? likely : all).Distinct().OrderBy(o => o.Network).ThenBy(o => o.Address.StartsWith("192.168.") ? 0 : 1).ToList();
    }
}
