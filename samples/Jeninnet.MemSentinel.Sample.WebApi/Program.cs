//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Sample.WebApi;

/// <summary>
/// Web API entry point demonstrating captive (leaking) vs fixed scoped patterns.
/// </summary>
internal static class Program {
    public static void Main(string[] args) {
        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddSingleton<LeakySingleton>();
        builder.Services.AddScoped<ScopedRequestState>();
        builder.Services.AddScoped<IScopedLeakWatchTarget>(sp => sp.GetRequiredService<ScopedRequestState>());
        builder.Services.AddMemSentinel();
        builder.Services.AddSingleton<IAlertSink, ConsoleAlertSink>();

        var app = builder.Build();

        app.UseMemSentinel();

        app.MapGet("/", () => Results.Ok(new {
            message = "Jeninnet.MemSentinel Web API sample",
            leaking = "/leak (captures scoped service in singleton)",
            fixedEndpoint = "/fixed (uses scoped service per request)"
        }));

        // Leaking pattern: singleton captures scoped service instance.
        app.MapGet("/leak", (LeakySingleton singleton, ScopedRequestState scoped) => {
            singleton.Capture(scoped);
            return Results.Ok(new { mode = "leak", captured = singleton.Count, note = "Scoped instance captured by singleton; request boundary tracking will report survivors." });
        });

        // Fixed pattern: no singleton capture.
        app.MapGet("/fixed", (ScopedRequestState scoped) => {
            scoped.Touch();
            return Results.Ok(new { mode = "fixed", note = "Scoped instance is owned by request scope only." });
        });

        app.Run();
    }

    private sealed class LeakySingleton {
        private readonly List<object> _captured = [];

        public int Count => _captured.Count;

        public void Capture(object instance) => _captured.Add(instance);
    }

    private sealed class ScopedRequestState : IScopedLeakWatchTarget {
        private readonly byte[] _buffer = new byte[16 * 1024];

        public string? CapturingSingletonName => nameof(LeakySingleton);

        public void Touch() => _buffer[0] = 1;
    }

    private sealed class ConsoleAlertSink : IAlertSink {
        public void Publish(MemoryAlert alert) {
            Console.WriteLine($"[ALERT] {alert.Severity} {alert.Category} target={alert.TargetName}");
            Console.WriteLine($"        {alert.Description}");
        }
    }
}
