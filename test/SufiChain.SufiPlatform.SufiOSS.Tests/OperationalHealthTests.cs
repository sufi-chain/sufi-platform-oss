using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using SufiChain.SufiPlatform.SufiOSS.Hosting;
using Xunit;

namespace SufiChain.SufiPlatform.SufiOSS.Tests;

public class OperationalHealthTests
{
    [Fact]
    public async Task Healthy_report_matches_the_webapp_status_payload()
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        var report = new HealthReport(
            new Dictionary<string, HealthReportEntry>
            {
                ["process"] = new(HealthStatus.Healthy, null, TimeSpan.Zero, null, null)
            },
            TimeSpan.Zero);

        await SufiOSSOperationalHealth.WriteAsync(context, report);

        context.Response.Body.Position = 0;
        using var document = await JsonDocument.ParseAsync(context.Response.Body);
        Assert.Equal("healthy", document.RootElement.GetProperty("status").GetString());
        Assert.False(document.RootElement.TryGetProperty("warnings", out _));
    }

    [Theory]
    [InlineData("mongodb://127.0.0.1:27017/SufiPlatform", true)]
    [InlineData("Data Source=sufiplatform.db", false)]
    public void Mongo_connection_strings_are_detected(string connectionString, bool mongo)
    {
        Assert.Equal(mongo, SufiOSSOperationalHealth.LooksLikeMongo(connectionString));
    }
}
