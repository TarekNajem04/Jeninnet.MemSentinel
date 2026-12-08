//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
using System.Runtime.CompilerServices;

namespace Jeninnet.MemSentinel.Desktop;

/// <summary>
/// Verifies that a closed window or form released its view model.
/// </summary>
/// <remarks>
/// Holds the owner and the view model through <see cref="WeakReference{T}"/> only.
/// <see cref="Verify"/> forces full collections and gives a verdict only once the owner itself is
/// gone: while the window/form is alive it owns its <c>DataContext</c>/fields, so judging the view
/// model earlier would always look like a leak. Call it after the owner has been released (a
/// dispatcher callback, a teardown path, or a test). The first failing verification publishes an
/// alert and later calls return the same verdict without republishing.
/// </remarks>
public sealed class LifecycleRegistration {
    private readonly WeakReference<object> _owner;
    private readonly WeakReference<object>? _viewModel;
    private readonly IAlertSink _sink;
    private readonly string _ownerKind;
    private bool _reported;

    internal LifecycleRegistration(object owner, string ownerKind, object? viewModel, IAlertSink sink) {
        _owner = new WeakReference<object>(owner);
        _ownerKind = ownerKind;
        _sink = sink;
        OwnerName = owner.GetType().Name;
        ViewModelTypeName = viewModel?.GetType().Name;
        _viewModel = viewModel is null ? null : new WeakReference<object>(viewModel);
    }

    /// <summary>
    /// Gets the runtime type name of the tracked window or form.
    /// </summary>
    public string OwnerName { get; }

    /// <summary>
    /// Gets the view model type name captured at tracking time, or <see langword="null"/> when none was supplied.
    /// </summary>
    public string? ViewModelTypeName { get; }

    /// <summary>
    /// Gets a value indicating whether the view model was reported as leaked.
    /// </summary>
    public bool HasLeaked { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the owner's close/dispose event was observed.
    /// </summary>
    public bool IsClosed { get; private set; }

    /// <summary>
    /// Records that the owner was closed or disposed. Verification itself stays deferred: the
    /// owner is still alive while raising its own event.
    /// </summary>
    public void MarkClosed() => IsClosed = true;

    /// <summary>
    /// Forces collections and verifies that the view model was released after the owner.
    /// </summary>
    /// <returns>
    /// <see langword="true"/> when the owner is still alive (no verdict possible), there is no view
    /// model, or it was collected; otherwise <see langword="false"/>.
    /// </returns>
    public bool Verify() {
        if(_viewModel is null) {
            return true;
        }

#pragma warning disable S1215 // GC.Collect is required to deterministically verify view model release after a window/form is released.
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
#pragma warning restore S1215

        if(IsAlive(_owner)) {
            // The owner still holds the view model; a verdict now would be a guaranteed false positive.
            return true;
        }

        if(!_viewModel.TryGetTarget(out var viewModel)) {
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
                _ownerKind + " '" + OwnerName + "' closed but view model was not released."));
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
