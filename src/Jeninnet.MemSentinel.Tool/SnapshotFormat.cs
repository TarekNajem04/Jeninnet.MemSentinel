//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
using System.Security.Cryptography;

namespace Jeninnet.MemSentinel.Tool;

/// <summary>
/// Snapshot format version and options-hash computation.
/// </summary>
public static class SnapshotFormat {
    /// <summary>
    /// The only snapshot format version this tool reads and writes.
    /// </summary>
    public const int Version = 1;

    /// <summary>
    /// Computes the opaque options hash recorded in snapshot files.
    /// </summary>
    /// <param name="options">The analysis budgets used at capture time.</param>
    /// <returns>Lowercase hex SHA-256 over the canonical budget string.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> is <see langword="null"/>.</exception>
    public static string ComputeOptionsHash(DumpAnalysisOptions options) {
        ArgumentNullException.ThrowIfNull(options);

        var canonical = string.Join(
            ";",
            "memsentinel-snapshot-v1",
            "graph:" + options.Graph.MaxObjectsScanned.ToString(System.Globalization.CultureInfo.InvariantCulture)
                + "," + options.Graph.MaxNodes.ToString(System.Globalization.CultureInfo.InvariantCulture)
                + "," + options.Graph.MaxEdges.ToString(System.Globalization.CultureInfo.InvariantCulture)
                + "," + options.Graph.MaxDuration.Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture),
            "finder:" + options.Finder.MaxPaths.ToString(System.Globalization.CultureInfo.InvariantCulture)
                + "," + options.Finder.MaxVisitedNodes.ToString(System.Globalization.CultureInfo.InvariantCulture)
                + "," + options.Finder.MaxDuration.Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture),
            "dominator:" + options.Dominator.MaxNodesForExact.ToString(System.Globalization.CultureInfo.InvariantCulture)
                + "," + options.Dominator.MaxDuration.Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture));
        var bytes = System.Text.Encoding.UTF8.GetBytes(canonical);
        var hash = SHA256.HashData(bytes);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
