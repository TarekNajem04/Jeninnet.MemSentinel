//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Engine;

/// <summary>
/// Default in-process watchdog engine that tracks objects with weak references and emits Gen2 survival alerts.
/// </summary>
public sealed class CoreSentinelEngine : IMemSentinel, IAsyncDisposable {
    private readonly Channel<TrackedObjectEntry> _channel;
    private readonly List<TrackedObjectEntry> _active;
    private readonly IAlertSink _sink;
    private readonly MemSentinelOptions _options;
    private readonly ILeakHeuristicEvaluator[] _heuristics;
    private readonly IRetentionPathResolver? _retentionPathResolver;
    private readonly CancellationTokenSource _cts;
    private readonly Task _loop;
    private readonly TimeSpan _pollInterval;
    private readonly int _initialGen2Count;
    private readonly Func<bool>? _isEnabled;
    private int _droppedEntries;
    private int _disposeState;

    /// <summary>
    /// Initializes a new instance of the <see cref="CoreSentinelEngine"/> class.
    /// </summary>
    /// <param name="sink">The alert sink.</param>
    /// <param name="options">The engine options. When <see langword="null"/>, defaults are used.</param>
    /// <param name="retentionPathResolver">Optional on-demand retention path resolver (invoked only for critical alerts).</param>
    /// <param name="isEnabled">
    /// Optional live enable predicate consulted on every watch and monitor iteration. Hosts that bind
    /// configuration pass <c>() =&gt; monitor.CurrentValue.Enabled</c> so reloads pause the engine;
    /// when <see langword="null"/>, the cloned <see cref="MemSentinelOptions.Enabled"/> value applies.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="sink"/> is <see langword="null"/>.</exception>
    public CoreSentinelEngine(IAlertSink sink, MemSentinelOptions? options = null, IRetentionPathResolver? retentionPathResolver = null, Func<bool>? isEnabled = null)
        : this(sink, options, retentionPathResolver, isEnabled, true, TimeSpan.FromSeconds(1)) {
    }

    internal CoreSentinelEngine(IAlertSink sink, MemSentinelOptions? options, bool startMonitoringLoop)
        : this(sink, options, null, null, startMonitoringLoop, TimeSpan.FromSeconds(1)) {
    }

    internal CoreSentinelEngine(IAlertSink sink, MemSentinelOptions? options, bool startMonitoringLoop, TimeSpan pollInterval)
        : this(sink, options, null, null, startMonitoringLoop, pollInterval) {
    }

    internal CoreSentinelEngine(IAlertSink sink, MemSentinelOptions? options, IRetentionPathResolver? retentionPathResolver, bool startMonitoringLoop, TimeSpan pollInterval)
        : this(sink, options, retentionPathResolver, null, startMonitoringLoop, pollInterval) {
    }

    internal CoreSentinelEngine(IAlertSink sink, MemSentinelOptions? options, IRetentionPathResolver? retentionPathResolver, Func<bool>? isEnabled, bool startMonitoringLoop, TimeSpan pollInterval) {
        if(sink is null) {
            throw new ArgumentNullException(nameof(sink));
        }

        _sink = sink;
        _options = options?.Clone() ?? new MemSentinelOptions();
        _options.Validate();
        _heuristics = [.. _options.Heuristics];
        _retentionPathResolver = retentionPathResolver;
        _isEnabled = isEnabled;
        _pollInterval = pollInterval;

        // Captured before the loop task starts: a Gen2 collection between construction and the
        // first loop iteration must still be evaluated, not mistaken for the initial state.
        _initialGen2Count = GC.CollectionCount(2);

        _channel = Channel.CreateBounded<TrackedObjectEntry>(new BoundedChannelOptions(_options.ChannelCapacity) {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true,
            SingleWriter = false,
        });
        _active = [];
        _cts = new CancellationTokenSource();
        _loop = startMonitoringLoop
            ? Task.Run(() => MonitorLoopAsync(_cts.Token), _cts.Token)
            : Task.CompletedTask;
    }

