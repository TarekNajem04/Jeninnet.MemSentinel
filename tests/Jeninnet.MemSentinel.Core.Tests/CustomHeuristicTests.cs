//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Tests;

/// <summary>
/// Verifies user-pluggable heuristics: registration, invocation, isolation, and unchanged built-ins.
/// </summary>
[TestClass]
public sealed class CustomHeuristicTests {
    /// <summary>
    /// A registered heuristic fires on a surviving object even below the built-in survival threshold.
    /// </summary>
    [TestMethod]
    public async Task CustomHeuristicFiresAlert() => await MSTestAssertions.ThatAsync(async () => {
        var sink = new TestSink();
        var options = new MemSentinelOptions { MaxSurvivedGen2Collections = 5 };
        options.AddHeuristic(new RecordingHeuristic("Domain", context => CreateAlert(context, "custom:" + context.Tag)));
        await using var engine = new CoreSentinelEngine(sink, options, startMonitoringLoop: false);

        var target = new object();
        engine.Watch(target, "unit", maxSurvivedGen2Collections: 5);
        engine.DrainPending().Should().Be(1);

        var baseGen2 = GC.CollectionCount(2);
        engine.EvaluateSurvivors(baseGen2 + 1).Should().Be(1);

        sink.Alerts.Count.Should().Be(1);
        sink.Alerts[0].Description.Should().Contain("custom:unit");

        // One alert per target: the entry is removed after the custom alert.
        engine.EvaluateSurvivors(baseGen2 + 2).Should().Be(0);
        sink.Alerts.Count.Should().Be(1);
        GC.KeepAlive(target);
    });

    /// <summary>
    /// A throwing heuristic is isolated and the next heuristic still runs.
    /// </summary>
    [TestMethod]
    public async Task ThrowingHeuristicIsIsolated() => await MSTestAssertions.ThatAsync(async () => {
        var sink = new TestSink();
        var options = new MemSentinelOptions { MaxSurvivedGen2Collections = 5 };
        options.AddHeuristic(new ThrowingHeuristic());
        var recorder = new RecordingHeuristic("AfterThrow", context => CreateAlert(context, "after-throw"));
        options.AddHeuristic(recorder);
        await using var engine = new CoreSentinelEngine(sink, options, startMonitoringLoop: false);

        var target = new object();
        engine.Watch(target, "unit", maxSurvivedGen2Collections: 5);
        engine.DrainPending().Should().Be(1);

        // No exception escapes; the throwing plugin is skipped and the recorder fires.
        engine.EvaluateSurvivors(GC.CollectionCount(2) + 1).Should().Be(1);
        recorder.Evaluations.Should().Be(1);
        sink.Alerts.Count.Should().Be(1);
        sink.Alerts[0].Description.Should().Contain("after-throw");
        GC.KeepAlive(target);
    });

    /// <summary>
    /// When the built-in survival check alerts, custom heuristics are not evaluated for that target.
    /// </summary>
    [TestMethod]
    public async Task BuiltInAlertPreemptsCustomHeuristics() => await MSTestAssertions.ThatAsync(async () => {
        var sink = new TestSink();
        var options = new MemSentinelOptions { MaxSurvivedGen2Collections = 2 };
        var recorder = new RecordingHeuristic("Unused", _ => null);
        options.AddHeuristic(recorder);
        await using var engine = new CoreSentinelEngine(sink, options, startMonitoringLoop: false);

        var target = new object();
        engine.Watch(target, "unit", maxSurvivedGen2Collections: 2);
        engine.DrainPending().Should().Be(1);

        engine.EvaluateSurvivors(GC.CollectionCount(2) + 2).Should().Be(1);
        recorder.Evaluations.Should().Be(0);
        sink.Alerts[0].Category.Should().Be(LeakCategory.ObjectSurvival);
        GC.KeepAlive(target);
    });

    /// <summary>
    /// The context exposes the tracked metadata and the evaluation round count.
    /// </summary>
    [TestMethod]
    public async Task ContextCarriesTrackedMetadata() => await MSTestAssertions.ThatAsync(async () => {
        var sink = new TestSink();
        var options = new MemSentinelOptions { MaxSurvivedGen2Collections = 5 };
        LeakEvaluationContext? seen = null;
        options.AddHeuristic(new RecordingHeuristic("Inspector", context => {
            seen = context;
            return null;
        }));
        await using var engine = new CoreSentinelEngine(sink, options, startMonitoringLoop: false);

        var target = new object();
        engine.Watch(target, "unit", maxSurvivedGen2Collections: 5);
        engine.DrainPending().Should().Be(1);

        var currentGen2 = GC.CollectionCount(2) + 2;
        engine.EvaluateSurvivors(currentGen2).Should().Be(0);

        seen.Should().NotBeNull();
        seen!.TypeName.Should().Be(typeof(object).FullName);
        seen.Tag.Should().Be("unit");
        seen.SurvivedGen2Collections.Should().Be(2);
        seen.MaxSurvivedGen2Collections.Should().Be(5);
        seen.CurrentGen2Count.Should().Be(currentGen2);
        GC.KeepAlive(target);
    });

    /// <summary>
    /// Null heuristics are rejected at the boundary.
    /// </summary>
    [TestMethod]
    public void AddHeuristicRejectsNull() {
        var options = new MemSentinelOptions();
        ArgumentNullException? caught = null;
        try {
            options.AddHeuristic(null!);
        }
        catch(ArgumentNullException ex) {
            caught = ex;
        }

        caught.Should().NotBeNull();
        caught!.ParamName.Should().Be("heuristic");
    }

