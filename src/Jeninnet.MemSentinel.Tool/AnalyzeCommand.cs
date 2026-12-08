//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Tool;

/// <summary>
/// A single per-type row reported by the <c>analyze</c> verb.
/// </summary>
public sealed class AnalyzeFinding {
    /// <summary>
    /// Gets or sets the runtime type name.
    /// </summary>
    public string Type { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the number of heap instances found.
    /// </summary>
    public int InstanceCount { get; set; }

    /// <summary>
    /// Gets or sets the summed instance sizes in bytes.
    /// </summary>
    public long ShallowBytes { get; set; }

    /// <summary>
    /// Gets or sets the summed retained bytes in bytes.
    /// </summary>
    public long RetainedBytes { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the retained size is a labeled approximation.
    /// </summary>
    public bool IsApproximate { get; set; }

    /// <summary>
    /// Gets or sets the rendered retention path for the first rooted instance.
    /// </summary>
    public string? SamplePath { get; set; }

    /// <summary>
    /// Gets or sets the classification diagnosis for the sample path.
    /// </summary>
    public string? Diagnosis { get; set; }
}

/// <summary>
/// Thin CLI adapter over <see cref="DumpHeapAnalyzer"/> for offline <c>.dmp</c> analysis.
/// </summary>
/// <remarks>
/// The verb adds no analysis logic of its own: it resolves the dump, forwards the target
/// types and budgets to <see cref="DumpHeapAnalyzer.AnalyzeTypes"/>, renders the per-type
/// summaries, and optionally records them as a <see cref="HeapSnapshot"/> for <c>budget</c>.
/// </remarks>
public static class AnalyzeCommand {
    /// <summary>
    /// Analyzes a dump file and writes the per-type retention summaries.
    /// </summary>
    /// <param name="dumpPath">The full path of the <c>.dmp</c> file.</param>
    /// <param name="targetTypes">Type names to analyze; <see langword="null"/> or empty inventories the top types.</param>
    /// <param name="maxTypes">Maximum types for automatic inventory.</param>
    /// <param name="snapshotOut">Optional snapshot file path recording this analysis for <c>budget</c>.</param>
    /// <param name="format">Output format: <c>text</c> or <c>json</c>.</param>
    /// <param name="output">The writer for findings.</param>
    /// <param name="error">The writer for usage errors.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>
    /// <see cref="ExitCodes.Success"/> when the analysis completes,
    /// <see cref="ExitCodes.UsageError"/> for bad arguments, missing files, or unreadable dumps.
    /// </returns>
    public static async Task<int> RunAsync(
        string dumpPath,
        IReadOnlyList<string>? targetTypes,
        int maxTypes,
        string? snapshotOut,
        string format,
        TextWriter output,
        TextWriter error,
        CancellationToken cancellationToken = default) {
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);

        if(string.IsNullOrWhiteSpace(dumpPath) || !File.Exists(dumpPath)) {
            await error.WriteLineAsync("Dump file '" + dumpPath + "' does not exist.").ConfigureAwait(false);
            return ExitCodes.UsageError;
        }

        if(maxTypes < 1) {
            await error.WriteLineAsync("--max-types must be greater than zero.").ConfigureAwait(false);
            return ExitCodes.UsageError;
        }

        if(!IsFormatSupported(format)) {
            await error.WriteLineAsync("Unsupported format '" + format + "'. Use --format text|json.").ConfigureAwait(false);
            return ExitCodes.UsageError;
        }

        var options = new DumpAnalysisOptions();
        IReadOnlyList<DumpTypeSummary>? summaries;
        try {
            summaries = DumpHeapAnalyzer.AnalyzeTypes(
                dumpPath,
                targetTypes is null || targetTypes.Count == 0 ? null : targetTypes,
                options,
                maxTypes,
                null,
                cancellationToken);
        }
#pragma warning disable CA1031 // Offline dump analysis must degrade to a CLI error, never throw.
        catch(Exception ex) when(ex is not OperationCanceledException) {
            await error.WriteLineAsync("Unable to analyze dump '" + dumpPath + "': " + ex.Message).ConfigureAwait(false);
            return ExitCodes.UsageError;
        }
#pragma warning restore CA1031

        if(summaries is null) {
            await error.WriteLineAsync("Unable to open dump '" + dumpPath + "'.").ConfigureAwait(false);
            return ExitCodes.UsageError;
        }

        if(!string.IsNullOrWhiteSpace(snapshotOut)) {
            var snapshot = ToSnapshot(summaries, options);
            if(!SnapshotStore.TrySave(snapshotOut, snapshot, out var saveError)) {
                await error.WriteLineAsync(saveError).ConfigureAwait(false);
                return ExitCodes.UsageError;
            }
        }

        var findings = ToFindings(summaries);
        if(IsJson(format)) {
            await output.WriteLineAsync(ToolJson.Serialize(findings)).ConfigureAwait(false);
        } else {
            foreach(var finding in findings) {
                cancellationToken.ThrowIfCancellationRequested();
                await output.WriteLineAsync(
                    finding.Type + ": instances " + finding.InstanceCount.ToString(System.Globalization.CultureInfo.InvariantCulture)
                    + ", shallow " + finding.ShallowBytes.ToString(System.Globalization.CultureInfo.InvariantCulture)
                    + " bytes, retained " + finding.RetainedBytes.ToString(System.Globalization.CultureInfo.InvariantCulture)
                    + " bytes" + (finding.IsApproximate ? " (approximate)" : string.Empty)).ConfigureAwait(false);
                if(!string.IsNullOrEmpty(finding.SamplePath)) {
                    await output.WriteLineAsync("  path: " + finding.SamplePath).ConfigureAwait(false);
                }

                if(!string.IsNullOrEmpty(finding.Diagnosis)) {
                    await output.WriteLineAsync("  diagnosis: " + finding.Diagnosis).ConfigureAwait(false);
                }
            }

            await output.WriteLineAsync(
                findings.Count.ToString(System.Globalization.CultureInfo.InvariantCulture) + " type(s) analyzed.").ConfigureAwait(false);
        }

        return ExitCodes.Success;
    }

    private static List<AnalyzeFinding> ToFindings(IReadOnlyList<DumpTypeSummary> summaries) {
        var findings = new List<AnalyzeFinding>(summaries.Count);
        foreach(var summary in summaries) {
            if(summary is null) {
                continue;
            }

            findings.Add(new AnalyzeFinding {
                Type = summary.TypeName,
                InstanceCount = summary.InstanceCount,
                ShallowBytes = summary.ShallowBytes,
                RetainedBytes = summary.RetainedBytes,
                IsApproximate = summary.IsApproximate,
                SamplePath = summary.SamplePath,
                Diagnosis = summary.Diagnosis,
            });
        }

        return findings;
    }

    private static HeapSnapshot ToSnapshot(IReadOnlyList<DumpTypeSummary> summaries, DumpAnalysisOptions options) {
        var snapshot = new HeapSnapshot {
            OptionsHash = SnapshotFormat.ComputeOptionsHash(options),
            CapturedAt = DateTimeOffset.UtcNow,
        };
        foreach(var summary in summaries) {
            if(summary is null) {
                continue;
            }

            snapshot.Types.Add(new HeapTypeEntry {
                Type = summary.TypeName,
                InstanceCount = summary.InstanceCount,
                ShallowBytes = summary.ShallowBytes,
                RetainedBytes = summary.RetainedBytes,
                IsApproximate = summary.IsApproximate,
            });
        }

        return snapshot;
    }

    private static bool IsJson(string format) => string.Equals(format, "json", StringComparison.OrdinalIgnoreCase);

    private static bool IsFormatSupported(string format) =>
        string.Equals(format, "text", StringComparison.OrdinalIgnoreCase) || IsJson(format);
}
