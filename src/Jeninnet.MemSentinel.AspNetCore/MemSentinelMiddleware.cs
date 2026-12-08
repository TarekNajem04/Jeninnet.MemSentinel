//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.AspNetCore;

/// <summary>
/// Request-tracking middleware for MemSentinel.
/// </summary>
/// <remarks>
/// Initializes a new instance of the <see cref="MemSentinelMiddleware"/> class.
/// </remarks>
/// <param name="next">The next middleware.</param>
public sealed class MemSentinelMiddleware(RequestDelegate next) {
    private readonly RequestDelegate _next = next ?? throw new ArgumentNullException(nameof(next));

    /// <summary>
    /// Tracks request-scoped services and invokes the next middleware.
    /// </summary>
    /// <remarks>
    /// Only request-scoped <see cref="IScopedLeakWatchTarget"/> instances are tracked.
    /// The <see cref="HttpContext"/> itself is intentionally not tracked: it is framework-owned
    /// and tracking every context would add per-request allocations without identifying a root cause.
    /// The <paramref name="sentinel"/> parameter ensures the engine singleton is activated via
    /// dependency injection; per-request engine watches are reserved for explicit user code.
    /// </remarks>
    /// <param name="context">HTTP context.</param>
    /// <param name="sentinel">MemSentinel service.</param>
    /// <param name="options">Options monitor.</param>
    /// <param name="tracker">Request boundary tracker.</param>
    /// <param name="sink">Alert sink.</param>
    /// <returns>A task.</returns>
    /// <exception cref="ArgumentNullException">Any argument is <see langword="null"/>.</exception>
    public Task InvokeAsync(HttpContext context, IMemSentinel sentinel, IOptionsMonitor<MemSentinelOptions> options, RequestBoundaryLeakTracker tracker, IAlertSink sink) {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(sentinel);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(tracker);
        ArgumentNullException.ThrowIfNull(sink);

        var current = options.CurrentValue;
        if(!current.Enabled) {
            return _next(context);
        }

        return InvokeCoreAsync(context, tracker, sink);
    }

    private Task InvokeCoreAsync(HttpContext context, RequestBoundaryLeakTracker tracker, IAlertSink sink) {
        Task task;
        try {
            task = _next(context);
        }
        catch {
            PublishCompleted(context, tracker, sink);
            throw;
        }

        if(task.IsCompletedSuccessfully) {
            PublishCompleted(context, tracker, sink);
            return Task.CompletedTask;
        }

        return AwaitAndPublishAsync(task, context, tracker, sink);
    }

    private static async Task AwaitAndPublishAsync(Task task, HttpContext context, RequestBoundaryLeakTracker tracker, IAlertSink sink) {
        try {
            await task.ConfigureAwait(false);
        }
        finally {
            PublishCompleted(context, tracker, sink);
        }
    }

    private static void PublishCompleted(HttpContext context, RequestBoundaryLeakTracker tracker, IAlertSink sink) {
        // Track at completion, not at start: an entry is only judged by requests that complete
        // after its own, so a long-running request (WebSocket, SSE, gRPC stream) is never
        // mistaken for a leak because other requests finished first.
        var scopedTargets = context.RequestServices.GetService<IEnumerable<IScopedLeakWatchTarget>>();
        if(scopedTargets is not null) {
            foreach(var target in scopedTargets) {
                tracker.Track(target, target.GetType().Name, target.CapturingSingletonName);
            }
        }

        var alerts = tracker.OnRequestCompleted();
        for(var i = 0; i < alerts.Count; i++) {
            sink.Publish(alerts[i]);
        }
    }
}
