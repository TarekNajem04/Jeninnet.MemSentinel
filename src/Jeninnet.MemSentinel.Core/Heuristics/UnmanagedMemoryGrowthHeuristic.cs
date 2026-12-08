//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Heuristics;

/// <summary>
/// Detects unmanaged/native memory growth by comparing process private bytes with managed heap bytes.
/// </summary>
public sealed class UnmanagedMemoryGrowthHeuristic : ILeakHeuristic {
    private const long BYTES_PER_MEGABYTE = 1024L * 1024L;

    /// <inheritdoc />
    public string Name => "UnmanagedMemoryGrowth";

    /// <inheritdoc />
    public LeakCategory Category => LeakCategory.UnmanagedMemoryGrowth;

    /// <summary>
    /// Gets the last delta that produced an alert, or -1 when no alert has been emitted.
    /// </summary>
    public long LastAlertedDeltaBytes { get; private set; } = -1;

    /// <summary>
    /// Evaluates unmanaged growth using injected counters.
    /// </summary>
    /// <param name="privateMemoryBytes">Process private memory bytes.</param>
    /// <param name="managedMemoryBytes">Managed heap bytes.</param>
    /// <param name="thresholdBytes">Configured delta threshold in bytes.</param>
    /// <returns>An alert when the gap exceeds the threshold and changed materially; otherwise <see langword="null"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="thresholdBytes"/> is zero or negative.</exception>
    public MemoryAlert? Evaluate(long privateMemoryBytes, long managedMemoryBytes, long thresholdBytes) {
        if(thresholdBytes <= 0) {
            throw new ArgumentOutOfRangeException(nameof(thresholdBytes), thresholdBytes, "Threshold must be greater than zero.");
        }

        var delta = privateMemoryBytes - managedMemoryBytes;
        if(delta < 0) {
            delta = 0;
        }

        if(delta < thresholdBytes) {
            return null;
        }

        if(!HasMaterialChange(delta, thresholdBytes)) {
            return null;
        }

        LastAlertedDeltaBytes = delta;
        var deltaMb = delta / (double)BYTES_PER_MEGABYTE;
        var description = string.Format(
            CultureInfo.InvariantCulture,
            "Unmanaged memory growth detected: delta {0:F1} MB (private={1:F1} MB, managed={2:F1} MB, threshold={3:F1} MB).",
            deltaMb,
            privateMemoryBytes / (double)BYTES_PER_MEGABYTE,
            managedMemoryBytes / (double)BYTES_PER_MEGABYTE,
            thresholdBytes / (double)BYTES_PER_MEGABYTE);

        return new MemoryAlert(
            DateTimeOffset.UtcNow,
            LeakSeverity.Warning,
            LeakCategory.UnmanagedMemoryGrowth,
            "Process.PrivateMemorySize64",
            description,
            null);
    }

    private bool HasMaterialChange(long delta, long thresholdBytes) {
        if(LastAlertedDeltaBytes < 0) {
            return true;
        }

        var materialChange = thresholdBytes / 10;
        const long minimumChange = 64L * BYTES_PER_MEGABYTE;
        if(materialChange < minimumChange) {
            materialChange = minimumChange;
        }

        var difference = delta - LastAlertedDeltaBytes;
        if(difference < 0) {
            difference = -difference;
        }

        return difference >= materialChange;
    }
}
