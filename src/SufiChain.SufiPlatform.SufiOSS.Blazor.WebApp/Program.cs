using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Serilog;
using SufiChain.SufiPlatform.SufiOSS.Hosting;
using SufiChain.SufiPlatform.SufiOSS.Setup;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiOSS;

public class Program
{
    public static async Task<int> Main(string[] args)
    {
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteTo.Async(c => c.Console())
            .CreateLogger();

        try
        {
            if (!SufiOSSSetupStore.Exists() && !SufiOSSHeadlessSetup.TryWriteFromEnvironment())
            {
                Log.Fatal("SufiOSS setup is missing. Run SufiOSS.Setup, the Linux shell setup, or start this host from Sufi Run.");
                return 2;
            }

            var builder = WebApplication.CreateBuilder(args);
            builder.Host.UseSerilog();
            builder.Host.UseAutofac();
            var setup = SufiOSSSetupStore.Load();
            ApplySetup(builder.Configuration, setup);
            SufiOSSFileAccessSecret.Apply(builder.Configuration);
            var module = string.Equals(setup?.Persistence, SufiOSSPersistenceKinds.Mongo, StringComparison.OrdinalIgnoreCase)
                ? typeof(SufiOSSMongoHostModule)
                : typeof(SufiOSSEfHostModule);

            if (module == typeof(SufiOSSEfHostModule))
            {
                await SufiOSSEfSchemaMigrator.MigrateAsync(setup);
            }

            await builder.AddApplicationAsync(module);
            var app = builder.Build();
            await app.InitializeApplicationAsync();
            await app.RunAsync();
            return 0;
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "SufiOSS host terminated.");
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
            var connectionString = setup.ConnectionString;
            if (connectionString.Contains("Data Source=", StringComparison.OrdinalIgnoreCase))
            {
                connectionString = connectionString.TrimEnd(';');
                if (!connectionString.Contains("Default Timeout=", StringComparison.OrdinalIgnoreCase))
                {
                    connectionString += ";Default Timeout=30";
                }
            }

            configuration["ConnectionStrings:Default"] = connectionString;
            configuration["ConnectionStrings:SufiLocalization"] = connectionString;
            configuration["ConnectionStrings:SufiWorks"] = connectionString;
            configuration["ConnectionStrings:SufiWorksKnowledgeBase"] = connectionString;
            configuration["ConnectionStrings:SufiComChat"] = connectionString;
            configuration["ConnectionStrings:SufiWorksTicketing"] = connectionString;
            configuration["ConnectionStrings:SufiWorksLiveChat"] = connectionString;
        }

        if (!string.IsNullOrWhiteSpace(setup.AppUrl))
        {
            configuration["App:SelfUrl"] = setup.AppUrl;
            configuration["App:CorsOrigins"] = setup.AppUrl;
            configuration["App:RedirectAllowedUrls"] = setup.AppUrl;
        }

        if (setup.TrustedProxies.Count > 0)
        {
            configuration["SufiOSS:TrustedProxies"] = string.Join(",", setup.TrustedProxies);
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
}
