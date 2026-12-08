//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Diagnostics;

/// <summary>
/// Aggregates sampled allocations per type with a bounded type table.
/// </summary>
/// <remarks>
/// Tracks total sampled bytes and sample counts keyed by runtime-reported type name. The table
/// holds at most <c>maxTypes</c> entries; additional types are ignored and counted in
/// <see cref="DroppedTypeCount"/>. Use <see cref="GetTopTypes(int)"/> to feed heuristic
/// top-type inputs such as the LOH fragmentation report.
/// </remarks>
public sealed class SampledAllocationTracker {
    private const int DEFAULT_MAX_TYPES = 256;

#if NET9_0_OR_GREATER
    private readonly Lock _gate = new();
#else
    private readonly object _gate = new();
#endif
    private readonly Dictionary<string, long> _totals = [with(StringComparer.Ordinal)];
    private readonly int _maxTypes;
    private int _droppedTypes;

    /// <summary>
    /// Initializes a new instance of the <see cref="SampledAllocationTracker"/> class.
    /// </summary>
    /// <param name="maxTypes">Maximum tracked type entries. Must be greater than zero.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxTypes"/> is less than or equal to zero.</exception>
    public SampledAllocationTracker(int maxTypes = DEFAULT_MAX_TYPES) {
        if(maxTypes <= 0) {
            throw new ArgumentOutOfRangeException(nameof(maxTypes), maxTypes, "Max types must be greater than zero.");
        }

        _maxTypes = maxTypes;
    }

    /// <summary>
    /// Gets the number of tracked type entries.
    /// </summary>
    public int TrackedTypeCount {
        get {
            lock(_gate) {
                return _totals.Count;
            }
        }
    }

    /// <summary>
    /// Gets the number of sampled types dropped because the table was full.
    /// </summary>
    public int DroppedTypeCount => Volatile.Read(ref _droppedTypes);

    /// <summary>
    /// Records a sampled allocation.
    /// </summary>
    /// <param name="sample">The sampled allocation. Samples without a type name are ignored.</param>
    public void Track(SampledAllocationEvent sample) {
        if(string.IsNullOrEmpty(sample.TypeName)) {
            return;
        }

        lock(_gate) {
            if(_totals.TryGetValue(sample.TypeName, out var bytes)) {
                _totals[sample.TypeName] = bytes + sample.ObjectSizeBytes;
                return;
            }

            if(_totals.Count >= _maxTypes) {
                Interlocked.Increment(ref _droppedTypes);
                return;
            }

            _totals.Add(sample.TypeName, sample.ObjectSizeBytes);
        }
    }

    /// <summary>
    /// Gets the top allocating type names ordered by sampled bytes, highest first.
    /// </summary>
    /// <param name="count">Maximum number of type names to return.</param>
    /// <returns>Type names ordered by sampled bytes, highest first.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="count"/> is negative.</exception>
    public IReadOnlyList<string> GetTopTypes(int count) {
        if(count < 0) {
            throw new ArgumentOutOfRangeException(nameof(count), count, "Count must be zero or greater.");
        }

        lock(_gate) {
            return [.. _totals
                .OrderByDescending(static entry => entry.Value)
                .Take(count)
                .Select(static entry => entry.Key)];
        }
    }
}
