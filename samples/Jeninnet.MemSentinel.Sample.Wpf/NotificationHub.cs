//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Sample.Wpf;

/// <summary>
/// Long-lived notification hub used by the WPF sample.
/// </summary>
public sealed class NotificationHub {
    /// <summary>
    /// Raised when a notification is published.
    /// </summary>
    public event EventHandler<string>? Changed;

    /// <summary>
    /// Publishes a message.
    /// </summary>
    /// <param name="message">The message.</param>
    public void Publish(string message) => Changed?.Invoke(this, message);
}
