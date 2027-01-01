using System.Net;
using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.Server.Kestrel.Https;
using SufiChain.SufiPlatform.SufiOSS.Edge;
using Yarp.ReverseProxy.Configuration;

var home = EdgePaths.Home();
Directory.CreateDirectory(home);
var routesPath = EdgePaths.RoutesFile(home);
var table = new EdgeRouteTable();
table.Replace(EdgeRouteTable.Load(routesPath).Routes);
var authority = new LocalCertificateAuthority(home);
authority.EnsureRoot();
foreach (var hostName in table.Snapshot.Keys)
{
    authority.GetServerCertificate(hostName);
}

var ports = EdgeListenPorts.Choose();
File.WriteAllText(
    Path.Combine(home, "edge-status.json"),
    $$"""
    {
      "httpsPort": {{ports.Https}},
      "httpPort": {{ports.Http}},
      "sha256": "{{authority.Sha256Fingerprint}}",
      "sha1": "{{authority.Sha1Thumbprint}}"
    }
    """);

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(options =>
{
    options.Listen(IPAddress.Any, ports.Http);
    options.Listen(IPAddress.Any, ports.Https, listen =>
    {
        listen.UseHttps(https =>
        {
            https.ServerCertificateSelector = (_, name) =>
            {
                var host = EdgeRouteTable.NormalizeHost(name);
                if (host is null || !table.TryGetDestination(host, out var _))
                {
                    return authority.GetServerCertificate(table.Snapshot.Keys.FirstOrDefault() ?? "sufi.local");
                }

                return authority.GetServerCertificate(host);
            };
        });
    });
});

builder.Services.AddSingleton(table);
builder.Services.AddSingleton(authority);
builder.Services.AddSingleton<EdgeProxyConfigProvider>();
builder.Services.AddSingleton<IProxyConfigProvider>(sp => sp.GetRequiredService<EdgeProxyConfigProvider>());
builder.Services.AddReverseProxy();
builder.Services.AddHostedService<EdgeRuntimeService>();

var app = builder.Build();
app.UseWebSockets();
app.Use(async (context, next) =>
{
    if (!LanAddress.IsPrivateClient(context.Connection.RemoteIpAddress))
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return;
    }

    if (EdgeRequestFilter.IsBlockedPath(context.Request.Path))
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return;
    }

    if (context.Request.Path.Equals("/edge-health", StringComparison.OrdinalIgnoreCase))
    {
        await context.Response.WriteAsJsonAsync(new { status = "ok", httpsPort = ports.Https, httpPort = ports.Http });
        return;
    }

    if (!context.Request.IsHttps && context.Request.Path.Equals("/sufi-run-ca.cer", StringComparison.OrdinalIgnoreCase))
    {
        context.Response.ContentType = "application/pkix-cert";
        await context.Response.Body.WriteAsync(authority.ExportPublicRoot());
        return;
    }

    if (EdgeSetup.IsSetupPath(context.Request.Path))
    {
        await EdgeSetup.WriteAsync(context, authority, table, ports.Https, ports.Http);
        return;
    }

    var host = EdgeRouteTable.NormalizeHost(context.Request.Host.Host);
    if (host is null || !table.TryGetDestination(host, out _))
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return;
    }

    if (!context.Request.IsHttps)
    {
        var target = EdgeListenPorts.PublicHttpsUrl(host, ports.Https) + context.Request.Path + context.Request.QueryString;
        context.Response.Redirect(target);
        return;
    }

    EdgeRequestFilter.PrepareProxyHeaders(context.Request);
    await next();
});
app.MapReverseProxy();
await app.RunAsync();

internal sealed class EdgeRuntimeService : BackgroundService
{
    private readonly EdgeRouteTable _table;
    private readonly EdgeProxyConfigProvider _proxy;
    private readonly MdnsResponder _mdns;
    private readonly ILogger<EdgeRuntimeService> _logger;
    private readonly string _routesPath;

    public EdgeRuntimeService(
        EdgeRouteTable table,
        EdgeProxyConfigProvider proxy,
        ILogger<MdnsResponder> mdnsLogger,
        ILogger<EdgeRuntimeService> logger)
    {
        _table = table;
        _proxy = proxy;
        _mdns = new MdnsResponder(table, mdnsLogger);
        _logger = logger;
        _routesPath = EdgePaths.RoutesFile(EdgePaths.Home());
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _mdns.Start();
        using var watcher = WatchRoutes();
        while (!stoppingToken.IsCancellationRequested)
        {
            _mdns.RefreshAddress();
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(15), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await _mdns.DisposeAsync();
        await base.StopAsync(cancellationToken);
    }

    private FileSystemWatcher? WatchRoutes()
    {
        var directory = Path.GetDirectoryName(_routesPath);
        var file = Path.GetFileName(_routesPath);
        if (string.IsNullOrWhiteSpace(directory) || string.IsNullOrWhiteSpace(file))
        {
            return null;
        }

        Directory.CreateDirectory(directory);
        var watcher = new FileSystemWatcher(directory, file)
        {
            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName
        };
        watcher.Changed += (_, _) => Reload();
        watcher.Created += (_, _) => Reload();
        watcher.Renamed += (_, _) => Reload();
        watcher.EnableRaisingEvents = true;
        return watcher;
    }

    private void Reload()
    {
        try
        {
            _table.Replace(EdgeRouteTable.Load(_routesPath).Routes);
            _proxy.Reload();
            _ = _mdns.ProbeConflictsAsync(CancellationToken.None);
            _logger.LogInformation("Reloaded SufiOSS edge routes.");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not reload edge routes.");
        }
    }
}
