using System.Net;
using System.Net.Sockets;

namespace SufiChain.SufiPlatform.SufiOSS.Setup.Engine;

public sealed class DomainBinder
{
    public async Task BindAsync(SetupRequest request, CancellationToken cancellationToken = default)
    {
        if (SetupDefaults.IsLocalUrl(request.AppUrl))
        {
            return;
        }

        if (!Uri.TryCreate(request.AppUrl, UriKind.Absolute, out var uri))
        {
            throw new InvalidOperationException("Public URL is required.");
        }

        EnsurePortAvailable(80);
        EnsurePortAvailable(443);

        var proxyDir = Path.Combine(request.DataDirectory, "proxy");
        Directory.CreateDirectory(proxyDir);
        var caddyfile = Path.Combine(proxyDir, "Caddyfile");
        var host = uri.Host;
        await File.WriteAllTextAsync(
            caddyfile,
            $"{host} {{{Environment.NewLine}    reverse_proxy host.docker.internal:{request.HostPort}{Environment.NewLine}}}{Environment.NewLine}",
            cancellationToken);

        await EnsureCaddyImageAsync(cancellationToken);
        await ProcessRunner.RunAsync("docker", ["rm", "-f", "sufichain-oss-proxy"], cancellationToken: cancellationToken);
        var run = await ProcessRunner.RunAsync(
            "docker",
            [
                "run", "-d",
                "--name", "sufichain-oss-proxy",
                "--add-host", "host.docker.internal:host-gateway",
                "-p", "80:80",
                "-p", "443:443",
                "-v", $"{caddyfile}:/etc/caddy/Caddyfile",
                "-v", "sufichain-oss-caddy-data:/data",
                "-v", "sufichain-oss-caddy-config:/config",
                "caddy:2"
            ],
            cancellationToken: cancellationToken);
        if (!run.Ok)
        {
            throw new InvalidOperationException(run.Combined);
        }
    }

    private static async Task EnsureCaddyImageAsync(CancellationToken cancellationToken)
    {
        var inspect = await ProcessRunner.RunAsync("docker", ["image", "inspect", "caddy:2"], cancellationToken: cancellationToken);
        if (inspect.Ok)
        {
            return;
        }

        var pull = await ProcessRunner.RunAsync("docker", ["pull", "caddy:2"], cancellationToken: cancellationToken);
        if (pull.Ok)
        {
            return;
        }

        var fallback = await ProcessRunner.RunAsync("docker", ["pull", "public.ecr.aws/docker/library/caddy:2"], cancellationToken: cancellationToken);
        if (!fallback.Ok)
        {
            throw new InvalidOperationException(string.IsNullOrWhiteSpace(pull.Combined) ? fallback.Combined : pull.Combined);
        }

        var tag = await ProcessRunner.RunAsync("docker", ["tag", "public.ecr.aws/docker/library/caddy:2", "caddy:2"], cancellationToken: cancellationToken);
        if (!tag.Ok)
        {
            throw new InvalidOperationException(tag.Combined);
        }
    }

    private static void EnsurePortAvailable(int port)
    {
        try
        {
            var listener = new TcpListener(IPAddress.Any, port);
            listener.Start();
            listener.Stop();
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Port {port} is not available. {ex.Message}");
        }
    }
}
