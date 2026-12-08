//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
using System.Runtime.CompilerServices;

namespace Jeninnet.MemSentinel.Sample.Console;

/// <summary>
/// Console entry point demonstrating leaking vs fixed buffer patterns.
/// </summary>
internal static class Program {
    public static async Task Main(string[] args) {
        var mode = args.Length > 1 && string.Equals(args[0], "--mode", StringComparison.OrdinalIgnoreCase)
            ? args[1]
            : "leak";

        System.Console.WriteLine("Jeninnet.MemSentinel console sample");
        System.Console.WriteLine($"Mode: {mode}");
        System.Console.WriteLine("Modes: leak | fixed");

        var sink = new ConsoleAlertSink();
        await using var sentinel = new CoreSentinelEngine(sink, new MemSentinelOptions { Enabled = true, MaxSurvivedGen2Collections = 1 });

        if(string.Equals(mode, "fixed", StringComparison.OrdinalIgnoreCase)) {
            RunFixed(sentinel);
        } else {
            RunLeaky(sentinel);
        }

        // The engine evaluates survivors on its one-second monitor loop, so the sample must
        // outlive at least one full poll after the forced Gen2 collection.
        await Task.Delay(2_500); // allow engine to process
    }

    private static void RunLeaky(CoreSentinelEngine sentinel) {
        var cache = new List<byte[]>();
        for(var i = 0; i < 200; i++) {
            var buffer = new byte[64 * 1024];
            cache.Add(buffer); // leaking pattern: unbounded retention
            sentinel.Watch(buffer, "leaky-buffer", maxSurvivedGen2Collections: 1);
        }

        ForceGc();
        System.Console.WriteLine($"Leaky cache size: {cache.Count} (retained).");
        System.Console.WriteLine("Observe: buffers survive Gen2 and MemSentinel emits alerts.");
        GC.KeepAlive(cache);
    }

    private static void RunFixed(CoreSentinelEngine sentinel) {
        AllocateFixedBuffers(sentinel);
        ForceGc();
        System.Console.WriteLine("Fixed mode: buffers were not retained by application roots.");
        System.Console.WriteLine("Observe: no growth from retained app-owned buffers.");
    }

    /// <summary>
    /// Allocates and watches buffers in a separate frame: the engine may evaluate during the
    /// forced collection, and a loop local still alive in this frame would legitimately alert.
    /// </summary>
    /// <param name="sentinel">The engine to watch with.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void AllocateFixedBuffers(CoreSentinelEngine sentinel) {
        for(var i = 0; i < 50; i++) {
            var buffer = new byte[16 * 1024];
            sentinel.Watch(buffer, "fixed-buffer", maxSurvivedGen2Collections: 2);
            // fixed pattern: no root holds buffer; it becomes collectible
        }
    }

    private static void ForceGc() {
#pragma warning disable S1215 // Intentional: sample forces GC to make leak/survival observable.
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true, compacting: false);
        GC.WaitForPendingFinalizers();
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true, compacting: false);
#pragma warning restore S1215
    }

    private sealed class ConsoleAlertSink : IAlertSink {
        public void Publish(MemoryAlert alert) {
            System.Console.WriteLine($"[ALERT] {alert.Severity} {alert.Category} target={alert.TargetName}");
            System.Console.WriteLine($"        {alert.Description}");
        }
    }
}
