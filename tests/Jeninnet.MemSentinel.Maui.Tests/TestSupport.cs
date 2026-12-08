//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Maui.Tests;

/// <summary>
/// Records watch registrations without starting an engine.
/// </summary>
internal sealed class RecordingSentinel : IMemSentinel {
    /// <summary>
    /// Gets the recorded registrations. Targets are weak, exactly like the engine's tracker,
    /// so the fake never keeps a page alive and distorts release verification.
    /// </summary>
    public List<(WeakReference<object> Target, string? Tag, int? MaxSurvived)> Watched { get; } = [];

    /// <inheritdoc />
    public void Watch(object target, string? tag = null, int? maxSurvivedGen2Collections = null) {
        Watched.Add((new WeakReference<object>(target), tag, maxSurvivedGen2Collections));
    }
}

/// <summary>
/// Collects published alerts for assertions.
/// </summary>
internal sealed class RecordingSink : IAlertSink {
    /// <summary>
    /// Gets the published alerts.
    /// </summary>
    public List<MemoryAlert> Alerts { get; } = [];

    /// <inheritdoc />
    public void Publish(MemoryAlert alert) {
        ArgumentNullException.ThrowIfNull(alert);
        Alerts.Add(alert);
    }
}

/// <summary>
/// A view-model stand-in with a stable type name.
/// </summary>
internal sealed class ViewModel {
    /// <summary>
    /// Gets or sets an arbitrary version used to keep the type non-empty.
    /// </summary>
    public int Version { get; set; }
}
