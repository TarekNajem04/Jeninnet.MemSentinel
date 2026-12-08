//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.AspNetCore;

/// <summary>
/// Represents a versioned diagnostics report snapshot.
/// </summary>
public sealed class MemSentinelReportDocument {
    /// <summary>
    /// Gets the schema version.
    /// </summary>
    /// <remarks>
    /// <c>1.1</c> adds <see cref="Incidents"/>; every <c>1.0</c> field is unchanged, so consumers
    /// that ignore unknown properties need no change.
    /// </remarks>
    public string SchemaVersion { get; init; } = "1.1";

    /// <summary>
    /// Gets the UTC timestamp when the report was created.
    /// </summary>
    public DateTimeOffset Timestamp { get; init; }

    /// <summary>
    /// Gets memory metrics.
    /// </summary>
    public MemSentinelMemoryMetrics Memory { get; init; } = new();

    /// <summary>
    /// Gets active suspects.
    /// </summary>
    public IReadOnlyList<MemSentinelSuspectReport> ActiveSuspects { get; init; } = [];

    /// <summary>
    /// Gets recent alerts.
    /// </summary>
    public IReadOnlyList<MemSentinelAlertReport> RecentAlerts { get; init; } = [];

    /// <summary>
    /// Gets the correlated incidents (schema 1.1), ordered by last seen descending.
    /// </summary>
    public IReadOnlyList<MemSentinelIncidentReport> Incidents { get; init; } = [];
}

/// <summary>
/// Represents process memory metrics.
/// </summary>
public sealed class MemSentinelMemoryMetrics {
    /// <summary>
    /// Gets the total managed memory in bytes.
    /// </summary>
    public long GcTotalMemoryBytes { get; init; }

    /// <summary>
    /// Gets Gen0 collection count.
    /// </summary>
    public int Gen0Collections { get; init; }

    /// <summary>
    /// Gets Gen1 collection count.
    /// </summary>
    public int Gen1Collections { get; init; }

    /// <summary>
    /// Gets Gen2 collection count.
    /// </summary>
    public int Gen2Collections { get; init; }
}

/// <summary>
/// Represents an active suspect summary.
/// </summary>
public sealed class MemSentinelSuspectReport {
    /// <summary>
    /// Gets the target name.
    /// </summary>
    public string TargetName { get; init; } = string.Empty;

    /// <summary>
    /// Gets the latest severity.
    /// </summary>
    public string Severity { get; init; } = string.Empty;

    /// <summary>
    /// Gets the latest category.
    /// </summary>
    public string Category { get; init; } = string.Empty;

    /// <summary>
    /// Gets the number of alerts observed for this target.
    /// </summary>
    public int AlertCount { get; init; }

    /// <summary>
    /// Gets the latest alert timestamp.
    /// </summary>
    public DateTimeOffset LastSeen { get; init; }

    /// <summary>
    /// Gets the retained bytes attributed to the suspect target by dominator analysis.
    /// </summary>
    /// <remarks>
    /// Zero until an analysis flow (offline dump analysis, CLI) populates it; the in-process
    /// endpoint never takes heap snapshots automatically. See <see cref="RetainedBytesApproximate"/>
    /// for how the value was produced.
    /// </remarks>
    public long RetainedBytes { get; init; }

    /// <summary>
    /// Gets a value indicating whether <see cref="RetainedBytes"/> is a labeled approximation.
    /// </summary>
    /// <remarks>
    /// <see langword="false"/> means exact dominators; <see langword="true"/> means shallow
    /// object-size sums after a budget was exceeded. The schema notes the method so consumers
    /// never mistake one for the other.
    /// </remarks>
    public bool RetainedBytesApproximate { get; init; }
}

/// <summary>
/// Represents a correlated incident in the report (schema 1.1).
/// </summary>
public sealed class MemSentinelIncidentReport {
    /// <summary>
    /// Gets the incident identity (the alert target name).
    /// </summary>
    public string Identity { get; init; } = string.Empty;

    /// <summary>
    /// Gets the earliest alert timestamp in the incident.
    /// </summary>
    public DateTimeOffset FirstSeen { get; init; }

    /// <summary>
    /// Gets the latest alert timestamp in the incident.
    /// </summary>
    public DateTimeOffset LastSeen { get; init; }

    /// <summary>
    /// Gets the number of alerts correlated into the incident.
    /// </summary>
    public int AlertCount { get; init; }

    /// <summary>
    /// Gets the alert rate per minute over the incident span (one-minute floor).
    /// </summary>
    public double RatePerMinute { get; init; }

    /// <summary>
    /// Gets the severity of the latest alert.
    /// </summary>
    public string Severity { get; init; } = string.Empty;

    /// <summary>
    /// Gets the category of the latest alert.
    /// </summary>
    public string Category { get; init; } = string.Empty;

    /// <summary>
    /// Gets the description of the latest alert.
    /// </summary>
    public string LatestDescription { get; init; } = string.Empty;

    /// <summary>
    /// Gets the retention path of the latest alert that carried one.
    /// </summary>
    public string? RetentionPath { get; init; }
}

/// <summary>
/// Represents an alert in the report.
/// </summary>
public sealed class MemSentinelAlertReport {
    /// <summary>
    /// Gets the alert timestamp.
    /// </summary>
    public DateTimeOffset Timestamp { get; init; }

    /// <summary>
    /// Gets the severity.
    /// </summary>
    public string Severity { get; init; } = string.Empty;

    /// <summary>
    /// Gets the category.
    /// </summary>
    public string Category { get; init; } = string.Empty;

    /// <summary>
    /// Gets the target name.
    /// </summary>
    public string TargetName { get; init; } = string.Empty;

    /// <summary>
    /// Gets the description.
    /// </summary>
    public string Description { get; init; } = string.Empty;

    /// <summary>
    /// Gets the optional retention path.
    /// </summary>
    public string? RetentionPath { get; init; }
}
