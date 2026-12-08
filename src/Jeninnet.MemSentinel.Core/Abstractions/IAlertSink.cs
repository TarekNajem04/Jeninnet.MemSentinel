//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Abstractions;

/// <summary>
/// Receives memory-leak alerts emitted by the watchdog engine.
/// </summary>
/// <remarks>
/// Implementations must be fast and must not throw. The engine isolates sink failures, but a well-behaved
/// sink avoids impacting the monitored application.
/// </remarks>
public interface IAlertSink {
    /// <summary>
    /// Publishes a memory alert.
    /// </summary>
    /// <param name="alert">The alert to publish.</param>
    /// <exception cref="ArgumentNullException"><paramref name="alert"/> is <see langword="null"/>.</exception>
    void Publish(MemoryAlert alert);
}
