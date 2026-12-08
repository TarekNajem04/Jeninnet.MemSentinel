//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Tool;

/// <summary>
/// A per-type byte delta between two snapshots.
/// </summary>
public sealed class BudgetDelta {
    /// <summary>
    /// Gets or sets the runtime type name.
    /// </summary>
    public string Type { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the baseline shallow bytes.
    /// </summary>
    public long BaselineBytes { get; set; }

    /// <summary>
    /// Gets or sets the current shallow bytes.
    /// </summary>
    public long CurrentBytes { get; set; }

    /// <summary>
    /// Gets or sets the growth clamped at zero (shrinks report zero, never a credit).
    /// </summary>
    public long NewBytes { get; set; }
}

/// <summary>
/// The deterministic result of comparing a baseline snapshot to a current snapshot.
/// </summary>
public sealed class BudgetResult {
    /// <summary>
    /// Gets or sets the saturated sum of per-type growth in bytes.
    /// </summary>
    public long NewBytes { get; set; }

    /// <summary>
    /// Gets or sets the number of types present only in the current snapshot.
    /// </summary>
    public int NewTypes { get; set; }

    /// <summary>
    /// Gets or sets the number of types present only in the baseline snapshot.
    /// </summary>
    public int RemovedTypes { get; set; }

    /// <summary>
    /// Gets or sets the allowed growth in bytes.
    /// </summary>
    public long MaxNewBytes { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether <see cref="NewBytes"/> exceeds <see cref="MaxNewBytes"/>.
    /// </summary>
    public bool Exceeded { get; set; }

    /// <summary>
    /// Gets or sets the per-type deltas ordered by growth then name.
    /// </summary>
    public List<BudgetDelta> Deltas { get; set; } = [];
}

/// <summary>
/// Compares two snapshot files with a leak budget for CI gates.
/// </summary>
/// <remarks>
/// The comparison is deterministic: the same two files and the same budget always produce
/// the same verdict. Growth is the saturated sum of per-type shallow-byte increases clamped
/// at zero — shrinks never offset growth elsewhere, so a single growing cache cannot hide
/// behind an unrelated shrinking buffer.
/// </remarks>
public static class BudgetCommand {
    /// <summary>
    /// Diffs a baseline snapshot against a current snapshot.
    /// </summary>
    /// <param name="baselinePath">The committed baseline snapshot file.</param>
    /// <param name="currentPath">The current snapshot file.</param>
    /// <param name="maxNewBytes">The allowed growth in bytes.</param>
    /// <param name="format">Output format: <c>text</c> or <c>json</c>.</param>
    /// <param name="output">The writer for the budget report.</param>
    /// <param name="error">The writer for usage errors.</param>
    /// <returns>
    /// <see cref="ExitCodes.Success"/> when the budget holds,
    /// <see cref="ExitCodes.ViolationsFound"/> when growth exceeds the budget,
    /// <see cref="ExitCodes.UsageError"/> for bad arguments or unreadable inputs.
    /// </returns>
    public static async Task<int> RunAsync(
        string baselinePath,
        string currentPath,
        long maxNewBytes,
        string format,
        TextWriter output,
        TextWriter error) {
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);

        var inputs = await LoadInputsAsync(baselinePath, currentPath, maxNewBytes, format, error).ConfigureAwait(false);
        if(inputs is null) {
            return ExitCodes.UsageError;
        }

        var result = Compare(inputs.Baseline, inputs.Current, maxNewBytes);
        await RenderReportAsync(result, format, output).ConfigureAwait(false);

        return result.Exceeded ? ExitCodes.ViolationsFound : ExitCodes.Success;
    }

    private sealed record BudgetInputs(HeapSnapshot Baseline, HeapSnapshot Current);

    private static async Task<BudgetInputs?> LoadInputsAsync(
        string baselinePath,
        string currentPath,
        long maxNewBytes,
        string format,
        TextWriter error) {
        if(maxNewBytes < 0) {
            await error.WriteLineAsync("--max-new-bytes must be zero or greater.").ConfigureAwait(false);
            return null;
        }

        if(!IsFormatSupported(format)) {
            await error.WriteLineAsync("Unsupported format '" + format + "'. Use --format text|json.").ConfigureAwait(false);
            return null;
        }

        if(!SnapshotStore.TryLoad(baselinePath, out var baseline, out var baselineError) || baseline is null) {
            await error.WriteLineAsync(baselineError).ConfigureAwait(false);
            return null;
        }

        if(!SnapshotStore.TryLoad(currentPath, out var current, out var currentError) || current is null) {
            await error.WriteLineAsync(currentError).ConfigureAwait(false);
            return null;
        }

        if(!string.Equals(baseline.OptionsHash, current.OptionsHash, StringComparison.Ordinal)) {
            await error.WriteLineAsync(
                "Snapshots are not comparable: options hashes differ ('" + baseline.OptionsHash + "' vs '" + current.OptionsHash + "').").ConfigureAwait(false);
            return null;
        }

        return new BudgetInputs(baseline, current);
    }

