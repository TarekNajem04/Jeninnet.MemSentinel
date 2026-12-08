//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Hosting;

/// <summary>
/// Measures the allocation traffic of a handled message/work item scope.
/// </summary>
/// <remarks>
/// Uses the process-wide cumulative allocation counter, so a garbage collection during the scope
/// can no longer hide real growth (the previous heap-size reading could shrink). Under concurrent
/// scopes other threads' allocations are attributed to whichever scope disposes, which is a
/// documented approximation; a per-thread counter is not usable because a scope may hop threads.
/// </remarks>
public sealed class MessageMemoryScope : IDisposable {
    private readonly IAlertSink _sink;
    private readonly string _name;
    private readonly long _startAllocatedBytes;
    private readonly long _thresholdBytes;
    private bool _disposed;

    /// <summary>
    /// Initializes a new instance of the <see cref="MessageMemoryScope"/> class.
    /// </summary>
    /// <param name="sink">Alert sink.</param>
    /// <param name="name">Scope name.</param>
    /// <param name="thresholdBytes">Delta threshold in bytes.</param>
    /// <exception cref="ArgumentNullException"><paramref name="sink"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="name"/> is null or whitespace.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="thresholdBytes"/> is zero or negative.</exception>
    public MessageMemoryScope(IAlertSink sink, string name, long thresholdBytes = 1024 * 1024) {
        _sink = sink ?? throw new ArgumentNullException(nameof(sink));
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if(thresholdBytes <= 0) {
            throw new ArgumentOutOfRangeException(nameof(thresholdBytes), thresholdBytes, "Threshold must be greater than zero.");
        }

        _name = name;
        _thresholdBytes = thresholdBytes;
        _startAllocatedBytes = GC.GetTotalAllocatedBytes(precise: false);
    }

    /// <summary>
    /// Gets the allocated bytes measured during the scope after disposal.
    /// </summary>
    public long DeltaBytes { get; private set; }

    /// <inheritdoc />
    public void Dispose() {
        if(_disposed) {
            return;
        }

        _disposed = true;
        DeltaBytes = GC.GetTotalAllocatedBytes(precise: false) - _startAllocatedBytes;
        if(DeltaBytes >= _thresholdBytes) {
            _sink.Publish(new MemoryAlert(
                DateTimeOffset.UtcNow,
                LeakSeverity.Warning,
                LeakCategory.ManagedHeapGrowth,
                _name,
                "Message scope allocated " + DeltaBytes + " bytes (threshold " + _thresholdBytes + ")."));
        }
    }
}
