//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Diagnostics.ClrMD;

/// <summary>
/// Analyzes whole-dump type inventories with bounded per-type retention analysis.
/// </summary>
/// <remarks>
/// Batch counterpart of <see cref="DumpRetentionAnalyzer"/>: opens the dump once and reuses the
/// same budgeted pipeline (reverse graph, shortest path, PDB source attribution, classification,
/// dominators) for every requested or inventoried type, so the CLI <c>analyze</c> verb never
/// duplicates analysis logic.
/// <para>
/// Cost model: each type is analyzed with its own bounded graph/finder/dominator budgets, so the
/// total time scales with the number of types (the automatic inventory is capped at
/// <c>maxTypes</c>, default 10) while the memory peak stays flat per type. On very large dumps,
/// pass a short explicit target list. A single shared graph would cut repeated heap scans but
/// would also let one type exhaust the shared node/edge budget for the others.
/// </para>
/// </remarks>
public static class DumpHeapAnalyzer {
    /// <summary>
    /// Analyzes retention for the requested types, or the top types by shallow size.
    /// </summary>
    /// <param name="dumpPath">The full path of the <c>.dmp</c> file.</param>
    /// <param name="targetTypes">Type names to analyze; when <see langword="null"/> or empty, the top types by shallow heap size are inventoried.</param>
    /// <param name="options">Analysis budgets.</param>
    /// <param name="maxTypes">Maximum types for automatic inventory (explicit type lists are not truncated).</param>
    /// <param name="classifier">Classifier to use. Defaults to built-in classifiers.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>
    /// Per-type summaries ordered by retained bytes then name, or <see langword="null"/> when the
    /// dump cannot be opened. Types with no reachable instances are skipped.
    /// </returns>
    /// <exception cref="ArgumentException"><paramref name="dumpPath"/> is null, empty, or whitespace; or a target type name is.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxTypes"/> is less than one, or an analysis budget is invalid.</exception>
    public static IReadOnlyList<DumpTypeSummary>? AnalyzeTypes(
        string dumpPath,
        IEnumerable<string>? targetTypes = null,
        DumpAnalysisOptions? options = null,
        int maxTypes = 10,
        IRetentionPathClassifier? classifier = null,
        CancellationToken cancellationToken = default) {
        if(string.IsNullOrWhiteSpace(dumpPath)) {
            throw new ArgumentException("Dump file path is required.", nameof(dumpPath));
        }

        if(maxTypes < 1) {
            throw new ArgumentOutOfRangeException(nameof(maxTypes), maxTypes, "Maximum type count must be greater than zero.");
        }

        options ??= new DumpAnalysisOptions();
        options.Validate();
        cancellationToken.ThrowIfCancellationRequested();

        if(!ClrMdSnapshot.TryCreateForDumpFile(dumpPath, out var snapshot, out _) || snapshot is null) {
            return null;
        }

        using(snapshot) {
            var heap = snapshot.Runtime.Heap;
            var roots = RetentionReportBuilder.CollectRoots(heap, cancellationToken);
            var names = ResolveTypeNames(heap, targetTypes, options, maxTypes, cancellationToken);
            var selected = classifier ?? CompositeRetentionPathClassifier.CreateDefault();
            var summaries = new List<DumpTypeSummary>(names.Count);
            foreach(var name in names) {
                cancellationToken.ThrowIfCancellationRequested();
                var summary = AnalyzeType(heap, roots, name, options, selected, cancellationToken);
                if(summary is not null) {
                    summaries.Add(summary);
                }
            }

            summaries.Sort(static (left, right) => {
                var byBytes = right.RetainedBytes.CompareTo(left.RetainedBytes);
                return byBytes != 0 ? byBytes : string.CompareOrdinal(left.TypeName, right.TypeName);
            });
            return summaries;
        }
    }

    private static List<string> ResolveTypeNames(
        ClrHeap heap,
        IEnumerable<string>? targetTypes,
        DumpAnalysisOptions options,
        int maxTypes,
        CancellationToken cancellationToken) {
        var explicitNames = CollectExplicitNames(targetTypes, cancellationToken);

        // The contract says null or empty inventories the top types.
        if(explicitNames.Count > 0) {
            return explicitNames;
        }

        return InventoryTopTypes(heap, options, maxTypes, cancellationToken);
    }

