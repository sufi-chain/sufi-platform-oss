using System.Diagnostics;
using SufiChain.SufiPlatform.SufiOSS.Setup;

namespace SufiChain.SufiPlatform.SufiOSS.Setup.Engine;

public sealed class SetupEngine
{
    private readonly RequirementService _requirements = new();
    private readonly ServiceStarter _services = new();
    private readonly DomainBinder _domain = new();

    public Task<RequirementStatus> CheckRequirementsAsync(CancellationToken cancellationToken = default)
        => CheckRequirementsAsync(useDocker: false, cancellationToken);

    public Task<RequirementStatus> CheckRequirementsAsync(bool useDocker, CancellationToken cancellationToken = default)
    {
        if (!useDocker)
        {
            return Task.FromResult(new RequirementStatus
            {
                Native = true,
                Detail = "native"
            });
        }

        return _requirements.CheckAsync(cancellationToken);
    }

    public async Task<SetupResult> RunAsync(SetupRequest request, Action<string>? progress = null, CancellationToken cancellationToken = default)
    {
        var texts = SetupTexts.For(request.Language);
        try
        {
            if (string.IsNullOrWhiteSpace(request.OssRoot))
            {
                request.OssRoot = SetupDefaults.FindOssRoot();
            }

            if (string.IsNullOrWhiteSpace(request.DataDirectory))
            {
                request.DataDirectory = Path.Combine(request.OssRoot, "data");
            }

            Directory.CreateDirectory(request.DataDirectory);
            if (!request.UseDocker)
            {
                return await RunNativeAsync(request, texts, progress, cancellationToken);
            }

            progress?.Invoke(texts.Checking);
            var requirements = await _requirements.EnsureAsync(request.SkipInstall, progress, cancellationToken);
            if (!requirements.Ready)
            {
                var detail = string.IsNullOrWhiteSpace(requirements.Detail) || requirements.Detail == "docker"
                    ? texts.DockerMissing
                    : $"{texts.DockerMissing} {requirements.Detail}";
                return SetupResult.Fail(2, detail);
            }

            progress?.Invoke(texts.Ready);
            var started = await _services.StartAsync(request, cancellationToken);
            var document = SetupDefaults.ToDocument(request, started.Redis, started.Qdrant);
            var setupPath = Path.Combine(request.DataDirectory, "oss-setup.json");
            var error = SufiOSSSetupCompletion.TrySave(document, setupPath);
            if (error is not null)
            {
                return SetupResult.Fail(3, error);
            }

            progress?.Invoke(texts.Migrating);
            try
            {
                await _services.RunMigratorAsync(request, started, cancellationToken);
            }
            catch (Exception ex)
            {
                return SetupResult.Fail(4, $"{texts.MigratorFailed} {ex.Message}".Trim());
            }

            progress?.Invoke(texts.StartingHost);
            await _services.StartWebAsync(request, started, cancellationToken);
            var loginUrl = $"http://127.0.0.1:{request.HostPort}/account/login";
            if (!await _services.WaitForHostAsync(loginUrl, request.ContainerName, cancellationToken))
            {
                return SetupResult.Fail(5, texts.Failed);
            }

            await _domain.BindAsync(request, cancellationToken);
            var openUrl = SetupDefaults.IsLocalUrl(request.AppUrl) ? request.AppUrl.TrimEnd('/') : request.AppUrl.TrimEnd('/');
            if (request.OpenBrowser && !request.Headless)
            {
                TryOpen(openUrl);
            }

            return SetupResult.Ok(texts.Done, setupPath, openUrl);
        }
        catch (Exception ex)
        {
            return SetupResult.Fail(1, ex.Message);
        }
    }

    private async Task<SetupResult> RunNativeAsync(SetupRequest request, SetupTexts texts, Action<string>? progress, CancellationToken cancellationToken)
    {
        progress?.Invoke(texts.Ready);
        var dataDir = Path.Combine(request.DataDirectory, "data");
        Directory.CreateDirectory(dataDir);
        if (SetupDefaults.NormalizeDatabase(request.Database) == SetupDatabases.Sqlite
            && (string.IsNullOrWhiteSpace(request.ConnectionString)
                || request.ConnectionString.Contains("/app/data/", StringComparison.OrdinalIgnoreCase)))
        {
            SufiChain.SufiPlatform.SufiOSS.Setup.SufiOSSSqliteDatabase.AdoptLegacyFile(dataDir);
            request.ConnectionString = "Data Source=" + Path.Combine(dataDir, SufiChain.SufiPlatform.SufiOSS.Setup.SufiOSSSqliteDatabase.FileName) + ";Default Timeout=30";
        }

        if (SetupDefaults.NormalizeDatabase(request.Database) != SetupDatabases.Sqlite
            && SetupDefaults.NormalizeDatabase(request.Database) != SetupDatabases.Mongo
            && string.IsNullOrWhiteSpace(request.ConnectionString))
        {
            return SetupResult.Fail(3, "Native setup needs a connection string for this database. Use --docker to start the database container.");
        }

        var document = SetupDefaults.ToDocument(request, "", "");
        var setupPath = Path.Combine(dataDir, "oss-setup.json");
        var error = SufiOSSSetupCompletion.TrySave(document, setupPath);
        if (error is not null)
        {
            return SetupResult.Fail(3, error);
        }

        var migrator = NativeProcess.Resolve(request.MigratorExecutable, request.OssRoot, "SufiChain.SufiPlatform.SufiOSS.DbMigrator");
        var host = NativeProcess.Resolve(request.HostExecutable, request.OssRoot, "SufiChain.SufiPlatform.SufiOSS.Blazor.WebApp");
        if (migrator is null || host is null)
        {
            return SetupResult.Fail(4, "Native setup could not find the published host and migrator. Pass --host and --migrator.");
        }

        progress?.Invoke(texts.Migrating);
        var migrated = await NativeProcess.RunAsync(migrator, request.DataDirectory, request.HostPort, cancellationToken);
        if (migrated != 0)
        {
            return SetupResult.Fail(4, texts.MigratorFailed);
        }

        progress?.Invoke(texts.StartingHost);
        NativeProcess.Start(host, request.DataDirectory, request.HostPort);
        var loginUrl = $"http://127.0.0.1:{request.HostPort}/account/login";
        if (!await NativeProcess.WaitAsync(loginUrl, cancellationToken))
        {
            return SetupResult.Fail(5, texts.Failed);
        }

        var openUrl = request.AppUrl.TrimEnd('/');
        if (request.OpenBrowser && !request.Headless)
        {
            TryOpen(openUrl);
        }

        return SetupResult.Ok(texts.Done, setupPath, openUrl);
    }

    private static void TryOpen(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true });
        }
        catch
        {
            // Opening a browser is optional.
        }
    }
}
