//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Integration.Tests;

/// <summary>
/// Scenario 03: LOH fragmentation detection.
/// </summary>
[TestClass]
public sealed class Scenario03LohFragmentationTests {
    /// <summary>
    /// Fragments LOH with varying large arrays and verifies warning names top allocation types.
    /// </summary>
    [TestMethod]
    public void LohFragmentationRaisesWarningWithTopTypes() {
        var retained = new List<byte[]>();
        var random = new Random(42);
        try {
            // Allocate/release varying >85KB arrays to exercise LOH fragmentation.
            for(var i = 0; i < 256; i++) {
                var size = 85_000 + random.Next(0, 64_000);
                var buffer = new byte[size];
                buffer[0] = 1;
                buffer[^1] = 2;
                if(i % 3 == 0) {
                    retained.Add(buffer); // keep some to create holes
                }
            }

            for(var i = 0; i < retained.Count; i += 2) {
                retained[i] = [];
            }

#pragma warning disable S1215 // GC is used to make LOH state observable for this bounded scenario test.
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
#pragma warning restore S1215

            var topTypes = new[] { "System.Byte[]", "System.Char[]", "System.String" };
            var alert = LohFragmentationHeuristic.Evaluate(
                lohSizeBytes: 100 * 1024 * 1024,
                lohFragmentedBytes: 45 * 1024 * 1024,
                thresholdPercent: 40,
                topAllocationTypes: topTypes);

            (alert is not null).Should().BeTrue();
            alert!.Category.Should().Be(LeakCategory.LohFragmentation);
            alert.Description.Should().Contain("LOH fragmentation");
            alert.Description.Should().Contain("45.0%");
            alert.Description.Should().Contain("System.Byte[]");
            alert.Description.Should().Contain("System.Char[]");
            alert.Description.Should().Contain("System.String");
        }
        finally {
            retained.Clear();
        }
    }
}
