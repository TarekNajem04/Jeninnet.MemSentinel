//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Desktop;

/// <summary>
/// Tracks WPF window lifecycle and verifies DataContext/view model release after close.
/// </summary>
/// <remarks>
/// Initializes a new instance of the <see cref="WpfWindowLifecycleTracker"/> class.
/// </remarks>
/// <param name="sentinel">MemSentinel engine.</param>
/// <param name="sink">Alert sink.</param>
/// <exception cref="ArgumentNullException"><paramref name="sentinel"/> or <paramref name="sink"/> is <see langword="null"/>.</exception>
public sealed class WpfWindowLifecycleTracker(IMemSentinel sentinel, IAlertSink sink) {
    private readonly IMemSentinel _sentinel = sentinel ?? throw new ArgumentNullException(nameof(sentinel));
    private readonly IAlertSink _sink = sink ?? throw new ArgumentNullException(nameof(sink));

    /// <summary>
    /// Tracks a window and returns a registration that verifies DataContext release.
    /// </summary>
    /// <param name="window">Window to track.</param>
    /// <returns>A registration; call <see cref="LifecycleRegistration.Verify"/> after the window is released.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="window"/> is <see langword="null"/>.</exception>
    public LifecycleRegistration Track(Window window) {
        ArgumentNullException.ThrowIfNull(window);

        _sentinel.Watch(window, window.GetType().Name);
        var registration = new LifecycleRegistration(window, "WPF window", window.DataContext, _sink);
        window.Closed += (_, _) => registration.MarkClosed();
        return registration;
    }
}
