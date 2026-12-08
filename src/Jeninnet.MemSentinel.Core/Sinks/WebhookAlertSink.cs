//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Sinks;

/// <summary>
/// Posts memory alerts as JSON to a Slack or Microsoft Teams incoming webhook.
/// </summary>
/// <remarks>
/// Alerts are queued on a bounded channel and delivered by a single background sender, so
/// publishing never blocks the caller. When the queue is full the oldest
/// alert is dropped and counted in <see cref="DroppedAlerts"/>. Delivery failures are isolated:
/// they never throw into the host application. The posted body is a <c>{"text": ...}</c> JSON
/// document accepted by Slack incoming webhooks and Teams incoming-webhook connectors.
/// </remarks>
public sealed class WebhookAlertSink : IAlertSink, IAsyncDisposable {
    private readonly Channel<MemoryAlert> _channel;
    private readonly HttpClient _httpClient;
    private readonly WebhookSinkOptions _options;
    private readonly Uri _endpoint;
    private readonly CancellationTokenSource _cts = new();
    private readonly Task _sender;
#if NET9_0_OR_GREATER
    private readonly Lock _enqueueGate = new();
#else
    private readonly object _enqueueGate = new();
#endif
    private int _droppedAlerts;
    private int _disposeState;

    /// <summary>
    /// Initializes a new instance of the <see cref="WebhookAlertSink"/> class.
    /// </summary>
    /// <param name="endpoint">The incoming-webhook endpoint URI. The URL is never logged or embedded in exceptions.</param>
    /// <exception cref="ArgumentNullException"><paramref name="endpoint"/> is <see langword="null"/>.</exception>
    public WebhookAlertSink(Uri endpoint)
        : this(endpoint, new WebhookSinkOptions(), handler: null) {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="WebhookAlertSink"/> class.
    /// </summary>
    /// <param name="endpoint">The incoming-webhook endpoint URI. The URL is never logged or embedded in exceptions.</param>
    /// <param name="options">The delivery queue, timeout, and retry options.</param>
    /// <exception cref="ArgumentNullException"><paramref name="endpoint"/> or <paramref name="options"/> is <see langword="null"/>.</exception>
    public WebhookAlertSink(Uri endpoint, WebhookSinkOptions options)
        : this(endpoint, options, handler: null) {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="WebhookAlertSink"/> class with a custom HTTP handler.
    /// </summary>
    /// <param name="endpoint">The incoming-webhook endpoint URI.</param>
    /// <param name="options">The delivery queue, timeout, and retry options.</param>
    /// <param name="handler">An optional HTTP message handler. When <see langword="null"/>, the default handler is used.</param>
    /// <exception cref="ArgumentNullException"><paramref name="endpoint"/> or <paramref name="options"/> is <see langword="null"/>.</exception>
    internal WebhookAlertSink(Uri endpoint, WebhookSinkOptions options, HttpMessageHandler? handler) {
        if(endpoint is null) {
            throw new ArgumentNullException(nameof(endpoint));
        }

        if(options is null) {
            throw new ArgumentNullException(nameof(options));
        }

        options.Validate();
        _endpoint = endpoint;
        _options = options.Clone();
        _httpClient = handler is null ? new HttpClient() : new HttpClient(handler);
        _httpClient.Timeout = _options.Timeout;
        _channel = Channel.CreateBounded<MemoryAlert>(new BoundedChannelOptions(_options.MaxQueueLength) {
            // Wait keeps TryWrite honest: false means full, so Publish can evict the oldest
            // item explicitly and count it. DropOldest would discard silently.
            FullMode = BoundedChannelFullMode.Wait,
            // Publish reads one item when the queue is full, so the channel has more than one reader.
            SingleReader = false,
            SingleWriter = false,
        });
        _sender = Task.Run(() => SenderLoopAsync(_cts.Token), _cts.Token);
    }

    /// <summary>
    /// Gets the number of alerts dropped because the queue was full or delivery failed.
    /// </summary>
    public int DroppedAlerts => Volatile.Read(ref _droppedAlerts);

    /// <inheritdoc />
    public void Publish(MemoryAlert alert) {
        if(alert is null) {
            throw new ArgumentNullException(nameof(alert));
        }

        lock(_enqueueGate) {
            if(_channel.Writer.TryWrite(alert)) {
                return;
            }

            // Queue full: evict the oldest alert so the newest is never lost, and count it.
            if(_channel.Reader.TryRead(out _)) {
                Interlocked.Increment(ref _droppedAlerts);
            }

            if(!_channel.Writer.TryWrite(alert)) {
                Interlocked.Increment(ref _droppedAlerts);
            }
        }
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync() {
        if(Interlocked.Exchange(ref _disposeState, 1) != 0) {
            return;
        }

#if NET8_0_OR_GREATER
        await _cts.CancelAsync().ConfigureAwait(false);
#else
        _cts.Cancel();
#endif
        _channel.Writer.TryComplete();

        try {
            await _sender.ConfigureAwait(false);
        }
        catch(OperationCanceledException) {
            // Expected during shutdown.
        }

        // A cancelled WaitToReadAsync wins over queued items, so count anything
        // the background loop never reached. Every published alert is therefore
        // either delivered or counted in DroppedAlerts.
        while(_channel.Reader.TryRead(out _)) {
            Interlocked.Increment(ref _droppedAlerts);
        }

        _cts.Dispose();
        _httpClient.Dispose();
    }

    private async Task SenderLoopAsync(CancellationToken cancellationToken) {
        while(await _channel.Reader.WaitToReadAsync(cancellationToken).ConfigureAwait(false)) {
            while(_channel.Reader.TryRead(out var alert)) {
                await SendWithRetryAsync(alert, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    private async Task SendWithRetryAsync(MemoryAlert alert, CancellationToken cancellationToken) {
        var attempt = 0;
        while(true) {
            attempt++;
            var retryable = true;
            try {
                using var content = new StringContent(BuildPayload(alert), Encoding.UTF8, "application/json");
                using var response = await _httpClient.PostAsync(_endpoint, content, cancellationToken).ConfigureAwait(false);
                if(response.IsSuccessStatusCode) {
                    return;
                }

                // Retry only transient statuses: a 400/401/404 will not heal and would block
                // every queued alert behind the retry delay.
                retryable = (int)response.StatusCode is 408 or 429 or >= 500;
            }
#pragma warning disable CA1031, RCS1075 // Delivery failures must not break the watchdog.
            catch(Exception) {
                // Intentionally swallowed: sink isolation is a constitutional invariant.
            }
#pragma warning restore CA1031, RCS1075

            if(!retryable) {
                Interlocked.Increment(ref _droppedAlerts);
                return;
            }

            if(attempt >= _options.MaxDeliveryAttempts || cancellationToken.IsCancellationRequested) {
                Interlocked.Increment(ref _droppedAlerts);
                return;
            }

            try {
                await Task.Delay(_options.RetryDelay, cancellationToken).ConfigureAwait(false);
            }
            catch(OperationCanceledException) {
                Interlocked.Increment(ref _droppedAlerts);
                return;
            }
        }
    }

    private static string BuildPayload(MemoryAlert alert) {
        var timestamp = alert.Timestamp.ToString("O", CultureInfo.InvariantCulture);
        var retention = alert.RetentionPath is null ? "" : $" Ret: {alert.RetentionPath}";
        var text = $"[{alert.Severity}] {alert.Category} {alert.TargetName}: {alert.Description} ({timestamp}){retention}";

        var payload = new StringBuilder(text.Length + 16);
        payload.Append("{\"text\":\"");
        JsonText.AppendEscaped(payload, text);
        payload.Append("\"}");
        return payload.ToString();
    }
}
