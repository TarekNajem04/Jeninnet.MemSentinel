//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Diagnostics.ClrMD.Graph;

/// <summary>
/// Options controlling reverse reference graph construction.
/// </summary>
public sealed class ReverseGraphBuildOptions {
    /// <summary>
    /// Gets or sets the maximum number of heap objects scanned.
    /// </summary>
    public int MaxObjectsScanned { get; set; } = 200_000;

    /// <summary>
    /// Gets or sets the maximum number of graph nodes stored.
    /// </summary>
    public int MaxNodes { get; set; } = 100_000;

    /// <summary>
    /// Gets or sets the maximum number of reverse edges stored.
    /// </summary>
    public int MaxEdges { get; set; } = 200_000;

    /// <summary>
    /// Gets or sets the maximum build duration.
    /// </summary>
    public TimeSpan MaxDuration { get; set; } = TimeSpan.FromSeconds(10);

    /// <summary>
    /// Validates the options.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">A value is invalid.</exception>
    public void Validate() {
        OptionValidation.ValidatePositive(MaxObjectsScanned);
        OptionValidation.ValidatePositive(MaxNodes);
        OptionValidation.ValidatePositive(MaxEdges);
        OptionValidation.ValidateMaxDuration(MaxDuration);
    }
}
