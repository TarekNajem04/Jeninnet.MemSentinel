//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.AspNetCore.Tests;

/// <summary>
/// Tests for request/scoped leak tracking.
/// </summary>
[TestClass]
public sealed class RequestScopedLeakTrackingTests {
    /// <summary>
    /// Reproduces captive dependency end-to-end and reports survivor with count and captor.
    /// </summary>
    [TestMethod]
    public async Task CaptiveDependencyIsReportedAfterTenRequests() {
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
        for(var i = 0; i < 12; i++) {
            _ = await client.GetStringAsync("/");
        }

        sink.Alerts.Count.Should().BeGreaterThan(0);
        var alert = sink.Alerts.First(a => a.TargetName.Contains(nameof(MyScopedService)));
        alert.TargetName.Should().Contain(nameof(MyScopedService));
        alert.Description.Should().Contain("survived");
        alert.Description.Should().Contain("requests");
        alert.Description.Should().Contain(nameof(CapturingSingleton));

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
