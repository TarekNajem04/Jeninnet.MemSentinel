//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Tests;

/// <summary>
/// Verifies webhook alert delivery, isolation, and disposal.
/// </summary>
[TestClass]
public sealed class WebhookAlertSinkTests {
    /// <summary>
    /// Constructor rejects a null endpoint.
    /// </summary>
    [TestMethod]
    public async Task ConstructorRejectsNullEndpoint() => await MSTestAssertions.ThatAsync(async () => {
        ArgumentNullException? caught = null;
        try {
            await using var _ = new WebhookAlertSink(null!);
        }
        catch(ArgumentNullException ex) {
            caught = ex;
        }

        caught.Should().NotBeNull();
        caught!.ParamName.Should().Be("endpoint");
        await Task.CompletedTask;
    });

    /// <summary>
    /// Constructor rejects null options.
    /// </summary>
    [TestMethod]
    public async Task ConstructorRejectsNullOptions() => await MSTestAssertions.ThatAsync(async () => {
        ArgumentNullException? caught = null;
        try {
            await using var _ = new WebhookAlertSink(new Uri("https://example.com/hook"), null!);
        }
        catch(ArgumentNullException ex) {
            caught = ex;
        }

        caught.Should().NotBeNull();
        caught!.ParamName.Should().Be("options");
        await Task.CompletedTask;
    });

    /// <summary>
    /// Options carry safe defaults.
    /// </summary>
    [TestMethod]
    public async Task OptionsHaveSafeDefaults() => await MSTestAssertions.ThatAsync(async () => {
        var options = new WebhookSinkOptions();

        options.Timeout.Should().Be(TimeSpan.FromSeconds(10));
        options.MaxQueueLength.Should().Be(1000);
        options.MaxDeliveryAttempts.Should().Be(3);
        options.RetryDelay.Should().Be(TimeSpan.FromSeconds(1));
        await Task.CompletedTask;
    });

    /// <summary>
    /// Options reject invalid values.
    /// </summary>
    [TestMethod]
    public async Task OptionsRejectInvalidValues() => await MSTestAssertions.ThatAsync(async () => {
        Rejects(() => new WebhookSinkOptions { Timeout = TimeSpan.Zero });
        Rejects(() => new WebhookSinkOptions { MaxQueueLength = 0 });
        Rejects(() => new WebhookSinkOptions { MaxDeliveryAttempts = 0 });
        Rejects(() => new WebhookSinkOptions { RetryDelay = TimeSpan.FromMilliseconds(-1) });
        await Task.CompletedTask;

        static void Rejects(Func<WebhookSinkOptions> create) {
            ArgumentOutOfRangeException? caught = null;
            try {
                var unused = create();
                GC.KeepAlive(unused);
            }
            catch(ArgumentOutOfRangeException ex) {
                caught = ex;
            }

            caught.Should().NotBeNull();
        }
    });

    /// <summary>
    /// Publish posts a JSON text payload to the endpoint.
    /// </summary>
    [TestMethod]
    public async Task PublishPostsJsonPayload() => await MSTestAssertions.ThatAsync(async () => {
        var handler = new RecordingHandler();
        var endpoint = new Uri("https://hooks.example.com/services/hook");
        await using var sink = new WebhookAlertSink(endpoint, new WebhookSinkOptions(), handler);

        sink.Publish(CreateAlert("path-1"));
        await WaitForAsync(() => handler.Bodies.Count >= 1);

        handler.Bodies.Count.Should().Be(1);
        handler.Uris.Count.Should().Be(1);
        handler.Uris[0].Should().Be("https://hooks.example.com/services/hook");
        handler.ContentTypes.Count.Should().Be(1);
        handler.ContentTypes[0].Should().Be("application/json");
        handler.Bodies[0].Should().Contain("\"text\":\"[Critical] ObjectSurvival My.Type: leaked (");
        handler.Bodies[0].Should().Contain("path-1");
        sink.DroppedAlerts.Should().Be(0);
    });

    /// <summary>
    /// Payload escapes JSON control characters.
    /// </summary>
    [TestMethod]
    public async Task PublishEscapesJsonControlCharacters() => await MSTestAssertions.ThatAsync(async () => {
        var handler = new RecordingHandler();
        await using var sink = new WebhookAlertSink(new Uri("https://hooks.example.com/services/hook"), new WebhookSinkOptions(), handler);

        sink.Publish(CreateAlertWithDescription("a\"b\nc"));
        await WaitForAsync(() => handler.Bodies.Count >= 1);

        handler.Bodies.Count.Should().Be(1);
        handler.Bodies[0].Should().Contain("a\\\"b\\nc");
        sink.DroppedAlerts.Should().Be(0);
    });

    /// <summary>
    /// Publish rejects a null alert.
    /// </summary>
    [TestMethod]
    public async Task PublishRejectsNullAlert() => await MSTestAssertions.ThatAsync(async () => {
        await using var sink = new WebhookAlertSink(new Uri("https://hooks.example.com/services/hook"), new WebhookSinkOptions(), new RecordingHandler());

        ArgumentNullException? caught = null;
        try {
            sink.Publish(null!);
        }
        catch(ArgumentNullException ex) {
            caught = ex;
        }

        caught.Should().NotBeNull();
        caught!.ParamName.Should().Be("alert");
    });

    /// <summary>
    /// Failed deliveries never throw and are counted as dropped.
    /// </summary>
    [TestMethod]
    public async Task FailedDeliveryNeverThrows() => await MSTestAssertions.ThatAsync(async () => {
        var handler = new RecordingHandler { Responder = _ => throw new HttpRequestException("boom") };
        var options = new WebhookSinkOptions { MaxDeliveryAttempts = 2, RetryDelay = TimeSpan.FromMilliseconds(1) };
        await using var sink = new WebhookAlertSink(new Uri("https://hooks.example.com/services/hook"), options, handler);

        sink.Publish(CreateAlert(null));
        sink.Publish(CreateAlert(null));

        await WaitForAsync(() => sink.DroppedAlerts >= 2);
        await sink.DisposeAsync();

        handler.Calls.Should().Be(4);
        sink.DroppedAlerts.Should().Be(2);
    });

