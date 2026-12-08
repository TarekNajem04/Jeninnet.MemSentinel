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
    internal const double MinimumRateWindowMinutes = 1.0;

    internal AlertIncident(
        string identity,
        DateTimeOffset firstSeen,
        DateTimeOffset lastSeen,
        int alertCount,
        LeakSeverity severity,
        LeakCategory category,
        string latestDescription,
        string? retentionPath) {
        if(string.IsNullOrWhiteSpace(identity)) {
            throw new ArgumentException("Incident identity is required.", nameof(identity));
        }

        if(alertCount <= 0) {
            throw new ArgumentOutOfRangeException(nameof(alertCount), alertCount, "Alert count must be greater than zero.");
        }

        if(lastSeen < firstSeen) {
            throw new ArgumentOutOfRangeException(nameof(lastSeen), lastSeen, "Last seen must not precede first seen.");
        }

        Identity = identity;
        FirstSeen = firstSeen;
        LastSeen = lastSeen;
        AlertCount = alertCount;
        Severity = severity;
        Category = category;
        LatestDescription = latestDescription;
        RetentionPath = retentionPath;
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
    public double RatePerMinute => AlertCount / Math.Max(Duration.TotalMinutes, MinimumRateWindowMinutes);
}
