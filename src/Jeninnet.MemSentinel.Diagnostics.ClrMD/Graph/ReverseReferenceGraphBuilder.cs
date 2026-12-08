//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Diagnostics.ClrMD.Graph;

/// <summary>
/// Builds a bounded reverse reference graph from a CLR heap.
/// </summary>
public static class ReverseReferenceGraphBuilder {
    /// <summary>
    /// Builds a reverse reference graph for a target type name.
    /// </summary>
    /// <param name="heap">The CLR heap to scan.</param>
    /// <param name="targetTypeName">The target type name to find.</param>
    /// <param name="options">Build limits.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The built graph.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="heap"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="targetTypeName"/> is null or whitespace.</exception>
    public static ReverseReferenceGraph Build(
        ClrHeap heap,
        string targetTypeName,
        ReverseGraphBuildOptions? options = null,
        CancellationToken cancellationToken = default) {
        ArgumentNullException.ThrowIfNull(heap);

        if(string.IsNullOrWhiteSpace(targetTypeName)) {
            throw new ArgumentException("Target type name is required.", nameof(targetTypeName));
        }

        options ??= new ReverseGraphBuildOptions();
        options.Validate();

        var targets = new List<ReferenceGraphNode>();
        var nodes = new Dictionary<ulong, ReferenceGraphNode>();
        var reverseEdges = new Dictionary<ulong, List<ulong>>();
        var scanned = 0;
        var edgeCount = 0;
        var truncated = false;
        var sw = Stopwatch.StartNew();

        foreach(var obj in heap.EnumerateObjects(carefully: true)) {
            cancellationToken.ThrowIfCancellationRequested();

            if(scanned >= options.MaxObjectsScanned || sw.Elapsed > options.MaxDuration) {
                truncated = true;
                break;
            }

            scanned++;
            if(!obj.IsValid || obj.IsFree) {
                continue;
            }

            var typeName = obj.Type?.Name;
            var node = new ReferenceGraphNode(obj.Address, typeName, obj.Size);

            var isTarget = string.Equals(typeName, targetTypeName, StringComparison.Ordinal);
            if(isTarget) {
                targets.Add(node);
            }

            if((isTarget || nodes.Count < options.MaxNodes) && !nodes.ContainsKey(node.Address)) {
                if(nodes.Count >= options.MaxNodes) {
                    // Only targets reach this branch when the budget is full; they are always
                    // kept for correctness, but the result is truncated.
                    truncated = true;
                }

                nodes[node.Address] = node;
            }

            if(edgeCount >= options.MaxEdges) {
                truncated = true;
                break;
            }

            foreach(var reference in obj.EnumerateReferences(carefully: true, considerDependantHandles: true)) {
                cancellationToken.ThrowIfCancellationRequested();

                if(!reference.IsValid || reference.IsFree) {
                    continue;
                }

                if(edgeCount >= options.MaxEdges) {
                    truncated = true;
                    break;
                }

                if(!reverseEdges.TryGetValue(reference.Address, out var referrers)) {
                    if(reverseEdges.Count >= options.MaxNodes) {
                        truncated = true;
                        break;
                    }

                    referrers = [with(1)];
                    reverseEdges[reference.Address] = referrers;
                }

                // Avoid duplicate self/duplicate edge in common case.
                if(referrers.Count == 0 || referrers[^1] != obj.Address) {
                    referrers.Add(obj.Address);
                    edgeCount++;
                }

                if(!nodes.ContainsKey(reference.Address)) {
                    if(nodes.Count < options.MaxNodes) {
                        nodes[reference.Address] = new ReferenceGraphNode(reference.Address, reference.Type?.Name, reference.Size);
                    } else {
                        truncated = true;
                    }
                }
            }

            if(truncated) {
                break;
            }
        }

        return new ReverseReferenceGraph(targets, nodes, reverseEdges, scanned, truncated);
    }
}
