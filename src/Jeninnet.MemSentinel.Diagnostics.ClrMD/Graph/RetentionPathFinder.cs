//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Diagnostics.ClrMD.Graph;

/// <summary>
/// Finds shortest retention paths from GC roots to a target object.
/// </summary>
public static class RetentionPathFinder {
    /// <summary>
    /// Finds shortest retention paths from roots to the target object.
    /// </summary>
    /// <param name="targetAddress">The target object address.</param>
    /// <param name="graph">The reverse reference graph.</param>
    /// <param name="roots">Known GC roots.</param>
    /// <param name="options">Search options.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Paths ordered by length (shortest first).</returns>
    /// <exception cref="ArgumentNullException"><paramref name="graph"/> or <paramref name="roots"/> is <see langword="null"/>.</exception>
    public static IReadOnlyList<RetentionPath> FindShortestPaths(
        ulong targetAddress,
        ReverseReferenceGraph graph,
        IReadOnlyDictionary<ulong, RetentionRoot> roots,
        RetentionPathFinderOptions? options = null,
        CancellationToken cancellationToken = default) {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(roots);
        options ??= new RetentionPathFinderOptions();
        options.Validate();

        var results = new List<RetentionPath>(options.MaxPaths);
        var parent = new Dictionary<ulong, ulong>();
        var visited = new HashSet<ulong>();
        var queue = new Queue<ulong>();
        var sw = Stopwatch.StartNew();

        visited.Add(targetAddress);
        queue.Enqueue(targetAddress);

        if(roots.TryGetValue(targetAddress, out var selfRoot)) {
            results.Add(BuildPath(targetAddress, targetAddress, parent, graph, roots, selfRoot));
            return results;
        }

        while(queue.Count > 0) {
            cancellationToken.ThrowIfCancellationRequested();
            if(sw.Elapsed > options.MaxDuration || visited.Count > options.MaxVisitedNodes) {
                break;
            }

            var current = queue.Dequeue();
            if(!graph.ReverseEdges.TryGetValue(current, out var referrers)) {
                continue;
            }

            for(var i = 0; i < referrers.Count; i++) {
                cancellationToken.ThrowIfCancellationRequested();
                var referrer = referrers[i];
                if(!visited.Add(referrer)) {
                    continue;
                }

                parent[referrer] = current;

                if(roots.TryGetValue(referrer, out var root)) {
                    results.Add(BuildPath(referrer, targetAddress, parent, graph, roots, root));
                    if(results.Count >= options.MaxPaths) {
                        return results;
                    }

                    continue;
                }

                if(visited.Count > options.MaxVisitedNodes) {
                    return results;
                }

                queue.Enqueue(referrer);
            }
        }

        return results;
    }

    private static RetentionPath BuildPath(
        ulong rootAddress,
        ulong targetAddress,
        Dictionary<ulong, ulong> parent,
        ReverseReferenceGraph graph,
        IReadOnlyDictionary<ulong, RetentionRoot> roots,
        RetentionRoot root) {
        var reversed = new List<RetentionPathSegment>();
        var rootDescription = string.IsNullOrWhiteSpace(root.Name) ? root.Kind : root.Kind + ": " + root.Name;
        reversed.Add(new RetentionPathSegment(rootAddress, rootDescription));

        var current = rootAddress;
        while(current != targetAddress) {
            if(!parent.TryGetValue(current, out var next)) {
                break;
            }

            current = next;
            reversed.Add(new RetentionPathSegment(current, DescribeNode(current, graph, roots)));
        }

        // The BFS walked referrers from the target outward, so parent[node] is the next node
        // toward the target. Following it from the root yields the segments root-to-target.
        return new RetentionPath(reversed);
    }

    private static string DescribeNode(ulong address, ReverseReferenceGraph graph, IReadOnlyDictionary<ulong, RetentionRoot> roots) {
        if(roots.TryGetValue(address, out var root)) {
            return string.IsNullOrWhiteSpace(root.Name) ? root.Kind : root.Kind + ": " + root.Name;
        }

        if(graph.Nodes.TryGetValue(address, out var node)) {
            var typeName = node.TypeName;
            if(typeName?.Length > 0) {
                return typeName;
            }
        }

        return $"0x{address:x}";
    }
}
