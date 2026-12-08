//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Tests;

/// <summary>
/// Verifies the public Core contracts (models and abstractions).
/// </summary>
[TestClass]
public sealed class CoreContractsTests {
    /// <summary>
    /// MemoryAlert stores every constructor value unchanged.
    /// </summary>
    [TestMethod]
    public void MemoryAlertStoresValues() => MSTestAssertions.That(() => {
        var timestamp = new DateTimeOffset(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);
        var alert = new MemoryAlert(timestamp, LeakSeverity.Critical, LeakCategory.ObjectSurvival, "My.Service", "Object survived too long.", "Root -> My.Service");

        alert.Timestamp.Should().Be(timestamp);
        alert.Severity.Should().Be(LeakSeverity.Critical);
        alert.Category.Should().Be(LeakCategory.ObjectSurvival);
        alert.TargetName.Should().Be("My.Service");
        alert.Description.Should().Be("Object survived too long.");
        alert.RetentionPath.Should().Be("Root -> My.Service");
    });

    /// <summary>
    /// The retention path is optional.
    /// </summary>
    [TestMethod]
    public void MemoryAlertAllowsNullRetentionPath() => MSTestAssertions.That(() => {
        new MemoryAlert(DateTimeOffset.UtcNow, LeakSeverity.Warning, LeakCategory.LohFragmentation, "Buffer", "LOH growth detected.")
            .RetentionPath.Should().BeNull();
    });

    /// <summary>
    /// A null target name is rejected at the boundary.
    /// </summary>
    [TestMethod]
    public void MemoryAlertRejectsNullTargetName() => MSTestAssertions.That(() => {
        ((Action)(() => _ = new MemoryAlert(DateTimeOffset.UtcNow, LeakSeverity.Info, LeakCategory.ObjectSurvival, null!, "desc")))
            .Should().Throw<ArgumentNullException>();
    });

    /// <summary>
    /// A null description is rejected at the boundary.
    /// </summary>
    [TestMethod]
    public void MemoryAlertRejectsNullDescription() => MSTestAssertions.That(() => {
        ((Action)(() => _ = new MemoryAlert(DateTimeOffset.UtcNow, LeakSeverity.Info, LeakCategory.ObjectSurvival, "Target", null!)))
            .Should().Throw<ArgumentNullException>();
    });

    /// <summary>
    /// Every public abstraction is implementable by a consumer.
    /// </summary>
    [TestMethod]
    public void ContractsAreImplementable() => MSTestAssertions.That(() => {
        IMemSentinel sentinel = new TestSentinel();
        IAlertSink sink = new TestSink();
        ILeakHeuristic heuristic = new TestHeuristic();
        IRetentionPathResolver resolver = new TestResolver();

        sentinel.Watch(new object(), "tag", 3);
        var alert = new MemoryAlert(DateTimeOffset.UtcNow, LeakSeverity.Info, heuristic.Category, "Target", "desc");
        sink.Publish(alert);
        heuristic.Name.Should().Be("test");
        heuristic.Category.Should().Be(LeakCategory.ObjectSurvival);
        resolver.ResolveRetainingPath(new object()).Should().BeNull();
    });

    private sealed class TestSentinel : IMemSentinel {
        public void Watch(object target, string? tag = null, int? maxSurvivedGen2Collections = null) {
        }
    }

    private sealed class TestSink : IAlertSink {
        public void Publish(MemoryAlert alert) {
        }
    }

    private sealed class TestHeuristic : ILeakHeuristic {
        public string Name => "test";

        public LeakCategory Category => LeakCategory.ObjectSurvival;
    }

    private sealed class TestResolver : IRetentionPathResolver {
        public string? ResolveRetainingPath(object target) => null;
    }
}
