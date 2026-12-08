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
/// Options for a single <c>analyze</c> invocation.
/// </summary>
/// <param name="DumpPath">The full path of the <c>.dmp</c> file.</param>
/// <param name="TargetTypes">Type names to analyze; <see langword="null"/> or empty inventories the top types.</param>
/// <param name="MaxTypes">Maximum types for automatic inventory.</param>
/// <param name="SnapshotOut">Optional snapshot file path recording this analysis for <c>budget</c>.</param>
/// <param name="Format">Output format: <c>text</c> or <c>json</c>.</param>
/// <param name="Output">The writer for findings.</param>
/// <param name="Error">The writer for usage errors.</param>
/// <param name="CancellationToken">Cancellation token.</param>
public sealed record AnalyzeRequest(
    string DumpPath,
    IReadOnlyList<string>? TargetTypes,
    int MaxTypes,
    string? SnapshotOut,
    string Format,
    TextWriter Output,
    TextWriter Error,
    CancellationToken CancellationToken = default);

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
    /// <param name="request">The analysis request.</param>
    /// <returns>
    /// <see cref="ExitCodes.Success"/> when the analysis completes,
    /// <see cref="ExitCodes.UsageError"/> for bad arguments, missing files, or unreadable dumps.
    /// </returns>
    public static async Task<int> RunAsync(AnalyzeRequest request) {
        ArgumentNullException.ThrowIfNull(request);

        var validation = await ValidateInputsAsync(request).ConfigureAwait(false);
        if(validation is not null) {
            return validation.Value;
        }

        var options = new DumpAnalysisOptions();
        var summaries = await AnalyzeDumpAsync(request, options).ConfigureAwait(false);
        if(summaries is null) {
            return ExitCodes.UsageError;
        }

        if(!string.IsNullOrWhiteSpace(request.SnapshotOut)) {
            var snapshot = ToSnapshot(summaries, options);
            if(!SnapshotStore.TrySave(request.SnapshotOut, snapshot, out var saveError)) {
                await request.Error.WriteLineAsync(saveError).ConfigureAwait(false);
                return ExitCodes.UsageError;
            }
        }

        await RenderAsync(ToFindings(summaries), request).ConfigureAwait(false);
        return ExitCodes.Success;
    }

    /// <summary>
    /// Validates the request inputs, reporting the first problem.
    /// </summary>
    /// <param name="request">The analysis request.</param>
    /// <returns>UsageError after reporting, or null when the inputs are valid.</returns>
    private static async Task<int?> ValidateInputsAsync(AnalyzeRequest request) {
        if(string.IsNullOrWhiteSpace(request.DumpPath) || !File.Exists(request.DumpPath)) {
            await request.Error.WriteLineAsync("Dump file '" + request.DumpPath + "' does not exist.").ConfigureAwait(false);
            return ExitCodes.UsageError;
        }

        if(request.MaxTypes < 1) {
            await request.Error.WriteLineAsync("--max-types must be greater than zero.").ConfigureAwait(false);
            return ExitCodes.UsageError;
        }

        if(!IsFormatSupported(request.Format)) {
            await request.Error.WriteLineAsync("Unsupported format '" + request.Format + "'. Use --format text|json.").ConfigureAwait(false);
            return ExitCodes.UsageError;
        }

        return null;
    }

    /// <summary>
    /// Analyzes the dump, reporting failures as CLI errors.
    /// </summary>
    /// <param name="request">The analysis request.</param>
    /// <param name="options">The dump analysis budgets.</param>
    /// <returns>The summaries, or null after reporting when the dump cannot be analyzed.</returns>
    private static async Task<IReadOnlyList<DumpTypeSummary>?> AnalyzeDumpAsync(
        AnalyzeRequest request,
        DumpAnalysisOptions options) {
        IReadOnlyList<DumpTypeSummary>? summaries;
        try {
            summaries = DumpHeapAnalyzer.AnalyzeTypes(
                request.DumpPath,
                request.TargetTypes is null || request.TargetTypes.Count == 0 ? null : request.TargetTypes,
                options,
                request.MaxTypes,
                null,
                request.CancellationToken);
        }
#pragma warning disable CA1031 // Offline dump analysis must degrade to a CLI error, never throw.
        catch(Exception ex) when(ex is not OperationCanceledException) {
            await request.Error.WriteLineAsync("Unable to analyze dump '" + request.DumpPath + "': " + ex.Message).ConfigureAwait(false);
            return null;
        }
#pragma warning restore CA1031

        if(summaries is null) {
            await request.Error.WriteLineAsync("Unable to open dump '" + request.DumpPath + "'.").ConfigureAwait(false);
        }

        return summaries;
    }

    /// <summary>
    /// Renders findings in the requested format.
    /// </summary>
    /// <param name="findings">The findings to render.</param>
    /// <param name="request">The analysis request.</param>
    private static async Task RenderAsync(List<AnalyzeFinding> findings, AnalyzeRequest request) {
        if(IsJson(request.Format)) {
            await request.Output.WriteLineAsync(ToolJson.Serialize(findings)).ConfigureAwait(false);
            return;
        }

        foreach(var finding in findings) {
            request.CancellationToken.ThrowIfCancellationRequested();
            await request.Output.WriteLineAsync(
                finding.Type + ": instances " + finding.InstanceCount.ToString(System.Globalization.CultureInfo.InvariantCulture)
                + ", shallow " + finding.ShallowBytes.ToString(System.Globalization.CultureInfo.InvariantCulture)
                + " bytes, retained " + finding.RetainedBytes.ToString(System.Globalization.CultureInfo.InvariantCulture)
                + " bytes" + (finding.IsApproximate ? " (approximate)" : string.Empty)).ConfigureAwait(false);
            if(!string.IsNullOrEmpty(finding.SamplePath)) {
                await request.Output.WriteLineAsync("  path: " + finding.SamplePath).ConfigureAwait(false);
            }

            if(!string.IsNullOrEmpty(finding.Diagnosis)) {
                await request.Output.WriteLineAsync("  diagnosis: " + finding.Diagnosis).ConfigureAwait(false);
            }
        }

        await request.Output.WriteLineAsync(
            findings.Count.ToString(System.Globalization.CultureInfo.InvariantCulture) + " type(s) analyzed.").ConfigureAwait(false);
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
