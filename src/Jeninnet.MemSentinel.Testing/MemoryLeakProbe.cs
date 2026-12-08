//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Testing;

/// <summary>
/// Tracks objects through weak references and decides, after full collections, which ones leaked.
/// </summary>
/// <remarks>
/// The probe deliberately holds no strong reference to a tracked object, so it can never be the
/// reason an object survives. A snapshot forces full blocking collections, prunes collected
/// entries, and reports the survivors. This type has no test-framework dependency; the MSTest
/// assertion entry points live in <c>Jeninnet.MemSentinel.Testing.MSTest</c>.
/// </remarks>
public sealed class MemoryLeakProbe {
    private readonly WeakReferenceTracker _tracker;
    private readonly MemoryProbeOptions _options;
    private MemoryTraffic _lastTraffic;

    /// <summary>
    /// Initializes a new instance of the <see cref="MemoryLeakProbe"/> class.
    /// </summary>
    /// <param name="options">Probe options; defaults are used when <see langword="null"/>.</param>
    /// <exception cref="ArgumentOutOfRangeException">An option is invalid.</exception>
    public MemoryLeakProbe(MemoryProbeOptions? options = null) {
        _options = options?.Clone() ?? new MemoryProbeOptions();
        _options.Validate();
        _tracker = new WeakReferenceTracker(_options.Capacity);
        _lastTraffic = MemoryTraffic.Capture();
    }

    /// <summary>
    /// Gets the total number of objects tracked, including ones already collected.
    /// </summary>
    public int TrackedCount { get; private set; }

    /// <summary>
    /// Gets the last captured snapshot, or <see langword="null"/> before the first capture.
    /// </summary>
    public MemorySnapshot? LastSnapshot { get; private set; }

    /// <summary>
    /// Registers an object for weak tracking.
    /// </summary>
    /// <param name="target">The object to track. The probe does not keep it alive.</param>
    /// <param name="tag">An optional diagnostic tag included in snapshots.</param>
    /// <exception cref="ArgumentNullException"><paramref name="target"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The probe capacity is exhausted.</exception>
    public void Track(object target, string? tag = null) {
        ArgumentNullException.ThrowIfNull(target);

        if(!_tracker.Register(target, tag)) {
            throw new InvalidOperationException(
                "The memory probe capacity of " + _options.Capacity.ToString(CultureInfo.InvariantCulture) + " tracked objects is exhausted.");
        }

        TrackedCount++;
    }

    /// <summary>
    /// Forces full collections and captures the surviving tracked objects.
    /// </summary>
    /// <returns>The captured snapshot; it also becomes <see cref="LastSnapshot"/>.</returns>
    public MemorySnapshot Capture() {
        _tracker.DrainPending();
        for(var round = 0; round < _options.CollectionRounds; round++) {
            CollectFull();
        }

        _tracker.PruneDead();
        var survivors = _tracker.Snapshot();
        var gen2Count = GC.CollectionCount(2);
        var leaked = new List<LeakedObject>(survivors.Length);
        foreach(var entry in survivors) {
            leaked.Add(new LeakedObject(entry.TypeName, entry.Tag, gen2Count - entry.InitialGen2Count));
        }

        leaked.Sort(static (left, right) => {
            var byType = string.CompareOrdinal(left.TypeName, right.TypeName);
            return byType != 0 ? byType : string.CompareOrdinal(left.Tag, right.Tag);
        });

        var counters = MemoryTraffic.Capture();
        var snapshot = new MemorySnapshot(DateTimeOffset.UtcNow, TrackedCount, leaked, counters.Delta(_lastTraffic));
        _lastTraffic = counters;
        LastSnapshot = snapshot;
        return snapshot;
    }

    private static void CollectFull() {
#pragma warning disable S1215 // Forcing a full collection is the point of a leak assertion; nothing else can distinguish a leak from garbage.
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true, compacting: false);
        GC.WaitForPendingFinalizers();
#pragma warning restore S1215
    }
}
