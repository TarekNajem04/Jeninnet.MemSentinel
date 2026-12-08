//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Tests;

/// <summary>
/// Tests retention resolver wiring in the core engine.
/// </summary>
[TestClass]
public sealed class CoreSentinelEngineRetentionResolverTests {
    /// <summary>
    /// Non-critical alerts never trigger the retention resolver.
    /// </summary>
    [TestMethod]
    public async Task NonCriticalAlertDoesNotTriggerResolver() {
        var resolver = new CountingResolver();
        var sink = new CapturingSink();
        await using var engine = new CoreSentinelEngine(sink, options: null, retentionPathResolver: resolver, startMonitoringLoop: false, pollInterval: TimeSpan.FromSeconds(1));

        var target = new object();
        var initialGen2 = GC.CollectionCount(2);
        engine.Watch(target, "t", maxSurvivedGen2Collections: 1);
        engine.DrainPending();

        var alerts = engine.EvaluateSurvivors(initialGen2 + 1);
        GC.KeepAlive(target);

        alerts.Should().Be(1);
        sink.Alerts.Count.Should().Be(1);
        sink.Alerts[0].Severity.Should().Be(LeakSeverity.Warning);
        sink.Alerts[0].RetentionPath.Should().BeNull();
        resolver.CallCount.Should().Be(0);
    }

    /// <summary>
    /// Critical alerts trigger resolver once and enrich the alert.
    /// </summary>
    [TestMethod]
    public async Task CriticalAlertTriggersResolverAndEnrichesAlert() {
        var resolver = new CountingResolver { Result = "Static Field: App.Root -> MyApp.LeakedTarget | diagnosis=StaticCollection" };
        var sink = new CapturingSink();
        await using var engine = new CoreSentinelEngine(sink, options: null, retentionPathResolver: resolver, startMonitoringLoop: false, pollInterval: TimeSpan.FromSeconds(1));

        var target = new object();
        var initialGen2 = GC.CollectionCount(2);
        engine.Watch(target, "t", maxSurvivedGen2Collections: 1);
        engine.DrainPending();

        var alerts = engine.EvaluateSurvivors(initialGen2 + 2);
        GC.KeepAlive(target);

        alerts.Should().Be(1);
        resolver.CallCount.Should().Be(1);
        sink.Alerts[0].Severity.Should().Be(LeakSeverity.Critical);
        sink.Alerts[0].RetentionPath.Should().Be("Static Field: App.Root -> MyApp.LeakedTarget | diagnosis=StaticCollection");
    }

    /// <summary>
    /// Resolver failures are isolated and explicit request is supported.
    /// </summary>
    [TestMethod]
    public async Task ResolverFailureIsIsolatedAndExplicitRequestWorks() {
        var resolver = new ThrowingResolver();
        var sink = new CapturingSink();
        await using var engine = new CoreSentinelEngine(sink, options: null, retentionPathResolver: resolver, startMonitoringLoop: false, pollInterval: TimeSpan.FromSeconds(1));

        var target = new object();
        var initialGen2 = GC.CollectionCount(2);
        engine.Watch(target, "t", maxSurvivedGen2Collections: 1);
        engine.DrainPending();

        var alerts = engine.EvaluateSurvivors(initialGen2 + 2);
        GC.KeepAlive(target);

        alerts.Should().Be(1);
        sink.Alerts[0].RetentionPath.Should().BeNull();

        // Explicit request delegates to resolver (and throws in this fake) - engine method should bubble? no, engine method returns resolver result.
        var threw = false;
        try {
            engine.ResolveRetentionPath(target);
        }
        catch(InvalidOperationException) {
            threw = true;
        }

        threw.Should().BeTrue();
    }

    private sealed class CountingResolver : IRetentionPathResolver {
        public int CallCount;
        public string? Result = "Root -> Leaked";
        public string? ResolveRetainingPath(object target) {
            CallCount++;
            _ = target;
            return Result;
        }
    }

    private sealed class ThrowingResolver : IRetentionPathResolver {
        public string? ResolveRetainingPath(object target) => throw new InvalidOperationException("boom");
    }

    private sealed class CapturingSink : IAlertSink {
        public List<MemoryAlert> Alerts { get; } = [];

        public void Publish(MemoryAlert alert) => Alerts.Add(alert);
    }
}
