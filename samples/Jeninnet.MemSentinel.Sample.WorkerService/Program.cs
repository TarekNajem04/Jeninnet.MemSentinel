//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Sample.WorkerService;

/// <summary>
/// Worker Service entry point demonstrating per-iteration buffer retention vs release.
/// </summary>
internal static class Program {
    public static void Main(string[] args) {
        var builder = Host.CreateApplicationBuilder(args);

        var mode = builder.Configuration["Mode"] ?? "leak";
        builder.Services.AddSingleton(new SampleMode(mode));
        builder.Services.AddSingleton<IAlertSink, ConsoleAlertSink>();
        builder.Services.AddMemSentinelHosting();
        builder.Services.AddHostedService<LeakyWorker>();

        var host = builder.Build();
        host.Run();
    }

    private sealed class SampleMode(string mode) {
        public string Mode { get; } = mode;
    }

    private sealed class LeakyWorker(SampleMode mode, IAlertSink sink) : BackgroundService {
        private readonly List<byte[]> _cache = [];

        protected override async Task ExecuteAsync(CancellationToken stoppingToken) {
            Console.WriteLine($"Worker sample mode: {mode.Mode} (set Mode=leak or Mode=fixed)");
            var iteration = 0;
            while(!stoppingToken.IsCancellationRequested && iteration < 20) {
                iteration++;
                var buffer = new byte[64 * 1024];

                if(string.Equals(mode.Mode, "fixed", StringComparison.OrdinalIgnoreCase)) {
                    // Fixed pattern: process and release; do not retain per-iteration buffers.
                    Process(buffer);
                } else {
                    // Leaking pattern: keeps every buffer alive.
                    _cache.Add(buffer);
                    GC.KeepAlive(_cache);
                }

                await Task.Delay(TimeSpan.FromMilliseconds(200), stoppingToken);
            }

            Console.WriteLine(string.Equals(mode.Mode, "fixed", StringComparison.OrdinalIgnoreCase)
                ? "Fixed mode complete: no per-iteration buffer cache was retained."
                : $"Leak mode complete: retained buffers={_cache.Count}");
            GC.KeepAlive(sink);
        }

        private static void Process(byte[] buffer) => buffer[0] = 1;
    }

    private sealed class ConsoleAlertSink : IAlertSink {
        public void Publish(MemoryAlert alert) {
            Console.WriteLine($"[ALERT] {alert.Severity} {alert.Category} target={alert.TargetName}");
            Console.WriteLine($"        {alert.Description}");
        }
    }
}
