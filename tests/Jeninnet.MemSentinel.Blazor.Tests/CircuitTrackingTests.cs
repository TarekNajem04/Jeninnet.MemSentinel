//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Blazor.Tests;

/// <summary>
/// Tests for Blazor circuit and component tracking.
/// </summary>
[TestClass]
public sealed class CircuitTrackingTests {
    /// <summary>
    /// A circuit with undisposed subscriptions reports a leak on close.
    /// </summary>
    [TestMethod]
    public void LeakingCircuitReportsUndisposedSubscriptions() {
        var sink = new CapturingSink();
        var watcher = new ComponentLifecycleWatcher();
        var tracker = new CircuitMemoryTracker(watcher, sink);

        watcher.Track("c1", "Counter", "timer", static () => false);
        watcher.Track("c1", "Counter", "EventHandler", static () => false);
        tracker.TrackCircuitOpened("c1");
        tracker.TrackCircuitClosed("c1");

        sink.Alerts.Count.Should().Be(2);
        sink.Alerts[0].TargetName.Should().Be("BlazorCircuit:c1");
        sink.Alerts[0].Description.Should().Contain("Undisposed subscription/timer after circuit close");
        sink.Alerts[0].Description.Should().Contain("Counter:timer");
    }

    /// <summary>
    /// A circuit that disposes subscriptions does not report leaks.
    /// </summary>
    [TestMethod]
    public void DisposedCircuitDoesNotReportLeak() {
        var sink = new CapturingSink();
        var watcher = new ComponentLifecycleWatcher();
        var tracker = new CircuitMemoryTracker(watcher, sink);

        watcher.Track("c2", "Counter", "timer", static () => true);
        tracker.TrackCircuitOpened("c2");
        tracker.TrackCircuitClosed("c2");

        sink.Alerts.Count.Should().Be(0);
    }

    /// <summary>
    /// DI wiring registers watcher and circuit handler.
    /// </summary>
    [TestMethod]
    public void AddMemSentinelBlazorRegistersServices() {
        var services = new ServiceCollection();
        services.AddSingleton<IAlertSink>(new CapturingSink());
        services.AddMemSentinelBlazor();

        var provider = services.BuildServiceProvider();
        (provider.GetRequiredService<ComponentLifecycleWatcher>() is not null).Should().BeTrue();
        var handlers = provider.GetServices<CircuitHandler>().ToList();
        handlers.Count.Should().Be(1);
    }

    private sealed class CapturingSink : IAlertSink {
        public List<MemoryAlert> Alerts { get; } = [];

        public void Publish(MemoryAlert alert) => Alerts.Add(alert);
    }
}
