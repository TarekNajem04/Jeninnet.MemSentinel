//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.AspNetCore;

/// <summary>
/// Alert sink decorator that records OpenTelemetry-compatible telemetry.
/// </summary>
/// <param name="inner">Inner sink.</param>
internal sealed class MemSentinelTelemetryAlertSink(IAlertSink inner) : IAlertSink {
    private readonly IAlertSink _inner = inner ?? throw new ArgumentNullException(nameof(inner));

    /// <inheritdoc />
    public void Publish(MemoryAlert alert) {
        _inner.Publish(alert);
        MemSentinelTelemetry.RecordAlert(alert);
    }
}
