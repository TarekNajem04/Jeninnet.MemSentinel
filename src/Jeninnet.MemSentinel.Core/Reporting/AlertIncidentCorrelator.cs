//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Reporting;

/// <summary>
/// Correlates repeated alerts into bounded, per-target incidents.
/// </summary>
/// <remarks>
/// <para>Correlation is deterministic: incidents are keyed by the alert target name, the first and
/// last seen timestamps are true minimum and maximum values (arrival order does not matter), and
/// the latest metadata comes from the alert with the greatest timestamp (ties: later arrival wins).</para>
/// <para>State is bounded by <see cref="MaxIncidents"/>. When a new identity would exceed the cap,
/// the least recently seen incident is evicted; ties break on the ordinal identity, so the eviction
/// is reproducible. Incidents are not aged out otherwise: an incident lives until its target is
/// evicted or the process ends.</para>
/// </remarks>
public sealed class AlertIncidentCorrelator {
#if NET9_0_OR_GREATER
    private readonly Lock _gate = new();
#else
    private readonly object _gate = new();
#endif
    private readonly Dictionary<string, IncidentState> _incidents = [with(StringComparer.Ordinal)];

    /// <summary>
    /// Initializes a new instance of the <see cref="AlertIncidentCorrelator"/> class.
    /// </summary>
    /// <param name="maxIncidents">Maximum number of incidents retained. Defaults to 100.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxIncidents"/> is not positive.</exception>
    public AlertIncidentCorrelator(int maxIncidents = 100) {
        if(maxIncidents <= 0) {
            throw new ArgumentOutOfRangeException(nameof(maxIncidents), maxIncidents, "Max incidents must be greater than zero.");
        }

        MaxIncidents = maxIncidents;
    }

    /// <summary>
    /// Gets the maximum number of incidents retained.
    /// </summary>
    public int MaxIncidents { get; }

    /// <summary>
    /// Gets the current number of correlated incidents.
    /// </summary>
    public int Count {
        get {
            lock(_gate) {
                return _incidents.Count;
            }
        }
    }

    /// <summary>
    /// Records an alert into its target's incident, creating the incident when needed.
    /// </summary>
    /// <param name="alert">The alert to correlate.</param>
    /// <exception cref="ArgumentNullException"><paramref name="alert"/> is <see langword="null"/>.</exception>
    public void Observe(MemoryAlert alert) {
        if(alert is null) {
            throw new ArgumentNullException(nameof(alert));
        }

        lock(_gate) {
            if(_incidents.TryGetValue(alert.TargetName, out var state)) {
                state.Observe(alert);
                return;
            }

            if(_incidents.Count >= MaxIncidents) {
                EvictLeastRecentlySeen();
            }

            _incidents[alert.TargetName] = new IncidentState(alert);
        }
    }

    /// <summary>
    /// Returns an immutable snapshot ordered by last seen (descending) then identity.
    /// </summary>
    /// <returns>The correlated incidents at call time.</returns>
    public IReadOnlyList<AlertIncident> Snapshot() {
        lock(_gate) {
            var incidents = new List<AlertIncident>(_incidents.Count);
            foreach(var pair in _incidents) {
                incidents.Add(pair.Value.ToIncident(pair.Key));
            }

            incidents.Sort(static (left, right) => {
                var byLastSeen = right.LastSeen.CompareTo(left.LastSeen);
                return byLastSeen != 0 ? byLastSeen : string.CompareOrdinal(left.Identity, right.Identity);
            });
            return incidents;
        }
    }

    private void EvictLeastRecentlySeen() {
        string? victim = null;
        var victimLastSeen = DateTimeOffset.MaxValue;
        foreach(var pair in _incidents) {
            var isOlder = pair.Value.LastSeen < victimLastSeen;
            var isTieBreaker = pair.Value.LastSeen == victimLastSeen
                && (victim is null || string.CompareOrdinal(pair.Key, victim) < 0);
            if(isOlder || isTieBreaker) {
                victim = pair.Key;
                victimLastSeen = pair.Value.LastSeen;
            }
        }

        if(victim is not null) {
            _incidents.Remove(victim);
        }
    }

    /// <summary>
    /// Mutable per-target state, only touched under the correlator lock.
    /// </summary>
    private sealed class IncidentState {
        internal IncidentState(MemoryAlert alert) {
            FirstSeen = alert.Timestamp;
            LastSeen = alert.Timestamp;
            AlertCount = 1;
            Severity = alert.Severity;
            Category = alert.Category;
            LatestDescription = alert.Description;
            RetentionPath = alert.RetentionPath;
        }

        internal DateTimeOffset FirstSeen { get; private set; }

        internal DateTimeOffset LastSeen { get; private set; }

        internal int AlertCount { get; private set; }

        internal LeakSeverity Severity { get; private set; }

        internal LeakCategory Category { get; private set; }

        internal string LatestDescription { get; private set; }

        internal string? RetentionPath { get; private set; }

        internal void Observe(MemoryAlert alert) {
            AlertCount++;
            if(alert.Timestamp < FirstSeen) {
                FirstSeen = alert.Timestamp;
            }

            if(alert.Timestamp >= LastSeen) {
                LastSeen = alert.Timestamp;
                Severity = alert.Severity;
                Category = alert.Category;
                LatestDescription = alert.Description;
                RetentionPath = alert.RetentionPath ?? RetentionPath;
            }
        }

        internal AlertIncident ToIncident(string identity) =>
            new(new IncidentSnapshot(
                identity, FirstSeen, LastSeen, AlertCount, Severity, Category, LatestDescription, RetentionPath));
    }
}
