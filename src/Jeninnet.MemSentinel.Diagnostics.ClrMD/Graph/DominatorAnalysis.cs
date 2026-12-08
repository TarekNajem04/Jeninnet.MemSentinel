//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Diagnostics.ClrMD.Graph;

/// <summary>
/// Computes immediate dominators and retained sizes over a bounded reference graph.
/// </summary>
/// <remarks>
/// Exact Cooper-Harvey-Kennedy immediate dominators over the root-reachable subgraph, followed by
/// bottom-up retained-size accumulation over the dominator tree (saturating on overflow).
/// Multi-root heaps are joined under a synthetic super-root (an address no real object can hold),
/// so nodes reachable from several roots are attributed to no single root — exactly matching the
/// "freeing X releases N bytes" semantics. Unreachable objects are excluded entirely: the next
/// collection would reclaim them without any action.
/// Over budget (truncated input, the node-count gate, or the duration backstop) the result degrades
/// deterministically to shallow object-size sums labeled
/// <see cref="DominatorResult.IsApproximate"/>. Cancellation is honored; every loop is budgeted,
/// so the analysis never hangs.
/// </remarks>
public static class DominatorAnalysis {
    /// <summary>
    /// Synthetic super-root joining every retention root (no real object can hold this address).
    /// </summary>
    private const ulong SUPER_ROOT = ulong.MaxValue;

    /// <summary>
    /// Computes dominators and retained sizes for a reference graph.
    /// </summary>
    /// <param name="graph">The bounded reverse reference graph.</param>
    /// <param name="roots">Known GC roots keyed by object address.</param>
    /// <param name="options">Analysis budgets.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Per-address retained bytes and immediate dominators.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="graph"/> or <paramref name="roots"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">An analysis budget is invalid.</exception>
    public static DominatorResult Compute(
        ReverseReferenceGraph graph,
        IReadOnlyDictionary<ulong, RetentionRoot> roots,
        DominatorOptions? options = null,
        CancellationToken cancellationToken = default) {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(roots);
        options ??= new DominatorOptions();
        options.Validate();
        cancellationToken.ThrowIfCancellationRequested();

        // Forward edges (referrer -> referents), inverted from the stored reverse map, plus sizes.
        var sizes = CollectSizes(graph);
        var forward = new Dictionary<ulong, List<ulong>>();
        AddReverseEdges(graph, forward, sizes, cancellationToken);
        foreach(var key in roots.Keys.Where(key => !sizes.ContainsKey(key))) {
            sizes[key] = 0;
        }

        // Reachable set: roots plus forward flood. Unreachable objects are excluded.
        var reachable = FloodReachable(roots, forward, cancellationToken);

        if(graph.WasTruncated || reachable.Count > options.MaxNodesForExact) {
            return ShallowFallback(sizes, reachable);
        }

        return ComputeExact(forward, graph.ReverseEdges, sizes, reachable, roots, options, cancellationToken);
    }

    private static Dictionary<ulong, ulong> CollectSizes(ReverseReferenceGraph graph) {
        var sizes = new Dictionary<ulong, ulong>();
        foreach(var node in graph.Nodes) {
            sizes[node.Key] = node.Value.Size;
        }

        return sizes;
    }

    private static void AddReverseEdges(
        ReverseReferenceGraph graph,
        Dictionary<ulong, List<ulong>> forward,
        Dictionary<ulong, ulong> sizes,
        CancellationToken cancellationToken) {
        foreach(var entry in graph.ReverseEdges) {
            var referent = entry.Key;
            var referrers = entry.Value;
            for(var i = 0; i < referrers.Count; i++) {
                cancellationToken.ThrowIfCancellationRequested();
                var referrer = referrers[i];
                if(!forward.TryGetValue(referrer, out var referents)) {
                    referents = [];
                    forward[referrer] = referents;
                }

                referents.Add(referent);
                if(!sizes.ContainsKey(referrer)) {
                    sizes[referrer] = 0;
                }
            }

            if(!sizes.ContainsKey(referent)) {
                sizes[referent] = 0;
            }
        }
    }

    private static HashSet<ulong> FloodReachable(
        IReadOnlyDictionary<ulong, RetentionRoot> roots,
        Dictionary<ulong, List<ulong>> forward,
        CancellationToken cancellationToken) {
        var reachable = new HashSet<ulong>();
        var stack = new Stack<ulong>();
        foreach(var key in roots.Keys.Where(key => !reachable.Contains(key))) {
            reachable.Add(key);
            stack.Push(key);
        }

        while(stack.Count > 0) {
            cancellationToken.ThrowIfCancellationRequested();
            var current = stack.Pop();
            if(!forward.TryGetValue(current, out var referents)) {
                continue;
            }

            for(var i = 0; i < referents.Count; i++) {
                if(reachable.Add(referents[i])) {
                    stack.Push(referents[i]);
                }
            }
        }

        return reachable;
    }

