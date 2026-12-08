//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Maui;

/// <summary>
/// Tracks MAUI page lifetimes and verifies that a page's BindingContext is released after unload.
/// </summary>
/// <remarks>
/// Mirrors the desktop lifecycle trackers: the page is registered with the engine through a weak
/// reference, and the BindingContext is observed through a weak reference so verification never
/// keeps the view model alive. The tracker logic itself is MAUI-agnostic
/// (<see cref="Track(object, object?, string?)"/>); <see cref="MauiPageExtensions.TrackPage"/>
/// supplies the MAUI page and its <c>Unloaded</c> event.
/// </remarks>
public sealed class PageLifecycleTracker {
    private readonly IMemSentinel _sentinel;
    private readonly IAlertSink _sink;

    /// <summary>
    /// Initializes a new instance of the <see cref="PageLifecycleTracker"/> class.
    /// </summary>
    /// <param name="sentinel">MemSentinel engine.</param>
    /// <param name="sink">Alert sink.</param>
    /// <exception cref="ArgumentNullException"><paramref name="sentinel"/> or <paramref name="sink"/> is <see langword="null"/>.</exception>
    public PageLifecycleTracker(IMemSentinel sentinel, IAlertSink sink) {
        ArgumentNullException.ThrowIfNull(sentinel);
        ArgumentNullException.ThrowIfNull(sink);
        _sentinel = sentinel;
        _sink = sink;
    }

    /// <summary>
    /// Registers a page and its BindingContext for release verification.
    /// </summary>
    /// <param name="page">The page object to monitor. The watchdog holds only a weak reference.</param>
    /// <param name="bindingContext">The page's BindingContext, or <see langword="null"/> when it has none.</param>
    /// <param name="pageName">An optional page name; the runtime type name is used when omitted.</param>
    /// <returns>A registration whose <see cref="PageLifecycleRegistration.Verify"/> checks release.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="page"/> is <see langword="null"/>.</exception>
    public PageLifecycleRegistration Track(object page, object? bindingContext, string? pageName = null) {
        ArgumentNullException.ThrowIfNull(page);
        var name = string.IsNullOrWhiteSpace(pageName) ? page.GetType().Name : pageName;
        _sentinel.Watch(page, name);
        return new PageLifecycleRegistration(name, page, bindingContext, _sink);
    }
}
