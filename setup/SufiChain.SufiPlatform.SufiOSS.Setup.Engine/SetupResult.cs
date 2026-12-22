namespace SufiChain.SufiPlatform.SufiOSS.Setup.Engine;

public sealed class SetupResult
{
    public bool Succeeded { get; init; }

    public int ExitCode { get; init; }

    public string Message { get; init; } = "";

    public string? SetupPath { get; init; }

    public string? HostUrl { get; init; }

    public static SetupResult Ok(string message, string setupPath, string hostUrl) => new()
    {
        Succeeded = true,
        ExitCode = 0,
        Message = message,
        SetupPath = setupPath,
        HostUrl = hostUrl
    };

    public static SetupResult Fail(int exitCode, string message) => new()
    {
        Succeeded = false,
        ExitCode = exitCode,
        Message = message
    };
}

public sealed class RequirementStatus
{
    public bool DockerInstalled { get; init; }

    public bool ComposeInstalled { get; init; }

    public bool EngineRunning { get; init; }

    public bool Native { get; init; }

    public bool Ready => Native || (DockerInstalled && ComposeInstalled && EngineRunning);

    public string Detail { get; init; } = "";
}