    private static DominatorResult ComputeExact(
        Dictionary<ulong, List<ulong>> forward,
        IReadOnlyDictionary<ulong, IReadOnlyList<ulong>> reverse,
        Dictionary<ulong, ulong> sizes,
        HashSet<ulong> reachable,
        IReadOnlyDictionary<ulong, RetentionRoot> roots,
        DominatorOptions options,
        CancellationToken cancellationToken) =>
        new ExactDominatorSolver(forward, reverse, sizes, reachable, roots, options).Solve(cancellationToken);

    /// <summary>
    /// Cooper-Harvey-Kennedy solver state. A dedicated worker keeps every phase within
    /// analyzer budgets while the timeout and cancellation backstops stay identical.
    /// </summary>
    private sealed class ExactDominatorSolver {
        private readonly Dictionary<ulong, List<ulong>> _forward;
        private readonly IReadOnlyDictionary<ulong, IReadOnlyList<ulong>> _reverse;
        private readonly Dictionary<ulong, ulong> _sizes;
        private readonly HashSet<ulong> _reachable;
        private readonly IReadOnlyDictionary<ulong, RetentionRoot> _roots;
        private readonly DominatorOptions _options;
        private readonly Stopwatch _watch = Stopwatch.StartNew();

        internal ExactDominatorSolver(
            Dictionary<ulong, List<ulong>> forward,
            IReadOnlyDictionary<ulong, IReadOnlyList<ulong>> reverse,
            Dictionary<ulong, ulong> sizes,
            HashSet<ulong> reachable,
            IReadOnlyDictionary<ulong, RetentionRoot> roots,
            DominatorOptions options) {
            _forward = forward;
            _reverse = reverse;
            _sizes = sizes;
            _reachable = reachable;
            _roots = roots;
            _options = options;
        }

        internal DominatorResult Solve(CancellationToken cancellationToken) {
            var computed = ComputeReversePostorder(cancellationToken);
            if(computed is null) {
                return ShallowFallback(_sizes, _reachable);
            }

            var (order, number) = computed.Value;
            var idom = IterateToFixpoint(order, number, cancellationToken);
            if(idom is null) {
                return ShallowFallback(_sizes, _reachable);
            }

            return AccumulateRetained(order, idom, cancellationToken);
        }

        /// <summary>
        /// Reverse postorder from the super-root; the super-root is order zero.
        /// </summary>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The order and numbering, or null when the duration backstop trips.</returns>
        private (List<ulong> Order, Dictionary<ulong, int> Number)? ComputeReversePostorder(CancellationToken cancellationToken) {
            var rootKeys = new List<ulong>(_roots.Keys).ToArray();
            var finish = new List<ulong>(_reachable.Count + 1);
            var visited = new HashSet<ulong> { SUPER_ROOT };
            var stack = new Stack<(ulong Node, int Next)>();
            stack.Push((SUPER_ROOT, 0));
            while(stack.Count > 0) {
                cancellationToken.ThrowIfCancellationRequested();
                if(_watch.Elapsed > _options.MaxDuration) {
                    return null;
                }

                var (node, next) = stack.Pop();
                var children = ChildrenOf(node, _forward, rootKeys);
                if(next < children.Count) {
                    stack.Push((node, next + 1));
                    if(visited.Add(children[next])) {
                        stack.Push((children[next], 0));
                    }

                    continue;
                }

                finish.Add(node);
            }

            var order = new List<ulong>(finish.Count);
            for(var i = finish.Count - 1; i >= 0; i--) {
                order.Add(finish[i]);
            }

            var number = new Dictionary<ulong, int>(order.Count);
            for(var i = 0; i < order.Count; i++) {
                number[order[i]] = i;
            }

            return (order, number);
        }

        /// <summary>
        /// Cooper-Harvey-Kennedy fixpoint: roots are dominated by the super-root; every other reachable
        /// node meets a processed predecessor in the first pass via its DFS-tree parent.
        /// </summary>
        /// <param name="order">Reverse postorder of reachable nodes.</param>
        /// <param name="number">Postorder numbering of reachable nodes.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The idom map, or null when a backstop trips so the caller degrades.</returns>
        private Dictionary<ulong, ulong>? IterateToFixpoint(
            List<ulong> order,
            Dictionary<ulong, int> number,
            CancellationToken cancellationToken) {
            var idom = new Dictionary<ulong, ulong> { [SUPER_ROOT] = SUPER_ROOT };
            var changed = true;
            var passes = 0;
            while(changed) {
                cancellationToken.ThrowIfCancellationRequested();
                if(_watch.Elapsed > _options.MaxDuration || passes > _reachable.Count + 1) {
                    return null;
                }

                changed = false;
                passes++;
                for(var i = 1; i < order.Count; i++) {
                    var finger = MeetPredecessors(order[i], idom, number);
                    if(finger is null) {
                        continue;
                    }

                    if(!idom.TryGetValue(order[i], out var current) || current != finger.Value) {
                        idom[order[i]] = finger.Value;
                        changed = true;
                    }
                }
            }

            return idom;
        }

