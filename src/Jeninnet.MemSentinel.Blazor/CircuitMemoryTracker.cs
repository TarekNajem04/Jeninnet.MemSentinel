//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Blazor;

/// <summary>
/// Tracks Blazor circuit lifetime and reports leaks when a circuit closes.
/// </summary>
/// <remarks>
/// Initializes a new instance of the <see cref="CircuitMemoryTracker"/> class.
/// </remarks>
/// <param name="watcher">Component lifecycle watcher.</param>
/// <param name="sink">Alert sink.</param>
/// <exception cref="ArgumentNullException"><paramref name="watcher"/> or <paramref name="sink"/> is <see langword="null"/>.</exception>
public sealed class CircuitMemoryTracker(ComponentLifecycleWatcher watcher, IAlertSink sink) : CircuitHandler {
    private readonly ComponentLifecycleWatcher _watcher = watcher ?? throw new ArgumentNullException(nameof(watcher));
    private readonly IAlertSink _sink = sink ?? throw new ArgumentNullException(nameof(sink));
#if NET9_0_OR_GREATER
    private readonly Lock _gate = new();
#else
    private readonly object _gate = new();
#endif
    private readonly HashSet<string> _openCircuits = [with(StringComparer.Ordinal)];

    /// <inheritdoc />
    public override Task OnCircuitOpenedAsync(Circuit circuit, CancellationToken cancellationToken) {
        ArgumentNullException.ThrowIfNull(circuit);
        TrackCircuitOpened(circuit.Id);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public override Task OnCircuitClosedAsync(Circuit circuit, CancellationToken cancellationToken) {
        ArgumentNullException.ThrowIfNull(circuit);
        TrackCircuitClosed(circuit.Id);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Records a circuit as opened.
    /// </summary>
    /// <param name="circuitId">Circuit identifier.</param>
    /// <exception cref="ArgumentException"><paramref name="circuitId"/> is null or whitespace.</exception>
    public void TrackCircuitOpened(string circuitId) {
        ArgumentException.ThrowIfNullOrWhiteSpace(circuitId);
        lock(_gate) {
            _openCircuits.Add(circuitId);
        }
    }

    /// <summary>
    /// Records a circuit close and publishes alerts for undisposed tracked subscriptions.
    /// </summary>
    /// <param name="circuitId">Circuit identifier.</param>
    /// <exception cref="ArgumentException"><paramref name="circuitId"/> is null or whitespace.</exception>
    public void TrackCircuitClosed(string circuitId) {
        ArgumentException.ThrowIfNullOrWhiteSpace(circuitId);

        bool wasOpen;
        lock(_gate) {
            wasOpen = _openCircuits.Remove(circuitId);
        }

        if(!wasOpen) {
            // Closing a circuit this tracker never saw open (handler registered mid-circuit):
            // there is no tracked lifetime to verify.
            return;
        }

        var undisposed = _watcher.DrainUndisposed(circuitId);
        for(var i = 0; i < undisposed.Count; i++) {
            _sink.Publish(new MemoryAlert(
                DateTimeOffset.UtcNow,
                LeakSeverity.Warning,
                LeakCategory.EventSubscription,
                "BlazorCircuit:" + circuitId,
                "Undisposed subscription/timer after circuit close: " + undisposed[i] + "."));
        }
    }
}
