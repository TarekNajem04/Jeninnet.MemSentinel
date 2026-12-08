//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
using System.Collections.ObjectModel;

namespace Jeninnet.MemSentinel.Diagnostics.ClrMD.Graph;

/// <summary>
/// Represents a bounded reverse reference graph.
/// </summary>
/// <remarks>
/// All collections are defensively copied and exposed read-only: the graph is shared by the path
/// finder and the dominator analysis, and a consumer must not be able to mutate its state.
/// </remarks>
public sealed class ReverseReferenceGraph {
    /// <summary>
    /// Initializes a new instance of the <see cref="ReverseReferenceGraph"/> class.
    /// </summary>
    /// <param name="targets">The target nodes.</param>
    /// <param name="nodes">Known nodes by address.</param>
    /// <param name="reverseEdges">Reverse edges map.</param>
    /// <param name="scannedObjectCount">Number of scanned heap objects.</param>
    /// <param name="wasTruncated">Whether limits truncated the graph.</param>
    /// <exception cref="ArgumentNullException">A collection argument is <see langword="null"/>.</exception>
    public ReverseReferenceGraph(
        IReadOnlyList<ReferenceGraphNode> targets,
        IReadOnlyDictionary<ulong, ReferenceGraphNode> nodes,
        IReadOnlyDictionary<ulong, List<ulong>> reverseEdges,
        int scannedObjectCount,
        bool wasTruncated) {
        ArgumentNullException.ThrowIfNull(targets);
        ArgumentNullException.ThrowIfNull(nodes);
        ArgumentNullException.ThrowIfNull(reverseEdges);

        Targets = Array.AsReadOnly(targets.ToArray());
        Nodes = new ReadOnlyDictionary<ulong, ReferenceGraphNode>(new Dictionary<ulong, ReferenceGraphNode>(nodes));

        var edges = new Dictionary<ulong, IReadOnlyList<ulong>>(reverseEdges.Count);
        foreach(var pair in reverseEdges) {
            edges[pair.Key] = Array.AsReadOnly(pair.Value.ToArray());
        }

        ReverseEdges = new ReadOnlyDictionary<ulong, IReadOnlyList<ulong>>(edges);
        ScannedObjectCount = scannedObjectCount;
        WasTruncated = wasTruncated;
    }

    /// <summary>
    /// Gets target nodes matching the requested type.
    /// </summary>
    public IReadOnlyList<ReferenceGraphNode> Targets { get; }

    /// <summary>
    /// Gets known nodes by address.
    /// </summary>
    public IReadOnlyDictionary<ulong, ReferenceGraphNode> Nodes { get; }

    /// <summary>
    /// Gets reverse edges: referent address to referrer addresses (read-only).
    /// </summary>
    public IReadOnlyDictionary<ulong, IReadOnlyList<ulong>> ReverseEdges { get; }

    /// <summary>
    /// Gets the number of heap objects scanned.
    /// </summary>
    public int ScannedObjectCount { get; }

    /// <summary>
    /// Gets a value indicating whether the graph was truncated by limits.
    /// </summary>
    public bool WasTruncated { get; }
}
