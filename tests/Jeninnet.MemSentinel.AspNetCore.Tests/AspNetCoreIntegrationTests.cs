//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.AspNetCore.Tests;

/// <summary>
/// Integration tests for ASP.NET Core registration and middleware.
/// </summary>
[TestClass]
public sealed class AspNetCoreIntegrationTests {
    /// <summary>
    /// AddMemSentinel registers the watchdog once and duplicate registrations are idempotent.
    /// </summary>
    [TestMethod]
    public void AddMemSentinelRegistersOnceAndIsIdempotent() {
        var services = new ServiceCollection();
        services.AddMemSentinel();
        services.AddMemSentinel();

        var sentinelDescriptors = services.Where(static d => d.ServiceType == typeof(IMemSentinel)).ToList();

        sentinelDescriptors.Count.Should().Be(1);
    }

    /// <summary>
    /// Options bind from IConfiguration and support runtime enable/disable.
    /// </summary>
    [TestMethod]
    public void OptionsBindFromConfigurationAndSupportRuntimeToggle() {
        var configData = new Dictionary<string, string?> {
            ["MemSentinel:Enabled"] = "false",
            ["MemSentinel:StaticCollectionSampleWindow"] = "9",
        };
        IConfiguration config = new ConfigurationBuilder().AddInMemoryCollection(configData).Build();

        var services = new ServiceCollection();
        services.AddSingleton(config);
        services.AddMemSentinel();

        using var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptionsMonitor<MemSentinelOptions>>();

        options.CurrentValue.Enabled.Should().BeFalse();
        options.CurrentValue.StaticCollectionSampleWindow.Should().Be(9);
    }

    /// <summary>
    /// UseMemSentinel installs middleware in a real host without per-request engine watches.
    /// </summary>
    /// <remarks>
    /// Intentional contract: the middleware tracks only request-scoped
    /// <see cref="IScopedLeakWatchTarget"/> instances via <see cref="RequestBoundaryLeakTracker"/>.
    /// It must not call <see cref="IMemSentinel.Watch"/> for every <see cref="HttpContext"/>
    /// because that would exceed the 64-bytes-per-request performance gate and report noisy
    /// framework-owned contexts instead of application root causes.
    /// </remarks>
    [TestMethod]
    public async Task UseMemSentinelRunsMiddlewareInRealHost() {
        var fake = new FakeSentinel();

        using var host = new HostBuilder()
            .ConfigureWebHost(webBuilder => webBuilder.UseTestServer()
                .ConfigureServices(services => {
                    services.AddSingleton<IMemSentinel>(fake);
                    services.AddMemSentinel();
                })
                .Configure(app => {
                    app.UseMemSentinel();
                    app.Run(async context => await context.Response.WriteAsync("ok"));
                }))
            .Build();

        await host.StartAsync();
        var client = host.GetTestClient();
        var response = await client.GetStringAsync("/");

        response.Should().Be("ok");
        fake.WatchCount.Should().Be(0);

        await host.StopAsync();
    }

    private sealed class FakeSentinel : IMemSentinel {
        public int WatchCount;

        public void Watch(object target, string? tag = null, int? maxSurvivedGen2Collections = null) => WatchCount++;

    }
}
