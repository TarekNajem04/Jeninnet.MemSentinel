//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.AspNetCore;

/// <summary>
/// OpenTelemetry-compatible instrumentation for MemSentinel using System.Diagnostics APIs.
/// </summary>
public static class MemSentinelTelemetry {
    /// <summary>
    /// Meter name.
    /// </summary>
    public const string MeterName = "Jeninnet.MemSentinel";

    /// <summary>
    /// Activity source name.
    /// </summary>
    public const string ActivitySourceName = "Jeninnet.MemSentinel";

    private static readonly Meter _meter = new(MeterName, "1.0.0");
    private static readonly Counter<long> _alertsCounter = _meter.CreateCounter<long>("memsentinel.alerts.count", unit: "{alert}", description: "Number of memory leak alerts emitted.");
    private static readonly Counter<long> _survivalsCounter = _meter.CreateCounter<long>("memsentinel.object.survivals", unit: "{object}", description: "Number of object survival leak signals.");

    static MemSentinelTelemetry() {
        _meter.CreateObservableGauge("memsentinel.memory.heap.size", static () => GC.GetTotalMemory(false), unit: "By", description: "Managed heap size in bytes.");
        _meter.CreateObservableCounter("memsentinel.gc.collections.count", static () => new[] {
            new Measurement<long>(GC.CollectionCount(0), new KeyValuePair<string, object?>("gc.generation", 0)),
            new Measurement<long>(GC.CollectionCount(1), new KeyValuePair<string, object?>("gc.generation", 1)),
            new Measurement<long>(GC.CollectionCount(2), new KeyValuePair<string, object?>("gc.generation", 2)),
        }, unit: "{collection}", description: "GC collection count by generation.");
    }

    /// <summary>
    /// Gets the activity source.
    /// </summary>
    public static ActivitySource ActivitySource { get; } = new(ActivitySourceName, "1.0.0");

    /// <summary>
    /// Records an alert.
    /// </summary>
    /// <param name="alert">The alert.</param>
    /// <exception cref="ArgumentNullException"><paramref name="alert"/> is <see langword="null"/>.</exception>
    public static void RecordAlert(MemoryAlert alert) {
        ArgumentNullException.ThrowIfNull(alert);

        var tags = new TagList {
            { "memsentinel.alert.severity", alert.Severity.ToString() },
            { "memsentinel.alert.category", alert.Category.ToString() },
        };
        _alertsCounter.Add(1, tags);

        if(alert.Category == LeakCategory.ObjectSurvival) {
            _survivalsCounter.Add(1, tags);
        }

        using var activity = ActivitySource.StartActivity("memsentinel.alert", ActivityKind.Internal);
        activity?.SetTag("memsentinel.alert.severity", alert.Severity.ToString())
                .SetTag("memsentinel.alert.category", alert.Category.ToString())
                .SetTag("memsentinel.alert.target_name", alert.TargetName)
                .SetTag("memsentinel.alert.description", alert.Description);
    }
}
