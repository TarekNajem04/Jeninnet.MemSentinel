//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Diagnostics.ClrMD.Graph;

/// <summary>
/// Options controlling retention path search.
/// </summary>
public sealed class RetentionPathFinderOptions {
    /// <summary>
    /// Gets or sets the maximum number of paths to return.
    /// </summary>
    public int MaxPaths { get; set; } = 3;

    /// <summary>
    /// Gets or sets the maximum number of visited nodes.
    /// </summary>
    public int MaxVisitedNodes { get; set; } = 100_000;

    /// <summary>
    /// Gets or sets the maximum search duration.
    /// </summary>
    public TimeSpan MaxDuration { get; set; } = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Validates the options.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">A limit is out of range.</exception>
    public void Validate() {
        OptionValidation.ValidatePositive(MaxPaths);
        OptionValidation.ValidatePositive(MaxVisitedNodes);
        OptionValidation.ValidateMaxDuration(MaxDuration);
    }
}
