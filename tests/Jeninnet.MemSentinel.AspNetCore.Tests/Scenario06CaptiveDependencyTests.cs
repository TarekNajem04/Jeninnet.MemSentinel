//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.AspNetCore.Tests;

/// <summary>
/// Scenario 06: captive dependency integration test.
/// </summary>
[TestClass]
public sealed class Scenario06CaptiveDependencyTests {
    /// <summary>
    /// Scoped service captured by singleton is reported after ten requests; correct scope does not report.
    /// </summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [TestMethod]
    public async Task CaptiveDependencyIsReportedAndControlCaseIsClean() {
        var sink = new CapturingSink();
        var singleton = new CapturingSingleton();

        using var host = new HostBuilder()
            .ConfigureWebHost(webBuilder => webBuilder.UseTestServer()
                .ConfigureServices(services => {
                    services.AddSingleton(singleton);
                    services.AddSingleton<IAlertSink>(sink);
                    services.AddScoped<MyScopedService>();
                    services.AddScoped<IScopedLeakWatchTarget>(sp => sp.GetRequiredService<MyScopedService>());
                    services.AddMemSentinel();
                })
                .Configure(app => {
                    app.UseMemSentinel();
                    app.Run(context => {
                        var scoped = context.RequestServices.GetRequiredService<MyScopedService>();
                        context.RequestServices.GetRequiredService<CapturingSingleton>().Capture(scoped);
                        return context.Response.WriteAsync("ok");
                    });
                }))
            .Build();

        await host.StartAsync();
        var client = host.GetTestClient();
        for(var i = 0; i < 10; i++) {
            _ = await client.GetStringAsync("/");
        }

#pragma warning disable S1215 // Full GC is required by scenario to prove instances survive collections.
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
#pragma warning restore S1215

        for(var i = 0; i < 2; i++) {
            _ = await client.GetStringAsync("/");
        }

        sink.Alerts.Count.Should().BeGreaterThan(0);
        var alert = sink.Alerts.First(a => a.TargetName.Contains(nameof(MyScopedService), StringComparison.Ordinal));
        alert.TargetName.Should().Contain(nameof(MyScopedService));
        alert.Description.Should().Contain("survived");
        alert.Description.Should().Contain("10");
        alert.Description.Should().Contain(nameof(CapturingSingleton));

        var controlSink = new CapturingSink();
        using var controlHost = new HostBuilder()
            .ConfigureWebHost(webBuilder => webBuilder.UseTestServer()
                .ConfigureServices(services => {
                    services.AddSingleton<IAlertSink>(controlSink);
                    services.AddScoped<MyScopedService>();
                    services.AddScoped<IScopedLeakWatchTarget>(sp => sp.GetRequiredService<MyScopedService>());
                    services.AddMemSentinel();
                })
                .Configure(app => {
                    app.UseMemSentinel();
                    app.Run(async context => {
                        _ = context.RequestServices.GetRequiredService<MyScopedService>();
                        await context.Response.WriteAsync("ok");
                    });
                }))
            .Build();

        await controlHost.StartAsync();
        var controlClient = controlHost.GetTestClient();
        for(var i = 0; i < 12; i++) {
            _ = await controlClient.GetStringAsync("/");
#pragma warning disable S1215 // Full GC is required by scenario control case.
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
#pragma warning restore S1215
        }

        controlSink.Alerts.Any(static a => a.Description.Contains(nameof(CapturingSingleton), StringComparison.Ordinal)).Should().BeFalse();
        controlSink.Alerts.Any(static a => a.TargetName.Contains(nameof(MyScopedService), StringComparison.Ordinal)).Should().BeFalse();

        await controlHost.StopAsync();
        await host.StopAsync();
        GC.KeepAlive(singleton);
    }

    private sealed class CapturingSingleton {
        private readonly List<object> _captured = [];

        public void Capture(object instance) => _captured.Add(instance);
    }

    private sealed class MyScopedService : IScopedLeakWatchTarget {
        public string? CapturingSingletonName => nameof(CapturingSingleton);
    }

    private sealed class CapturingSink : IAlertSink {
        public List<MemoryAlert> Alerts { get; } = [];

        public void Publish(MemoryAlert alert) => Alerts.Add(alert);
    }
}
