using System.Net.Sockets;

namespace SufiChain.SufiPlatform.SufiOSS.Setup.Engine;

public sealed class StartedServices
{
    public required string Redis { get; init; }

    public required string Qdrant { get; init; }

    public required bool UseComposeNetwork { get; init; }
}

public sealed class ServiceStarter
{
    public async Task<StartedServices> StartAsync(SetupRequest request, CancellationToken cancellationToken = default)
    {
        var composeFile = Path.Combine(request.OssRoot, "etc", "docker", "docker-compose.yml");
        var redisRunning = await ContainerRunningAsync("sufichain-oss-redis", cancellationToken);
        var qdrantRunning = await ContainerRunningAsync("sufichain-oss-qdrant", cancellationToken);
        var reuseRedis = !string.IsNullOrWhiteSpace(request.Redis) || (!redisRunning && await PortOpenAsync("127.0.0.1", 6379, cancellationToken));
        var reuseQdrant = !string.IsNullOrWhiteSpace(request.Qdrant) || (!qdrantRunning && (await PortOpenAsync("127.0.0.1", 6334, cancellationToken) || await PortOpenAsync("127.0.0.1", 6333, cancellationToken)));

        var startComposeRedis = !reuseRedis;
        var startComposeQdrant = !reuseQdrant;
        if (startComposeRedis || startComposeQdrant)
        {
            var services = new List<string>();
            if (startComposeRedis)
            {
                await EnsureImageAsync("redis:7-alpine", cancellationToken);
                services.Add("redis");
            }
            if (startComposeQdrant)
            {
                await EnsureImageAsync("qdrant/qdrant:v1.13.4", cancellationToken);
                services.Add("qdrant");
            }
            var up = await ProcessRunner.RunAsync("docker", ["compose", "-f", composeFile, "up", "-d", .. services], request.OssRoot, cancellationToken: cancellationToken);
            if (!up.Ok)
            {
                throw new InvalidOperationException(up.Combined);
            }
        }

        var profile = SetupDefaults.ComposeProfile(request.Database);
        if (profile is not null)
        {
            var db = await ProcessRunner.RunAsync(
                "docker",
                ["compose", "-f", composeFile, "--profile", profile, "up", "-d", profile],
                request.OssRoot,
                cancellationToken: cancellationToken);
            if (!db.Ok)
            {
                throw new InvalidOperationException(db.Combined);
            }

            await WaitHealthyAsync($"sufichain-oss-{profile}", cancellationToken);
        }

        if (startComposeRedis)
        {
            await WaitHealthyAsync("sufichain-oss-redis", cancellationToken);
        }

        if (startComposeQdrant)
        {
            await WaitHealthyAsync("sufichain-oss-qdrant", cancellationToken);
        }

        var useComposeNetwork = startComposeRedis || startComposeQdrant || redisRunning || qdrantRunning || profile is not null;
        var redis = !string.IsNullOrWhiteSpace(request.Redis)
            ? request.Redis!
            : useComposeNetwork && !reuseRedis ? SetupDefaults.RedisCompose : SetupDefaults.RedisHost;
        var qdrant = !string.IsNullOrWhiteSpace(request.Qdrant)
            ? request.Qdrant!
            : useComposeNetwork && !reuseQdrant ? SetupDefaults.QdrantCompose : SetupDefaults.QdrantHost;

        if (reuseRedis && string.IsNullOrWhiteSpace(request.Redis))
        {
            redis = SetupDefaults.RedisHost;
        }

        if (reuseQdrant && string.IsNullOrWhiteSpace(request.Qdrant))
        {
            qdrant = SetupDefaults.QdrantHost;
        }

        return new StartedServices
        {
            Redis = redis,
            Qdrant = qdrant,
            UseComposeNetwork = useComposeNetwork && !reuseRedis && !reuseQdrant
        };
    }

