//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Diagnostics.ClrMD.Graph;

/// <summary>
/// Options controlling dominator and retained-size analysis.
/// </summary>
public sealed class DominatorOptions {
    /// <summary>
    /// Gets or sets the maximum reachable node count for exact analysis.
    /// </summary>
    /// <remarks>
    /// Larger graphs degrade deterministically to shallow object-size sums labeled approximate.
    /// </remarks>
    public int MaxNodesForExact { get; set; } = 50_000;

    /// <summary>
    /// Gets or sets the maximum analysis duration.
    /// </summary>
    /// <remarks>
    /// A wall-clock backstop guaranteeing the analysis never hangs; it is not the determinism
    /// mechanism (the node-count gate above is). On timeout the result degrades to shallow sums.
    /// </remarks>
    public TimeSpan MaxDuration { get; set; } = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Validates the options.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">A value is invalid.</exception>
    public void Validate() {
        OptionValidation.ValidatePositive(MaxNodesForExact);
        OptionValidation.ValidateMaxDuration(MaxDuration);
    }
}
