//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
using Jeninnet.MemSentinel.Core.Reporting;

namespace Jeninnet.MemSentinel.Core.Tests;

/// <summary>
/// Verifies incident snapshot validation and field exposure.
/// </summary>
[TestClass]
public sealed class AlertIncidentTests {
    private static readonly DateTimeOffset Start = new(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);

    /// <summary>
    /// A null snapshot is rejected at the boundary.
    /// </summary>
    [TestMethod]
    public void IncidentRejectsNullSnapshot() {
        ArgumentNullException? caught = null;
        try {
            _ = new AlertIncident(null!);
        }
        catch(ArgumentNullException ex) {
            caught = ex;
        }

        caught.Should().NotBeNull();
        caught!.ParamName.Should().Be("snapshot");
    }

    /// <summary>
    /// A blank identity is rejected: incidents are keyed by target name.
    /// </summary>
    [TestMethod]
    public void IncidentRejectsBlankIdentity() {
        ArgumentException? caught = null;
        try {
            _ = new AlertIncident(new IncidentSnapshot("  ", Start, Start, 1, LeakSeverity.Warning, LeakCategory.ObjectSurvival, "d", null));
        }
        catch(ArgumentException ex) {
            caught = ex;
        }

        caught.Should().NotBeNull();
    }

    /// <summary>
    /// A non-positive alert count is rejected.
    /// </summary>
    [TestMethod]
    public void IncidentRejectsNonPositiveCount() {
        ArgumentOutOfRangeException? caught = null;
        try {
            _ = new AlertIncident(new IncidentSnapshot("A", Start, Start, 0, LeakSeverity.Warning, LeakCategory.ObjectSurvival, "d", null));
        }
        catch(ArgumentOutOfRangeException ex) {
            caught = ex;
        }

        caught.Should().NotBeNull();
    }

    /// <summary>
    /// An inverted span is rejected: last seen must not precede first seen.
    /// </summary>
    [TestMethod]
    public void IncidentRejectsInvertedSpan() {
        ArgumentOutOfRangeException? caught = null;
        try {
            _ = new AlertIncident(new IncidentSnapshot("A", Start.AddMinutes(1), Start, 1, LeakSeverity.Warning, LeakCategory.ObjectSurvival, "d", null));
        }
        catch(ArgumentOutOfRangeException ex) {
            caught = ex;
        }

        caught.Should().NotBeNull();
    }

    /// <summary>
    /// Every snapshot field is exposed on the incident, including category and retention path.
    /// </summary>
    [TestMethod]
    public void IncidentExposesAllSnapshotFields() {
        var incident = new AlertIncident(
            new IncidentSnapshot("A", Start, Start.AddMinutes(3), 4, LeakSeverity.Critical, LeakCategory.EventSubscription, "desc", "root -> A"));

        incident.Identity.Should().Be("A");
        incident.FirstSeen.Should().Be(Start);
        incident.LastSeen.Should().Be(Start.AddMinutes(3));
        incident.AlertCount.Should().Be(4);
        incident.Severity.Should().Be(LeakSeverity.Critical);
        incident.Category.Should().Be(LeakCategory.EventSubscription);
        incident.LatestDescription.Should().Be("desc");
        incident.RetentionPath.Should().Be("root -> A");
        incident.Duration.Should().Be(TimeSpan.FromMinutes(3));
    }
}