    /// <inheritdoc />
    public void Watch(object target, string? tag = null, int? maxSurvivedGen2Collections = null) {
        if(target is null) {
            throw new ArgumentNullException(nameof(target));
        }

        // Argument validation never depends on runtime configuration (McConnell): a bad
        // threshold is a caller error even while the engine is disabled.
        var threshold = maxSurvivedGen2Collections ?? _options.MaxSurvivedGen2Collections;
        if(threshold <= 0) {
            throw new ArgumentOutOfRangeException(nameof(maxSurvivedGen2Collections), threshold, "Max survived Gen2 collections must be greater than zero.");
        }

        if(!IsEnabledNow() || Volatile.Read(ref _disposeState) != 0) {
            return;
        }

        var entry = new TrackedObjectEntry(
            new WeakReference<object>(target),
            target.GetType().FullName ?? target.GetType().Name,
            tag,
            DateTimeOffset.UtcNow,
            threshold,
            GC.CollectionCount(2));

        _channel.Writer.TryWrite(entry);
    }

    /// <summary>
    /// Evaluates active tracked entries against the current Gen2 collection count.
    /// </summary>
    /// <param name="currentGen2Count">The current Gen2 collection count.</param>
    /// <returns>The number of alerts emitted.</returns>
    internal int EvaluateSurvivors(int currentGen2Count) {
        var alerts = 0;

        for(var i = _active.Count - 1; i >= 0; i--) {
            var entry = _active[i];

            if(!entry.Reference.TryGetTarget(out var target)) {
                _active.RemoveAt(i);
                continue;
            }

            var alert = ObjectSurvivalHeuristic.Evaluate(entry, currentGen2Count)
                ?? EvaluateCustomHeuristics(entry, target, currentGen2Count);
            if(alert is null) {
                continue;
            }

            if(alert.Severity == LeakSeverity.Critical && _retentionPathResolver is not null) {
                alert = EnrichWithRetentionPath(alert, target);
            }

            PublishSafe(alert);
            _active.RemoveAt(i);
            alerts++;
        }

        return alerts;
    }

    /// <summary>
    /// Gets the number of active tracking entries dropped because the active list was full.
    /// </summary>
    public int DroppedEntries => Volatile.Read(ref _droppedEntries);

    internal int DrainPending() {
        var count = 0;
        while(_channel.Reader.TryRead(out var entry)) {
            _active.Add(entry);
            count++;
        }

        // The pending channel is bounded, but the active list lives until targets die or
        // alert. Under a high watch rate with rare Gen2 collections it would grow without
        // limit, so it is capped too: drop the oldest observations and expose the count.
        var overflow = _active.Count - _options.MaxActiveEntries;
        if(overflow > 0) {
            _active.RemoveRange(0, overflow);
            Interlocked.Add(ref _droppedEntries, overflow);
        }

        return count;
    }

    /// <summary>
    /// Runs the registered user heuristics in order and returns the first alert, if any.
    /// </summary>
    /// <param name="entry">The surviving tracked entry.</param>
    /// <param name="target">The live target object, borrowed for the call.</param>
    /// <param name="currentGen2Count">The Gen2 collection count of this evaluation round.</param>
    /// <returns>The first alert produced, or <see langword="null"/> when every heuristic declined.</returns>
    private MemoryAlert? EvaluateCustomHeuristics(TrackedObjectEntry entry, object target, int currentGen2Count) {
        if(_heuristics.Length == 0) {
            return null;
        }

        var context = new LeakEvaluationContext(entry, target, currentGen2Count);
        foreach(var heuristic in _heuristics) {
            var alert = EvaluateHeuristicSafe(heuristic, context);
            if(alert is not null) {
                return alert;
            }
        }

        return null;
    }

