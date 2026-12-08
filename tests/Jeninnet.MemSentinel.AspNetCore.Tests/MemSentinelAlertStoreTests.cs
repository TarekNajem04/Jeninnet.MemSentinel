//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.AspNetCore.Tests;

/// <summary>
/// Tests for the bounded alert store and its incident correlation wiring.
/// </summary>
[TestClass]
public sealed class MemSentinelAlertStoreTests {
    /// <summary>
    /// The store bounds incidents with the configured cap and keeps the most recent target.
    /// </summary>
    [TestMethod]
    public void StoreBoundsIncidentsAndKeepsNewestTarget() {
        var store = new MemSentinelAlertStore(maxAlerts: 10, maxIncidents: 1);
        var now = DateTimeOffset.UtcNow;
        store.Publish(new MemoryAlert(now, LeakSeverity.Warning, LeakCategory.ObjectSurvival, "A", "first"));
        store.Publish(new MemoryAlert(now.AddMinutes(1), LeakSeverity.Warning, LeakCategory.ObjectSurvival, "B", "second"));

        var report = store.CreateReport();

        report.SchemaVersion.Should().Be("1.1");
        report.Incidents.Count.Should().Be(1);
        report.Incidents[0].Identity.Should().Be("B");
        report.Incidents[0].AlertCount.Should().Be(1);
    }

    /// <summary>
    /// Alerts beyond the alert cap still update their incident: incident state is independent of
    /// the recent-alert ring.
    /// </summary>
    [TestMethod]
    public void IncidentsOutliveTheRecentAlertRing() {
        var store = new MemSentinelAlertStore(maxAlerts: 1, maxIncidents: 10);
        var now = DateTimeOffset.UtcNow;
        store.Publish(new MemoryAlert(now, LeakSeverity.Warning, LeakCategory.ObjectSurvival, "A", "first"));
        store.Publish(new MemoryAlert(now.AddMinutes(1), LeakSeverity.Warning, LeakCategory.ObjectSurvival, "A", "second"));
        store.Publish(new MemoryAlert(now.AddMinutes(2), LeakSeverity.Warning, LeakCategory.ObjectSurvival, "A", "third"));

        var report = store.CreateReport();

        report.RecentAlerts.Count.Should().Be(1);
        report.RecentAlerts[0].Description.Should().Be("third");
        report.Incidents.Count.Should().Be(1);
        report.Incidents[0].AlertCount.Should().Be(3);
        report.Incidents[0].LatestDescription.Should().Be("third");
    }
}
