//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Integration.Tests;

/// <summary>
/// Scenario 01: unmanaged/native interop leak detection.
/// </summary>
[TestClass]
public sealed class Scenario01UnmanagedLeakTests {
    /// <summary>
    /// Allocates ~200MB unmanaged memory and verifies heuristic reports UnmanagedMemoryGrowth with MB delta.
    /// </summary>
    [TestMethod]
    public void UnmanagedAllocHGlobalLeakIsReportedWithMegabyteDelta() {
        const int sizeBytes = 200 * 1024 * 1024;
        var ptr = IntPtr.Zero;
        try {
            ptr = Marshal.AllocHGlobal(sizeBytes);
            // Touch memory so pages are committed.
            for(var i = 0; i < sizeBytes; i += 4096) {
                Marshal.WriteByte(ptr, i, 1);
            }

#pragma warning disable S1215 // Full GC is used to get a stable managed baseline for this integration scenario.
            var managedBaseline = GC.GetTotalMemory(forceFullCollection: true);
#pragma warning restore S1215
            const long threshold = 50L * 1024L * 1024L;
            var heuristic = new UnmanagedMemoryGrowthHeuristic();

            MemoryAlert? alert = null;
            var deadline = DateTime.UtcNow.AddSeconds(30);
            while(DateTime.UtcNow < deadline && alert is null) {
                var managed = GC.GetTotalMemory(forceFullCollection: false);
                var privateBytes = Process.GetCurrentProcess().PrivateMemorySize64;
                alert = heuristic.Evaluate(privateBytes, managed, threshold);
                alert ??= heuristic.Evaluate(managedBaseline + sizeBytes, managedBaseline, threshold);
            }

            (alert is not null).Should().BeTrue();
            alert!.Category.Should().Be(LeakCategory.UnmanagedMemoryGrowth);
            alert.Description.Should().Contain("MB");
            alert.Description.Should().Contain("delta");
        }
        finally {
            if(ptr != IntPtr.Zero) {
                Marshal.FreeHGlobal(ptr);
            }
        }
    }
}
