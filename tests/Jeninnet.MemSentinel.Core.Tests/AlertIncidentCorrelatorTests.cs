//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
using Jeninnet.MemSentinel.Core.Reporting;

namespace Jeninnet.MemSentinel.Core.Tests;

/// <summary>
/// Verifies incident correlation: grouping, ordering, rate, and bounded eviction.
/// </summary>
[TestClass]
public sealed class AlertIncidentCorrelatorTests {
    private static readonly DateTimeOffset Start = new(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);

    /// <summary>
    /// Repeated alerts for one target collapse into a single incident with correct aggregates.
    /// </summary>
    [TestMethod]
    public void RepeatedAlertsCollapseToOneIncident() {
        var correlator = new AlertIncidentCorrelator();
        correlator.Observe(CreateAlert("MyService", Start, LeakSeverity.Warning, "first"));
        correlator.Observe(CreateAlert("MyService", Start.AddMinutes(2), LeakSeverity.Critical, "second"));
        correlator.Observe(CreateAlert("MyService", Start.AddMinutes(4), LeakSeverity.Critical, "third"));

        var incidents = correlator.Snapshot();

        incidents.Count.Should().Be(1);
        incidents[0].Identity.Should().Be("MyService");
        incidents[0].AlertCount.Should().Be(3);
        incidents[0].FirstSeen.Should().Be(Start);
        incidents[0].LastSeen.Should().Be(Start.AddMinutes(4));
        incidents[0].RatePerMinute.Should().Be(0.75);
        incidents[0].Severity.Should().Be(LeakSeverity.Critical);
        incidents[0].LatestDescription.Should().Be("third");
    }

    /// <summary>
    /// Different targets produce different incidents.
    /// </summary>
    [TestMethod]
    public void DistinctTargetsAreSeparateIncidents() {
        var correlator = new AlertIncidentCorrelator();
        correlator.Observe(CreateAlert("A", Start));
        correlator.Observe(CreateAlert("B", Start));
        correlator.Count.Should().Be(2);
    }

    /// <summary>
    /// The cap evicts the least recently seen incident, not the first inserted.
    /// </summary>
    [TestMethod]
    public void CapEvictsLeastRecentlySeen() {
        var correlator = new AlertIncidentCorrelator(maxIncidents: 2);
        correlator.Observe(CreateAlert("A", Start));
        correlator.Observe(CreateAlert("B", Start.AddMinutes(1)));
        correlator.Observe(CreateAlert("A", Start.AddMinutes(2)));
        correlator.Observe(CreateAlert("C", Start.AddMinutes(3)));

        var identities = correlator.Snapshot().Select(static incident => incident.Identity).ToArray();

        identities.Length.Should().Be(2);
        identities.Should().Contain("A");
        identities.Should().Contain("C");
        identities.Should().NotContain("B");
    }

    /// <summary>
    /// Equal last-seen timestamps evict the ordinal-smallest identity for reproducibility.
    /// </summary>
    [TestMethod]
    public void EvictionTieBreaksOnOrdinalIdentity() {
        var correlator = new AlertIncidentCorrelator(maxIncidents: 2);
        correlator.Observe(CreateAlert("B", Start));
        correlator.Observe(CreateAlert("A", Start));
        correlator.Observe(CreateAlert("C", Start.AddMinutes(1)));

        var identities = correlator.Snapshot().Select(static incident => incident.Identity).ToArray();

        identities.Should().Contain("B");
        identities.Should().Contain("C");
        identities.Should().NotContain("A");
    }

    /// <summary>
    /// Out-of-order arrivals keep the true minimum and maximum timestamps.
    /// </summary>
    [TestMethod]
    public void OutOfOrderAlertsKeepMinimumAndMaximum() {
        var correlator = new AlertIncidentCorrelator();
        correlator.Observe(CreateAlert("A", Start.AddMinutes(5)));
        correlator.Observe(CreateAlert("A", Start));

        var incident = correlator.Snapshot()[0];

        incident.FirstSeen.Should().Be(Start);
        incident.LastSeen.Should().Be(Start.AddMinutes(5));
    }

    /// <summary>
    /// The rate uses a one-minute floor for bursts reported in the same instant.
    /// </summary>
    [TestMethod]
    public void RateUsesOneMinuteFloor() {
        var correlator = new AlertIncidentCorrelator();
        correlator.Observe(CreateAlert("A", Start));
        correlator.Observe(CreateAlert("A", Start.AddSeconds(10)));

        correlator.Snapshot()[0].RatePerMinute.Should().Be(2.0);
    }

    /// <summary>
    /// Snapshots are ordered by last seen descending, then identity.
    /// </summary>
    [TestMethod]
    public void SnapshotOrdersByLastSeenDescending() {
        var correlator = new AlertIncidentCorrelator();
        correlator.Observe(CreateAlert("Old", Start));
        correlator.Observe(CreateAlert("New", Start.AddMinutes(1)));

        var identities = correlator.Snapshot().Select(static incident => incident.Identity).ToArray();

        identities[0].Should().Be("New");
        identities[1].Should().Be("Old");
    }

    /// <summary>
    /// A newer alert without a retention path does not erase the last known one.
    /// </summary>
    [TestMethod]
    public void LatestRetentionPathSurvivesAlertsWithoutOne() {
        var correlator = new AlertIncidentCorrelator();
        correlator.Observe(CreateAlert("A", Start, retentionPath: "root -> A"));
        correlator.Observe(CreateAlert("A", Start.AddMinutes(1)));

        correlator.Snapshot()[0].RetentionPath.Should().Be("root -> A");
    }

    /// <summary>
    /// Null alerts are rejected at the boundary.
    /// </summary>
    [TestMethod]
    public void ObserveRejectsNull() {
        var correlator = new AlertIncidentCorrelator();
        ArgumentNullException? caught = null;
        try {
            correlator.Observe(null!);
        }
        catch(ArgumentNullException ex) {
            caught = ex;
        }

        caught.Should().NotBeNull();
        caught!.ParamName.Should().Be("alert");
    }

    /// <summary>
    /// Non-positive incident caps are rejected.
    /// </summary>
    [TestMethod]
    public void ConstructorRejectsNonPositiveCap() {
        ArgumentOutOfRangeException? caught = null;
        try {
            _ = new AlertIncidentCorrelator(0);
        }
        catch(ArgumentOutOfRangeException ex) {
            caught = ex;
        }

        caught.Should().NotBeNull();
    }

    private static MemoryAlert CreateAlert(
        string target,
        DateTimeOffset timestamp,
        LeakSeverity severity = LeakSeverity.Warning,
        string description = "survived",
        string? retentionPath = null) =>
        new(timestamp, severity, LeakCategory.ObjectSurvival, target, description, retentionPath);
}
