//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Reporting;

/// <summary>
/// Represents one correlated incident: repeated alerts for the same target.
/// </summary>
/// <remarks>
/// The incident identity is the alert target name. The rate is the alert count per minute over
/// the incident span, with a one-minute floor so a burst reported in the same instant still has
/// a finite, documented rate instead of a division by zero.
/// </remarks>
public sealed class AlertIncident {
    internal const double MINIMUM_RATE_WINDOW_MINUTES = 1.0;

    internal AlertIncident(IncidentSnapshot snapshot) {
        if(snapshot is null) {
            throw new ArgumentNullException(nameof(snapshot));
        }

        if(string.IsNullOrWhiteSpace(snapshot.Identity)) {
            throw new ArgumentException("Incident identity is required.", nameof(snapshot));
        }

        if(snapshot.AlertCount <= 0) {
            throw new ArgumentOutOfRangeException(nameof(snapshot), snapshot.AlertCount, "Alert count must be greater than zero.");
        }

        if(snapshot.LastSeen < snapshot.FirstSeen) {
            throw new ArgumentOutOfRangeException(nameof(snapshot), snapshot.LastSeen, "Last seen must not precede first seen.");
        }

        Identity = snapshot.Identity;
        FirstSeen = snapshot.FirstSeen;
        LastSeen = snapshot.LastSeen;
        AlertCount = snapshot.AlertCount;
        Severity = snapshot.Severity;
        Category = snapshot.Category;
        LatestDescription = snapshot.LatestDescription;
        RetentionPath = snapshot.RetentionPath;
    }

    /// <summary>
    /// Gets the incident identity (the alert target name).
    /// </summary>
    public string Identity { get; }

    /// <summary>
    /// Gets the earliest alert timestamp in the incident.
    /// </summary>
    public DateTimeOffset FirstSeen { get; }

    /// <summary>
    /// Gets the latest alert timestamp in the incident.
    /// </summary>
    public DateTimeOffset LastSeen { get; }

    /// <summary>
    /// Gets the number of alerts correlated into the incident.
    /// </summary>
    public int AlertCount { get; }

    /// <summary>
    /// Gets the severity of the latest alert.
    /// </summary>
    public LeakSeverity Severity { get; }

    /// <summary>
    /// Gets the category of the latest alert.
    /// </summary>
    public LeakCategory Category { get; }

    /// <summary>
    /// Gets the description of the latest alert.
    /// </summary>
    public string LatestDescription { get; }

    /// <summary>
    /// Gets the retention path of the latest alert that carried one.
    /// </summary>
    public string? RetentionPath { get; }

    /// <summary>
    /// Gets the incident duration (<see cref="LastSeen"/> minus <see cref="FirstSeen"/>).
    /// </summary>
    public TimeSpan Duration => LastSeen - FirstSeen;

    /// <summary>
    /// Gets the alert rate per minute over the incident span, with a one-minute floor.
    /// </summary>
    public double RatePerMinute => AlertCount / Math.Max(Duration.TotalMinutes, MINIMUM_RATE_WINDOW_MINUTES);
}

/// <summary>
/// Immutable incident data transferred from the correlator state to the snapshot.
/// </summary>
/// <remarks>
/// A single parameter object keeps the <see cref="AlertIncident"/> constructor within the
/// analyzer parameter budget as the incident schema grows.
/// </remarks>
/// <param name="Identity">The incident identity (the alert target name).</param>
/// <param name="FirstSeen">The earliest alert timestamp in the incident.</param>
/// <param name="LastSeen">The latest alert timestamp in the incident.</param>
/// <param name="AlertCount">The number of correlated alerts.</param>
/// <param name="Severity">The severity of the latest alert.</param>
/// <param name="Category">The category of the latest alert.</param>
/// <param name="LatestDescription">The description of the latest alert.</param>
/// <param name="RetentionPath">The retention path of the latest alert that carried one.</param>
internal sealed record IncidentSnapshot(
    string Identity,
    DateTimeOffset FirstSeen,
    DateTimeOffset LastSeen,
    int AlertCount,
    LeakSeverity Severity,
    LeakCategory Category,
    string LatestDescription,
    string? RetentionPath);
