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
        var forward = new Dictionary<ulong, List<ulong>>();
        var sizes = new Dictionary<ulong, ulong>();
        foreach(var node in graph.Nodes) {
            sizes[node.Key] = node.Value.Size;
        }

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

        foreach(var key in roots.Keys.Where(key => !sizes.ContainsKey(key))) {
            sizes[key] = 0;
        }

        // Reachable set: roots plus forward flood. Unreachable objects are excluded.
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

        if(graph.WasTruncated || reachable.Count > options.MaxNodesForExact) {
            return ShallowFallback(sizes, reachable);
        }

        return ComputeExact(forward, graph.ReverseEdges, sizes, reachable, roots, options, cancellationToken);
    }

    private static DominatorResult ComputeExact(
        Dictionary<ulong, List<ulong>> forward,
        IReadOnlyDictionary<ulong, IReadOnlyList<ulong>> reverse,
        Dictionary<ulong, ulong> sizes,
        HashSet<ulong> reachable,
        IReadOnlyDictionary<ulong, RetentionRoot> roots,
        DominatorOptions options,
        CancellationToken cancellationToken) {
        // Reverse postorder from the super-root; the super-root is order zero.
        var rootKeys = new List<ulong>(roots.Keys).ToArray();
        var watch = Stopwatch.StartNew();
        var finish = new List<ulong>(reachable.Count + 1);
        var visited = new HashSet<ulong> { SUPER_ROOT };
        var stack = new Stack<(ulong Node, int Next)>();
        stack.Push((SUPER_ROOT, 0));
        while(stack.Count > 0) {
            cancellationToken.ThrowIfCancellationRequested();
            if(watch.Elapsed > options.MaxDuration) {
                return ShallowFallback(sizes, reachable);
            }

            var (node, next) = stack.Pop();
            var children = ChildrenOf(node, forward, rootKeys);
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

        // Cooper-Harvey-Kennedy: roots are dominated by the super-root; every other reachable
        // node meets a processed predecessor in the first pass via its DFS-tree parent.
        var idom = new Dictionary<ulong, ulong> { [SUPER_ROOT] = SUPER_ROOT };
        var changed = true;
        var passes = 0;
        while(changed) {
            cancellationToken.ThrowIfCancellationRequested();
            if(watch.Elapsed > options.MaxDuration || passes > reachable.Count + 1) {
                return ShallowFallback(sizes, reachable);
            }

            changed = false;
            passes++;
            for(var i = 1; i < order.Count; i++) {
                var node = order[i];
                ulong? finger = null;
                if(reverse.TryGetValue(node, out var referrers)) {
                    for(var j = 0; j < referrers.Count; j++) {
                        var predecessor = referrers[j];
                        if(!reachable.Contains(predecessor) || !idom.ContainsKey(predecessor)) {
                            continue;
                        }

                        finger = finger is null ? predecessor : Intersect(finger.Value, predecessor, idom, number);
                    }
                }

                if(roots.ContainsKey(node)) {
                    finger = finger is null ? SUPER_ROOT : Intersect(finger.Value, SUPER_ROOT, idom, number);
                }

                if(finger is null) {
                    continue;
                }

                if(!idom.TryGetValue(node, out var current) || current != finger.Value) {
                    idom[node] = finger.Value;
                    changed = true;
                }
            }
        }

        // Bottom-up accumulation over the dominator tree (a tree: reversed preorder is bottom-up).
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

        var retained = new Dictionary<ulong, ulong>(reachable.Count + 1);
        for(var i = order.Count - 1; i >= 0; i--) {
            cancellationToken.ThrowIfCancellationRequested();
            var node = order[i];
            var sum = sizes.TryGetValue(node, out var own) ? own : 0UL;
            if(childrenOf.TryGetValue(node, out var dominated)) {
                for(var k = 0; k < dominated.Count; k++) {
                    sum = SaturateAdd(sum, retained[dominated[k]]);
                }
            }

            retained[node] = sum;
        }

        var retainedOut = new Dictionary<ulong, ulong>(reachable.Count);
        var idomOut = new Dictionary<ulong, ulong?>(reachable.Count);
        foreach(var node in reachable) {
            retainedOut[node] = retained[node];
            var dominator = idom[node];
            idomOut[node] = dominator == SUPER_ROOT ? null : dominator;
        }

        return new DominatorResult(retainedOut, idomOut, false);
    }

    private static DominatorResult ShallowFallback(Dictionary<ulong, ulong> sizes, HashSet<ulong> reachable) {
        var retained = new Dictionary<ulong, ulong>(reachable.Count);
        foreach(var node in reachable) {
            retained[node] = sizes.TryGetValue(node, out var size) ? size : 0UL;
        }

        return new DominatorResult(retained, new Dictionary<ulong, ulong?>(), true);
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
