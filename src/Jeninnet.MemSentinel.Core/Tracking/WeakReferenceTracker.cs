//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Tracking;

/// <summary>
/// Tracks objects using weak references so the watchdog never keeps targets alive.
/// </summary>
public sealed class WeakReferenceTracker {
    private readonly ConcurrentQueue<TrackedObjectEntry> _pending;
    private readonly List<TrackedObjectEntry> _active;
#if NET9_0_OR_GREATER
    private readonly Lock _sync;
#else
    private readonly object _sync;
#endif
    private readonly int _capacity;
    private int _registeredCount;

    /// <summary>
    /// Initializes a new instance of the <see cref="WeakReferenceTracker"/> class.
    /// </summary>
    /// <param name="capacity">The maximum number of active tracked entries.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="capacity"/> is less than or equal to zero.</exception>
    public WeakReferenceTracker(int capacity = 10_000) {
        if(capacity <= 0) {
            throw new ArgumentOutOfRangeException(nameof(capacity), capacity, "Capacity must be greater than zero.");
        }

#if NET9_0_OR_GREATER
        _pending = new ConcurrentQueue<TrackedObjectEntry>();
        _active = [];
        _sync = new Lock();
        _capacity = capacity;
#else
        _pending = new ConcurrentQueue<TrackedObjectEntry>();
        _active = [];
        _sync = new object();
        _capacity = capacity;
#endif
    }

    /// <summary>
    /// Gets the number of active tracked entries.
    /// </summary>
    public int ActiveCount {
        get {
            lock(_sync) {
                return _active.Count;
            }
        }
    }

    /// <summary>
    /// Gets the number of pending entries waiting to be drained.
    /// </summary>
    public int PendingCount => _pending.Count;

    /// <summary>
    /// Registers an object for tracking.
    /// </summary>
    /// <param name="target">The object to track.</param>
    /// <param name="tag">An optional diagnostic tag.</param>
    /// <param name="maxSurvivedGen2Collections">The maximum allowed Gen2 survivals before alerting.</param>
    /// <returns><see langword="true"/> when the target was accepted; otherwise <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="target"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxSurvivedGen2Collections"/> is less than or equal to zero.</exception>
    public bool Register(object target, string? tag = null, int maxSurvivedGen2Collections = 2) {
        if(target is null) {
            throw new ArgumentNullException(nameof(target));
        }

        if(maxSurvivedGen2Collections <= 0) {
            throw new ArgumentOutOfRangeException(nameof(maxSurvivedGen2Collections), maxSurvivedGen2Collections, "Max survived Gen2 collections must be greater than zero.");
        }

        if(!TryReserveSlot()) {
            return false;
        }

        var entry = new TrackedObjectEntry(
            new WeakReference<object>(target),
            target.GetType().FullName ?? target.GetType().Name,
            tag,
            DateTimeOffset.UtcNow,
            maxSurvivedGen2Collections,
            GC.CollectionCount(2));

        _pending.Enqueue(entry);
        return true;
    }

    /// <summary>
    /// Moves pending registrations into the active tracking list.
    /// </summary>
    /// <returns>The number of entries drained.</returns>
    public int DrainPending() {
        var drained = 0;

        lock(_sync) {
            while(_pending.TryDequeue(out var entry)) {
                _active.Add(entry);
                drained++;
            }
        }

        return drained;
    }

    /// <summary>
    /// Removes entries whose targets have been garbage collected.
    /// </summary>
    /// <returns>The number of removed entries.</returns>
    public int PruneDead() {
        var removed = 0;

        lock(_sync) {
            for(var i = _active.Count - 1; i >= 0; i--) {
                if(!_active[i].Reference.TryGetTarget(out _)) {
                    _active.RemoveAt(i);
                    Interlocked.Decrement(ref _registeredCount);
                    removed++;
                }
            }
        }

        return removed;
    }

    /// <summary>
    /// Returns a snapshot of active entries.
    /// </summary>
    /// <returns>A copy of the active entries.</returns>
    public TrackedObjectEntry[] Snapshot() {
        lock(_sync) {
            return [.. _active];
        }
    }

    /// <summary>
    /// Reserves one of the bounded slots with a CAS loop so concurrent registrations
    /// cannot exceed the capacity (check-then-act would).
    /// </summary>
    private bool TryReserveSlot() {
        while(true) {
            var current = Volatile.Read(ref _registeredCount);
            if(current >= _capacity) {
                return false;
            }

            if(Interlocked.CompareExchange(ref _registeredCount, current + 1, current) == current) {
                return true;
            }
        }
    }
}
