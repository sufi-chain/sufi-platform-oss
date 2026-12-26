using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using SufiChain.SufiPlatform.SufiOSS;
using SufiChain.SufiPlatform.SufiOSS.Setup;
using Volo.Abp;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Data;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiOSS.DbMigrator;

public class Program
{
    public static async Task<int> Main(string[] args)
    {
        Log.Logger = new LoggerConfiguration().WriteTo.Console().CreateLogger();
        try
        {
            if (!SufiOSSSetupStore.Exists())
            {
                Log.Fatal("SufiOSS setup file is missing. Run setup before the migrator.");
                return 2;
            }

            var setup = SufiOSSSetupStore.Load();
            var module = string.Equals(setup?.Persistence, SufiOSSPersistenceKinds.Mongo, StringComparison.OrdinalIgnoreCase)
                ? typeof(SufiOSSMongoHostModule)
                : typeof(SufiOSSEfHostModule);

            var builder = WebApplication.CreateBuilder(args);
            builder.Host.UseSerilog();
            builder.Host.UseAutofac();
            builder.Services.Configure<AbpBackgroundWorkerOptions>(options => options.IsEnabled = false);
            ApplySetup(builder.Configuration, setup);

            if (module == typeof(SufiOSSEfHostModule))
            {
                await SufiOSSEfSchemaMigrator.MigrateAsync(setup);
                Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            }

            await builder.AddApplicationAsync(module);
            var app = builder.Build();
            await app.InitializeApplicationAsync();
            var seeder = app.Services.GetRequiredService<IDataSeeder>();
            await seeder.SeedInSeparateUowAsync(
                tenantId: null,
                options: new AbpUnitOfWorkOptions { IsTransactional = false },
                requiresNew: true);
            await app.StopAsync();
            return 0;
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "OSS migrator failed.");
            return 1;
        }
        finally
        {
            await Log.CloseAndFlushAsync();
        }
    }

    private static void ApplySetup(IConfigurationManager configuration, SufiOSSSetupDocument? setup)
    {
        if (setup is null)
        {
            return;
        }

        SufiOSSPersonaSeedConfiguration.Apply(configuration, setup.PersonaSeed);

        if (!string.IsNullOrWhiteSpace(setup.ConnectionString))
        {
            var connectionString = WithSqliteBusyTimeout(setup.ConnectionString);
            configuration["ConnectionStrings:Default"] = connectionString;
            configuration["ConnectionStrings:SufiLocalization"] = connectionString;
            configuration["ConnectionStrings:SufiHelpDesk"] = connectionString;
            configuration["ConnectionStrings:SufiHelpDeskKnowledgeBase"] = connectionString;
            configuration["ConnectionStrings:SufiComChat"] = connectionString;
            configuration["ConnectionStrings:SufiHelpDeskTicketing"] = connectionString;
            configuration["ConnectionStrings:SufiHelpDeskLiveChat"] = connectionString;
        }

        if (!string.IsNullOrWhiteSpace(setup.AppUrl))
        {
            configuration["App:SelfUrl"] = setup.AppUrl;
            configuration["App:CorsOrigins"] = setup.AppUrl;
            configuration["App:RedirectAllowedUrls"] = setup.AppUrl;
        }

        var culture = SufiOSSCulture.Normalize(setup.Culture);
        configuration["Localization:DefaultCulture"] = culture;
        configuration["Settings:Abp.Localization.DefaultLanguage"] = culture;

        if (!string.IsNullOrWhiteSpace(setup.Redis))
        {
            configuration["Redis:IsEnabled"] = "true";
            configuration["Redis:Configuration"] = setup.Redis;
        }
        else
        {
            configuration["Redis:IsEnabled"] = "false";
        }

        if (!string.IsNullOrWhiteSpace(setup.Qdrant))
        {
            configuration["VectorStore:Qdrant:Url"] = setup.Qdrant;
        }
    }

    private static string WithSqliteBusyTimeout(string connectionString)
    {
        if (!connectionString.Contains("Data Source=", StringComparison.OrdinalIgnoreCase))
        {
            return connectionString;
        }

        var sqlite = connectionString.TrimEnd(';');
        if (!sqlite.Contains("Default Timeout=", StringComparison.OrdinalIgnoreCase))
        {
            sqlite += ";Default Timeout=30";
        }

        return sqlite;
    }
}
