//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Abstractions;

/// <summary>
/// A leak heuristic the engine executes for every surviving tracked object.
/// </summary>
/// <remarks>
/// <para><strong>Preconditions</strong></para>
/// <list type="bullet">
/// <item><see cref="LeakEvaluationContext"/> is non-null and its <see cref="LeakEvaluationContext.Target"/> is reachable for the duration of the call.</item>
/// <item>The heuristic has been registered through <see cref="MemSentinelOptions.AddHeuristic"/>; the engine invokes registered heuristics in registration order after the built-in survival check declines to alert.</item>
/// </list>
/// <para><strong>Invariants</strong></para>
/// <list type="bullet">
/// <item>Implementations are deterministic for a given context: the same context must produce the same result.</item>
/// <item>Implementations never retain the target, the context, or engine internals beyond the call.</item>
/// <item>Implementations return at most one alert and should complete quickly: they run on the engine's evaluation path, under the same one-alert-per-target and bounded-queue budgets as built-in heuristics.</item>
/// <item>Implementations may throw; the engine isolates the failure and continues with the next heuristic. A throw is never propagated to the monitored application.</item>
/// </list>
/// <para><strong>Postconditions</strong></para>
/// <list type="bullet">
/// <item>Returning a non-null alert publishes it (after optional retention-path enrichment) and removes the target from active tracking.</item>
/// <item>Returning <see langword="null"/> leaves the target tracked for the next Gen2 evaluation round.</item>
/// </list>
/// </remarks>
public interface ILeakHeuristicEvaluator : ILeakHeuristic {
    /// <summary>
    /// Evaluates one surviving object and optionally produces an alert.
    /// </summary>
    /// <param name="context">The immutable evaluation inputs. Do not retain them.</param>
    /// <returns>An alert to publish, or <see langword="null"/> to keep tracking.</returns>
    MemoryAlert? Evaluate(LeakEvaluationContext context);
}