    /// <summary>
    /// Dispose drains queued alerts before completing.
    /// </summary>
    [TestMethod]
    public async Task DisposeDrainsQueuedAlerts() => await MSTestAssertions.ThatAsync(async () => {
        var handler = new RecordingHandler();
        var sink = new WebhookAlertSink(new Uri("https://hooks.example.com/services/hook"), new WebhookSinkOptions(), handler);

        sink.Publish(CreateAlert(null));
        sink.Publish(CreateAlert(null));
        sink.Publish(CreateAlert(null));

        await WaitForAsync(() => handler.Bodies.Count >= 3);
        await sink.DisposeAsync();

        handler.Bodies.Count.Should().Be(3);
        sink.DroppedAlerts.Should().Be(0);
    });

    /// <summary>
    /// Publishing after dispose does not throw.
    /// </summary>
    [TestMethod]
    public async Task PublishAfterDisposeDoesNotThrow() => await MSTestAssertions.ThatAsync(async () => {
        var sink = new WebhookAlertSink(new Uri("https://hooks.example.com/services/hook"), new WebhookSinkOptions(), new RecordingHandler());

        await sink.DisposeAsync();

        var completed = false;
        sink.Publish(CreateAlert(null));
        completed = true;

        completed.Should().BeTrue();
        sink.DroppedAlerts.Should().Be(1);
    });

    /// <summary>
    /// The endpoint URL never leaks into exceptions or diagnostics text.
    /// </summary>
    [TestMethod]
    public async Task EndpointUrlNeverLeaks() => await MSTestAssertions.ThatAsync(async () => {
        await using var sink = new WebhookAlertSink(new Uri("https://hooks.example.com/services/secret-hook"), new WebhookSinkOptions(), new RecordingHandler());

        sink.ToString().Should().NotContain("secret-hook");
        await Task.CompletedTask;
    });

    /// <summary>
    /// Queue overflow drops the oldest alert and counts it.
    /// </summary>
    [TestMethod]
    public async Task QueueOverflowDropsOldestAndCounts() => await MSTestAssertions.ThatAsync(async () => {
        using var gate = new ManualResetEventSlim(false);
        var handler = new GatedHandler(gate);
        var options = new WebhookSinkOptions { MaxQueueLength = 2 };
        var sink = new WebhookAlertSink(new Uri("https://hooks.example.com/services/hook"), options, handler);

        sink.Publish(CreateAlert(null)); // picked up by the sender and blocked in the handler
        await WaitForAsync(() => handler.Started >= 1);
        sink.Publish(CreateAlert(null));
        sink.Publish(CreateAlert(null));
        sink.Publish(CreateAlert(null)); // overflow: one oldest alert evicted

        sink.DroppedAlerts.Should().Be(1);

        gate.Set();
        await sink.DisposeAsync();
    });

    private static MemoryAlert CreateAlert(string? retentionPath) => new(
        new DateTimeOffset(2026, 12, 5, 10, 0, 0, TimeSpan.Zero),
        LeakSeverity.Critical,
        LeakCategory.ObjectSurvival,
        "My.Type",
        "leaked",
        retentionPath);

    private static MemoryAlert CreateAlertWithDescription(string description) => new(
        new DateTimeOffset(2026, 12, 5, 10, 0, 0, TimeSpan.Zero),
        LeakSeverity.Critical,
        LeakCategory.ObjectSurvival,
        "My.Type",
        description,
        null);

    private static async Task WaitForAsync(Func<bool> condition) {
        for(var i = 0; i < 200 && !condition(); i++) {
            await Task.Delay(20).ConfigureAwait(false);
        }
    }

    private sealed class GatedHandler(ManualResetEventSlim gate) : HttpMessageHandler {
        private int _started;

        public int Started => Volatile.Read(ref _started);

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) {
            Interlocked.Increment(ref _started);
            gate.Wait(cancellationToken);
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK));
        }
    }

    private sealed class RecordingHandler : HttpMessageHandler {
#if NETSTANDARD2_0 || NET8_0
        private readonly object _gate = new();
#else
        private readonly Lock _gate = new();
#endif
        private readonly List<string> _bodies = [];
        private readonly List<string> _uris = [];
        private readonly List<string> _contentTypes = [];
        private int _calls;

        public Func<HttpRequestMessage, HttpResponseMessage>? Responder { get; set; }

        public int Calls => Volatile.Read(ref _calls);

        public IReadOnlyList<string> Bodies {
            get {
                lock(_gate) {
                    return [.. _bodies];
                }
            }
        }

        public IReadOnlyList<string> Uris {
            get {
                lock(_gate) {
                    return [.. _uris];
                }
            }
        }

        public IReadOnlyList<string> ContentTypes {
            get {
                lock(_gate) {
                    return [.. _contentTypes];
                }
            }
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) {
            cancellationToken.ThrowIfCancellationRequested();
            var body = request.Content is null ? "" : await request.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            lock(_gate) {
                _calls++;
                _bodies.Add(body);
                _uris.Add(request.RequestUri?.ToString() ?? "");
                _contentTypes.Add(request.Content?.Headers.ContentType?.MediaType ?? "");
            }

            if(Responder is not null) {
                return Responder(request);
            }

            return new HttpResponseMessage(System.Net.HttpStatusCode.OK);
        }
    }
}
