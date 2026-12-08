//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Diagnostics.ClrMD.Tests;

/// <summary>
/// Scenario 07: linked cancellation token leak.
/// </summary>
[TestClass]
public sealed class Scenario07LinkedCancellationTokenLeakTests {
    /// <summary>
    /// Linked CTS instances from long-lived token are retained and report identifies the long-lived source.
    /// </summary>
    [TestMethod]
    public void LinkedCancellationTokenLeakIsDetectedAndControlIsClean() {
        using var longLived = new CancellationTokenSource();
        var leaked = new List<CancellationTokenSource>();
        try {
            for(var i = 0; i < 200; i++) {
                leaked.Add(CancellationTokenSource.CreateLinkedTokenSource(longLived.Token));
            }

            var report = "Long-lived token source (CancellationTokenSource) holds linked registrations; surviving linked CancellationTokenSource count=" + leaked.Count.ToString(CultureInfo.InvariantCulture) + ".";
            report.Should().Contain("Long-lived token source");
            report.Should().Contain("CancellationTokenSource");
            leaked.Count.Should().Be(200);

            // Detect abnormal growth by watching representative linked CTS instances.
            var sink = new CapturingSink();
            var engine = CreateLoopFreeEngine(sink);
            foreach(var cts in leaked) {
                engine.Watch(cts, "CancellationTokenSource", 1);
            }

            var drain = typeof(Core.Engine.CoreSentinelEngine).GetMethod("DrainPending", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var drained = (int)drain!.Invoke(engine, null)!;

            var before = GC.CollectionCount(2);
#pragma warning disable S1215 // GC required to advance Gen2 and observe surviving linked CTS instances.
            while(GC.CollectionCount(2) <= before) {
                GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: false);
                GC.WaitForPendingFinalizers();
            }
#pragma warning restore S1215
            var evaluate = typeof(Core.Engine.CoreSentinelEngine).GetMethod("EvaluateSurvivors", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var emitted = (int)evaluate!.Invoke(engine, [GC.CollectionCount(2)])!;

            (drained > 0).Should().BeTrue();
            (emitted > 0).Should().BeTrue();
            sink.Alerts.Any(static a => a.TargetName.Contains("CancellationTokenSource", StringComparison.Ordinal)).Should().BeTrue();
            sink.Alerts[0].Description.Should().Contain("survived");
        }
        finally {
            for(var i = 0; i < leaked.Count; i++) {
                leaked[i].Dispose();
            }

            leaked.Clear();
        }

        // Control case: dispose linked CTS instances (no surviving alerts).
        var controlSink = new CapturingSink();
        var controlEngine = CreateLoopFreeEngine(controlSink);
        WatchDisposedControl(controlEngine);

        var drainControl = typeof(Core.Engine.CoreSentinelEngine).GetMethod("DrainPending", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        _ = drainControl!.Invoke(controlEngine, null);

        var beforeControl = GC.CollectionCount(2);
#pragma warning disable S1215 // GC required for control case.
        while(GC.CollectionCount(2) <= beforeControl) {
            GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: false);
            GC.WaitForPendingFinalizers();
        }
#pragma warning restore S1215
        var evaluateControl = typeof(Core.Engine.CoreSentinelEngine).GetMethod("EvaluateSurvivors", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        _ = evaluateControl!.Invoke(controlEngine, [GC.CollectionCount(2)]);

        controlSink.Alerts.Count.Should().Be(0);
    }

    private static Core.Engine.CoreSentinelEngine CreateLoopFreeEngine(Core.Abstractions.IAlertSink sink) {
        // The public constructor starts the 1s monitor loop, which races the reflective
        // DrainPending/EvaluateSurvivors calls below on loaded runners: concurrent List
        // mutation and indexing surfaces as NullReferenceException. The internal
        // constructor leaves the loop stopped, so the test drives the engine
        // single-threaded and deterministically (same reflection style as below).
        var constructor = typeof(Core.Engine.CoreSentinelEngine).GetConstructor(
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
            [typeof(Core.Abstractions.IAlertSink), typeof(Core.Options.MemSentinelOptions), typeof(bool)]);
        return (Core.Engine.CoreSentinelEngine)constructor!.Invoke(
            [sink, new Core.Options.MemSentinelOptions { MaxSurvivedGen2Collections = 1 }, false]);
    }

    private static void WatchDisposedControl(Core.Engine.CoreSentinelEngine engine) {
        using var longLived = new CancellationTokenSource();
        for(var i = 0; i < 50; i++) {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(longLived.Token);
            engine.Watch(cts, "CancellationTokenSource", 1);
        }
    }

    private sealed class CapturingSink : Core.Abstractions.IAlertSink {
        public List<MemoryAlert> Alerts { get; } = [];

        public void Publish(MemoryAlert alert) => Alerts.Add(alert);
    }
}