    /// <summary>
    /// Duplicate heuristic names are rejected: alerts could not be attributed otherwise.
    /// </summary>
    [TestMethod]
    public void AddHeuristicRejectsDuplicateName() {
        var options = new MemSentinelOptions();
        options.AddHeuristic(new RecordingHeuristic("Duplicate", _ => null));
        ArgumentException? caught = null;
        try {
            options.AddHeuristic(new RecordingHeuristic("Duplicate", _ => null));
        }
        catch(ArgumentException ex) {
            caught = ex;
        }

        caught.Should().NotBeNull();
        caught!.ParamName.Should().Be("heuristic");
    }

    /// <summary>
    /// The maximum heuristics budget is enforced at registration.
    /// </summary>
    [TestMethod]
    public void AddHeuristicEnforcesMaximum() {
        var options = new MemSentinelOptions { MaxCustomHeuristics = 1 };
        options.AddHeuristic(new RecordingHeuristic("First", _ => null));
        InvalidOperationException? caught = null;
        try {
            options.AddHeuristic(new RecordingHeuristic("Second", _ => null));
        }
        catch(InvalidOperationException ex) {
            caught = ex;
        }

        caught.Should().NotBeNull();
    }

    /// <summary>
    /// Lowering the maximum below the registered count makes validation fail.
    /// </summary>
    [TestMethod]
    public void ValidateFailsWhenRegisteredHeuristicsExceedMaximum() {
        var options = new MemSentinelOptions();
        options.AddHeuristic(new RecordingHeuristic("One", _ => null));
        options.AddHeuristic(new RecordingHeuristic("Two", _ => null));
        options.MaxCustomHeuristics = 1;

        InvalidOperationException? caught = null;
        try {
            options.Validate();
        }
        catch(InvalidOperationException ex) {
            caught = ex;
        }

        caught.Should().NotBeNull();
    }

    /// <summary>
    /// The maximum heuristics setting must stay positive.
    /// </summary>
    [TestMethod]
    public void MaxCustomHeuristicsRejectsNonPositive() {
        ArgumentOutOfRangeException? caught = null;
        try {
            _ = new MemSentinelOptions { MaxCustomHeuristics = 0 };
        }
        catch(ArgumentOutOfRangeException ex) {
            caught = ex;
        }

        caught.Should().NotBeNull();
    }

    /// <summary>
    /// Cloning preserves the registered heuristics by reference.
    /// </summary>
    [TestMethod]
    public void CloneKeepsHeuristics() {
        var heuristic = new RecordingHeuristic("Shared", _ => null);
        var options = new MemSentinelOptions();
        options.AddHeuristic(heuristic);

        var clone = options.Clone();

        clone.Heuristics.Count.Should().Be(1);
        (ReferenceEquals(clone.Heuristics[0], heuristic)).Should().BeTrue();
    }

    /// <summary>
    /// The heuristics view is read-only and cannot be downcast to the backing list.
    /// </summary>
    [TestMethod]
    public void HeuristicsViewIsReadOnly() => MSTestAssertions.That(() => {
        var options = new MemSentinelOptions();
        options.AddHeuristic(new NamedHeuristic("one"));

        IReadOnlyList<ILeakHeuristicEvaluator> view = options.Heuristics;

        (view is List<ILeakHeuristicEvaluator>).Should().BeFalse();
        view.Count.Should().Be(1);
    });

    /// <summary>
    /// Clone does not throw when the maximum was lowered after registration; Validate reports it.
    /// </summary>
    [TestMethod]
    public void CloneDoesNotThrowWhenMaximumWasLowered() => MSTestAssertions.That(() => {
        var options = new MemSentinelOptions();
        options.AddHeuristic(new NamedHeuristic("one"));
        options.AddHeuristic(new NamedHeuristic("two"));
        options.MaxCustomHeuristics = 1;

        var clone = options.Clone();

        clone.Heuristics.Count.Should().Be(2);
        InvalidOperationException? caught = null;
        try {
            clone.Validate();
        }
        catch(InvalidOperationException ex) {
            caught = ex;
        }

        caught.Should().NotBeNull();
    });

    private static MemoryAlert CreateAlert(LeakEvaluationContext context, string description) =>
        new(DateTimeOffset.UtcNow, LeakSeverity.Warning, LeakCategory.ObjectSurvival, context.TypeName, description, null);

    private sealed class RecordingHeuristic(string name, Func<LeakEvaluationContext, MemoryAlert?> evaluate) : ILeakHeuristicEvaluator {
        public string Name => name;

        public LeakCategory Category => LeakCategory.ObjectSurvival;

        public int Evaluations { get; private set; }

        public MemoryAlert? Evaluate(LeakEvaluationContext context) {
            Evaluations++;
            return evaluate(context);
        }
    }

    private sealed class NamedHeuristic(string name) : ILeakHeuristicEvaluator {
        public string Name => name;

        public LeakCategory Category => LeakCategory.ObjectSurvival;

        public MemoryAlert? Evaluate(LeakEvaluationContext context) => null;
    }

    private sealed class ThrowingHeuristic : ILeakHeuristicEvaluator {
        public string Name => "Throwing";

        public LeakCategory Category => LeakCategory.ObjectSurvival;

        public MemoryAlert? Evaluate(LeakEvaluationContext context) => throw new InvalidOperationException("Plugin failure for isolation test.");
    }

    private sealed class TestSink : IAlertSink {
        public List<MemoryAlert> Alerts { get; } = [];

        public void Publish(MemoryAlert alert) => Alerts.Add(alert);
    }
}
