//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Blazor;

/// <summary>
/// Tracks component subscriptions/timers and reports undisposed items when a circuit closes.
/// </summary>
public sealed class ComponentLifecycleWatcher {
#if NET9_0_OR_GREATER
    private readonly Lock _gate = new();
#else
    private readonly object _gate = new();
#endif
    private readonly Dictionary<string, List<TrackedSubscription>> _subscriptions = [with(StringComparer.Ordinal)];

    /// <summary>
    /// Tracks a disposable subscription/timer for a circuit.
    /// </summary>
    /// <param name="circuitId">Circuit identifier.</param>
    /// <param name="componentName">Component name.</param>
    /// <param name="subscriptionName">Subscription/timer name.</param>
    /// <param name="isDisposed">Probe returning <see langword="true"/> when disposed.</param>
    /// <exception cref="ArgumentException">A name argument is null or whitespace.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="isDisposed"/> is <see langword="null"/>.</exception>
    public void Track(string circuitId, string componentName, string subscriptionName, Func<bool> isDisposed) {
        ArgumentException.ThrowIfNullOrWhiteSpace(circuitId);
        ArgumentException.ThrowIfNullOrWhiteSpace(componentName);
        ArgumentException.ThrowIfNullOrWhiteSpace(subscriptionName);
        ArgumentNullException.ThrowIfNull(isDisposed);

        lock(_gate) {
            if(!_subscriptions.TryGetValue(circuitId, out var list)) {
                list = [];
                _subscriptions[circuitId] = list;
            }

            list.Add(new TrackedSubscription(componentName, subscriptionName, isDisposed));
        }
    }

    /// <summary>
    /// Gets undisposed subscription names for a circuit and clears tracked entries.
    /// </summary>
    /// <param name="circuitId">Circuit identifier.</param>
    /// <returns>Undisposed items.</returns>
    /// <exception cref="ArgumentException"><paramref name="circuitId"/> is null or whitespace.</exception>
    public IReadOnlyList<string> DrainUndisposed(string circuitId) {
        ArgumentException.ThrowIfNullOrWhiteSpace(circuitId);

        List<TrackedSubscription>? list;
        lock(_gate) {
            if(!_subscriptions.TryGetValue(circuitId, out list)) {
                return [];
            }

            _subscriptions.Remove(circuitId);
        }

        var leaks = new List<string>();
        for(var i = 0; i < list.Count; i++) {
            var item = list[i];
            bool disposed;
            try {
                disposed = item.IsDisposed();
            }
            catch {
                disposed = false;
            }

            if(!disposed) {
                leaks.Add(item.ComponentName + ":" + item.SubscriptionName);
            }
        }

        return leaks;
    }

    private sealed record TrackedSubscription(string ComponentName, string SubscriptionName, Func<bool> IsDisposed);
}
