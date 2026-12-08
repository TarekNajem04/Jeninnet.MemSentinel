//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Abstractions;

/// <summary>
/// Tracks object lifetimes and coordinates memory-leak detection.
/// </summary>
public interface IMemSentinel {
    /// <summary>
    /// Registers an object for lifetime monitoring.
    /// </summary>
    /// <param name="target">The object to monitor. The watchdog holds only a weak reference.</param>
    /// <param name="tag">An optional diagnostic tag used to identify the tracked instance.</param>
    /// <param name="maxSurvivedGen2Collections">
    /// The maximum number of Gen2 garbage collections the object may survive before an alert is raised.
    /// When <see langword="null"/>, <see cref="MemSentinelOptions.MaxSurvivedGen2Collections"/> applies.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="target"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The effective maximum is less than or equal to zero.</exception>
    void Watch(object target, string? tag = null, int? maxSurvivedGen2Collections = null);
}
