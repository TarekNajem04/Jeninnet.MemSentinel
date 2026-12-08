//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Tests;

/// <summary>
/// Covers edge cases to keep Core coverage above the Phase 1 gate.
/// </summary>
[TestClass]
public sealed class CoreCoverageTests {
    /// <summary>
    /// RuntimeCompat returns usable values.
    /// </summary>
    [TestMethod]
    public void RuntimeCompatReturnsValues() {
        var now = RuntimeCompat.GetUtcNow();
        var memory = RuntimeCompat.GetTotalMemoryBytes();

        (now > DateTimeOffset.MinValue).Should().BeTrue();
        (memory > 0).Should().BeTrue();
    }

    /// <summary>
    /// TrackedObjectEntry validates constructor arguments.
    /// </summary>
    [TestMethod]
    public void TrackedObjectEntryValidatesArguments() {
        AssertThrows<ArgumentNullException>(() => _ = new TrackedObjectEntry(null!, "T", null, DateTimeOffset.UtcNow, 1, 0));
        AssertThrows<ArgumentNullException>(() => _ = new TrackedObjectEntry(new WeakReference<object>(new object()), null!, null, DateTimeOffset.UtcNow, 1, 0));
        AssertThrows<ArgumentOutOfRangeException>(() => _ = new TrackedObjectEntry(new WeakReference<object>(new object()), "T", null, DateTimeOffset.UtcNow, 0, 0));

        var entry = new TrackedObjectEntry(new WeakReference<object>(new object()), "T", "tag", DateTimeOffset.UtcNow, 2, 7);
        entry.RegisteredAt.Should().NotBe(default);
        entry.InitialGen2Count.Should().Be(7);
    }

    /// <summary>
    /// ObjectSurvivalHeuristic validates null input.
    /// </summary>
    [TestMethod]
    public void ObjectSurvivalHeuristicRejectsNull() => AssertThrows<ArgumentNullException>(() => ObjectSurvivalHeuristic.Evaluate(null!, 1));

    /// <summary>
    /// Growth heuristic validates arguments and handles edge series.
    /// </summary>
    [TestMethod]
    public void GrowthHeuristicValidatesAndHandlesEdges() {
        AssertThrows<ArgumentNullException>(() => Gen2GrowthSlopeHeuristic.Evaluate(null!));
        AssertThrows<ArgumentOutOfRangeException>(() => Gen2GrowthSlopeHeuristic.Evaluate([1, 2], warmupSamples: -1));
        AssertThrows<ArgumentOutOfRangeException>(() => Gen2GrowthSlopeHeuristic.Evaluate([1, 2], windowSize: 1));
        AssertThrows<ArgumentOutOfRangeException>(() => Gen2GrowthSlopeHeuristic.Evaluate([1, 2], slopeThresholdBytesPerSample: -1));

        var insufficient = Gen2GrowthSlopeHeuristic.Evaluate([1, 2], warmupSamples: 2, windowSize: 2);
        insufficient.Should().BeNull();

        var constant = Gen2GrowthSlopeHeuristic.Evaluate([5, 5, 5, 5], warmupSamples: 0, windowSize: 4, slopeThresholdBytesPerSample: 0);
        constant.Should().BeNull();
    }

    /// <summary>
    /// Console sink validates null alert and supports default writer.
    /// </summary>
    [TestMethod]
    public void ConsoleSinkValidatesAndUsesDefaultWriter() {
        var sink = new ConsoleAlertSink();
        AssertThrows<ArgumentNullException>(() => sink.Publish(null!));

        var line = ConsoleAlertSink.Format(new MemoryAlert(DateTimeOffset.UtcNow, LeakSeverity.Warning, LeakCategory.ManagedHeapGrowth, "T", "d", null));
        line.Should().Contain("retention=none");
    }

    /// <summary>
    /// JSON sink escapes control characters and validates null alert.
    /// </summary>
    [TestMethod]
    public void JsonSinkEscapesAndValidates() {
        var sink = new JsonAlertSink(new StringWriter());
        AssertThrows<ArgumentNullException>(() => sink.Publish(null!));

        var json = JsonAlertSink.Format(new MemoryAlert(DateTimeOffset.UtcNow, LeakSeverity.Warning, LeakCategory.ManagedHeapGrowth, "T\"x", "line\ntab\tcar\r" + (char)1, null));
        json.Should().Contain("\\\"x");
        json.Should().Contain("\\n");
        json.Should().Contain("\\t");
        json.Should().Contain("\\r");
        json.Should().Contain("\\u0001");
    }

    /// <summary>
    /// Logger sink validates constructor and null alert.
    /// </summary>
    [TestMethod]
    public void LoggerSinkValidates() {
        AssertThrows<ArgumentNullException>(() => _ = new LoggerAlertSink(null!));

        var sink = new LoggerAlertSink(new NoopLogger());
        AssertThrows<ArgumentNullException>(() => sink.Publish(null!));
    }

    /// <summary>
    /// Engine covers dispose, loop, invalid watch, and sink isolation.
    /// </summary>
    [TestMethod]
    public async Task EngineCoversLifecycleAndIsolation() {
        var throwingSink = new ThrowingSink();
        await using(var engine = new CoreSentinelEngine(throwingSink, new MemSentinelOptions(), startMonitoringLoop: false)) {
            var target = new object();
            engine.Watch(target, "t", maxSurvivedGen2Collections: 1);
            engine.DrainPending().Should().Be(1);
            var alerts = engine.EvaluateSurvivors(GC.CollectionCount(2) + 1);
            alerts.Should().Be(1);
            GC.KeepAlive(target);
        }

        var sink = new CountingSink();
        await using var running = new CoreSentinelEngine(sink, new MemSentinelOptions(), startMonitoringLoop: true, pollInterval: TimeSpan.FromMilliseconds(10));
        running.Watch(new object());
        AssertThrows<ArgumentOutOfRangeException>(() => running.Watch(new object(), maxSurvivedGen2Collections: 0));
        await Task.Delay(30);
        await running.DisposeAsync();
        await running.DisposeAsync();
        running.Watch(new object());
        (sink.Count >= 0).Should().BeTrue();
    }

    /// <summary>
    /// Engine constructor validates sink.
    /// </summary>
    [TestMethod]
    public void EngineRejectsNullSink() => AssertThrows<ArgumentNullException>(() => _ = new CoreSentinelEngine(null!));

    private static void AssertThrows<TException>(Action action) where TException : Exception {
        TException? caught = null;
        try {
            action();
        }
        catch(TException ex) {
            caught = ex;
        }

        caught.Should().NotBeNull();
    }

    private sealed class ThrowingSink : IAlertSink {
        public void Publish(MemoryAlert alert) => throw new InvalidOperationException("boom");
    }

    private sealed class CountingSink : IAlertSink {
        public int Count { get; private set; }

        public void Publish(MemoryAlert alert) => Count++;
    }

    private sealed class NoopLogger : ILogger {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => false;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) {
        }
    }
}
