//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Sinks;

/// <summary>
/// Configures the <see cref="WebhookAlertSink"/> delivery queue, timeouts, and retries.
/// </summary>
public sealed class WebhookSinkOptions {
    /// <summary>
    /// Gets or sets the HTTP request timeout.
    /// </summary>
    /// <remarks>Defaults to 10 seconds. Must be greater than zero.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">The value is zero or negative.</exception>
    public TimeSpan Timeout {
        get;
        set {
            if(value <= TimeSpan.Zero) {
                throw new ArgumentOutOfRangeException(nameof(value), value, "Timeout must be greater than zero.");
            }

            field = value;
        }
    } = TimeSpan.FromSeconds(10);

    /// <summary>
    /// Gets or sets the bounded capacity of the delivery queue.
    /// </summary>
    /// <remarks>Defaults to <c>1000</c>. Must be greater than zero. When the queue is full, the oldest alert is dropped and counted in <see cref="WebhookAlertSink.DroppedAlerts"/>.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">The value is less than or equal to zero.</exception>
    public int MaxQueueLength {
        get;
        set {
            if(value <= 0) {
                throw new ArgumentOutOfRangeException(nameof(value), value, "Max queue length must be greater than zero.");
            }

            field = value;
        }
    } = 1000;

    /// <summary>
    /// Gets or sets the maximum delivery attempts per alert, including the first attempt.
    /// </summary>
    /// <remarks>Defaults to <c>3</c>. Must be greater than zero.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">The value is less than or equal to zero.</exception>
    public int MaxDeliveryAttempts {
        get;
        set {
            if(value <= 0) {
                throw new ArgumentOutOfRangeException(nameof(value), value, "Max delivery attempts must be greater than zero.");
            }

            field = value;
        }
    } = 3;

    /// <summary>
    /// Gets or sets the delay between delivery attempts.
    /// </summary>
    /// <remarks>Defaults to 1 second. Zero disables the wait between attempts.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">The value is negative.</exception>
    public TimeSpan RetryDelay {
        get;
        set {
            if(value < TimeSpan.Zero) {
                throw new ArgumentOutOfRangeException(nameof(value), value, "Retry delay must be zero or greater.");
            }

            field = value;
        }
    } = TimeSpan.FromSeconds(1);

    /// <summary>
    /// Creates a copy of the current options instance.
    /// </summary>
    /// <returns>A new <see cref="WebhookSinkOptions"/> with the same values.</returns>
    public WebhookSinkOptions Clone() => new() {
        Timeout = Timeout,
        MaxQueueLength = MaxQueueLength,
        MaxDeliveryAttempts = MaxDeliveryAttempts,
        RetryDelay = RetryDelay,
    };

    /// <summary>
    /// Validates the current option values.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">One or more option values are invalid.</exception>
    public void Validate() {
        ValidateTimeout(Timeout);
        ValidateMaxQueueLength(MaxQueueLength);
        ValidateMaxDeliveryAttempts(MaxDeliveryAttempts);
        ValidateRetryDelay(RetryDelay);
    }

    private static void ValidateTimeout(TimeSpan value) {
        if(value <= TimeSpan.Zero) {
            throw new ArgumentOutOfRangeException(nameof(value), value, "Timeout must be greater than zero.");
        }
    }

    private static void ValidateMaxQueueLength(int value) {
        if(value <= 0) {
            throw new ArgumentOutOfRangeException(nameof(value), value, "Max queue length must be greater than zero.");
        }
    }

    private static void ValidateMaxDeliveryAttempts(int value) {
        if(value <= 0) {
            throw new ArgumentOutOfRangeException(nameof(value), value, "Max delivery attempts must be greater than zero.");
        }
    }

    private static void ValidateRetryDelay(TimeSpan value) {
        if(value < TimeSpan.Zero) {
            throw new ArgumentOutOfRangeException(nameof(value), value, "Retry delay must be zero or greater.");
        }
    }
}
