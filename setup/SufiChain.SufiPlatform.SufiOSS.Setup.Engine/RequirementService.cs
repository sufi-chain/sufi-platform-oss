namespace SufiChain.SufiPlatform.SufiOSS.Setup.Engine;

public sealed class RequirementService
{
    private string _installDetail = "";

    public async Task<RequirementStatus> CheckAsync(CancellationToken cancellationToken = default)
    {
        var docker = await ProcessRunner.CommandExistsAsync("docker", cancellationToken);
        if (!docker)
        {
            return new RequirementStatus { Detail = string.IsNullOrWhiteSpace(_installDetail) ? "docker" : _installDetail };
        }

        var version = await ProcessRunner.RunAsync("docker", ["version", "--format", "{{.Server.Version}}"], cancellationToken: cancellationToken);
        var compose = await ProcessRunner.RunAsync("docker", ["compose", "version"], cancellationToken: cancellationToken);
        var engine = version.Ok && !string.IsNullOrWhiteSpace(version.StdOut);
        return new RequirementStatus
        {
            DockerInstalled = true,
            ComposeInstalled = compose.Ok,
            EngineRunning = engine,
            Detail = engine && compose.Ok ? "ready" : (version.Combined + " " + compose.Combined).Trim()
        };
    }

    public async Task<RequirementStatus> EnsureAsync(bool skipInstall, Action<string>? progress, CancellationToken cancellationToken = default)
    {
        var status = await CheckAsync(cancellationToken);
        if (status.Ready || skipInstall)
        {
            return status;
        }

        progress?.Invoke("install");
        await InstallAsync(cancellationToken);
        status = await CheckAsync(cancellationToken);
        if (status.Ready)
        {
            return status;
        }

        if (!status.DockerInstalled && !File.Exists(DockerDesktopPath()))
        {
            return status;
        }

        for (var attempt = 0; attempt < 180; attempt++)
        {
            status = await CheckAsync(cancellationToken);
            if (status.Ready)
            {
                return status;
            }

            await TryStartEngineAsync(cancellationToken);
            await Task.Delay(5000, cancellationToken);
        }

        return status;
    }

    private async Task InstallAsync(CancellationToken cancellationToken)
    {
        if (OperatingSystem.IsWindows())
        {
            var featureDetail = await EnableWindowsContainerFeaturesAsync(cancellationToken);
            var installed = false;
            if (await ProcessRunner.CommandExistsAsync("winget", cancellationToken))
            {
                var winget = await ProcessRunner.RunAsync(
                    "winget",
                    ["install", "-e", "--id", "Docker.DockerDesktop", "--accept-package-agreements", "--accept-source-agreements", "--disable-interactivity"],
                    cancellationToken: cancellationToken,
                    inheritStdio: true);
                installed = winget.Ok || File.Exists(DockerDesktopPath());
                if (!installed)
                {
                    _installDetail = TrimDetail(winget.Combined);
                }
            }

            if (!installed && !File.Exists(DockerDesktopPath()))
            {
                await InstallDockerDesktopAsync(cancellationToken);
            }

            if (!File.Exists(DockerDesktopPath()) && string.IsNullOrWhiteSpace(_installDetail))
            {
                _installDetail = string.IsNullOrWhiteSpace(featureDetail)
                    ? "Docker Desktop is not installed."
                    : featureDetail;
            }
            else if (!File.Exists(DockerDesktopPath()) && !string.IsNullOrWhiteSpace(featureDetail))
            {
                _installDetail = $"{_installDetail} {featureDetail}".Trim();
            }

            await TryStartEngineAsync(cancellationToken);
            return;
        }

        if (await ProcessRunner.CommandExistsAsync("apt-get", cancellationToken))
        {
            await ProcessRunner.RunAsync("sudo", ["apt-get", "update"], cancellationToken: cancellationToken, inheritStdio: true);
            await ProcessRunner.RunAsync("sudo", ["apt-get", "install", "-y", "docker.io", "docker-compose-v2"], cancellationToken: cancellationToken, inheritStdio: true);
            await ProcessRunner.RunAsync("sudo", ["systemctl", "enable", "--now", "docker"], cancellationToken: cancellationToken, inheritStdio: true);
            return;
        }

        if (await ProcessRunner.CommandExistsAsync("dnf", cancellationToken))
        {
            await ProcessRunner.RunAsync("sudo", ["dnf", "install", "-y", "docker", "docker-compose"], cancellationToken: cancellationToken, inheritStdio: true);
            await ProcessRunner.RunAsync("sudo", ["systemctl", "enable", "--now", "docker"], cancellationToken: cancellationToken, inheritStdio: true);
            return;
        }

        var script = Path.Combine(Path.GetTempPath(), "get-docker.sh");
        await ProcessRunner.RunAsync("curl", ["-fsSL", "https://get.docker.com", "-o", script], cancellationToken: cancellationToken);
        await ProcessRunner.RunAsync("sudo", ["sh", script], cancellationToken: cancellationToken, inheritStdio: true);
        await ProcessRunner.RunAsync("sudo", ["systemctl", "enable", "--now", "docker"], cancellationToken: cancellationToken, inheritStdio: true);
    }

    private static async Task TryStartEngineAsync(CancellationToken cancellationToken)
    {
        if (OperatingSystem.IsWindows())
        {
            var desktop = DockerDesktopPath();
            if (File.Exists(desktop))
            {
                ProcessRunner.StartDetached(desktop);
            }

            return;
        }

        await ProcessRunner.RunAsync("sudo", ["systemctl", "start", "docker"], cancellationToken: cancellationToken);
    }

