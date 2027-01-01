using System.Net;
using Microsoft.AspNetCore.Http;

namespace SufiChain.SufiPlatform.SufiOSS.Gateway;

public static class DirectLoopback
{
    public const string ItemKey = "SufiOSS.DirectLoopback";

    public static void Mark(HttpContext context)
    {
        context.Items[ItemKey] = Evaluate(context);
    }

    public static bool IsDirect(HttpContext context)
    {
        if (context.Items.TryGetValue(ItemKey, out var marked) && marked is bool value)
        {
            return value;
        }

        return Evaluate(context);
    }

    public static bool Evaluate(HttpContext context)
    {
        if (!LoopbackGuard.IsLoopback(context.Connection.RemoteIpAddress))
        {
            return false;
        }

        if (HasForwardedHeaders(context.Request.Headers))
        {
            return false;
        }

        return IsLoopbackHost(context.Request.Host.Host);
    }

    public static bool HasForwardedHeaders(IHeaderDictionary headers)
    {
        if (headers.ContainsKey("Forwarded"))
        {
            return true;
        }

        foreach (var header in headers.Keys)
        {
            if (header.StartsWith("X-Forwarded-", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    public static bool IsLoopbackHost(string? host)
    {
        if (string.IsNullOrWhiteSpace(host))
        {
            return false;
        }

        var name = host.Trim().Trim('[', ']');
        if (name.Equals("localhost", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return IPAddress.TryParse(name, out var address) && LoopbackGuard.IsLoopback(address);
    }
}
