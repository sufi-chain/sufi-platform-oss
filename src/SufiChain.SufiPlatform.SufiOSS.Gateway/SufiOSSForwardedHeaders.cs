using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HttpOverrides;

namespace SufiChain.SufiPlatform.SufiOSS.Gateway;

public static class SufiOSSForwardedHeaders
{
    public static ForwardedHeadersOptions Create(IEnumerable<string>? trustedProxies)
    {
        var options = new ForwardedHeadersOptions
        {
            ForwardedHeaders = ForwardedHeaders.XForwardedFor
                | ForwardedHeaders.XForwardedProto
                | ForwardedHeaders.XForwardedHost
        };
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
        options.KnownProxies.Add(IPAddress.Loopback);
        options.KnownProxies.Add(IPAddress.IPv6Loopback);

        foreach (var proxy in trustedProxies ?? [])
        {
            if (IPAddress.TryParse(proxy?.Trim(), out var address)
                && !options.KnownProxies.Contains(address))
            {
                options.KnownProxies.Add(address);
            }
        }

        return options;
    }
}
