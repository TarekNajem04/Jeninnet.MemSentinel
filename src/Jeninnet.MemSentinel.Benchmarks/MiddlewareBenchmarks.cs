//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Benchmarks;

/// <summary>
/// Measures ASP.NET Core middleware overhead per request.
/// </summary>
[MemoryDiagnoser]
[ShortRunJob]
[MarkdownExporter]
public class MiddlewareBenchmarks {
    private MemSentinelMiddleware _middleware = null!;
    private DefaultHttpContext _context = null!;
    private IMemSentinel _sentinel = null!;
    private IOptionsMonitor<MemSentinelOptions> _options = null!;
    private RequestBoundaryLeakTracker _tracker = null!;
    private IAlertSink _sink = null!;

    /// <summary>
    /// Sets up middleware pipeline.
    /// </summary>
    [GlobalSetup]
    public void Setup() {
        _middleware = new MemSentinelMiddleware(static _ => Task.CompletedTask);
        var services = new ServiceCollection().BuildServiceProvider();
        _context = new DefaultHttpContext {
            RequestServices = services,
        };
        _context.Request.Path = "/bench";
        _sink = new NoopSink();
        _sentinel = new CoreSentinelEngine(_sink, new MemSentinelOptions { MaxSurvivedGen2Collections = 10_000 }, startMonitoringLoop: false);
        _options = new StaticOptionsMonitor(new MemSentinelOptions());
        _tracker = new RequestBoundaryLeakTracker();
    }

    /// <summary>
    /// Cleans up resources.
    /// </summary>
    [GlobalCleanup]
    public async Task CleanupAsync() {
        if(_sentinel is IAsyncDisposable asyncDisposable) {
            await asyncDisposable.DisposeAsync();
        }

        (_context.RequestServices as IDisposable)?.Dispose();
    }

    /// <summary>
    /// Measures middleware invoke overhead with no scoped leak targets.
    /// </summary>
    /// <returns>A task.</returns>
    [Benchmark(Baseline = true)]
    public Task InvokeAsync_NoScopedTargets() => _middleware.InvokeAsync(_context, _sentinel, _options, _tracker, _sink);

    private sealed class NoopSink : IAlertSink {
        public void Publish(MemoryAlert alert) {
        }
    }

    private sealed class StaticOptionsMonitor(MemSentinelOptions value) : IOptionsMonitor<MemSentinelOptions> {
        public MemSentinelOptions CurrentValue { get; } = value;

        public MemSentinelOptions Get(string? name) => CurrentValue;

        public IDisposable? OnChange(Action<MemSentinelOptions, string?> listener) => null;
    }
}
