//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
using System.Runtime.CompilerServices;
using Jeninnet.MemSentinel.Testing;

namespace Jeninnet.MemSentinel.Sample.Testing;

/// <summary>
/// Demonstrates the framework-agnostic leak probe: one retained object and one collectible object.
/// </summary>
internal static class Program {
    private static void Main() {
        var probe = new MemoryLeakProbe();

        var retained = new byte[16 * 1024];
        probe.Track(retained, "retained-cache-entry");
        TrackTransient(probe);

        var snapshot = probe.Capture();
        System.Console.WriteLine(snapshot.Describe());
        System.Console.WriteLine(snapshot.HasLeaks
            ? "Verdict: leak detected (expected only for the retained entry)."
            : "Verdict: no leaks.");

        GC.KeepAlive(retained);
    }

    /// <summary>
    /// Tracks an object that is not rooted after this method returns.
    /// </summary>
    /// <param name="probe">The probe to register with.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void TrackTransient(MemoryLeakProbe probe) {
        var transient = new byte[16 * 1024];
        probe.Track(transient, "transient");
    }
}
