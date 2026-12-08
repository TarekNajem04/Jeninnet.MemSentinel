//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Testing.Tests;

/// <summary>
/// Tests for the snapshot diff and rendering.
/// </summary>
[TestClass]
public sealed class MemorySnapshotTests {
    /// <summary>
    /// The diff separates new survivors from resolved ones and reports the allocation delta.
    /// </summary>
    [TestMethod]
    public void DiffSeparatesNewAndResolvedLeaks() {
        var baseline = TestSupport.Snapshot(100, ("Sample.A", null), ("Sample.B", "b"));
        var current = TestSupport.Snapshot(250, ("Sample.B", "b"), ("Sample.C", "c"));

        var diff = current.Diff(baseline);

        diff.NewLeaks.Count.Should().Be(1);
        diff.NewLeaks[0].TypeName.Should().Be("Sample.C");
        diff.ResolvedLeaks.Count.Should().Be(1);
        diff.ResolvedLeaks[0].TypeName.Should().Be("Sample.A");
        diff.NewAllocatedBytes.Should().Be(150);
        diff.HasNewLeaks.Should().BeTrue();
    }

    /// <summary>
    /// Duplicate type/tag pairs are compared as a multiset, not by identity.
    /// </summary>
    [TestMethod]
    public void DiffCountsDuplicateKeysAsMultiset() {
        var baseline = TestSupport.Snapshot(0, ("Sample.A", null));
        var current = TestSupport.Snapshot(0, ("Sample.A", null), ("Sample.A", null));

        var diff = current.Diff(baseline);

        diff.NewLeaks.Count.Should().Be(1);
        diff.ResolvedLeaks.Count.Should().Be(0);
    }

    /// <summary>
    /// Diffing a snapshot against itself reports nothing new.
    /// </summary>
    [TestMethod]
    public void SelfDiffIsEmpty() {
        var snapshot = TestSupport.Snapshot(10, ("Sample.A", null));

        var diff = snapshot.Diff(snapshot);

        diff.NewLeaks.Count.Should().Be(0);
        diff.ResolvedLeaks.Count.Should().Be(0);
        diff.NewAllocatedBytes.Should().Be(0);
        diff.HasNewLeaks.Should().BeFalse();
    }

    /// <summary>
    /// The rendered summary is deterministic and names every leaked entry with its tag.
    /// </summary>
    [TestMethod]
    public void DescribeIsDeterministicAndNamesEntries() {
        var snapshot = TestSupport.Snapshot(1234, ("Sample.Cache", "cache"), ("Sample.Other", null));

        var first = snapshot.Describe();
        var second = snapshot.Describe();

        first.Should().Be(second);
        first.Should().Contain("2 tracked");
        first.Should().Contain("2 leaked");
        first.Should().Contain("1234 allocated bytes");
        first.Should().Contain("Sample.Cache [cache]");
        first.Should().Contain("Sample.Other");
        first.Should().Contain("survived 1 Gen2 collection(s)");
    }

    /// <summary>
    /// Diffing a null baseline is rejected at the boundary.
    /// </summary>
    [TestMethod]
    public void DiffRejectsNullBaseline() {
        var snapshot = TestSupport.Snapshot(0);
        TestSupport.Catch<ArgumentNullException>(() => snapshot.Diff(null!)).Should().NotBeNull();
    }
}
