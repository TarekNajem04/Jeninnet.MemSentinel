//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Hosting;

/// <summary>
/// Detects background worker loops that retain captured state across many iterations.
/// </summary>
/// <remarks>
/// Initializes a new instance of the <see cref="WorkerLoopWatchdog"/> class.
/// </remarks>
/// <param name="sink">Alert sink.</param>
/// <exception cref="ArgumentNullException"><paramref name="sink"/> is <see langword="null"/>.</exception>
public sealed class WorkerLoopWatchdog(IAlertSink sink) {
    private readonly IAlertSink _sink = sink ?? throw new ArgumentNullException(nameof(sink));
#if NET9_0_OR_GREATER
    private readonly Lock _gate = new();
#else
    private readonly object _gate = new();
#endif
    private readonly Dictionary<string, LoopState> _loops = [with(StringComparer.Ordinal)];

    /// <summary>
    /// Observes a loop iteration and optional captured state object.
    /// </summary>
    /// <param name="workerName">Worker name.</param>
    /// <param name="capturedState">Captured state object to monitor (optional).</param>
    /// <param name="maxIterations">Maximum iterations before a surviving capture is reported.</param>
    /// <exception cref="ArgumentException"><paramref name="workerName"/> is null or whitespace.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxIterations"/> is zero or negative.</exception>
    public void ObserveIteration(string workerName, object? capturedState = null, int maxIterations = 100) {
        ArgumentException.ThrowIfNullOrWhiteSpace(workerName);
        if(maxIterations <= 0) {
            throw new ArgumentOutOfRangeException(nameof(maxIterations), maxIterations, "Max iterations must be greater than zero.");
        }

        MemoryAlert? alert = null;
        lock(_gate) {
            if(!_loops.TryGetValue(workerName, out var state)) {
                state = new LoopState();
                _loops[workerName] = state;
            }

            state.IterationCount++;
            if(capturedState is not null) {
                if(state.CapturedReference is null || !state.CapturedReference.TryGetTarget(out var existing) || !ReferenceEquals(existing, capturedState)) {
                    state.CapturedReference = new WeakReference<object>(capturedState);
                    state.CapturedIterationCount = 1;
                    state.Alerted = false;
                } else {
                    state.CapturedIterationCount++;
                }

                if(!state.Alerted && state.CapturedIterationCount >= maxIterations && state.CapturedReference.TryGetTarget(out _)) {
                    state.Alerted = true;
                    alert = new MemoryAlert(
                        DateTimeOffset.UtcNow,
                        LeakSeverity.Warning,
                        LeakCategory.ClosureCapture,
                        workerName,
                        "Background worker loop retained captured state for " + state.CapturedIterationCount + " iterations (threshold " + maxIterations + ").");
                }
            }
        }

        if(alert is not null) {
            _sink.Publish(alert);
        }
    }

    /// <summary>
    /// Gets the observed iteration count for a worker.
    /// </summary>
    /// <param name="workerName">Worker name.</param>
    /// <returns>Iteration count.</returns>
    public int GetIterationCount(string workerName) {
        ArgumentException.ThrowIfNullOrWhiteSpace(workerName);
        lock(_gate) {
            return _loops.TryGetValue(workerName, out var state) ? state.IterationCount : 0;
        }
    }

    private sealed class LoopState {
        public int IterationCount;
        public WeakReference<object>? CapturedReference;
        public int CapturedIterationCount;
        public bool Alerted;
    }
}
