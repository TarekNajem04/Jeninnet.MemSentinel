//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Diagnostics.ClrMD;

/// <summary>
/// Analyzes external crash-dump files for object retention.
/// </summary>
/// <remarks>
/// Offline counterpart of <see cref="ClrMdRetentionResolver"/>: opens a <c>.dmp</c> file and runs the
/// same budgeted pipeline (reverse graph, shortest path, PDB source attribution, classification).
/// The <c>memsentinel analyze &lt;dump&gt;</c> verb is a thin adapter over
/// <see cref="Analyze"/>: it passes the dump path and target type through without duplicating logic.
/// </remarks>
public static class DumpRetentionAnalyzer {
    /// <summary>
    /// Opens a dump file and renders the retention path for a target type.
    /// </summary>
    /// <param name="dumpPath">The full path of the <c>.dmp</c> file.</param>
    /// <param name="targetTypeName">The target type name to find in the dump.</param>
    /// <param name="options">Analysis budgets.</param>
    /// <param name="classifier">Classifier to use. Defaults to built-in classifiers.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>
    /// A rendered retention path with diagnosis (same shape as the live resolver, including
    /// <c> (at file:line) </c> suffixes when PDBs resolve), or <see langword="null"/> when the dump
    /// cannot be opened or yields no path. Corrupt or foreign dumps degrade to <see langword="null"/>,
    /// never to a host exception.
    /// </returns>
    /// <exception cref="ArgumentException"><paramref name="dumpPath"/> or <paramref name="targetTypeName"/> is null, empty, or whitespace.</exception>
    /// <exception cref="ArgumentOutOfRangeException">An analysis budget is invalid.</exception>
    public static string? Analyze(
        string dumpPath,
        string targetTypeName,
        DumpAnalysisOptions? options = null,
        IRetentionPathClassifier? classifier = null,
        CancellationToken cancellationToken = default) {
        if(string.IsNullOrWhiteSpace(dumpPath)) {
            throw new ArgumentException("Dump file path is required.", nameof(dumpPath));
        }

        if(string.IsNullOrWhiteSpace(targetTypeName)) {
            throw new ArgumentException("Target type name is required.", nameof(targetTypeName));
        }

        options ??= new DumpAnalysisOptions();
        options.Validate();
        cancellationToken.ThrowIfCancellationRequested();

        if(!ClrMdSnapshot.TryCreateForDumpFile(dumpPath, out var snapshot, out _) || snapshot is null) {
            return null;
        }

        try {
            using(snapshot) {
                return RetentionReportBuilder.BuildReport(
                    snapshot.Runtime.Heap,
                    targetTypeName,
                    options.Graph,
                    options.Finder,
                    classifier ?? CompositeRetentionPathClassifier.CreateDefault(),
                    options.Dominator,
                    cancellationToken);
            }
        }
        catch(OperationCanceledException) {
            throw;
        }
#pragma warning disable CA1031 // Offline analysis must not throw on corrupt dumps.
        catch(Exception) {
            return null;
        }
#pragma warning restore CA1031
    }
}
