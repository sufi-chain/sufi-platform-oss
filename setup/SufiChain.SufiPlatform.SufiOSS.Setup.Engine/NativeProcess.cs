using System.Diagnostics;

namespace SufiChain.SufiPlatform.SufiOSS.Setup.Engine;

public static class NativeProcess
{
    public static string? Resolve(string configured, string ossRoot, string assemblyName)
    {
        if (!string.IsNullOrWhiteSpace(configured) && File.Exists(configured))
        {
            return Path.GetFullPath(configured);
        }

        var names = OperatingSystem.IsWindows()
            ? new[] { assemblyName + ".exe", assemblyName + ".dll" }
            : new[] { assemblyName, assemblyName + ".dll" };

        foreach (var folder in CandidateFolders(ossRoot))
        {
            foreach (var name in names)
            {
                var path = Path.Combine(folder, name);
                if (File.Exists(path))
                {
                    return path;
                }
            }
        }

        return null;
    }

    public static async Task<int> RunAsync(string executable, string workingDirectory, int port, CancellationToken cancellationToken)
    {
        using var process = Start(executable, workingDirectory, port);
        await process.WaitForExitAsync(cancellationToken);
        return process.ExitCode;
    }

    public static Process Start(string executable, string workingDirectory, int port)
    {
        var start = new ProcessStartInfo
        {
            WorkingDirectory = workingDirectory,
            UseShellExecute = false
        };
        if (executable.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
        {
            start.FileName = "dotnet";
            start.ArgumentList.Add(executable);
        }
        else
        {
            start.FileName = executable;
        }

        start.Environment["ASPNETCORE_URLS"] = $"http://127.0.0.1:{port}";
        start.Environment["ASPNETCORE_ENVIRONMENT"] = "Production";
        return Process.Start(start) ?? throw new InvalidOperationException("Could not start " + executable);
    }

    public static async Task<bool> WaitAsync(string url, CancellationToken cancellationToken)
    {
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        var deadline = DateTime.UtcNow.AddSeconds(120);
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

            await Task.Delay(2000, cancellationToken);
        }

        return false;
    }

    private static IEnumerable<string> CandidateFolders(string ossRoot)
    {
        yield return Path.Combine(ossRoot, "artifacts", "native-host");
        yield return Path.Combine(ossRoot, "artifacts", "native-migrator");
        yield return Path.Combine(AppContext.BaseDirectory, "host");
        yield return Path.Combine(AppContext.BaseDirectory, "migrator");
        yield return AppContext.BaseDirectory;
    }
}
