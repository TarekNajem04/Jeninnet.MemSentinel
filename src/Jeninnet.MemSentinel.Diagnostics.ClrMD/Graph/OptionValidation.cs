//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Diagnostics.ClrMD.Graph;

/// <summary>
/// Shared validation for the analysis-budget option groups.
/// </summary>
/// <remarks>
/// One implementation instead of three copies in <see cref="ReverseGraphBuildOptions"/>,
/// <see cref="RetentionPathFinderOptions"/>, and <see cref="DominatorOptions"/>; the caller's
/// argument expression supplies the reported parameter name.
/// </remarks>
internal static class OptionValidation {
    /// <summary>
    /// Validates that a limit is positive.
    /// </summary>
    /// <param name="value">The limit value.</param>
    /// <param name="paramName">The caller's expression name, supplied by the compiler.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is not positive.</exception>
    internal static void ValidatePositive(int value, [CallerArgumentExpression(nameof(value))] string? paramName = null) {
        if(value <= 0) {
            throw new ArgumentOutOfRangeException(paramName ?? nameof(value), value, "Value must be greater than zero.");
        }
    }

    /// <summary>
    /// Validates that a duration limit is positive.
    /// </summary>
    /// <param name="value">The duration value.</param>
    /// <param name="paramName">The caller's expression name, supplied by the compiler.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is not positive.</exception>
    internal static void ValidateMaxDuration(TimeSpan value, [CallerArgumentExpression(nameof(value))] string? paramName = null) {
        if(value <= TimeSpan.Zero) {
            throw new ArgumentOutOfRangeException(paramName ?? nameof(value), value, "MaxDuration must be greater than zero.");
        }
    }
}
