//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Diagnostics.ClrMD.Graph;

/// <summary>
/// Options controlling offline dump analysis.
/// </summary>
public sealed class DumpAnalysisOptions {
    /// <summary>
    /// Gets the reverse graph build limits. Tune budgets through the nested properties.
    /// </summary>
    public ReverseGraphBuildOptions Graph { get; } = new();

    /// <summary>
    /// Gets the path finder limits. Tune budgets through the nested properties.
    /// </summary>
    public RetentionPathFinderOptions Finder { get; } = new();

    /// <summary>
    /// Gets the dominator analysis budgets. Tune budgets through the nested properties.
    /// </summary>
    public DominatorOptions Dominator { get; } = new();

    /// <summary>
    /// Validates the options.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">A nested limit is invalid.</exception>
    public void Validate() {
        Graph.Validate();
        Finder.Validate();
        Dominator.Validate();
    }
}
