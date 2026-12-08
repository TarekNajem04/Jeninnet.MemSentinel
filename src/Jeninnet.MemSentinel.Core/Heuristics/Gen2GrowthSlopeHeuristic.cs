//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Heuristics;

/// <summary>
/// Detects sustained managed-memory growth by computing a linear-regression slope over Gen2-size samples.
/// </summary>
public sealed class Gen2GrowthSlopeHeuristic : ILeakHeuristic {
    /// <inheritdoc />
    public string Name => "Gen2GrowthSlope";

    /// <inheritdoc />
    public LeakCategory Category => LeakCategory.ManagedHeapGrowth;

    /// <summary>
    /// Evaluates a series of Gen2 heap-size samples (bytes) collected after full GC collections.
    /// </summary>
    /// <param name="samples">Gen2 size samples in chronological order.</param>
    /// <param name="warmupSamples">Number of leading warm-up samples to exclude.</param>
    /// <param name="windowSize">Maximum number of post-warmup samples to evaluate.</param>
    /// <param name="slopeThresholdBytesPerSample">Minimum positive slope (bytes/sample) required to alert.</param>
    /// <returns>An alert when sustained growth is detected; otherwise <see langword="null"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="samples"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="warmupSamples"/> is negative, <paramref name="windowSize"/> is less than 2, or
    /// <paramref name="slopeThresholdBytesPerSample"/> is negative.
    /// </exception>
    public static MemoryAlert? Evaluate(
        IReadOnlyList<long> samples,
        int warmupSamples = 2,
        int windowSize = 10,
        long slopeThresholdBytesPerSample = 0) {
        if(samples is null) {
            throw new ArgumentNullException(nameof(samples));
        }

        if(warmupSamples < 0) {
            throw new ArgumentOutOfRangeException(nameof(warmupSamples), warmupSamples, "Warm-up samples must be zero or greater.");
        }

        if(windowSize < 2) {
            throw new ArgumentOutOfRangeException(nameof(windowSize), windowSize, "Window size must be at least 2.");
        }

        if(slopeThresholdBytesPerSample < 0) {
            throw new ArgumentOutOfRangeException(nameof(slopeThresholdBytesPerSample), slopeThresholdBytesPerSample, "Slope threshold must be zero or greater.");
        }

        if(samples.Count <= warmupSamples) {
            return null;
        }

        var available = samples.Count - warmupSamples;
        var count = available < windowSize ? available : windowSize;
        if(count < 2) {
            return null;
        }

        var start = samples.Count - count;

        double sumX = 0;
        double sumY = 0;
        double sumXY = 0;
        double sumXX = 0;

        for(var i = 0; i < count; i++) {
            double x = i;
            double y = samples[start + i];
            sumX += x;
            sumY += y;
            sumXY += x * y;
            sumXX += x * x;
        }

        double n = count;
        var denominator = (n * sumXX) - (sumX * sumX);
        if(denominator == 0d) {
            return null;
        }

        var slope = ((n * sumXY) - (sumX * sumY)) / denominator;
        if(slope <= slopeThresholdBytesPerSample) {
            return null;
        }

        var meanY = sumY / n;
        double ssTot = 0;
        double ssRes = 0;
        var intercept = (sumY - (slope * sumX)) / n;
        for(var i = 0; i < count; i++) {
            double y = samples[start + i];
            var fit = intercept + (slope * i);
            var dy = y - meanY;
            var dr = y - fit;
            ssTot += dy * dy;
            ssRes += dr * dr;
        }

        var confidence = ssTot <= 0d ? 1d : 1d - (ssRes / ssTot);
        if(confidence < 0d) {
            confidence = 0d;
        } else if(confidence > 1d) {
            confidence = 1d;
        }

        var confidencePercent = (int)Math.Round(confidence * 100d, MidpointRounding.AwayFromZero);
        var last = samples[samples.Count - 1];
        var first = samples[start];

        return new MemoryAlert(
            DateTimeOffset.UtcNow,
            LeakSeverity.Warning,
            LeakCategory.ManagedHeapGrowth,
            "GC.GetTotalMemory",
            string.Format(
                CultureInfo.InvariantCulture,
                "Gen2 heap size shows sustained growth: slope {0:F2} bytes/sample over {1} samples (warm-up excluded: {2}, threshold: {3}, confidence: {4}%, first: {5}, last: {6}).",
                slope,
                count,
                warmupSamples,
                slopeThresholdBytesPerSample,
                confidencePercent,
                first,
                last),
            null);
    }
}
