//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Heuristics;

/// <summary>
/// Evaluates whether a tracked object has survived too many Gen2 garbage collections.
/// </summary>
public sealed class ObjectSurvivalHeuristic : ILeakHeuristic {
    /// <inheritdoc />
    public string Name => "ObjectSurvival";

    /// <inheritdoc />
    public LeakCategory Category => LeakCategory.ObjectSurvival;

    /// <summary>
    /// Evaluates a tracked entry against the current Gen2 collection count.
    /// </summary>
    /// <param name="entry">The tracked object entry.</param>
    /// <param name="currentGen2Count">The current Gen2 collection count.</param>
    /// <returns>An alert when the survival threshold is reached; otherwise <see langword="null"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="entry"/> is <see langword="null"/>.</exception>
    public static MemoryAlert? Evaluate(TrackedObjectEntry entry, int currentGen2Count) {
        if(entry is null) {
            throw new ArgumentNullException(nameof(entry));
        }

        if(!entry.Reference.TryGetTarget(out _)) {
            return null;
        }

        var survivedCollections = currentGen2Count - entry.InitialGen2Count;
        if(survivedCollections < entry.MaxSurvivedGen2Collections) {
            return null;
        }

        var severity = survivedCollections >= 2 ? LeakSeverity.Critical : LeakSeverity.Warning;

        return new MemoryAlert(
            DateTimeOffset.UtcNow,
            severity,
            LeakCategory.ObjectSurvival,
            entry.TypeName,
            $"Object '{entry.TypeName}' (tag: {entry.Tag ?? "none"}) survived {survivedCollections} Gen2 GC collections (threshold: {entry.MaxSurvivedGen2Collections}).",
            null);
    }
}
