//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Diagnostics.ClrMD.Graph;

/// <summary>
/// Builds a rendered retention report from a ClrMD heap.
/// </summary>
/// <remarks>
/// Shared by the live-process resolver (<see cref="ClrMdRetentionResolver"/>) and the offline dump
/// analyzer (<see cref="DumpRetentionAnalyzer"/>) so both surfaces run the same budgeted pipeline:
/// reverse graph, shortest path, PDB source attribution, classification, rendering.
/// </remarks>
internal static class RetentionReportBuilder {
    /// <summary>
    /// Builds a rendered retention path with diagnosis for a target type.
    /// </summary>
    /// <param name="heap">The CLR heap to analyze (live snapshot or imported dump).</param>
    /// <param name="targetTypeName">The target type name to find.</param>
    /// <param name="graphOptions">Graph build limits.</param>
    /// <param name="finderOptions">Path finder limits.</param>
    /// <param name="classifier">The classifier to use.</param>
    /// <param name="dominatorOptions">Dominator analysis budgets.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The rendered path with diagnosis, or <see langword="null"/> when unavailable.</returns>
    internal static string? BuildReport(
        ClrHeap heap,
        string targetTypeName,
        ReverseGraphBuildOptions graphOptions,
        RetentionPathFinderOptions finderOptions,
        IRetentionPathClassifier classifier,
        DominatorOptions? dominatorOptions,
        CancellationToken cancellationToken) {
        var graph = ReverseReferenceGraphBuilder.Build(heap, targetTypeName, graphOptions, cancellationToken);
        if(graph.Targets.Count == 0) {
            return null;
        }

        var roots = CollectRoots(heap, cancellationToken);
        // The first instance may be unreachable while later ones are rooted, so keep looking.
        var candidate = graph.Targets
            .Select(target => new {
                target.Address,
                Paths = RetentionPathFinder.FindShortestPaths(target.Address, graph, roots, finderOptions, cancellationToken),
            })
            .FirstOrDefault(static item => item.Paths.Count > 0);
        if(candidate is null) {
            return null;
        }

        var path = AttachSourceLocations(heap, candidate.Paths[0], cancellationToken);
        var targetAddress = candidate.Address;
        dominatorOptions ??= new DominatorOptions();
        var dominators = DominatorAnalysis.Compute(graph, roots, dominatorOptions, cancellationToken);
        var retainedBytes = dominators.RetainedBytes.TryGetValue(targetAddress, out var bytes) ? bytes : 0UL;
        return FormatResult(path, classifier.Classify(path), retainedBytes, dominators.IsApproximate);
    }

    /// <summary>
    /// Collects GC roots addressable from the heap.
    /// </summary>
    /// <param name="heap">The CLR heap to scan.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Roots keyed by object address.</returns>
    internal static Dictionary<ulong, RetentionRoot> CollectRoots(ClrHeap heap, CancellationToken cancellationToken) {
        Dictionary<ulong, RetentionRoot> roots = [];
        foreach(var root in heap.EnumerateRoots()) {
            cancellationToken.ThrowIfCancellationRequested();

            var address = root.Object.Address;
            if(address == 0 || roots.ContainsKey(address)) {
                continue;
            }

            var kind = root.RootKind.ToString();
            var name = root.Object.Type?.Name ?? kind;
            roots[address] = new RetentionRoot(address, kind, name);
        }

        return roots;
    }

    /// <summary>
    /// Attaches PDB source locations to path segments on a best-effort basis.
    /// </summary>
    /// <param name="heap">The CLR heap the addresses belong to.</param>
    /// <param name="path">The unattributed path.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The attributed path, or the original path when nothing resolves.</returns>
    internal static RetentionPath AttachSourceLocations(ClrHeap heap, RetentionPath path, CancellationToken cancellationToken) {
        try {
            var segments = path.Segments;
            List<RetentionPathSegment>? updated = null;
            for(var i = 0; i < segments.Count; i++) {
                cancellationToken.ThrowIfCancellationRequested();
                var segment = segments[i];
                if(segment.Source is not null) {
                    continue;
                }

                var location = TryLocateSegmentSource(heap, segment.Address);
                if(location is null) {
                    continue;
                }

                updated ??= [with(segments)];
                updated[i] = new RetentionPathSegment(segment.Address, segment.Description, location);
            }

            return updated is null ? path : new RetentionPath(updated);
        }
        catch(OperationCanceledException) {
            throw;
        }
#pragma warning disable CA1031 // Attribution is best-effort and must not break resolution.
        catch(Exception) {
            return path;
        }
#pragma warning restore CA1031
    }

    /// <summary>
    /// Renders a path with its classification diagnosis and retained size.
    /// </summary>
    /// <param name="path">The retention path.</param>
    /// <param name="classification">The selected classification, when available.</param>
    /// <param name="retainedBytes">The bytes freeing the target would release.</param>
    /// <param name="retainedApproximate"><see langword="true"/> when the size is a labeled approximation.</param>
    /// <returns>The rendered path, retained size, and diagnosis.</returns>
    internal static string FormatResult(
        RetentionPath path,
        LeakClassification? classification,
        ulong retainedBytes,
        bool retainedApproximate) {
        var rendered = path.Render();
        var method = retainedApproximate ? "approximate" : "exact";
        var withRetained = $"{rendered} | retainedBytes={retainedBytes} ({method})";
        return classification switch {
            null => withRetained,
            _ => $"{withRetained} | diagnosis={classification.ClassifierName} category={classification.Category} confidence={classification.Confidence:0.00} reason={classification.Reason}"
        };
    }

    private static SourceLocation? TryLocateSegmentSource(ClrHeap heap, ulong address) {
        if(address == 0) {
            return null;
        }

        var target = heap.GetObject(address);
        if(!target.IsValid) {
            return null;
        }

        var type = target.Type;
        if(type is null) {
            return null;
        }

        var assemblyPath = type.Module?.Name;
        if(string.IsNullOrWhiteSpace(assemblyPath)) {
            return null;
        }

        var typeToken = type.MetadataToken;
        if(typeToken == 0) {
            return null;
        }

        // Type-level approximation: the first attributed method points into the type's file,
        // not at the exact referencing line. Documented on PdbSourceAttributor.
        return PdbSourceAttributor.TryGetTypeSourceLocation(assemblyPath, typeToken);
    }
}
