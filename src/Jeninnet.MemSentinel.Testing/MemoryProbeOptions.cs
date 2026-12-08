//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
using System.Runtime.CompilerServices;

namespace Jeninnet.MemSentinel.Testing;

/// <summary>
/// Options controlling a <see cref="MemoryLeakProbe"/>.
/// </summary>
public sealed class MemoryProbeOptions {
    /// <summary>
    /// Gets or sets the maximum number of objects tracked at once. Defaults to 10,000.
    /// </summary>
    public int Capacity { get; set; } = 10_000;

    /// <summary>
    /// Gets or sets the number of full blocking collections performed before a snapshot is captured.
    /// Defaults to 2 (finalizers can resurrect objects, so one round is not enough).
    /// </summary>
    public int CollectionRounds { get; set; } = 2;

    /// <summary>
    /// Validates the options.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><see cref="Capacity"/> is not positive, or <see cref="CollectionRounds"/> is outside 1-10.</exception>
    public void Validate() {
        ValidatePositive(Capacity);
        ValidateRounds(CollectionRounds);
    }

    private static void ValidatePositive(int value, [CallerArgumentExpression(nameof(value))] string? paramName = null) {
        if(value <= 0) {
            throw new ArgumentOutOfRangeException(paramName ?? nameof(value), value, "Value must be greater than zero.");
        }
    }

    private static void ValidateRounds(int value, [CallerArgumentExpression(nameof(value))] string? paramName = null) {
        if(value is < 1 or > 10) {
            throw new ArgumentOutOfRangeException(paramName ?? nameof(value), value, "Collection rounds must be between 1 and 10.");
        }
    }

    /// <summary>
    /// Creates a copy of the options.
    /// </summary>
    /// <returns>A new instance with the same values.</returns>
    public MemoryProbeOptions Clone() => new() {
        Capacity = Capacity,
        CollectionRounds = CollectionRounds,
    };
}
