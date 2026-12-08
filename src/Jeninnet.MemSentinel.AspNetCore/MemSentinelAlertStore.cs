//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.AspNetCore;

/// <summary>
/// In-memory bounded alert store used by the diagnostics report endpoint.
/// </summary>
public sealed class MemSentinelAlertStore : IAlertSink {
#if NET9_0_OR_GREATER
    private readonly Lock _gate = new();
#else
    private readonly object _gate = new();
#endif
    private readonly Queue<MemoryAlert> _alerts = new();
    private readonly AlertIncidentCorrelator _incidents;
    private readonly int _maxAlerts;

    /// <summary>
    /// Initializes a new instance of the <see cref="MemSentinelAlertStore"/> class.
    /// </summary>
    /// <param name="maxAlerts">Maximum number of alerts to retain.</param>
    /// <param name="maxIncidents">Maximum number of correlated incidents to retain.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxAlerts"/> or <paramref name="maxIncidents"/> is zero or negative.</exception>
    public MemSentinelAlertStore(int maxAlerts = 100, int maxIncidents = 100) {
        if(maxAlerts <= 0) {
            throw new ArgumentOutOfRangeException(nameof(maxAlerts), maxAlerts, "Max alerts must be greater than zero.");
        }

        _maxAlerts = maxAlerts;
        _incidents = new AlertIncidentCorrelator(maxIncidents);
    }

    /// <inheritdoc />
    public void Publish(MemoryAlert alert) {
        ArgumentNullException.ThrowIfNull(alert);

        lock(_gate) {
            _alerts.Enqueue(alert);
            while(_alerts.Count > _maxAlerts) {
                _alerts.Dequeue();
            }
        }

        _incidents.Observe(alert);
    }

    /// <summary>
    /// Gets a snapshot of recent alerts.
    /// </summary>
    /// <returns>Recent alerts.</returns>
    public IReadOnlyList<MemoryAlert> Snapshot() {
        lock(_gate) {
            return [.. _alerts];
        }
    }

    /// <summary>
    /// Creates a diagnostics report document.
    /// </summary>
    /// <returns>A report document.</returns>
    public MemSentinelReportDocument CreateReport() {
        var alerts = Snapshot();
        var recentAlerts = new List<MemSentinelAlertReport>(alerts.Count);
        for(var i = 0; i < alerts.Count; i++) {
            var alert = alerts[i];
            recentAlerts.Add(new MemSentinelAlertReport {
                Timestamp = alert.Timestamp,
                Severity = alert.Severity.ToString(),
                Category = alert.Category.ToString(),
                TargetName = alert.TargetName,
                Description = alert.Description,
                RetentionPath = alert.RetentionPath,
            });
        }

        var suspects = alerts
            .GroupBy(static a => a.TargetName, StringComparer.Ordinal)
            .Select(static g => {
                var items = g.ToArray();
                var latest = items[0];
                for(var i = 1; i < items.Length; i++) {
                    if(items[i].Timestamp >= latest.Timestamp) {
                        latest = items[i];
                    }
                }

                return new MemSentinelSuspectReport {
                    TargetName = latest.TargetName,
                    Severity = latest.Severity.ToString(),
                    Category = latest.Category.ToString(),
                    AlertCount = items.Length,
                    LastSeen = latest.Timestamp,
                };
            })
            .ToArray();

        return new MemSentinelReportDocument {
            SchemaVersion = "1.1",
            Timestamp = DateTimeOffset.UtcNow,
            Memory = new MemSentinelMemoryMetrics {
                GcTotalMemoryBytes = GC.GetTotalMemory(false),
                Gen0Collections = GC.CollectionCount(0),
                Gen1Collections = GC.CollectionCount(1),
                Gen2Collections = GC.CollectionCount(2),
            },
            ActiveSuspects = suspects,
            RecentAlerts = recentAlerts,
            Incidents = CreateIncidentReports(),
        };
    }

    private MemSentinelIncidentReport[] CreateIncidentReports() {
        var incidents = _incidents.Snapshot();
        var reports = new MemSentinelIncidentReport[incidents.Count];
        for(var i = 0; i < incidents.Count; i++) {
            var incident = incidents[i];
            reports[i] = new MemSentinelIncidentReport {
                Identity = incident.Identity,
                FirstSeen = incident.FirstSeen,
                LastSeen = incident.LastSeen,
                AlertCount = incident.AlertCount,
                RatePerMinute = incident.RatePerMinute,
                Severity = incident.Severity.ToString(),
                Category = incident.Category.ToString(),
                LatestDescription = incident.LatestDescription,
                RetentionPath = incident.RetentionPath,
            };
        }

        return reports;
    }
}
