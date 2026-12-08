//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Heuristics;

/// <summary>
/// Registers static collection trackers and evaluates them as a group.
/// </summary>
public sealed class StaticCollectionMonitor {
    private readonly List<StaticCollectionTracker> _trackers = [];

    /// <summary>
    /// Gets the registered trackers.
    /// </summary>
    public IReadOnlyList<StaticCollectionTracker> Trackers => _trackers;

    /// <summary>
    /// Registers a static collection for sampling.
    /// </summary>
    /// <param name="declaringType">The declaring type name.</param>
    /// <param name="fieldName">The field name.</param>
    /// <param name="window">The sample window size.</param>
    /// <returns>The created tracker.</returns>
    /// <exception cref="ArgumentException"><paramref name="declaringType"/> or <paramref name="fieldName"/> is null or whitespace.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="window"/> is less than 2.</exception>
    public StaticCollectionTracker Register(string declaringType, string fieldName, int window) {
        var tracker = new StaticCollectionTracker(declaringType, fieldName, window);
        _trackers.Add(tracker);
        return tracker;
    }

    /// <summary>
    /// Evaluates all registered trackers.
    /// </summary>
    /// <returns>Alerts produced by trackers that detected monotonic growth.</returns>
    public IReadOnlyList<MemoryAlert> EvaluateAll() {
        var alerts = new List<MemoryAlert>(_trackers.Count);
        for(var i = 0; i < _trackers.Count; i++) {
            var alert = _trackers[i].Evaluate();
            if(alert is not null) {
                alerts.Add(alert);
            }
        }

        return alerts;
    }
}
