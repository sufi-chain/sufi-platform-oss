using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SufiChain.SufiPlatform.SufiOSS.Gateway;
using Xunit;

namespace SufiChain.SufiPlatform.SufiOSS.Tests;

public class DirectLoopbackTests
{
    [Fact]
    public void Direct_loopback_requires_loopback_ip_host_and_no_forwarded_headers()
    {
        Assert.True(DirectLoopback.Evaluate(Context(IPAddress.Loopback, "127.0.0.1")));
        Assert.True(DirectLoopback.Evaluate(Context(IPAddress.IPv6Loopback, "localhost")));
        Assert.False(DirectLoopback.Evaluate(Context(IPAddress.Parse("192.168.0.20"), "127.0.0.1")));
        Assert.False(DirectLoopback.Evaluate(Context(IPAddress.Loopback, "clinic.local")));

        var proxied = Context(IPAddress.Loopback, "127.0.0.1");
        proxied.Request.Headers["X-Forwarded-For"] = "192.168.0.20";
        Assert.False(DirectLoopback.Evaluate(proxied));

        var forwarded = Context(IPAddress.Loopback, "localhost");
        forwarded.Request.Headers["Forwarded"] = "for=192.168.0.20";
        Assert.False(DirectLoopback.Evaluate(forwarded));
    }

    [Fact]
    public async Task Proxied_loopback_request_is_not_direct_and_trusted_proxy_can_set_scheme()
    {
        using var host = await StartAsync();
        var client = host.GetTestClient();

        var direct = await client.GetAsync("http://127.0.0.1/probe");
        Assert.Equal("direct=True;scheme=http;ip=127.0.0.1", await direct.Content.ReadAsStringAsync());

        var proxied = new HttpRequestMessage(HttpMethod.Get, "http://clinic.local/probe");
        proxied.Headers.TryAddWithoutValidation("X-Forwarded-For", "192.168.0.20");
        proxied.Headers.TryAddWithoutValidation("X-Forwarded-Proto", "https");
        proxied.Headers.TryAddWithoutValidation("X-Forwarded-Host", "clinic.local");
        var proxiedResponse = await client.SendAsync(proxied);
        Assert.Equal("direct=False;scheme=https;ip=192.168.0.20", await proxiedResponse.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Untrusted_proxy_cannot_set_scheme_or_client_ip()
    {
        using var host = await StartAsync(remoteIp: IPAddress.Parse("8.8.8.8"));
        var client = host.GetTestClient();
        var request = new HttpRequestMessage(HttpMethod.Get, "http://clinic.local/probe");
        request.Headers.TryAddWithoutValidation("X-Forwarded-For", "192.168.0.20");
        request.Headers.TryAddWithoutValidation("X-Forwarded-Proto", "https");
        var response = await client.SendAsync(request);
        Assert.Equal("direct=False;scheme=http;ip=8.8.8.8", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public void Trusted_proxies_include_loopback_and_configured_addresses()
    {
        var options = SufiOSSForwardedHeaders.Create(["10.0.0.8", "not-an-ip"]);
        Assert.Contains(IPAddress.Loopback, options.KnownProxies);
        Assert.Contains(IPAddress.Parse("10.0.0.8"), options.KnownProxies);
        Assert.DoesNotContain(IPAddress.Parse("8.8.8.8"), options.KnownProxies);
    }

    private static DefaultHttpContext Context(IPAddress remote, string host)
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = remote;
        context.Request.Host = new HostString(host);
        return context;
    }

    private static async Task<IHost> StartAsync(IPAddress? remoteIp = null)
    {
        var host = await new HostBuilder()
            .ConfigureWebHost(web =>
            {
                web.UseTestServer();
                web.ConfigureServices(services =>
                {
                    services.Configure<ForwardedHeadersOptions>(options =>
                    {
                        var created = SufiOSSForwardedHeaders.Create(null);
                        options.ForwardedHeaders = created.ForwardedHeaders;
                        options.KnownIPNetworks.Clear();
                        options.KnownProxies.Clear();
                        foreach (var proxy in created.KnownProxies)
                        {
                            options.KnownProxies.Add(proxy);
                        }
                    });
                });
                web.Configure(app =>
                {
                    app.Use(async (context, next) =>
                    {
                        context.Connection.RemoteIpAddress = remoteIp ?? IPAddress.Loopback;
                        DirectLoopback.Mark(context);
                        await next();
                    });
                    app.UseForwardedHeaders();
                    app.Run(async context =>
                    {
                        var ip = context.Connection.RemoteIpAddress?.ToString() ?? "";
                        await context.Response.WriteAsync(
                            $"direct={DirectLoopback.IsDirect(context)};scheme={context.Request.Scheme};ip={ip}");
                    });
                });
            })
            .StartAsync();
        return host;
    }
}
