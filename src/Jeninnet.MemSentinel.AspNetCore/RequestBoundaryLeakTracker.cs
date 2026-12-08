//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.AspNetCore;

/// <summary>
/// Tracks request-scoped objects across request boundaries.
/// </summary>
public sealed class RequestBoundaryLeakTracker {
#if NET9_0_OR_GREATER
    private readonly Lock _gate = new();
#else
    private readonly object _gate = new();
#endif
    private readonly List<Entry> _entries = [with(16)];
    private long _requestCount;

    /// <summary>
    /// Tracks an object at request boundary.
    /// </summary>
    /// <param name="target">Target object.</param>
    /// <param name="name">Display name.</param>
    /// <param name="captorName">Optional captor name.</param>
    /// <exception cref="ArgumentNullException"><paramref name="target"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="name"/> is <see langword="null"/> or whitespace.</exception>
    public void Track(object target, string name, string? captorName = null) {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        lock(_gate) {
            _entries.Add(new Entry(new WeakReference<object>(target), name, captorName, _requestCount));
        }
    }

    /// <summary>
    /// Marks request completion and returns alerts for survivors.
    /// </summary>
    /// <returns>Alerts.</returns>
    public IReadOnlyList<MemoryAlert> OnRequestCompleted() {
        List<MemoryAlert>? alerts = null;
        lock(_gate) {
            _requestCount++;
            for(var i = _entries.Count - 1; i >= 0; i--) {
                if(!_entries[i].Reference.TryGetTarget(out _)) {
                    _entries.RemoveAt(i);
                    continue;
                }

                var survivedRequests = _requestCount - _entries[i].RequestIndex;
                if(survivedRequests < 10) {
                    continue;
                }

                var entry = _entries[i];
                _entries.RemoveAt(i);
                alerts ??= [];
                var captor = string.IsNullOrWhiteSpace(entry.CaptorName) ? "unknown captor" : entry.CaptorName;
                alerts.Add(new MemoryAlert(
                    DateTimeOffset.UtcNow,
                    LeakSeverity.Critical,
                    LeakCategory.ObjectSurvival,
                    entry.Name,
                    $"Scoped service '{entry.Name}' survived {survivedRequests} requests; likely captured by singleton '{captor}'."));
            }
        }

        return alerts ?? (IReadOnlyList<MemoryAlert>)[];
    }

    private readonly struct Entry(WeakReference<object> reference, string name, string? captorName, long requestIndex) {
        public WeakReference<object> Reference { get; } = reference;
        public string Name { get; } = name;
        public string? CaptorName { get; } = captorName;
        public long RequestIndex { get; } = requestIndex;
    }
}