    public async Task RunMigratorAsync(SetupRequest request, StartedServices services, CancellationToken cancellationToken = default)
    {
        await EnsureImageAsync(request.MigratorImage, cancellationToken);
        await RemoveContainerAsync(request.MigratorContainerName, cancellationToken);
        var args = BaseRunArgs(request, services, request.MigratorContainerName, request.MigratorImage, publishPort: false);
        var run = await ProcessRunner.RunAsync("docker", args, cancellationToken: cancellationToken);
        var logs = await ProcessRunner.RunAsync("docker", ["logs", request.MigratorContainerName], cancellationToken: cancellationToken);
        if (!run.Ok)
        {
            throw new InvalidOperationException(string.IsNullOrWhiteSpace(logs.Combined) ? run.Combined : logs.Combined);
        }
    }

    public async Task StartWebAsync(SetupRequest request, StartedServices services, CancellationToken cancellationToken = default)
    {
        await EnsureImageAsync(request.WebImage, cancellationToken);
        await RemoveContainerAsync(request.ContainerName, cancellationToken);
        var args = BaseRunArgs(request, services, request.ContainerName, request.WebImage, publishPort: true);
        args.Insert(1, "-d");
        var run = await ProcessRunner.RunAsync("docker", args, cancellationToken: cancellationToken);
        if (!run.Ok)
        {
            throw new InvalidOperationException(run.Combined);
        }
    }

    public async Task<bool> WaitForHostAsync(string url, string containerName, CancellationToken cancellationToken = default)
    {
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        var deadline = DateTime.UtcNow.AddSeconds(90);
        while (DateTime.UtcNow < deadline)
        {
            try
            {
                var response = await client.GetAsync(url, cancellationToken);
                if (response.IsSuccessStatusCode)
                {
                    return true;
                }
            }
            catch
            {
                // Host is still starting.
            }

            var running = await ProcessRunner.RunAsync("docker", ["inspect", "-f", "{{.State.Running}}", containerName], cancellationToken: cancellationToken);
            if (running.StdOut.Trim() != "true")
            {
                var logs = await ProcessRunner.RunAsync("docker", ["logs", "--tail", "80", containerName], cancellationToken: cancellationToken);
                throw new InvalidOperationException(logs.Combined);
            }

            await Task.Delay(3000, cancellationToken);
        }

        return false;
    }

    private static List<string> BaseRunArgs(SetupRequest request, StartedServices services, string containerName, string image, bool publishPort)
    {
        var dataDir = Path.GetFullPath(request.DataDirectory);
        var args = new List<string>
        {
            "run",
            "--name", containerName,
            "--add-host", "host.docker.internal:host-gateway",
            "-v", $"{dataDir}:/app/data",
            "-e", "ASPNETCORE_ENVIRONMENT=Development",
            "-e", "DOTNET_ENVIRONMENT=Development",
            "-e", "ASPNETCORE_URLS=http://+:8080",
            "-e", $"App__SelfUrl={request.AppUrl}",
            "-e", $"App__CorsOrigins={request.AppUrl}",
            "-e", $"App__RedirectAllowedUrls={request.AppUrl}"
        };

        if (publishPort)
        {
            args.Add("-p");
            args.Add($"{request.HostPort}:8080");
        }

        if (services.UseComposeNetwork)
        {
            args.Add("--network");
            args.Add(SetupDefaults.ComposeNetwork);
        }

        args.Add(image);
        return args;
    }

