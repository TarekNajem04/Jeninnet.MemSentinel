//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.AspNetCore.Tests;

/// <summary>
/// Tests for the embedded diagnostics dashboard.
/// </summary>
[TestClass]
public sealed class DashboardEndpointTests {
    /// <summary>
    /// The dashboard is not mapped when disabled by default.
    /// </summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TestMethod]
    public async Task DashboardIsDisabledByDefault() {
        using var host = new HostBuilder()
            .ConfigureWebHost(webBuilder => webBuilder.UseTestServer()
                .ConfigureServices(services => {
                    services.AddRouting();
                    services.AddMemSentinel();
                })
                .Configure(app => {
                    app.UseRouting();
                    app.UseEndpoints(endpoints => endpoints.MapMemSentinelDashboard());
                }))
            .Build();

        await host.StartAsync();
        var client = host.GetTestClient();
        var response = await client.GetAsync("/memsentinel");

        ((int)response.StatusCode).Should().Be(404);

        await host.StopAsync();
    }

    /// <summary>
    /// The dashboard route serves embedded HTML without external calls and exposes JSON data.
    /// </summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TestMethod]
    public async Task DashboardServesEmbeddedHtmlAndDataWhenEnabled() {
        RouteGroupBuilder? group = null;
        using var host = new HostBuilder()
            .ConfigureWebHost(webBuilder => webBuilder.UseTestServer()
                .ConfigureServices(services => {
                    services.AddRouting();
                    services.AddMemSentinel(options => options.EnableDashboard = true);
                })
                .Configure(app => {
                    app.UseRouting();
                    app.UseEndpoints(endpoints => group = endpoints.MapMemSentinelDashboard());
                }))
            .Build();

        await host.StartAsync();
        (group is not null).Should().BeTrue();
        var store = host.Services.GetRequiredService<MemSentinelAlertStore>();
        store.Publish(new MemoryAlert(DateTimeOffset.UtcNow, LeakSeverity.Warning, LeakCategory.ObjectSurvival, "MyService", "Survived"));

        var client = host.GetTestClient();
        var htmlResponse = await client.GetAsync("/memsentinel");
        htmlResponse.IsSuccessStatusCode.Should().BeTrue();
        htmlResponse.Content.Headers.ContentType?.MediaType.Should().Be("text/html");
        var html = await htmlResponse.Content.ReadAsStringAsync();
        html.Should().Contain("MemSentinel Dashboard");
        html.Should().Contain("Managed memory (live samples)");
        html.Should().Contain("Recent alerts");
        html.Should().Contain("Correlated incidents");
        html.Should().NotContain("https://");
        html.Should().NotContain("http://");

        var dataResponse = await client.GetAsync("/memsentinel/data");
        dataResponse.IsSuccessStatusCode.Should().BeTrue();
        var json = await dataResponse.Content.ReadAsStringAsync();
        json.Should().Contain("\"schemaVersion\":\"1.1\"");
        json.Should().Contain("\"recentAlerts\"");
        json.Should().Contain("\"incidents\"");
        json.Should().Contain("MyService");

        await host.StopAsync();
    }
}