    private static async Task<string> EnableWindowsContainerFeaturesAsync(CancellationToken cancellationToken)
    {
        var failed = new List<string>();
        foreach (var feature in new[] { "VirtualMachinePlatform", "Microsoft-Windows-Subsystem-Linux", "HypervisorPlatform" })
        {
            var result = await ProcessRunner.RunAsync(
                "dism",
                ["/online", "/enable-feature", $"/featurename:{feature}", "/all", "/norestart"],
                cancellationToken: cancellationToken);
            if (!result.Ok)
            {
                failed.Add(feature);
            }
        }

        return failed.Count == 0
            ? ""
            : $"This Windows image cannot enable {string.Join(", ", failed)}.";
    }

    private async Task InstallDockerDesktopAsync(CancellationToken cancellationToken)
    {
        var installer = FindLocalDockerInstaller() ?? await DownloadDockerDesktopInstallerAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(installer) || !File.Exists(installer))
        {
            if (string.IsNullOrWhiteSpace(_installDetail))
            {
                _installDetail = "Docker Desktop installer was not found and could not be downloaded.";
            }

            return;
        }

        var install = await ProcessRunner.RunAsync(
            installer,
            ["install", "--quiet", "--accept-license"],
            cancellationToken: cancellationToken,
            inheritStdio: true);
        if (!install.Ok && !File.Exists(DockerDesktopPath()))
        {
            var logDetail = ReadDockerInstallFailure();
            _installDetail = !string.IsNullOrWhiteSpace(logDetail)
                ? logDetail
                : string.IsNullOrWhiteSpace(install.Combined)
                    ? $"Docker Desktop installer exited {install.ExitCode}."
                    : TrimDetail(install.Combined);
        }
    }

    private async Task<string?> DownloadDockerDesktopInstallerAsync(CancellationToken cancellationToken)
    {
        var installer = Path.Combine(Path.GetTempPath(), "DockerDesktopInstaller.exe");
        const string url = "https://desktop.docker.com/win/main/amd64/Docker%20Desktop%20Installer.exe";
        if (await ProcessRunner.CommandExistsAsync("curl", cancellationToken))
        {
            var curl = await ProcessRunner.RunAsync(
                "curl",
                ["-L", "--fail", "--retry", "2", "-o", installer, url],
                cancellationToken: cancellationToken);
            if (curl.Ok && File.Exists(installer) && new FileInfo(installer).Length > 1_000_000)
            {
                return installer;
            }

            _installDetail = TrimDetail(curl.Combined);
        }

        var download = await ProcessRunner.RunAsync(
            "powershell",
            [
                "-NoProfile",
                "-ExecutionPolicy", "Bypass",
                "-Command",
                $"Invoke-WebRequest -Uri '{url}' -OutFile '{installer}'"
            ],
            cancellationToken: cancellationToken);
        if (download.Ok && File.Exists(installer) && new FileInfo(installer).Length > 1_000_000)
        {
            return installer;
        }

        _installDetail = string.IsNullOrWhiteSpace(download.Combined)
            ? "Docker Desktop download failed."
            : TrimDetail(download.Combined);
        return null;
    }

    private static string? FindLocalDockerInstaller()
    {
        var configured = Environment.GetEnvironmentVariable("SUFIOSS_DOCKER_INSTALLER");
        var roots = new[]
        {
            configured,
            Path.Combine(SetupDefaults.FindOssRoot(), "Docker Desktop Installer.exe"),
            Path.Combine(SetupDefaults.FindOssRoot(), "installers", "Docker Desktop Installer.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads", "Docker Desktop Installer.exe"),
            Path.Combine(Path.GetTempPath(), "DockerDesktopInstaller.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Docker", "Docker", "Docker Desktop Installer.exe")
        };

        foreach (var candidate in roots)
        {
            if (!string.IsNullOrWhiteSpace(candidate) && File.Exists(candidate) && new FileInfo(candidate).Length > 1_000_000)
            {
                return candidate;
            }
        }

        return null;
    }

    private static string ReadDockerInstallFailure()
    {
        var log = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "DockerDesktop", "install-log-admin.txt");
        if (!File.Exists(log))
        {
            return "";
        }

        try
        {
            var lines = File.ReadAllLines(log);
            var error = lines.LastOrDefault(line => line.Contains("[E]", StringComparison.Ordinal));
            if (string.IsNullOrWhiteSpace(error))
            {
                return "";
            }

            if (error.Contains("EnableFeaturesAction", StringComparison.OrdinalIgnoreCase)
                || error.Contains("VirtualMachinePlatform", StringComparison.OrdinalIgnoreCase)
                || error.Contains("Subsystem-Linux", StringComparison.OrdinalIgnoreCase))
            {
                return "Docker Desktop needs Virtual Machine Platform and WSL, which this Windows image cannot enable.";
            }

            return TrimDetail(error);
        }
        catch
        {
            return "";
        }
    }

    private static string TrimDetail(string value)
    {
        var text = (value ?? "").Replace('\r', ' ').Replace('\n', ' ').Trim();
        return text.Length <= 320 ? text : text[..320];
    }

    private static string DockerDesktopPath()
        => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Docker", "Docker", "Docker Desktop.exe");
}