        private ulong? MeetPredecessors(ulong node, Dictionary<ulong, ulong> idom, Dictionary<ulong, int> number) {
            ulong? finger = null;
            if(_reverse.TryGetValue(node, out var referrers)) {
                for(var j = 0; j < referrers.Count; j++) {
                    var predecessor = referrers[j];
                    if(!_reachable.Contains(predecessor) || !idom.ContainsKey(predecessor)) {
                        continue;
                    }

                    finger = finger is null ? predecessor : Intersect(finger.Value, predecessor, idom, number);
                }
            }

            if(_roots.ContainsKey(node)) {
                finger = finger is null ? SUPER_ROOT : Intersect(finger.Value, SUPER_ROOT, idom, number);
            }

            return finger;
        }

        /// <summary>
        /// Bottom-up accumulation over the dominator tree (a tree: reversed preorder is bottom-up).
        /// </summary>
        /// <param name="order">Reverse postorder of reachable nodes.</param>
        /// <param name="idom">Immediate-dominator map.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Per-address retained bytes and immediate dominators.</returns>
        private DominatorResult AccumulateRetained(
            List<ulong> order,
            Dictionary<ulong, ulong> idom,
            CancellationToken cancellationToken) {
            var childrenOf = BuildChildrenMap(idom);

            var retained = new Dictionary<ulong, ulong>(_reachable.Count + 1);
            for(var i = order.Count - 1; i >= 0; i--) {
                cancellationToken.ThrowIfCancellationRequested();
                var node = order[i];
                var sum = _sizes.TryGetValue(node, out var own) ? own : 0UL;
                if(childrenOf.TryGetValue(node, out var dominated)) {
                    for(var k = 0; k < dominated.Count; k++) {
                        sum = SaturateAdd(sum, retained[dominated[k]]);
                    }
                }

                retained[node] = sum;
            }

            var retainedOut = new Dictionary<ulong, ulong>(_reachable.Count);
            var idomOut = new Dictionary<ulong, ulong?>(_reachable.Count);
            foreach(var node in _reachable) {
                retainedOut[node] = retained[node];
                var dominator = idom[node];
                idomOut[node] = dominator == SUPER_ROOT ? null : dominator;
            }

            return new DominatorResult(retainedOut, idomOut, false);
        }

        private static Dictionary<ulong, List<ulong>> BuildChildrenMap(Dictionary<ulong, ulong> idom) {
            var childrenOf = new Dictionary<ulong, List<ulong>>();
            foreach(var pair in idom) {
                if(pair.Key == SUPER_ROOT) {
                    continue;
                }

                if(!childrenOf.TryGetValue(pair.Value, out var siblings)) {
                    siblings = [];
                    childrenOf[pair.Value] = siblings;
                }

                siblings.Add(pair.Key);
            }

            return childrenOf;
        }

        private static ulong Intersect(
            ulong first,
            ulong second,
            Dictionary<ulong, ulong> idom,
            Dictionary<ulong, int> number) {
            var finger1 = first;
            var finger2 = second;
            while(finger1 != finger2) {
                while(number[finger1] > number[finger2]) {
                    finger1 = idom[finger1];
                }

                while(number[finger2] > number[finger1]) {
                    finger2 = idom[finger2];
                }
            }

            return finger1;
        }

        private static IReadOnlyList<ulong> ChildrenOf(
            ulong node,
            Dictionary<ulong, List<ulong>> forward,
            ulong[] rootKeys) {
            if(node == SUPER_ROOT) {
                // Reused array: the DFS asks for the super-root children once per root, so
                // rebuilding the list each time would be O(roots^2) allocations.
                return rootKeys;
            }

            return forward.TryGetValue(node, out var referents) ? referents : [];
        }

        private static ulong SaturateAdd(ulong left, ulong right) {
            if(ulong.MaxValue - left < right) {
                return ulong.MaxValue;
            }

            return left + right;
        }
    }

    private static DominatorResult ShallowFallback(Dictionary<ulong, ulong> sizes, HashSet<ulong> reachable) {
        var retained = new Dictionary<ulong, ulong>(reachable.Count);
        foreach(var node in reachable) {
            retained[node] = sizes.TryGetValue(node, out var size) ? size : 0UL;
        }

        return new DominatorResult(retained, new Dictionary<ulong, ulong?>(), true);
    }
}
