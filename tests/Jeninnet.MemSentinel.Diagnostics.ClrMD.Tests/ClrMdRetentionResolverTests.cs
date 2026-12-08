//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Diagnostics.ClrMD.Tests;

/// <summary>
/// Tests for ClrMD retention resolver.
/// </summary>
/// <remarks>
/// Serialized like <see cref="DumpHeapAnalyzerTests"/>: resolving attaches to the live process,
/// and a concurrent attach corrupts the snapshot on loaded runners.
/// </remarks>
[TestClass]
[DoNotParallelize]
public sealed class ClrMdRetentionResolverTests {
    /// <summary>
    /// Repeated analyses are rate-limited before snapshot work.
    /// </summary>
    [TestMethod]
    public void RepeatedAnalysisIsRateLimited() {
        var calls = 0;
        var resolver = new ClrMdRetentionResolver(
            processIdProvider: () => {
                calls++;
                return Environment.ProcessId;
            },
            minInterval: TimeSpan.FromHours(1));

        var target = new object();
        _ = resolver.ResolveRetainingPath(target); // may create snapshot once
        var second = resolver.ResolveRetainingPath(target);

        second.Should().BeNull();
        calls.Should().Be(1);
    }

    /// <summary>
    /// Cancellation is honored.
    /// </summary>
    [TestMethod]
    public void CancellationIsHonored() {
        var resolver = new ClrMdRetentionResolver(minInterval: TimeSpan.Zero);
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var canceled = false;
        try {
            resolver.ResolveRetainingPath(new object(), cts.Token);
        }
        catch(OperationCanceledException) {
            canceled = true;
        }

        canceled.Should().BeTrue();
    }
}
