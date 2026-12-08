//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Tests;

/// <summary>
/// Verifies the core sentinel engine behavior.
/// </summary>
[TestClass]
public sealed class CoreSentinelEngineTests {
    /// <summary>
    /// A surviving target triggers one critical alert and is removed.
    /// </summary>
    [TestMethod]
    public async Task SurvivingTargetProducesOneAlert() => await MSTestAssertions.ThatAsync(async () => {
        var sink = new TestSink();
        var options = new MemSentinelOptions { MaxSurvivedGen2Collections = 2 };
        await using var engine = new CoreSentinelEngine(sink, options, startMonitoringLoop: false);

        var target = new object();
        engine.Watch(target, "unit", maxSurvivedGen2Collections: 2);
        engine.DrainPending().Should().Be(1);

        var alerts = engine.EvaluateSurvivors(GC.CollectionCount(2) + 2);

        alerts.Should().Be(1);
        sink.Alerts.Count.Should().Be(1);
        sink.Alerts[0].Category.Should().Be(LeakCategory.ObjectSurvival);
        sink.Alerts[0].Severity.Should().Be(LeakSeverity.Critical);
        sink.Alerts[0].TargetName.Should().Be(typeof(object).FullName);
        sink.Alerts[0].Description.Should().Contain("survived");

        var second = engine.EvaluateSurvivors(GC.CollectionCount(2) + 3);
        second.Should().Be(0);
        sink.Alerts.Count.Should().Be(1);

        GC.KeepAlive(target);
    });

    /// <summary>
    /// Watch does nothing when disabled.
    /// </summary>
    [TestMethod]
    public async Task WatchIsIgnoredWhenDisabled() => await MSTestAssertions.ThatAsync(async () => {
        var sink = new TestSink();
        var options = new MemSentinelOptions { Enabled = false };
        await using var engine = new CoreSentinelEngine(sink, options, startMonitoringLoop: false);

        engine.Watch(new object());

        engine.DrainPending().Should().Be(0);
    });

    /// <summary>
    /// Watch rejects a null target.
    /// </summary>
    [TestMethod]
    public async Task WatchRejectsNullTarget() => await MSTestAssertions.ThatAsync(async () => {
        var sink = new TestSink();
        await using var engine = new CoreSentinelEngine(sink, options: null, startMonitoringLoop: false);

        ArgumentNullException? caught = null;
        try {
            engine.Watch(null!);
        }
        catch(ArgumentNullException ex) {
            caught = ex;
        }

        caught.Should().NotBeNull();
        caught!.ParamName.Should().Be("target");
    });

    /// <summary>
    /// Watch does not block when the bounded channel is full.
    /// </summary>
    [TestMethod]
    public async Task WatchDoesNotBlockWhenChannelIsFull() => await MSTestAssertions.ThatAsync(async () => {
        var sink = new TestSink();
        var options = new MemSentinelOptions { ChannelCapacity = 2 };
        await using var engine = new CoreSentinelEngine(sink, options, startMonitoringLoop: false);

        var a = new object();
        var b = new object();
        var c = new object();

        engine.Watch(a, "a");
        engine.Watch(b, "b");
        engine.Watch(c, "c");

        var drained = engine.DrainPending();
        (drained >= 1).Should().BeTrue();
        (drained <= 2).Should().BeTrue();

        GC.KeepAlive(a);
        GC.KeepAlive(b);
        GC.KeepAlive(c);
    });

    /// <summary>
    /// The options threshold applies when Watch omits the parameter.
    /// </summary>
    [TestMethod]
    public async Task WatchUsesOptionsThresholdWhenOmitted() => await MSTestAssertions.ThatAsync(async () => {
        var sink = new TestSink();
        var options = new MemSentinelOptions { MaxSurvivedGen2Collections = 3 };
        await using var engine = new CoreSentinelEngine(sink, options, startMonitoringLoop: false);

        var target = new object();
        engine.Watch(target);
        engine.DrainPending().Should().Be(1);

        var baseGen2 = GC.CollectionCount(2);
        engine.EvaluateSurvivors(baseGen2 + 2).Should().Be(0);
        engine.EvaluateSurvivors(baseGen2 + 3).Should().Be(1);
        GC.KeepAlive(target);
    });

    /// <summary>
    /// An invalid threshold is rejected even while the engine is disabled.
    /// </summary>
    [TestMethod]
    public async Task WatchValidatesThresholdBeforeEnabledCheck() => await MSTestAssertions.ThatAsync(async () => {
        var sink = new TestSink();
        var options = new MemSentinelOptions { Enabled = false };
        await using var engine = new CoreSentinelEngine(sink, options, startMonitoringLoop: false);

        ArgumentOutOfRangeException? caught = null;
        try {
            engine.Watch(new object(), maxSurvivedGen2Collections: 0);
        }
        catch(ArgumentOutOfRangeException ex) {
            caught = ex;
        }

        caught.Should().NotBeNull();
        caught!.ParamName.Should().Be("maxSurvivedGen2Collections");
    });

    /// <summary>
    /// The active tracking list is capped and dropped entries are counted.
    /// </summary>
    [TestMethod]
    public async Task ActiveListIsCappedAndDropsAreCounted() => await MSTestAssertions.ThatAsync(async () => {
        var sink = new TestSink();
        var options = new MemSentinelOptions { MaxActiveEntries = 2 };
        await using var engine = new CoreSentinelEngine(sink, options, startMonitoringLoop: false);

        var a = new object();
        var b = new object();
        var c = new object();
        engine.Watch(a);
        engine.Watch(b);
        engine.Watch(c);
        engine.DrainPending().Should().Be(3);
        engine.DroppedEntries.Should().Be(1);

        engine.EvaluateSurvivors(GC.CollectionCount(2) + 2).Should().Be(2);
        GC.KeepAlive(a);
        GC.KeepAlive(b);
        GC.KeepAlive(c);
    });

    /// <summary>
    /// A live enable predicate gates Watch immediately when it flips.
    /// </summary>
    [TestMethod]
    public async Task WatchHonorsLiveEnablePredicate() => await MSTestAssertions.ThatAsync(async () => {
        var sink = new TestSink();
        var enabled = true;
        await using var engine = new CoreSentinelEngine(
            sink,
            new MemSentinelOptions(),
            retentionPathResolver: null,
            isEnabled: () => enabled,
            startMonitoringLoop: false,
            pollInterval: TimeSpan.FromSeconds(1));

        engine.Watch(new object());
        engine.DrainPending().Should().Be(1);

        enabled = false;
        engine.Watch(new object());
        engine.DrainPending().Should().Be(0);

        enabled = true;
        engine.Watch(new object());
        engine.DrainPending().Should().Be(1);
    });

    /// <summary>
    /// A throwing enable predicate is isolated and falls back to the configured value.
    /// </summary>
    [TestMethod]
    public async Task FailingEnablePredicateFallsBackToOptions() => await MSTestAssertions.ThatAsync(async () => {
        var sink = new TestSink();
        await using var engine = new CoreSentinelEngine(
            sink,
            new MemSentinelOptions(),
            retentionPathResolver: null,
            isEnabled: () => throw new InvalidOperationException("Host bug in the enable predicate."),
            startMonitoringLoop: false,
            pollInterval: TimeSpan.FromSeconds(1));

        engine.Watch(new object());
        engine.DrainPending().Should().Be(1);
    });

    private sealed class TestSink : IAlertSink {
        public List<MemoryAlert> Alerts { get; } = [];

        public void Publish(MemoryAlert alert) => Alerts.Add(alert);
    }
}
