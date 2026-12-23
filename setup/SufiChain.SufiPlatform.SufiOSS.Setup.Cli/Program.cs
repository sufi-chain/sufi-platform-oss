using SufiChain.SufiPlatform.SufiOSS.Setup;
using SufiChain.SufiPlatform.SufiOSS.Setup.Engine;

var engine = new SetupEngine();
if (SetupArguments.HasFlag(args, "--check"))
{
    var status = await engine.CheckRequirementsAsync(SetupArguments.HasFlag(args, "--docker"));
    Console.WriteLine(status.Ready ? "ready" : status.Detail);
    return status.Ready ? 0 : 2;
}

var shell = SetupArguments.HasFlag(args, "--shell")
    || (!SetupArguments.HasFlag(args, "--headless")
        && Environment.GetEnvironmentVariable("SUFIOSS_HEADLESS") != "1"
        && !Console.IsInputRedirected
        && args.Length == 0
        && !OperatingSystem.IsWindows());

var request = SetupArguments.Parse(args, headlessDefault: !shell);
if (shell)
{
    request.Headless = false;
    request.OpenBrowser = false;
    Prompt(request);
}

var result = await engine.RunAsync(request, message => Console.WriteLine(message));
Console.WriteLine(result.Message);
if (result.Succeeded && !string.IsNullOrWhiteSpace(result.HostUrl))
{
    Console.WriteLine(result.HostUrl);
}

return result.ExitCode;

static void Prompt(SetupRequest request)
{
    var language = Ask("Language [en/fa/ar/es]", request.Language);
    request.Language = SetupTexts.Normalize(language);
    var texts = SetupTexts.For(request.Language);
    Console.WriteLine(texts.Title);
    request.DisplayName = Ask(texts.DisplayName, request.DisplayName);
    request.AppUrl = Ask(texts.PublicUrl, string.IsNullOrWhiteSpace(request.AppUrl) ? "http://localhost:8080" : request.AppUrl);
    var docker = Ask("Docker [y/N]", request.UseDocker ? "y" : "n");
    request.UseDocker = docker.StartsWith("y", StringComparison.OrdinalIgnoreCase);
    request.Database = SetupDefaults.NormalizeDatabase(Ask($"{texts.Database} [sqlite/sqlserver/postgres/mysql/mariadb/mongo]", request.Database));
    if (request.Database != SetupDatabases.Sqlite)
    {
        request.ConnectionString = Ask(texts.Connection, request.ConnectionString ?? SetupDefaults.SuggestedConnection(request.Database));
    }

    var pack = SufiOSSPersonaSeedSettings.NormalizePackKey(Ask(
        $"{texts.BusinessPack} [none/{string.Join('/', SetupDefaults.BusinessPacks)}]",
        string.IsNullOrEmpty(request.BusinessPack) ? "none" : request.BusinessPack));
    request.BusinessPack = pack == "none" ? "" : pack;
    request.AdditionalPacks = SufiOSSPersonaSeedSettings.ParsePackList(
        Ask(texts.AdditionalPacks, string.Join(",", request.AdditionalPacks)));
    var coreStaff = Ask($"{texts.CoreStaffRoles} [Y/n]", request.SeedCoreStaffRoles ? "y" : "n");
    request.SeedCoreStaffRoles = !coreStaff.StartsWith("n", StringComparison.OrdinalIgnoreCase);
}

static string Ask(string label, string? current)
{
    Console.Write($"{label}: ");
    var value = Console.ReadLine();
    return string.IsNullOrWhiteSpace(value) ? current ?? "" : value.Trim();
}
