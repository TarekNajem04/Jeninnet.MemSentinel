//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Diagnostics.ClrMD.Tests;

/// <summary>
/// Tests for retention path leak classifiers.
/// </summary>
[TestClass]
public sealed class RetentionPathClassifierTests {
    /// <summary>
    /// Classifies event handler retention paths.
    /// </summary>
    [TestMethod]
    public void EventHandlerClassifierMatchesDelegatePath() {
        var path = Path("Static Field: App.Root", "System.EventHandler", "MyApp.LeakedTarget");
        var result = new EventHandlerLeakClassifier().Classify(path);

        result.Should().NotBeNull();
        result!.Category.Should().Be(LeakCategory.EventSubscription);
        result.Confidence.Should().Be(0.90);
        result.ClassifierName.Should().Be("EventHandler");
    }

    /// <summary>
    /// Classifies closure capture paths.
    /// </summary>
    [TestMethod]
    public void ClosureClassifierMatchesDisplayClass() {
        var path = Path("Handle: Local", "MyApp.Program+<>c__DisplayClass0_0", "MyApp.LeakedTarget");
        var result = new ClosureCaptureLeakClassifier().Classify(path);

        result.Should().NotBeNull();
        result!.Category.Should().Be(LeakCategory.ClosureCapture);
        result.Reason.Should().Contain("DisplayClass");
    }

    /// <summary>
    /// Classifies async state machine paths.
    /// </summary>
    [TestMethod]
    public void AsyncStateMachineClassifierMatchesDStateMachine() {
        var path = Path("Handle: Async", "MyApp.Worker+<RunAsync>d__5", "MyApp.LeakedTarget");
        var result = new AsyncStateMachineLeakClassifier().Classify(path);

        result.Should().NotBeNull();
        result!.Category.Should().Be(LeakCategory.ClosureCapture);
        result.Reason.Should().Contain("async state machine");
    }

    /// <summary>
    /// Classifies static collection leaks.
    /// </summary>
    [TestMethod]
    public void StaticCollectionClassifierMatchesStaticRootAndCollection() {
        var path = Path("Static Field: MyApp.Cache._items", "System.Collections.Generic.Dictionary`2[[System.String],[System.Object]]", "MyApp.LeakedTarget");
        var result = new StaticCollectionLeakClassifier().Classify(path);

        result.Should().NotBeNull();
        result!.Category.Should().Be(LeakCategory.StaticCollectionGrowth);
        result.Confidence.Should().Be(0.85);
    }

    /// <summary>
    /// Does not misclassify plain paths.
    /// </summary>
    [TestMethod]
    public void ClassifiersDoNotMatchPlainPath() {
        var path = Path("Handle: Local", "MyApp.Service", "MyApp.LeakedTarget");

        new EventHandlerLeakClassifier().Classify(path).Should().BeNull();
        new ClosureCaptureLeakClassifier().Classify(path).Should().BeNull();
        new AsyncStateMachineLeakClassifier().Classify(path).Should().BeNull();
        new StaticCollectionLeakClassifier().Classify(path).Should().BeNull();
    }

    /// <summary>
    /// Static classifier requires collection evidence (misclassification control).
    /// </summary>
    [TestMethod]
    public void StaticClassifierRequiresCollectionEvidence() {
        var staticWithoutCollection = Path("Static Field: MyApp.Cache._items", "MyApp.Service", "MyApp.LeakedTarget");
        var collectionWithoutStaticRoot = Path("Handle: Local", "System.Collections.Generic.List`1[[System.String]]", "MyApp.LeakedTarget");

        new StaticCollectionLeakClassifier().Classify(staticWithoutCollection).Should().BeNull();
        new StaticCollectionLeakClassifier().Classify(collectionWithoutStaticRoot).Should().BeNull();
    }

    /// <summary>
    /// Composite classifier selects highest confidence and enrich attaches output.
    /// </summary>
    [TestMethod]
    public void CompositeSelectsHighestConfidenceAndEnrichesAlert() {
        var path = Path("Static Field: App.Root", "System.EventHandler", "MyApp.Program+<>c__DisplayClass0_0", "MyApp.LeakedTarget");
        var classifier = CompositeRetentionPathClassifier.CreateDefault();

        var result = classifier.Classify(path);

        result.Should().NotBeNull();
        result!.ClassifierName.Should().Be("ClosureCapture");
        result.Confidence.Should().Be(0.95);

        var alert = new MemoryAlert(DateTimeOffset.UtcNow, LeakSeverity.Warning, LeakCategory.ObjectSurvival, "MyApp.LeakedTarget", "Survived.");
        var enriched = CompositeRetentionPathClassifier.Enrich(alert, path, classifier);

        enriched.Alert.Should().Be(alert);
        enriched.Path.Should().NotBeNull();
        enriched.Classification.Should().NotBeNull();
        enriched.RenderedPath.Should().Contain("Static Field: App.Root");
    }

    private static RetentionPath Path(params string[] segments) {
        List<RetentionPathSegment> list = [with(segments.Length)];
        for(var i = 0; i < segments.Length; i++) {
            list.Add(new RetentionPathSegment((ulong)(i + 1), segments[i]));
        }

        return new RetentionPath(list);
    }
}
