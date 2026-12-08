//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Testing.Tests;

/// <summary>
/// Shared deterministic builders and exception capture for the testing-package tests.
/// </summary>
internal static class TestSupport {
    /// <summary>
    /// Builds a synthetic snapshot with a known traffic reading and leaked entries.
    /// </summary>
    /// <param name="allocatedBytes">The allocation traffic recorded in the snapshot.</param>
    /// <param name="leaks">The leaked (type name, tag) pairs.</param>
    /// <returns>A snapshot that does not depend on GC timing.</returns>
    public static MemorySnapshot Snapshot(long allocatedBytes, params (string Type, string? Tag)[] leaks) {
        var objects = leaks.Select(static pair => new LeakedObject(pair.Type, pair.Tag, 1)).ToArray();
        return new MemorySnapshot(DateTimeOffset.UnixEpoch, leaks.Length, objects, new MemoryTraffic(allocatedBytes, 0));
    }

    /// <summary>
    /// Runs an action and returns the caught exception, or <see langword="null"/> when none was thrown.
    /// </summary>
    /// <typeparam name="TException">The expected exception type.</typeparam>
    /// <param name="action">The action to run.</param>
    /// <returns>The caught exception or <see langword="null"/>.</returns>
    public static TException? Catch<TException>(Action action)
        where TException : Exception {
        try {
            action();
        }
        catch(TException ex) {
            return ex;
        }

        return null;
    }
}
