//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
using Jeninnet.MemSentinel.Core.Tracking;

namespace Jeninnet.MemSentinel.Core.Abstractions;

/// <summary>
/// Immutable inputs handed to a pluggable heuristic for one surviving tracked object.
/// </summary>
/// <remarks>
/// The context is valid only for the duration of the <see cref="ILeakHeuristicEvaluator.Evaluate"/>
/// call: <see cref="Target"/> is borrowed, not owned. A heuristic must not store the target, the
/// context, or the underlying entry anywhere that outlives the call, otherwise the heuristic
/// itself becomes the leak.
/// </remarks>
public sealed class LeakEvaluationContext {
    internal LeakEvaluationContext(TrackedObjectEntry entry, object target, int currentGen2Count) {
        Target = target;
        TypeName = entry.TypeName;
        Tag = entry.Tag;
        MaxSurvivedGen2Collections = entry.MaxSurvivedGen2Collections;
        CurrentGen2Count = currentGen2Count;
        SurvivedGen2Collections = currentGen2Count - entry.InitialGen2Count;
    }

    /// <summary>
    /// Gets the surviving object. Borrowed for the call only; never retain it.
    /// </summary>
    public object Target { get; }

    /// <summary>
    /// Gets the runtime type name of the object.
    /// </summary>
    public string TypeName { get; }

    /// <summary>
    /// Gets the optional diagnostic tag supplied when the object was watched.
    /// </summary>
    public string? Tag { get; }

    /// <summary>
    /// Gets the number of Gen2 collections survived since the object was watched.
    /// </summary>
    public int SurvivedGen2Collections { get; }

    /// <summary>
    /// Gets the configured survival threshold for this object.
    /// </summary>
    public int MaxSurvivedGen2Collections { get; }

    /// <summary>
    /// Gets the Gen2 collection count observed for this evaluation round.
    /// </summary>
    public int CurrentGen2Count { get; }
}