    private static List<string> CollectExplicitNames(
        IEnumerable<string>? targetTypes,
        CancellationToken cancellationToken) {
        var explicitNames = new List<string>();
        if(targetTypes is null) {
            return explicitNames;
        }

        foreach(var name in targetTypes) {
            cancellationToken.ThrowIfCancellationRequested();
            if(string.IsNullOrWhiteSpace(name)) {
                throw new ArgumentException("Target type names must not be null, empty, or whitespace.", nameof(targetTypes));
            }

            if(!explicitNames.Contains(name, StringComparer.Ordinal)) {
                explicitNames.Add(name);
            }
        }

        return explicitNames;
    }

    private static List<string> InventoryTopTypes(
        ClrHeap heap,
        DumpAnalysisOptions options,
        int maxTypes,
        CancellationToken cancellationToken) {
        var totals = TallyHeapTypes(heap, options, cancellationToken);
        var ordered = new List<string>(totals.Keys);
        ordered.Sort((left, right) => {
            var byBytes = totals[right].Bytes.CompareTo(totals[left].Bytes);
            return byBytes != 0 ? byBytes : string.CompareOrdinal(left, right);
        });

        if(ordered.Count > maxTypes) {
            ordered.RemoveRange(maxTypes, ordered.Count - maxTypes);
        }

        return ordered;
    }

    private static Dictionary<string, (int Count, ulong Bytes)> TallyHeapTypes(
        ClrHeap heap,
        DumpAnalysisOptions options,
        CancellationToken cancellationToken) {
        var totals = new Dictionary<string, (int Count, ulong Bytes)>(StringComparer.Ordinal);
        var scanned = 0;
        foreach(var obj in heap.EnumerateObjects()) {
            cancellationToken.ThrowIfCancellationRequested();
            if(scanned >= options.Graph.MaxObjectsScanned) {
                break;
            }

            scanned++;
            if(!obj.IsValid || obj.IsFree) {
                continue;
            }

            var typeName = obj.Type?.Name;
            if(string.IsNullOrEmpty(typeName)) {
                continue;
            }

            if(totals.TryGetValue(typeName, out var current)) {
                totals[typeName] = (current.Count + 1, current.Bytes + obj.Size);
            } else {
                totals[typeName] = (1, obj.Size);
            }
        }

        return totals;
    }

    private static DumpTypeSummary? AnalyzeType(
        ClrHeap heap,
        IReadOnlyDictionary<ulong, RetentionRoot> roots,
        string typeName,
        DumpAnalysisOptions options,
        IRetentionPathClassifier classifier,
        CancellationToken cancellationToken) {
        var graph = ReverseReferenceGraphBuilder.Build(heap, typeName, options.Graph, cancellationToken);
        if(graph.Targets.Count == 0) {
            return null;
        }

        // The first instance may be unreachable while later ones are rooted, so keep looking.
        RetentionPath? path = null;
        foreach(var target in graph.Targets) {
            var paths = RetentionPathFinder.FindShortestPaths(target.Address, graph, roots, options.Finder, cancellationToken);
            if(paths.Count > 0) {
                path = paths[0];
                break;
            }
        }

        if(path is null) {
            return null;
        }

        path = RetentionReportBuilder.AttachSourceLocations(heap, path, cancellationToken);
        var classification = classifier.Classify(path);
        var dominators = DominatorAnalysis.Compute(graph, roots, options.Dominator, cancellationToken);

        var shallow = 0UL;
        var retained = 0UL;
        foreach(var target in graph.Targets) {
            cancellationToken.ThrowIfCancellationRequested();
            shallow = SaturateAdd(shallow, target.Size);
            if(dominators.RetainedBytes.TryGetValue(target.Address, out var held)) {
                retained = SaturateAdd(retained, held);
            }
        }

        return new DumpTypeSummary(
            typeName,
            graph.Targets.Count,
            SaturateToLong(shallow),
            SaturateToLong(retained),
            dominators.IsApproximate,
            path.Render(),
            classification is null
                ? null
                : $"{classification.ClassifierName} category={classification.Category} confidence={classification.Confidence:0.00} reason={classification.Reason}");
    }

    private static ulong SaturateAdd(ulong left, ulong right) {
        if(ulong.MaxValue - left < right) {
            return ulong.MaxValue;
        }

        return left + right;
    }

    private static long SaturateToLong(ulong value) => value > (ulong)long.MaxValue ? long.MaxValue : (long)value;
}