    private static async Task RenderReportAsync(BudgetResult result, string format, TextWriter output) {
        if(IsJson(format)) {
            await output.WriteLineAsync(ToolJson.Serialize(result)).ConfigureAwait(false);
            return;
        }

        await output.WriteLineAsync(
            "Budget: new bytes " + result.NewBytes.ToString(System.Globalization.CultureInfo.InvariantCulture)
            + " / max " + result.MaxNewBytes.ToString(System.Globalization.CultureInfo.InvariantCulture)
            + ", new types " + result.NewTypes.ToString(System.Globalization.CultureInfo.InvariantCulture)
            + ", removed types " + result.RemovedTypes.ToString(System.Globalization.CultureInfo.InvariantCulture)
            + ": " + (result.Exceeded ? "EXCEEDED" : "OK")).ConfigureAwait(false);
        foreach(var delta in result.Deltas) {
            if(delta.NewBytes == 0) {
                continue;
            }

            await output.WriteLineAsync(
                "  " + delta.Type + ": +" + delta.NewBytes.ToString(System.Globalization.CultureInfo.InvariantCulture)
                + " bytes (" + delta.BaselineBytes.ToString(System.Globalization.CultureInfo.InvariantCulture)
                + " -> " + delta.CurrentBytes.ToString(System.Globalization.CultureInfo.InvariantCulture) + ")").ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Compares two snapshots under a byte budget.
    /// </summary>
    /// <param name="baseline">The baseline snapshot.</param>
    /// <param name="current">The current snapshot.</param>
    /// <param name="maxNewBytes">The allowed growth in bytes.</param>
    /// <returns>The deterministic comparison result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="baseline"/> or <paramref name="current"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxNewBytes"/> is negative.</exception>
    public static BudgetResult Compare(HeapSnapshot baseline, HeapSnapshot current, long maxNewBytes) {
        ArgumentNullException.ThrowIfNull(baseline);
        ArgumentNullException.ThrowIfNull(current);

        if(maxNewBytes < 0) {
            throw new ArgumentOutOfRangeException(nameof(maxNewBytes), maxNewBytes, "The budget must be zero or greater.");
        }

        var baselineByType = IndexByType(baseline);
        var currentByType = IndexByType(current);

        var deltas = new List<BudgetDelta>(Math.Max(baselineByType.Count, currentByType.Count));
        foreach(var pair in currentByType) {
            var beforeBytes = baselineByType.TryGetValue(pair.Key, out var before) ? before.ShallowBytes : 0;
            deltas.Add(new BudgetDelta {
                Type = pair.Key,
                BaselineBytes = beforeBytes,
                CurrentBytes = pair.Value.ShallowBytes,
                NewBytes = Math.Max(0, pair.Value.ShallowBytes - beforeBytes),
            });
        }

        var newTypes = currentByType.Keys.Count(key => !baselineByType.ContainsKey(key));
        var removedTypes = baselineByType.Keys.Count(key => !currentByType.ContainsKey(key));

        deltas.Sort(static (left, right) => {
            var byGrowth = right.NewBytes.CompareTo(left.NewBytes);
            return byGrowth != 0 ? byGrowth : string.CompareOrdinal(left.Type, right.Type);
        });

        var newBytes = 0L;
        foreach(var delta in deltas) {
            newBytes = SaturateAdd(newBytes, delta.NewBytes);
        }

        return new BudgetResult {
            NewBytes = newBytes,
            NewTypes = newTypes,
            RemovedTypes = removedTypes,
            MaxNewBytes = maxNewBytes,
            Exceeded = newBytes > maxNewBytes,
            Deltas = deltas,
        };
    }

    private static Dictionary<string, HeapTypeEntry> IndexByType(HeapSnapshot snapshot) {
        var index = new Dictionary<string, HeapTypeEntry>(StringComparer.Ordinal);
        foreach(var entry in snapshot.Types.OfType<HeapTypeEntry>().Where(static entry => !string.IsNullOrEmpty(entry.Type))) {
            index[entry.Type] = entry;
        }

        return index;
    }

    private static long SaturateAdd(long left, long right) {
        if(long.MaxValue - left < right) {
            return long.MaxValue;
        }

        return left + right;
    }

    private static bool IsJson(string format) => string.Equals(format, "json", StringComparison.OrdinalIgnoreCase);

    private static bool IsFormatSupported(string format) =>
        string.Equals(format, "text", StringComparison.OrdinalIgnoreCase) || IsJson(format);
}
