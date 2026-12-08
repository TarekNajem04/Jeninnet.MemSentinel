//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Diagnostics.ClrMD.Tests;

/// <summary>
/// Scenario 05: closure captures this.
/// </summary>
[TestClass]
public sealed class Scenario05ClosureCaptureTests {
    private static readonly List<Action> _singleton = [];

    private string _name = "parent";

    /// <summary>
    /// Lambda capturing this is stored in singleton and classifier reports DisplayClass and parent type.
    /// </summary>
    [TestMethod]
    public void ClosureCapturingThisIsReported() {
        try {
#pragma warning disable RCS1118 // Must be a local variable (not const) so the lambda captures it and creates a DisplayClass.
            var suffix = "!";
#pragma warning restore RCS1118
            Action lambda = () => _name += suffix;
            _singleton.Add(lambda);

            var closureType = lambda.Target?.GetType().FullName ?? string.Empty;
            closureType.Should().Contain("DisplayClass");

            var path = new RetentionPath([
                new RetentionPathSegment(1, "Static Field: Singleton"),
                new RetentionPathSegment(2, closureType),
                new RetentionPathSegment(3, GetType().FullName ?? nameof(Scenario05ClosureCaptureTests)),
            ]);

            var classification = new ClosureCaptureLeakClassifier().Classify(path);

            (classification is not null).Should().BeTrue();
            classification!.Category.Should().Be(LeakCategory.ClosureCapture);
            path.Render().Should().Contain("DisplayClass");
            path.Render().Should().Contain(nameof(Scenario05ClosureCaptureTests));
        }
        finally {
            _singleton.Clear();
        }
    }

    /// <summary>
    /// A static lambda with no capture does not report a DisplayClass closure capture.
    /// </summary>
    [TestMethod]
    public void StaticLambdaWithoutCaptureDoesNotReportClosureCapture() {
        static void lambda() => GC.KeepAlive(42);
        _singleton.Add(lambda);
        try {
            var path = new RetentionPath([
                new RetentionPathSegment(1, "Static Field: Singleton"),
                new RetentionPathSegment(2, "System.Action"),
                new RetentionPathSegment(3, "System.Int32"),
            ]);

            var classification = new ClosureCaptureLeakClassifier().Classify(path);

            classification.Should().BeNull();
        }
        finally {
            _singleton.Clear();
        }
    }
}
