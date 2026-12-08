//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.AspNetCore.Tests;

/// <summary>
/// Tests for OpenTelemetry-compatible telemetry.
/// </summary>
[TestClass]
public sealed class TelemetryTests {
    /// <summary>
    /// Telemetry publishes memory, survival, and alert signals and activity output.
    /// </summary>
    [TestMethod]
    public void RecordAlertPublishesMetricsAndActivity() {
        var longMeasurements = new List<(string Instrument, long Value, string Severity, string Category)>();
        using var meterListener = new MeterListener();
        meterListener.InstrumentPublished = (instrument, listener) => {
            if(instrument.Meter.Name == MemSentinelTelemetry.MeterName) {
                listener.EnableMeasurementEvents(instrument);
            }
        };
        meterListener.SetMeasurementEventCallback<long>((instrument, measurement, tags, _) => {
            var severity = string.Empty;
            var category = string.Empty;
            foreach(var tag in tags) {
                if(tag.Key == "memsentinel.alert.severity") {
                    severity = tag.Value?.ToString() ?? string.Empty;
                } else if(tag.Key == "memsentinel.alert.category") {
                    category = tag.Value?.ToString() ?? string.Empty;
                }
            }

            longMeasurements.Add((instrument.Name, measurement, severity, category));
        });
        meterListener.Start();

        Activity? captured = null;
        using var activityListener = new ActivityListener {
            ShouldListenTo = source => source.Name == MemSentinelTelemetry.ActivitySourceName,
            Sample = (ref _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = activity => captured = activity,
        };
        ActivitySource.AddActivityListener(activityListener);

        var alert = new MemoryAlert(DateTimeOffset.UtcNow, LeakSeverity.Critical, LeakCategory.ObjectSurvival, "MyService", "Survived");
        MemSentinelTelemetry.RecordAlert(alert);
        meterListener.RecordObservableInstruments();

        longMeasurements.Any(static m => m.Instrument == "memsentinel.alerts.count" && m.Value == 1 && m.Severity == "Critical" && m.Category == "ObjectSurvival").Should().BeTrue();
        longMeasurements.Any(static m => m.Instrument == "memsentinel.object.survivals" && m.Value == 1).Should().BeTrue();
        longMeasurements.Any(static m => m.Instrument == "memsentinel.memory.heap.size").Should().BeTrue();
        longMeasurements.Any(static m => m.Instrument == "memsentinel.gc.collections.count").Should().BeTrue();
        (captured is not null).Should().BeTrue();
        captured!.OperationName.Should().Be("memsentinel.alert");
        captured.GetTagItem("memsentinel.alert.target_name")?.ToString().Should().Be("MyService");
    }
}
