//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Heuristics;

/// <summary>
/// Detects sustained pinned-object growth across GC collections.
/// </summary>
public sealed class PinnedObjectHeuristic : ILeakHeuristic {
    private int _consecutiveCollections;
    private bool _alerted;

    /// <inheritdoc />
    public string Name => "PinnedObjectGrowth";

    /// <inheritdoc />
    public LeakCategory Category => LeakCategory.PinnedObjects;

    /// <summary>
    /// Evaluates a pinned-object metric observation.
    /// </summary>
    /// <param name="pinnedObjectCount">Pinned object count metric, or a negative value when unavailable.</param>
    /// <param name="threshold">Configured pinned object threshold.</param>
    /// <param name="candidateType">Optional candidate type name.</param>
    /// <returns>An alert when pinned objects persist across two collections; otherwise <see langword="null"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="threshold"/> is negative.</exception>
    public MemoryAlert? Evaluate(long pinnedObjectCount, long threshold, string? candidateType = null) {
        if(threshold < 0) {
            throw new ArgumentOutOfRangeException(nameof(threshold), threshold, "Pinned object threshold must be zero or greater.");
        }

        if(threshold == 0 || pinnedObjectCount < 0) {
            Reset();
            return null;
        }

        if(pinnedObjectCount < threshold) {
            Reset();
            return null;
        }

        _consecutiveCollections++;
        if(_consecutiveCollections < 2 || _alerted) {
            return null;
        }

        _alerted = true;
        var typeName = "unavailable";
        var trimmed = candidateType?.Trim();
        if(trimmed is { Length: > 0 }) {
            typeName = trimmed;
        }

        var description = string.Format(
            CultureInfo.InvariantCulture,
            "Pinned objects persisted across {0} GC collections: count {1} (threshold {2}). Candidate type: {3}.",
            _consecutiveCollections,
            pinnedObjectCount,
            threshold,
            typeName);

        return new MemoryAlert(
            DateTimeOffset.UtcNow,
            LeakSeverity.Warning,
            LeakCategory.PinnedObjects,
            "GCHeapStats.PinnedObjectCount",
            description,
            null);
    }

    private void Reset() {
        _consecutiveCollections = 0;
        _alerted = false;
    }
}
