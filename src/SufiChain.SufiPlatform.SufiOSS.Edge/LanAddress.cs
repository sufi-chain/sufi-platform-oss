using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace SufiChain.SufiPlatform.SufiOSS.Edge;

public static class LanAddress
{
    public static IPAddress? FindIPv4()
    {
        IPAddress? fallback = null;
        foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (nic.OperationalStatus != OperationalStatus.Up || nic.NetworkInterfaceType == NetworkInterfaceType.Loopback)
            {
                continue;
            }

            if (IsVirtualOrVpn(nic.Name) || IsVirtualOrVpn(nic.Description))
            {
                continue;
            }

            foreach (var address in nic.GetIPProperties().UnicastAddresses)
            {
                if (address.Address.AddressFamily != AddressFamily.InterNetwork)
                {
                    continue;
                }

                if (IPAddress.IsLoopback(address.Address) || IsLinkLocal(address.Address))
                {
                    continue;
                }

                if (IsPrivate(address.Address))
                {
                    if (nic.NetworkInterfaceType == NetworkInterfaceType.Wireless80211)
                    {
                        return address.Address;
                    }

                    fallback ??= address.Address;
                }
            }
        }

        return fallback;
    }

    public static bool IsPrivateClient(IPAddress? address)
    {
        if (address is null)
        {
            return false;
        }

        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        return IPAddress.IsLoopback(address) || IsPrivate(address) || IsLinkLocal(address);
    }

    public static bool IsPrivate(IPAddress address)
    {
        var bytes = address.GetAddressBytes();
        if (bytes.Length != 4)
        {
            return false;
        }

        return bytes[0] == 10
            || (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31)
            || (bytes[0] == 192 && bytes[1] == 168);
    }

    public static bool IsLinkLocal(IPAddress address)
    {
        var bytes = address.GetAddressBytes();
        return bytes.Length == 4 && bytes[0] == 169 && bytes[1] == 254;
    }

    private static bool IsVirtualOrVpn(string value) =>
        value.Contains("NordLynx", StringComparison.OrdinalIgnoreCase)
        || value.Contains("OpenVPN", StringComparison.OrdinalIgnoreCase)
        || value.Contains("WSL", StringComparison.OrdinalIgnoreCase)
        || value.Contains("vEthernet", StringComparison.OrdinalIgnoreCase)
        || value.Contains("Hyper-V", StringComparison.OrdinalIgnoreCase)
        || value.Contains("Loopback", StringComparison.OrdinalIgnoreCase);
}
