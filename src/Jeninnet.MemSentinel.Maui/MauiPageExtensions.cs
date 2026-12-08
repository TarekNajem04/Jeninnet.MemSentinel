//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Maui;

/// <summary>
/// MAUI-specific helpers that connect pages to <see cref="PageLifecycleTracker"/>.
/// </summary>
public static class MauiPageExtensions {
    /// <summary>
    /// Tracks a MAUI page and captures its BindingContext for release verification.
    /// </summary>
    /// <param name="tracker">The lifecycle tracker.</param>
    /// <param name="page">The MAUI page to track.</param>
    /// <returns>A registration whose <see cref="PageLifecycleRegistration.Verify"/> checks release after the page is gone.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="tracker"/> or <paramref name="page"/> is <see langword="null"/>.</exception>
    public static PageLifecycleRegistration TrackPage(this PageLifecycleTracker tracker, Page page) {
        ArgumentNullException.ThrowIfNull(tracker);
        ArgumentNullException.ThrowIfNull(page);

        return tracker.Track(page, page.BindingContext, page.GetType().Name);
    }
}
