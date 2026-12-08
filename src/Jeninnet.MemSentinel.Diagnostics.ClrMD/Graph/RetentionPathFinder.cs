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

        return new PathSearch(graph, roots, options, targetAddress).Run(cancellationToken);
    }

    /// <summary>
    /// Breadth-first retention search state. A dedicated worker keeps the public entry point
    /// readable while every expansion helper stays within analyzer budgets.
    /// </summary>
    private sealed class PathSearch {
        private readonly ReverseReferenceGraph _graph;
        private readonly IReadOnlyDictionary<ulong, RetentionRoot> _roots;
        private readonly RetentionPathFinderOptions _options;
        private readonly ulong _targetAddress;
        private readonly Dictionary<ulong, ulong> _parent = [];
        private readonly HashSet<ulong> _visited = [];
        private readonly Queue<ulong> _queue = [];
        private readonly List<RetentionPath> _results = [];
        private readonly Stopwatch _sw = Stopwatch.StartNew();

        internal PathSearch(
            ReverseReferenceGraph graph,
            IReadOnlyDictionary<ulong, RetentionRoot> roots,
            RetentionPathFinderOptions options,
            ulong targetAddress) {
            _graph = graph;
            _roots = roots;
            _options = options;
            _targetAddress = targetAddress;
        }

        internal List<RetentionPath> Run(CancellationToken cancellationToken) {
            _visited.Add(_targetAddress);
            _queue.Enqueue(_targetAddress);

            if(_roots.TryGetValue(_targetAddress, out var selfRoot)) {
                _results.Add(BuildPath(_targetAddress, _targetAddress, _parent, _graph, _roots, selfRoot));
                return _results;
            }

            while(_queue.Count > 0) {
                cancellationToken.ThrowIfCancellationRequested();
                if(_sw.Elapsed > _options.MaxDuration || _visited.Count > _options.MaxVisitedNodes) {
                    break;
                }

                if(ExpandNext(cancellationToken)) {
                    break;
                }
            }

            return _results;
        }

        /// <summary>
        /// Expands one dequeued node.
        /// </summary>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>True when the result set is complete.</returns>
        private bool ExpandNext(CancellationToken cancellationToken) {
            var current = _queue.Dequeue();
            if(!_graph.ReverseEdges.TryGetValue(current, out var referrers)) {
                return false;
            }

            foreach(var referrer in referrers) {
                cancellationToken.ThrowIfCancellationRequested();
                if(ProcessReferrer(referrer, current)) {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Records one referrer edge.
        /// </summary>
        /// <param name="referrer">The referring object address.</param>
        /// <param name="current">The dequeued object the referrer points to.</param>
        /// <returns>True when the result set is complete.</returns>
        private bool ProcessReferrer(ulong referrer, ulong current) {
            if(!_visited.Add(referrer)) {
                return false;
            }

            _parent[referrer] = current;

            if(_roots.TryGetValue(referrer, out var root)) {
                _results.Add(BuildPath(referrer, _targetAddress, _parent, _graph, _roots, root));
                return _results.Count >= _options.MaxPaths;
            }

            if(_visited.Count > _options.MaxVisitedNodes) {
                return true;
            }

            _queue.Enqueue(referrer);
            return false;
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
}
