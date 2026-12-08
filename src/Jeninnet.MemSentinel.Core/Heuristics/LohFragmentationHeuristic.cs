//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Heuristics;

/// <summary>
/// Detects Large Object Heap fragmentation from GC memory information.
/// </summary>
public sealed class LohFragmentationHeuristic : ILeakHeuristic {
    /// <inheritdoc />
    public string Name => "LohFragmentation";

    /// <inheritdoc />
    public LeakCategory Category => LeakCategory.LohFragmentation;

    /// <summary>
    /// Evaluates LOH fragmentation using injected counters.
    /// </summary>
    /// <param name="lohSizeBytes">Total LOH size in bytes.</param>
    /// <param name="lohFragmentedBytes">Fragmented LOH bytes.</param>
    /// <param name="thresholdPercent">Fragmentation threshold percentage (1-100).</param>
    /// <param name="topAllocationTypes">Optional top LOH allocation type names.</param>
    /// <returns>An alert when fragmentation exceeds the threshold; otherwise <see langword="null"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// A size argument is negative, or <paramref name="thresholdPercent"/> is outside 1-100.
    /// </exception>
    public static MemoryAlert? Evaluate(long lohSizeBytes, long lohFragmentedBytes, int thresholdPercent, IReadOnlyList<string>? topAllocationTypes = null) {
        if(lohSizeBytes < 0) {
            throw new ArgumentOutOfRangeException(nameof(lohSizeBytes), lohSizeBytes, "LOH size must be zero or greater.");
        }

        if(lohFragmentedBytes < 0) {
            throw new ArgumentOutOfRangeException(nameof(lohFragmentedBytes), lohFragmentedBytes, "LOH fragmented bytes must be zero or greater.");
        }

        if(thresholdPercent is < 1 or > 100) {
            throw new ArgumentOutOfRangeException(nameof(thresholdPercent), thresholdPercent, "Threshold percent must be between 1 and 100.");
        }

        if(lohSizeBytes == 0) {
            return null;
        }

        var ratio = (double)lohFragmentedBytes / lohSizeBytes;
        var percent = ratio * 100d;
        if(percent < thresholdPercent) {
            return null;
        }

        var types = FormatTopTypes(topAllocationTypes);
        var description = string.Format(CultureInfo.InvariantCulture, "LOH fragmentation detected: {0:F1}% ({1} / {2} bytes), threshold {3}%. Top LOH types: {4}. Mitigation: use ArrayPool<T>, reduce large transient allocations, and reuse buffers.", percent, lohFragmentedBytes, lohSizeBytes, thresholdPercent, types);

        return new MemoryAlert(
            DateTimeOffset.UtcNow,
            LeakSeverity.Warning,
            LeakCategory.LohFragmentation,
            "GC.GetGCMemoryInfo",
            description,
            null);
    }

#if NET5_0_OR_GREATER
    /// <summary>
    /// Reads LOH fragmentation from the runtime GC memory info and evaluates it.
    /// </summary>
    /// <param name="thresholdPercent">Fragmentation threshold percentage (1-100).</param>
    /// <param name="topAllocationTypes">Optional top LOH allocation type names.</param>
    /// <returns>An alert when fragmentation exceeds the threshold; otherwise <see langword="null"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="thresholdPercent"/> is outside 1-100.</exception>
    public static MemoryAlert? EvaluateFromRuntime(int thresholdPercent = 40, IReadOnlyList<string>? topAllocationTypes = null) {
        var info = GC.GetGCMemoryInfo();
        var generations = info.GenerationInfo;
        if (generations.Length <= 3) {
            return null;
        }

        var loh = generations[3];
        return Evaluate(loh.SizeAfterBytes, loh.FragmentationAfterBytes, thresholdPercent, topAllocationTypes);
    }
#endif

    private static string FormatTopTypes(IReadOnlyList<string>? topAllocationTypes) {
        if(topAllocationTypes is null || topAllocationTypes.Count == 0) {
            return "unavailable";
        }

        var count = topAllocationTypes.Count < 3 ? topAllocationTypes.Count : 3;
        var items = new string[count];
        for(var i = 0; i < count; i++) {
            items[i] = topAllocationTypes[i];
        }

        return string.Join(", ", items);
    }
}
