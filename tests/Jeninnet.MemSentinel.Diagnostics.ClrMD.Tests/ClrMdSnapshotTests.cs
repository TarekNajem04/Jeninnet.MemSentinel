//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Diagnostics.ClrMD.Tests;

/// <summary>
/// Smoke tests for ClrMD snapshot attach.
/// </summary>
[TestClass]
public sealed class ClrMdSnapshotTests {
    /// <summary>
    /// Attaches to the current test process and reads a runtime version.
    /// </summary>
    [TestMethod]
    public void CreateForCurrentProcessReadsRuntimeVersion() {
        using var snapshot = ClrMdSnapshot.CreateForCurrentProcess();

        snapshot.Runtime.Should().NotBeNull();
        snapshot.RuntimeVersion.Should().NotBeNullOrEmpty();
    }

    /// <summary>
    /// TryCreate returns failure for an invalid process id without crashing.
    /// </summary>
    [TestMethod]
    public void TryCreateForInvalidProcessReturnsFailure() {
        var ok = ClrMdSnapshot.TryCreateForProcess(-1, out var snapshot, out var error);

        ok.Should().BeFalse();
        snapshot.Should().BeNull();
        error.Should().NotBeNullOrEmpty();
    }
}