    private static MemoryAlert? EvaluateHeuristicSafe(ILeakHeuristicEvaluator heuristic, LeakEvaluationContext context) {
        try {
            return heuristic.Evaluate(context);
        }
#pragma warning disable CA1031, RCS1075 // User heuristic failures are isolated by design; the watchdog must not crash the monitored application.
        catch(Exception) {
            return null;
        }
#pragma warning restore CA1031, RCS1075
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync() {
        if(Interlocked.Exchange(ref _disposeState, 1) != 0) {
            return;
        }

#if NET8_0_OR_GREATER
        await _cts.CancelAsync().ConfigureAwait(false);
#else
        _cts.Cancel();
#endif
        _channel.Writer.TryComplete();

        try {
            await _loop.ConfigureAwait(false);
        }
        catch(OperationCanceledException) {
            // Expected during shutdown.
        }

        _cts.Dispose();
    }

    private async Task MonitorLoopAsync(CancellationToken cancellationToken) {
        var lastCheckedGen2 = _initialGen2Count;

        while(!cancellationToken.IsCancellationRequested) {
            if(IsEnabledNow()) {
                DrainPending();

                var currentGen2 = GC.CollectionCount(2);
                if(currentGen2 > lastCheckedGen2) {
                    lastCheckedGen2 = currentGen2;
                    EvaluateSurvivors(currentGen2);
                }
            } else {
                // A paused engine observes nothing; keep the count current so resume does not
                // replay collections that happened during the pause.
                lastCheckedGen2 = GC.CollectionCount(2);
            }

            try {
                await Task.Delay(_pollInterval, cancellationToken).ConfigureAwait(false);
            }
            catch(OperationCanceledException) when(cancellationToken.IsCancellationRequested) {
                break;
            }
        }

        DrainPending();
    }

    /// <summary>
    /// Reads the live enable predicate, isolating host-supplied failures.
    /// </summary>
    /// <returns>The current enabled state; the cloned option value when no predicate is supplied or it fails.</returns>
    private bool IsEnabledNow() {
        if(_isEnabled is null) {
            return _options.Enabled;
        }

        try {
            return _isEnabled();
        }
#pragma warning disable CA1031, RCS1075 // The enable predicate is host-supplied; its failure must not crash the watchdog.
        catch(Exception) {
            return _options.Enabled;
        }
#pragma warning restore CA1031, RCS1075
    }

    /// <summary>
    /// Resolves a retention path on explicit user request.
    /// </summary>
    /// <param name="target">The target object.</param>
    /// <returns>A retention path, or <see langword="null"/> when unavailable.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="target"/> is <see langword="null"/>.</exception>
    public string? ResolveRetentionPath(object target) {
        if(target is null) {
            throw new ArgumentNullException(nameof(target));
        }

        return _retentionPathResolver switch {
            null => null,
            _ => _retentionPathResolver.ResolveRetainingPath(target)
        };
    }

    private MemoryAlert EnrichWithRetentionPath(MemoryAlert alert, object target) {
        try {
            var retentionPath = _retentionPathResolver!.ResolveRetainingPath(target);
            if(string.IsNullOrWhiteSpace(retentionPath)) {
                return alert;
            }

            return new MemoryAlert(
                alert.Timestamp,
                alert.Severity,
                alert.Category,
                alert.TargetName,
                alert.Description,
                retentionPath);
        }
#pragma warning disable CA1031, RCS1075 // Resolver failures are isolated by design; alerting must continue.
        catch(Exception) {
            return alert;
        }
#pragma warning restore CA1031, RCS1075
    }

    private void PublishSafe(MemoryAlert alert) {
        try {
            _sink.Publish(alert);
        }
#pragma warning disable CA1031, RCS1075 // Sink failures are isolated by design; the watchdog must not crash the monitored application.
        catch(Exception) {
            // Intentionally swallowed: sink isolation is a constitutional invariant.
        }
#pragma warning restore CA1031, RCS1075
    }
}
