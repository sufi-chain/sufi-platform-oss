namespace SufiChain.SufiPlatform.SufiOSS.Edge;

public static class EdgeRequestFilter
{
    public static bool IsBlockedPath(PathString path) =>
        path.StartsWithSegments("/sufi-run-gateway") || path.StartsWithSegments("/swagger");

    public static void PrepareProxyHeaders(HttpRequest request)
    {
        var remove = request.Headers.Keys
            .Where(key =>
                key.StartsWith("X-SufiRun-", StringComparison.OrdinalIgnoreCase)
                || key.Equals("Forwarded", StringComparison.OrdinalIgnoreCase)
                || key.StartsWith("X-Forwarded-", StringComparison.OrdinalIgnoreCase))
            .ToArray();
        foreach (var key in remove)
        {
            request.Headers.Remove(key);
        }

        var remote = request.HttpContext.Connection.RemoteIpAddress?.ToString() ?? string.Empty;
        request.Headers["X-Forwarded-For"] = remote;
        request.Headers["X-Forwarded-Proto"] = request.HttpContext.Request.IsHttps ? "https" : "http";
        request.Headers["X-Forwarded-Host"] = request.Host.Value;
    }
}
