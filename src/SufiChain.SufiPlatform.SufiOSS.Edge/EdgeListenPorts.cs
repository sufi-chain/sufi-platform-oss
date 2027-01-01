using System.Net;
using System.Net.Sockets;

namespace SufiChain.SufiPlatform.SufiOSS.Edge;

public static class EdgeListenPorts
{
    public static (int Https, int Http) Choose()
    {
        var https = ReadPort("SUFI_OSS_EDGE_HTTPS_PORT") ?? FirstFree(443, 8443);
        var http = ReadPort("SUFI_OSS_EDGE_HTTP_PORT") ?? FirstFree(80, 8080);
        return (https, http);
    }

    public static string PublicHttpsUrl(string host, int httpsPort) =>
        httpsPort == 443 ? $"https://{host}" : $"https://{host}:{httpsPort}";

    private static int? ReadPort(string name) =>
        int.TryParse(Environment.GetEnvironmentVariable(name), out var port) && port is > 0 and < 65536
            ? port
            : null;

    private static int FirstFree(int preferred, int fallback) =>
        CanBind(preferred) ? preferred : fallback;

    private static bool CanBind(int port)
    {
        try
        {
            var listener = new TcpListener(IPAddress.Any, port);
            listener.Start();
            listener.Stop();
            return true;
        }
        catch (SocketException)
        {
            return false;
        }
    }
}
