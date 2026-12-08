//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
using System.Runtime.CompilerServices;

namespace Jeninnet.MemSentinel.Maui;

/// <summary>
/// Verifies that a page's BindingContext was released, reporting one alert per registration when it leaks.
/// </summary>
/// <remarks>
/// Holds the page and the BindingContext through <see cref="WeakReference{T}"/> only.
/// <see cref="Verify"/> forces full collections, so a view model that is still reachable is a
/// genuine leak. While the page itself is still alive it owns the BindingContext, so verification
/// reports no verdict (returns <see langword="true"/>) instead of a false leak: call it after the
/// page has been released. The first failing verification publishes an alert and later calls
/// return the same verdict without republishing.
/// </remarks>
public sealed class PageLifecycleRegistration {
    private readonly WeakReference<object> _page;
    private readonly WeakReference<object>? _bindingContext;
    private readonly IAlertSink _sink;
    private bool _reported;

    internal PageLifecycleRegistration(string pageName, object page, object? bindingContext, IAlertSink sink) {
        PageName = pageName;
        BindingContextTypeName = bindingContext?.GetType().Name;
        _page = new WeakReference<object>(page);
        _bindingContext = bindingContext is null ? null : new WeakReference<object>(bindingContext);
        _sink = sink;
    }

    /// <summary>
    /// Gets the page name used in alerts.
    /// </summary>
    public string PageName { get; }

    /// <summary>
    /// Gets the BindingContext type name captured at tracking time, or <see langword="null"/> when there was none.
    /// </summary>
    public string? BindingContextTypeName { get; }

    /// <summary>
    /// Gets a value indicating whether the BindingContext was reported as leaked.
    /// </summary>
    public bool HasLeaked { get; private set; }

    /// <summary>
    /// Forces collections and verifies that the BindingContext was released.
    /// </summary>
    /// <returns>
    /// <see langword="true"/> when the page is still alive (no verdict possible), there is no
    /// BindingContext, or it was collected; otherwise <see langword="false"/>.
    /// </returns>
    public bool Verify() {
        if(_bindingContext is null) {
            return true;
        }

#pragma warning disable S1215 // GC.Collect is required to deterministically verify BindingContext/view model release after a page unload.
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
#pragma warning restore S1215

        if(IsAlive(_page)) {
            // The page owns its BindingContext; judging it now would always look like a leak.
            return true;
        }

        if(!_bindingContext.TryGetTarget(out var viewModel)) {
            return true;
        }

        HasLeaked = true;
        if(!_reported) {
            _reported = true;
            _sink.Publish(new MemoryAlert(
                DateTimeOffset.UtcNow,
                LeakSeverity.Warning,
                LeakCategory.ObjectSurvival,
                viewModel.GetType().Name,
                "MAUI page '" + PageName + "' unloaded but BindingContext/view model was not released."));
        }

        return false;
    }

    /// <summary>
    /// Checks liveness in its own frame: a target read in the same frame that calls
    /// <c>GC.Collect</c> can be kept alive by the JIT and would fake a leak.
    /// </summary>
    /// <param name="reference">The weak reference to check.</param>
    /// <returns><see langword="true"/> when the target is still alive.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool IsAlive(WeakReference<object> reference) => reference.TryGetTarget(out _);
}
