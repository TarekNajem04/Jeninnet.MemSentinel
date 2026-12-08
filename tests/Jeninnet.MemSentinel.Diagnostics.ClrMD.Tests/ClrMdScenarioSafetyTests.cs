//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Diagnostics.ClrMD.Tests;

/// <summary>
/// Scenario and safety tests for ClrMD retention analysis.
/// </summary>
/// <remarks>
/// Serialized like <see cref="DumpHeapAnalyzerTests"/>: live attach suspends the process to
/// write a snapshot, and a concurrent attach on a loaded runner makes DAC loading fail.
/// </remarks>
[TestClass]
[DoNotParallelize]
public sealed class ClrMdScenarioSafetyTests {
    /// <summary>
    /// Event-handler leak scenario produces root-to-target path and diagnosis.
    /// </summary>
    [TestMethod]
    public void EventHandlerScenarioProducesPathAndDiagnosis() {
        var path = ScenarioPath(
            "Static Field: MyApp.Bus._subscriptions",
            "System.EventHandler",
            "MyApp.Subscriber");

        AssertScenario(path, LeakCategory.EventSubscription, "EventHandler", "Static Field: MyApp.Bus._subscriptions -> System.EventHandler -> MyApp.Subscriber");
    }

    /// <summary>
    /// Closure capture scenario produces root-to-target path and diagnosis.
    /// </summary>
    [TestMethod]
    public void ClosureScenarioProducesPathAndDiagnosis() {
        var path = ScenarioPath(
            "Handle: Local",
            "MyApp.Service+<>c__DisplayClass0_0",
            "MyApp.LeakedTarget");

        AssertScenario(path, LeakCategory.ClosureCapture, "ClosureCapture", "Handle: Local -> MyApp.Service+<>c__DisplayClass0_0 -> MyApp.LeakedTarget");
    }

    /// <summary>
    /// Async state machine scenario produces root-to-target path and diagnosis.
    /// </summary>
    [TestMethod]
    public void AsyncStateMachineScenarioProducesPathAndDiagnosis() {
        var path = ScenarioPath(
            "Handle: Async",
            "MyApp.Worker+<RunAsync>d__5",
            "MyApp.LeakedTarget");

        AssertScenario(path, LeakCategory.ClosureCapture, "AsyncStateMachine", "Handle: Async -> MyApp.Worker+<RunAsync>d__5 -> MyApp.LeakedTarget");
    }

    /// <summary>
    /// Graph builder enforces timeout/limits safely.
    /// </summary>
    [TestMethod]
    public void GraphBuilderTimeoutAndLimitsAreSafe() {
        using var snapshot = ClrMdSnapshot.CreateForCurrentProcess();
        var graph = ReverseReferenceGraphBuilder.Build(
            snapshot.Runtime.Heap,
            typeof(object).FullName!,
            new ReverseGraphBuildOptions {
                MaxObjectsScanned = 5,
                MaxNodes = 5,
                MaxEdges = 1,
                MaxDuration = TimeSpan.FromMilliseconds(1),
            });

        graph.WasTruncated.Should().BeTrue();
    }

    /// <summary>
    /// Resolver never throws into host application on failure.
    /// </summary>
    [TestMethod]
    public void ResolverNeverThrowsIntoHostOnFailure() {
        var resolver = new ClrMdRetentionResolver(
            processIdProvider: static () => throw new InvalidOperationException("boom"),
            minInterval: TimeSpan.Zero);

        var result = resolver.ResolveRetainingPath(new object());

        result.Should().BeNull();
    }

    private static void AssertScenario(RetentionPath path, LeakCategory expectedCategory, string expectedClassifier, string expectedRenderedPath) {
        path.Render().Should().Be(expectedRenderedPath);

        var classification = CompositeRetentionPathClassifier.CreateDefault().Classify(path);
        classification.Should().NotBeNull();
        classification!.Category.Should().Be(expectedCategory);
        classification.ClassifierName.Should().Be(expectedClassifier);

        var alert = new MemoryAlert(DateTimeOffset.UtcNow, LeakSeverity.Critical, LeakCategory.ObjectSurvival, "MyApp.LeakedTarget", "Survived.");
        var enriched = CompositeRetentionPathClassifier.Enrich(alert, path);
        enriched.Classification.Should().NotBeNull();
        enriched.RenderedPath.Should().Be(expectedRenderedPath);
    }

    private static RetentionPath ScenarioPath(string root, string middle, string target) => new([
            new RetentionPathSegment(1, root),
            new RetentionPathSegment(2, middle),
            new RetentionPathSegment(3, target),
        ]);
}
