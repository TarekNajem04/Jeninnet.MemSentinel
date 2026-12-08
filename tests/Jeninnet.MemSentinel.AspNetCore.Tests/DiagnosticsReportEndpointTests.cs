//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.AspNetCore.Tests;

/// <summary>
/// Tests for the diagnostics report endpoint.
/// </summary>
[TestClass]
public sealed class DiagnosticsReportEndpointTests {
    /// <summary>
    /// The report endpoint is not mapped when disabled by default.
    /// </summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TestMethod]
    public async Task ReportEndpointIsDisabledByDefault() {
        using var host = new HostBuilder()
            .ConfigureWebHost(webBuilder => webBuilder.UseTestServer()
                .ConfigureServices(services => {
                    services.AddRouting();
                    services.AddMemSentinel();
                })
                .Configure(app => {
                    app.UseRouting();
                    app.UseMemSentinel();
                    app.UseEndpoints(endpoints => endpoints.MapMemSentinelReport());
                }))
            .Build();

        await host.StartAsync();
        var client = host.GetTestClient();
        var response = await client.GetAsync("/memsentinel/report");

        ((int)response.StatusCode).Should().Be(404);

        await host.StopAsync();
    }

    /// <summary>
    /// The report endpoint returns versioned JSON schema with metrics, suspects, and alerts when enabled.
    /// </summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TestMethod]
    public async Task ReportEndpointReturnsVersionedSchemaWhenEnabled() {
        using var host = new HostBuilder()
            .ConfigureWebHost(webBuilder => webBuilder.UseTestServer()
                .ConfigureServices(services => {
                    services.AddRouting();
                    services.AddMemSentinel(options => {
                        options.EnableReportEndpoint = true;
                        options.ReportPath = "/memsentinel/report";
                    });
                })
                .Configure(app => {
                    app.UseRouting();
                    app.UseMemSentinel();
                    app.UseEndpoints(endpoints => endpoints.MapMemSentinelReport());
                }))
            .Build();

        await host.StartAsync();
        var store = host.Services.GetRequiredService<MemSentinelAlertStore>();
        var first = DateTimeOffset.UtcNow;
        store.Publish(new MemoryAlert(first, LeakSeverity.Warning, LeakCategory.ObjectSurvival, "MyService", "Survived"));
        store.Publish(new MemoryAlert(first.AddMinutes(1), LeakSeverity.Critical, LeakCategory.ObjectSurvival, "MyService", "Survived again"));

        var client = host.GetTestClient();
        var response = await client.GetAsync("/memsentinel/report");

        response.IsSuccessStatusCode.Should().BeTrue();
        var json = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        root.GetProperty("schemaVersion").GetString().Should().Be("1.1");
        root.TryGetProperty("timestamp", out _).Should().BeTrue();
        root.GetProperty("memory").GetProperty("gcTotalMemoryBytes").GetInt64().Should().BeGreaterThanOrEqualTo(0);
        root.GetProperty("memory").GetProperty("gen2Collections").GetInt32().Should().BeGreaterThanOrEqualTo(0);
        root.GetProperty("recentAlerts").GetArrayLength().Should().BeGreaterThan(0);
        var alert = root.GetProperty("recentAlerts")[0];
        alert.GetProperty("targetName").GetString().Should().Be("MyService");
        alert.GetProperty("severity").GetString().Should().Be("Warning");
        alert.GetProperty("category").GetString().Should().Be("ObjectSurvival");
        root.GetProperty("activeSuspects").GetArrayLength().Should().BeGreaterThan(0);
        root.GetProperty("activeSuspects")[0].GetProperty("targetName").GetString().Should().Be("MyService");
        root.GetProperty("activeSuspects")[0].GetProperty("alertCount").GetInt32().Should().Be(2);
        root.GetProperty("activeSuspects")[0].GetProperty("retainedBytes").GetInt64().Should().Be(0);
        root.GetProperty("activeSuspects")[0].GetProperty("retainedBytesApproximate").GetBoolean().Should().BeFalse();

        // Schema 1.1: repeated alerts for one target collapse into one incident.
        root.GetProperty("incidents").GetArrayLength().Should().Be(1);
        var incident = root.GetProperty("incidents")[0];
        incident.GetProperty("identity").GetString().Should().Be("MyService");
        incident.GetProperty("alertCount").GetInt32().Should().Be(2);
        incident.GetProperty("severity").GetString().Should().Be("Critical");
        incident.GetProperty("ratePerMinute").GetDouble().Should().BeGreaterThan(0);
        incident.GetProperty("lastSeen").GetDateTimeOffset()
            .CompareTo(incident.GetProperty("firstSeen").GetDateTimeOffset()).Should().BeGreaterThanOrEqualTo(0);

        await host.StopAsync();
    }
}
