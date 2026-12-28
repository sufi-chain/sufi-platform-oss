using System.Data.Common;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using MongoDB.Bson;
using MongoDB.Driver;
using MySql.Data.MySqlClient;
using Npgsql;
using StackExchange.Redis;

namespace SufiChain.SufiPlatform.SufiOSS.Hosting;

public static class SufiOSSOperationalHealth
{
    public static IServiceCollection AddSufiOSSOperationalHealth(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHealthChecks()
            .AddCheck("process", () => HealthCheckResult.Healthy(), tags: ["live"])
            .AddAsyncCheck("database", cancellationToken => CheckDatabaseAsync(configuration, cancellationToken), tags: ["ready"])
            .AddAsyncCheck("redis", cancellationToken => CheckRedisAsync(configuration, cancellationToken), tags: ["ready"])
            .AddAsyncCheck("qdrant", cancellationToken => CheckQdrantAsync(configuration, cancellationToken), tags: ["ready"]);
        return services;
    }

    public static void MapSufiOSSOperationalHealth(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapHealthChecks("/health/live", new HealthCheckOptions
        {
            Predicate = registration => registration.Tags.Contains("live"),
            ResponseWriter = WriteAsync
        }).AllowAnonymous();
        endpoints.MapHealthChecks("/health/ready", new HealthCheckOptions
        {
            Predicate = registration => registration.Tags.Contains("ready"),
            ResponseWriter = WriteAsync
        }).AllowAnonymous();
    }

    public static Task WriteAsync(HttpContext context, HealthReport report)
    {
        context.Response.ContentType = "application/json";
        var status = report.Status == HealthStatus.Unhealthy ? "unhealthy" : "healthy";
        return context.Response.WriteAsync(JsonSerializer.Serialize(new { status }));
    }

    private static async Task<HealthCheckResult> CheckDatabaseAsync(IConfiguration configuration, CancellationToken cancellationToken)
    {
        var connectionString = configuration.GetConnectionString("Default");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return HealthCheckResult.Unhealthy("The default connection string is missing.");
        }

        try
        {
            if (LooksLikeMongo(connectionString))
            {
                var client = new MongoClient(connectionString);
                await client.GetDatabase("admin").RunCommandAsync<BsonDocument>(
                    new BsonDocument("ping", 1),
                    cancellationToken: cancellationToken);
                return HealthCheckResult.Healthy();
            }

            await using var connection = CreateConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT 1";
            await command.ExecuteScalarAsync(cancellationToken);
            return HealthCheckResult.Healthy();
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("The SufiOSS database did not answer.", ex);
        }
    }

    private static async Task<HealthCheckResult> CheckRedisAsync(IConfiguration configuration, CancellationToken cancellationToken)
    {
        if (!string.Equals(configuration["Redis:IsEnabled"], "true", StringComparison.OrdinalIgnoreCase))
        {
            return HealthCheckResult.Healthy();
        }

        var redis = configuration["Redis:Configuration"];
        if (string.IsNullOrWhiteSpace(redis))
        {
            return HealthCheckResult.Unhealthy("Redis is enabled without a configuration.");
        }

        try
        {
            using var connection = await ConnectionMultiplexer.ConnectAsync(redis);
            await connection.GetDatabase().PingAsync();
            cancellationToken.ThrowIfCancellationRequested();
            return HealthCheckResult.Healthy();
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Redis did not answer.", ex);
        }
    }

    private static async Task<HealthCheckResult> CheckQdrantAsync(IConfiguration configuration, CancellationToken cancellationToken)
    {
        var configuredUrl = configuration["VectorStore:Qdrant:Url"];
        if (string.IsNullOrWhiteSpace(configuredUrl))
        {
            return HealthCheckResult.Healthy();
        }

        if (!Uri.TryCreate(configuredUrl, UriKind.Absolute, out var qdrantUri))
        {
            return HealthCheckResult.Unhealthy("The Qdrant URL is not valid.");
        }

        try
        {
            var readinessUri = new UriBuilder(qdrantUri)
            {
                Scheme = qdrantUri.Scheme == Uri.UriSchemeHttps ? Uri.UriSchemeHttps : Uri.UriSchemeHttp,
                Port = qdrantUri.IsDefaultPort || qdrantUri.Port == 6334 ? 6333 : qdrantUri.Port,
                Path = "/readyz",
                Query = string.Empty
            }.Uri;
            using var httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(4) };
            using var response = await httpClient.GetAsync(readinessUri, cancellationToken);
            return response.IsSuccessStatusCode
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Unhealthy();
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Qdrant did not answer.", ex);
        }
    }

    public static bool LooksLikeMongo(string connectionString)
    {
        return connectionString.StartsWith("mongodb://", StringComparison.OrdinalIgnoreCase)
            || connectionString.StartsWith("mongodb+srv://", StringComparison.OrdinalIgnoreCase);
    }

    private static DbConnection CreateConnection(string connectionString)
    {
        if (connectionString.Contains("Data Source=", StringComparison.OrdinalIgnoreCase)
            && !connectionString.Contains("Server=", StringComparison.OrdinalIgnoreCase)
            && !connectionString.Contains("Host=", StringComparison.OrdinalIgnoreCase))
        {
            return new SqliteConnection(connectionString);
        }

        if (connectionString.Contains("Host=", StringComparison.OrdinalIgnoreCase)
            || connectionString.Contains("Username=", StringComparison.OrdinalIgnoreCase))
        {
            return new NpgsqlConnection(connectionString);
        }

        if (connectionString.Contains("Uid=", StringComparison.OrdinalIgnoreCase)
            || (connectionString.Contains("User=", StringComparison.OrdinalIgnoreCase)
                && !connectionString.Contains("User Id=", StringComparison.OrdinalIgnoreCase))
            || connectionString.Contains("Allow User Variables=", StringComparison.OrdinalIgnoreCase)
            || connectionString.Contains("SslMode=", StringComparison.OrdinalIgnoreCase)
            || connectionString.Contains("CharSet=", StringComparison.OrdinalIgnoreCase))
        {
            return new MySqlConnection(connectionString);
        }

        return new SqlConnection(connectionString);
    }
}
