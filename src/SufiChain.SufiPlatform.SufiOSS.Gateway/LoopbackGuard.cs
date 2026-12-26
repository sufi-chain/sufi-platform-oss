using System.Net;

namespace SufiChain.SufiPlatform.SufiOSS.Gateway;

public static class LoopbackGuard
{
    public static bool IsLoopback(IPAddress? address)
    {
        if (address is null)
        {
            return false;
        }

        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        return IPAddress.IsLoopback(address);
    }
}
