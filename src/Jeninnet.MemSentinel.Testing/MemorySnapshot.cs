//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Testing;

/// <summary>
/// An immutable view of a probe after a collection round: tracked count, survivors, and traffic.
/// </summary>
public sealed class MemorySnapshot {
    internal MemorySnapshot(DateTimeOffset capturedAt, int trackedCount, IReadOnlyList<LeakedObject> leakedObjects, MemoryTraffic traffic) {
        CapturedAt = capturedAt;
        TrackedCount = trackedCount;
        LeakedObjects = leakedObjects;
        Traffic = traffic;
    }

    /// <summary>
    /// Gets the UTC capture timestamp.
    /// </summary>
    public DateTimeOffset CapturedAt { get; }

    /// <summary>
    /// Gets the total number of objects tracked by the probe, including ones already collected.
    /// </summary>
    public int TrackedCount { get; }

    /// <summary>
    /// Gets the objects that survived the collection rounds, ordered by type name then tag.
    /// </summary>
    public IReadOnlyList<LeakedObject> LeakedObjects { get; }

    /// <summary>
    /// Gets the allocation traffic since the previous capture (or since the probe was created).
    /// </summary>
    public MemoryTraffic Traffic { get; }

    /// <summary>
    /// Gets a value indicating whether any tracked object survived.
    /// </summary>
    public bool HasLeaks => LeakedObjects.Count > 0;

    /// <summary>
    /// Diffs this snapshot against an earlier baseline.
    /// </summary>
    /// <param name="baseline">The earlier snapshot.</param>
    /// <returns>New and resolved leaks plus the allocation delta.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="baseline"/> is <see langword="null"/>.</exception>
    public MemorySnapshotDiff Diff(MemorySnapshot baseline) {
        ArgumentNullException.ThrowIfNull(baseline);

        var baselineCounts = CountByKey(baseline.LeakedObjects);
        var currentCounts = CountByKey(LeakedObjects);

        var newLeaks = new List<LeakedObject>();
        foreach(var item in LeakedObjects) {
            if(baselineCounts.TryGetValue(item.Key, out var remaining) && remaining > 0) {
                baselineCounts[item.Key] = remaining - 1;
            } else {
                newLeaks.Add(item);
            }
        }

        var resolved = new List<LeakedObject>();
        foreach(var item in baseline.LeakedObjects) {
            if(currentCounts.TryGetValue(item.Key, out var remaining) && remaining > 0) {
                currentCounts[item.Key] = remaining - 1;
            } else {
                resolved.Add(item);
            }
        }

        return new MemorySnapshotDiff(newLeaks, resolved, Traffic.AllocatedBytes - baseline.Traffic.AllocatedBytes);
    }

    /// <summary>
    /// Renders a deterministic human-readable summary used in assertion messages.
    /// </summary>
    /// <returns>One header line plus one line per leaked object.</returns>
    public string Describe() {
        var text = new System.Text.StringBuilder();
        text.Append("Memory snapshot ").Append(CapturedAt.ToString("O", CultureInfo.InvariantCulture))
            .Append(": ").Append(TrackedCount.ToString(CultureInfo.InvariantCulture)).Append(" tracked, ")
            .Append(LeakedObjects.Count.ToString(CultureInfo.InvariantCulture)).Append(" leaked, ")
            .Append(Traffic.AllocatedBytes.ToString(CultureInfo.InvariantCulture)).Append(" allocated bytes.");
        foreach(var leaked in LeakedObjects) {
            text.Append(Environment.NewLine).Append("  ").Append(leaked.TypeName)
                .Append(leaked.Tag is null ? string.Empty : " [" + leaked.Tag + "]")
                .Append(" survived ").Append(leaked.SurvivedCollections.ToString(CultureInfo.InvariantCulture)).Append(" Gen2 collection(s)");
        }

        return text.ToString();
    }

    private static Dictionary<string, int> CountByKey(IReadOnlyList<LeakedObject> items) =>
        items.GroupBy(static item => item.Key, StringComparer.Ordinal)
            .ToDictionary(static group => group.Key, static group => group.Count(), StringComparer.Ordinal);
}
