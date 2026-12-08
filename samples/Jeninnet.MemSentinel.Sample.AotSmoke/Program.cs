//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Sample.AotSmoke;

/// <summary>
/// Trim/AOT smoke sample: exercises the trim-safe Core surface (no ClrMD, no reflection emit).
/// </summary>
internal static class Program {
    public static async Task Main(string[] args) {
        var mode = args.Length > 0 ? args[0] : "watch";
        Console.WriteLine("Jeninnet.MemSentinel AOT smoke sample");
        Console.WriteLine($"Mode: {mode}");

        var sink = new CountingSink();
        await using var sentinel = new CoreSentinelEngine(sink, new MemSentinelOptions { Enabled = true });

        // Trim-safe: concrete types only, no MakeGenericType, no Assembly.Load, no reflection emit.
        var buffer = new byte[1024];
        sentinel.Watch(buffer, "aot-smoke-buffer");
        GC.KeepAlive(buffer);

        Console.WriteLine($"Watch registered. Alerts so far: {sink.Count}");
        Console.WriteLine("ClrMD on-demand snapshotting is intentionally not referenced here (not trim-safe).");
    }

    private sealed class CountingSink : IAlertSink {
        public int Count;

        public void Publish(MemoryAlert alert) => Count++;
    }
}