    private static async Task EnsureImageAsync(string image, CancellationToken cancellationToken)
    {
        if (await ImageExistsAsync(image, cancellationToken))
        {
            return;
        }

        var pull = await ProcessRunner.RunAsync("docker", ["pull", image], cancellationToken: cancellationToken);
        if (pull.Ok || await ImageExistsAsync(image, cancellationToken))
        {
            return;
        }

        foreach (var fallback in ImageFallbacks(image))
        {
            if (string.Equals(fallback, image, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!await ImageExistsAsync(fallback, cancellationToken))
            {
                var fallbackPull = await ProcessRunner.RunAsync("docker", ["pull", fallback], cancellationToken: cancellationToken);
                if (!fallbackPull.Ok && !await ImageExistsAsync(fallback, cancellationToken))
                {
                    continue;
                }
            }

            var tag = await ProcessRunner.RunAsync("docker", ["tag", fallback, image], cancellationToken: cancellationToken);
            if (tag.Ok)
            {
                return;
            }
        }

        throw new InvalidOperationException(string.IsNullOrWhiteSpace(pull.Combined) ? $"Image is missing: {image}" : pull.Combined);
    }

    private static IEnumerable<string> ImageFallbacks(string image)
    {
        if (IsDefaultMigratorImage(image))
        {
            yield return SetupImages.LocalMigrator;
            yield return "sufi-chain/sufi-platform-oss-migrator:local";
            yield return "sufichain/sufi-platform-oss-migrator:latest";
            yield break;
        }

        if (IsDefaultWebImage(image))
        {
            yield return SetupImages.LocalWeb;
            yield return "sufi-chain/sufi-platform-oss:local";
            yield return "sufichain/sufi-platform-oss:latest";
            yield break;
        }

        if (string.Equals(image, "redis:7-alpine", StringComparison.OrdinalIgnoreCase))
        {
            yield return "public.ecr.aws/docker/library/redis:7-alpine";
            yield break;
        }

        if (string.Equals(image, "caddy:2", StringComparison.OrdinalIgnoreCase))
        {
            yield return "public.ecr.aws/docker/library/caddy:2";
        }
    }

    private static bool IsDefaultWebImage(string image)
        => image.StartsWith("ghcr.io/sufi-chain/sufi-platform-oss:", StringComparison.OrdinalIgnoreCase)
           || image.StartsWith("sufichain/sufi-platform-oss:", StringComparison.OrdinalIgnoreCase);

    private static bool IsDefaultMigratorImage(string image)
        => image.StartsWith("ghcr.io/sufi-chain/sufi-platform-oss-migrator:", StringComparison.OrdinalIgnoreCase)
           || image.StartsWith("sufichain/sufi-platform-oss-migrator:", StringComparison.OrdinalIgnoreCase);

    private static async Task<bool> ImageExistsAsync(string image, CancellationToken cancellationToken)
    {
        var result = await ProcessRunner.RunAsync("docker", ["image", "inspect", image], cancellationToken: cancellationToken);
        return result.Ok;
    }

    private static async Task RemoveContainerAsync(string name, CancellationToken cancellationToken)
    {
        var existing = await ProcessRunner.RunAsync("docker", ["ps", "-a", "--filter", $"name=^/{name}$", "--format", "{{.Names}}"], cancellationToken: cancellationToken);
        if (existing.StdOut.Trim() == name)
        {
            await ProcessRunner.RunAsync("docker", ["rm", "-f", name], cancellationToken: cancellationToken);
        }
    }

    private static async Task<bool> ContainerRunningAsync(string name, CancellationToken cancellationToken)
    {
        var result = await ProcessRunner.RunAsync("docker", ["inspect", "-f", "{{.State.Running}}", name], cancellationToken: cancellationToken);
        return result.Ok && result.StdOut.Trim() == "true";
    }

    private static async Task WaitHealthyAsync(string name, CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < 60; attempt++)
        {
            var health = await ProcessRunner.RunAsync("docker", ["inspect", "-f", "{{if .State.Health}}{{.State.Health.Status}}{{else}}{{.State.Status}}{{end}}", name], cancellationToken: cancellationToken);
            var status = health.StdOut.Trim();
            if (status is "healthy" or "running")
            {
                return;
            }

            await Task.Delay(2000, cancellationToken);
        }

        throw new InvalidOperationException($"{name} did not become healthy.");
    }

    private static async Task<bool> PortOpenAsync(string host, int port, CancellationToken cancellationToken)
    {
        try
        {
            using var client = new TcpClient();
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(400);
            await client.ConnectAsync(host, port, timeout.Token);
            return true;
        }
        catch
        {
            return false;
        }
    }
}
