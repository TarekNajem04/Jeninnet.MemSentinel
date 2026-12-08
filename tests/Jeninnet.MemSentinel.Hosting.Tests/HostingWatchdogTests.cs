//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Hosting.Tests;

/// <summary>
/// Tests for hosting worker watchdog.
/// </summary>
[TestClass]
public sealed class HostingWatchdogTests {
    /// <summary>
    /// Infinite loop capture (Scenario 02) retains state and raises an actionable alert.
    /// </summary>
    [TestMethod]
    public void InfiniteLoopCaptureRaisesAlert() {
        var sink = new CapturingSink();
        var watchdog = new WorkerLoopWatchdog(sink);
        var captured = new List<byte[]>();

        for(var i = 0; i < 120; i++) {
            captured.Add(new byte[1024]);
            watchdog.ObserveIteration("worker-loop", captured, maxIterations: 100);
        }

        sink.Alerts.Count.Should().Be(1);
        sink.Alerts[0].TargetName.Should().Be("worker-loop");
        sink.Alerts[0].Description.Should().Contain("retained captured state");
        sink.Alerts[0].Description.Should().Contain("iterations");
        GC.KeepAlive(captured);
    }

    /// <summary>
    /// Per-message memory scope can be measured for consumer workloads.
    /// </summary>
    [TestMethod]
    public void MessageScopeMeasuresMemoryDelta() {
        var sink = new CapturingSink();
        var tracker = new MessageScopeTracker(sink);

        var scope = tracker.BeginScope("message:orders", thresholdBytes: long.MaxValue);
        var buffer = new byte[32 * 1024];
        GC.KeepAlive(buffer);
        scope.Dispose();

        sink.Alerts.Count.Should().Be(0);
        (scope.DeltaBytes >= 0).Should().BeTrue();
    }

    /// <summary>
    /// Message scope publishes alert when delta exceeds threshold.
    /// </summary>
    [TestMethod]
    public void MessageScopePublishesAlertWhenThresholdExceeded() {
        var sink = new CapturingSink();
        var scope = new MessageMemoryScope(sink, "message:big", thresholdBytes: 1);
        var buffers = new List<byte[]>();
        for(var i = 0; i < 64; i++) {
            buffers.Add(new byte[64 * 1024]);
        }

        scope.Dispose();
        GC.KeepAlive(buffers);

        sink.Alerts.Count.Should().Be(1);
        sink.Alerts[0].Category.Should().Be(LeakCategory.ManagedHeapGrowth);
        sink.Alerts[0].Description.Should().Contain("Message scope allocated");
    }

    /// <summary>
    /// HostBuilderExtensions registers worker watchdog services.
    /// </summary>
    [TestMethod]
    public void AddMemSentinelHostingRegistersServices() {
        var services = new ServiceCollection();
        services.AddSingleton<IAlertSink>(new CapturingSink());
        services.AddMemSentinelHosting();

        using var provider = services.BuildServiceProvider();
        (provider.GetRequiredService<WorkerLoopWatchdog>() is not null).Should().BeTrue();
        (provider.GetRequiredService<MessageScopeTracker>() is not null).Should().BeTrue();
    }

    private sealed class CapturingSink : IAlertSink {
        public List<MemoryAlert> Alerts { get; } = [];

        public void Publish(MemoryAlert alert) => Alerts.Add(alert);
    }
}
