//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Tool;

/// <summary>
/// Versioned heap snapshot: per-type counts and bytes plus the options hash that makes
/// two snapshots comparable. Written by <c>analyze --snapshot-out</c>, read by <c>budget</c>.
/// </summary>
public sealed class HeapSnapshot {
    /// <summary>
    /// Gets or sets the snapshot format version. Must equal <see cref="SnapshotFormat.Version"/>.
    /// </summary>
    public int FormatVersion { get; set; } = SnapshotFormat.Version;

    /// <summary>
    /// Gets or sets the opaque options hash recorded at capture time. Snapshots with
    /// different hashes were captured under different budgets and are not comparable.
    /// </summary>
    public string OptionsHash { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the capture timestamp.
    /// </summary>
    public DateTimeOffset CapturedAt { get; set; }

    /// <summary>
    /// Gets or sets the per-type rows, sorted by type name for deterministic files.
    /// </summary>
    public List<HeapTypeEntry> Types { get; set; } = [];
}
