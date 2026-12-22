using System.Diagnostics;
using System.Text;

namespace SufiChain.SufiPlatform.SufiOSS.Setup.Engine;

public sealed class ProcessResult
{
    public int ExitCode { get; init; }

    public string StdOut { get; init; } = "";

    public string StdErr { get; init; } = "";

    public bool Ok => ExitCode == 0;

    public string Combined => string.IsNullOrWhiteSpace(StdErr) ? StdOut : $"{StdOut}\n{StdErr}".Trim();
}

public static class ProcessRunner
{
    public static async Task<ProcessResult> RunAsync(
        string fileName,
        IEnumerable<string> arguments,
        string? workingDirectory = null,
        IDictionary<string, string>? environment = null,
        CancellationToken cancellationToken = default,
        bool inheritStdio = false)
    {
        RefreshWindowsPath();
        var start = new ProcessStartInfo
        {
            FileName = ResolveExecutable(fileName),
            WorkingDirectory = workingDirectory ?? Environment.CurrentDirectory,
            RedirectStandardOutput = !inheritStdio,
            RedirectStandardError = !inheritStdio,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        if (environment is not null)
        {
            foreach (var pair in environment)
            {
                start.Environment[pair.Key] = pair.Value;
            }
        }

        using var process = new Process { StartInfo = start };
        var stdout = new StringBuilder();
        var stderr = new StringBuilder();
        if (!inheritStdio)
        {
            process.OutputDataReceived += (_, e) =>
            {
                if (e.Data is not null) stdout.AppendLine(e.Data);
            };
            process.ErrorDataReceived += (_, e) =>
            {
                if (e.Data is not null) stderr.AppendLine(e.Data);
            };
        }

        try
        {
            if (!process.Start())
            {
                return new ProcessResult { ExitCode = 1, StdErr = $"Could not start {fileName}." };
            }
        }
        catch (Exception ex)
        {
            return new ProcessResult { ExitCode = 1, StdErr = ex.Message };
        }

        if (!inheritStdio)
        {
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
        }

        await process.WaitForExitAsync(cancellationToken);
        return new ProcessResult
        {
            ExitCode = process.ExitCode,
            StdOut = stdout.ToString().Trim(),
            StdErr = stderr.ToString().Trim()
        };
    }

    public static async Task<bool> CommandExistsAsync(string command, CancellationToken cancellationToken = default)
    {
        RefreshWindowsPath();
        if (File.Exists(ResolveExecutable(command)))
        {
            return true;
        }

        var probe = OperatingSystem.IsWindows() ? "where" : "which";
        var result = await RunAsync(probe, [command], cancellationToken: cancellationToken);
        return result.Ok && !string.IsNullOrWhiteSpace(result.StdOut);
    }

    public static void StartDetached(string fileName)
    {
        RefreshWindowsPath();
        var start = new ProcessStartInfo
        {
            FileName = ResolveExecutable(fileName),
            UseShellExecute = true
        };
        Process.Start(start);
    }

    private static void RefreshWindowsPath()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var machine = Environment.GetEnvironmentVariable("Path", EnvironmentVariableTarget.Machine) ?? "";
        var user = Environment.GetEnvironmentVariable("Path", EnvironmentVariableTarget.User) ?? "";
        var dockerBin = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Docker", "Docker", "resources", "bin");
        Environment.SetEnvironmentVariable("Path", $"{dockerBin};{machine};{user}");
    }

    private static string ResolveExecutable(string fileName)
    {
        if (Path.IsPathRooted(fileName) && File.Exists(fileName))
        {
            return fileName;
        }

        if (!OperatingSystem.IsWindows())
        {
            return fileName;
        }

        var names = fileName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
            ? new[] { fileName }
            : new[] { fileName + ".exe", fileName };
        foreach (var folder in (Environment.GetEnvironmentVariable("Path") ?? "").Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            foreach (var name in names)
            {
                var candidate = Path.Combine(folder.Trim(), name);
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }
        }

        return fileName;
    }
}
