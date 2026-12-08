//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Sample.BlazorServer;

public sealed class NotificationHub {
    public event EventHandler<string>? Changed;

    public void Publish(string message) => Changed?.Invoke(this, message);
}
