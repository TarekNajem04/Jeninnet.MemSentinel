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

        return new HeapScanner(heap, targetTypeName, options).Scan(cancellationToken);
    }

    /// <summary>
    /// Bounded heap scanner state. A dedicated worker keeps the public entry point readable
    /// while every recording helper stays within analyzer budgets.
    /// </summary>
    private sealed class HeapScanner {
        private readonly ClrHeap _heap;
        private readonly string _targetTypeName;
        private readonly ReverseGraphBuildOptions _options;
        private readonly List<ReferenceGraphNode> _targets = [];
        private readonly Dictionary<ulong, ReferenceGraphNode> _nodes = [];
        private readonly Dictionary<ulong, List<ulong>> _reverseEdges = [];
        private readonly Stopwatch _sw = Stopwatch.StartNew();
        private int _scanned;
        private int _edgeCount;
        private bool _truncated;

        internal HeapScanner(ClrHeap heap, string targetTypeName, ReverseGraphBuildOptions options) {
            _heap = heap;
            _targetTypeName = targetTypeName;
            _options = options;
        }

        internal ReverseReferenceGraph Scan(CancellationToken cancellationToken) {
            foreach(var obj in _heap.EnumerateObjects(carefully: true)) {
                cancellationToken.ThrowIfCancellationRequested();

                if(_scanned >= _options.MaxObjectsScanned || _sw.Elapsed > _options.MaxDuration) {
                    _truncated = true;
                    break;
                }

                _scanned++;
                if(!obj.IsValid || obj.IsFree) {
                    continue;
                }

                RecordObject(obj);
                RecordReferences(obj, cancellationToken);
                if(_truncated) {
                    break;
                }
            }

            return new ReverseReferenceGraph(_targets, _nodes, _reverseEdges, _scanned, _truncated);
        }

        private void RecordObject(ClrObject obj) {
            var typeName = obj.Type?.Name;
            var node = new ReferenceGraphNode(obj.Address, typeName, obj.Size);

            var isTarget = string.Equals(typeName, _targetTypeName, StringComparison.Ordinal);
            if(isTarget) {
                _targets.Add(node);
            }

            if((isTarget || _nodes.Count < _options.MaxNodes) && !_nodes.ContainsKey(node.Address)) {
                if(_nodes.Count >= _options.MaxNodes) {
                    // Only targets reach this branch when the budget is full; they are always
                    // kept for correctness, but the result is truncated.
                    _truncated = true;
                }

                _nodes[node.Address] = node;
            }

            if(_edgeCount >= _options.MaxEdges) {
                _truncated = true;
            }
        }

        private void RecordReferences(ClrObject obj, CancellationToken cancellationToken) {
            foreach(var reference in obj.EnumerateReferences(carefully: true, considerDependantHandles: true)) {
                cancellationToken.ThrowIfCancellationRequested();

                if(!reference.IsValid || reference.IsFree) {
                    continue;
                }

                if(_edgeCount >= _options.MaxEdges) {
                    _truncated = true;
                    return;
                }

                if(!TryGetReferrers(reference)) {
                    return;
                }

                var referrers = _reverseEdges[reference.Address];
                // Avoid duplicate self/duplicate edge in common case.
                if(referrers.Count == 0 || referrers[^1] != obj.Address) {
                    referrers.Add(obj.Address);
                    _edgeCount++;
                }

                AddReferenceNode(reference);
            }
        }

        private bool TryGetReferrers(ClrObject reference) {
            if(_reverseEdges.ContainsKey(reference.Address)) {
                return true;
            }

            if(_reverseEdges.Count >= _options.MaxNodes) {
                _truncated = true;
                return false;
            }

            _reverseEdges[reference.Address] = [with(1)];
            return true;
        }

        private void AddReferenceNode(ClrObject reference) {
            if(_nodes.ContainsKey(reference.Address)) {
                return;
            }

            if(_nodes.Count < _options.MaxNodes) {
                _nodes[reference.Address] = new ReferenceGraphNode(reference.Address, reference.Type?.Name, reference.Size);
            } else {
                _truncated = true;
            }
        }
    }
}
