//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Desktop;

/// <summary>
/// Tracks WinForms form lifecycle and verifies referenced view model release after close.
/// </summary>
/// <remarks>
/// Initializes a new instance of the <see cref="WinFormsLifecycleTracker"/> class.
/// </remarks>
/// <param name="sentinel">MemSentinel engine.</param>
/// <param name="sink">Alert sink.</param>
/// <exception cref="ArgumentNullException"><paramref name="sentinel"/> or <paramref name="sink"/> is <see langword="null"/>.</exception>
public sealed class WinFormsLifecycleTracker(IMemSentinel sentinel, IAlertSink sink) {
    private readonly IMemSentinel _sentinel = sentinel ?? throw new ArgumentNullException(nameof(sentinel));
    private readonly IAlertSink _sink = sink ?? throw new ArgumentNullException(nameof(sink));

    /// <summary>
    /// Tracks a form and returns a registration that verifies view model release.
    /// </summary>
    /// <param name="form">Form to track.</param>
    /// <param name="viewModel">Optional view model to verify.</param>
    /// <returns>A registration; call <see cref="LifecycleRegistration.Verify"/> after the form is released.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="form"/> is <see langword="null"/>.</exception>
    public LifecycleRegistration Track(Form form, object? viewModel = null) {
        ArgumentNullException.ThrowIfNull(form);

        _sentinel.Watch(form, form.GetType().Name);
        var registration = new LifecycleRegistration(form, "WinForms form", viewModel, _sink);
        form.FormClosed += (_, _) => registration.MarkClosed();
        form.Disposed += (_, _) => registration.MarkClosed();
        return registration;
    }
}
