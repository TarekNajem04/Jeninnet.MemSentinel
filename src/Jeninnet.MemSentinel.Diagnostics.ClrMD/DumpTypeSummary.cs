//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Diagnostics.ClrMD;

/// <summary>
/// Represents per-type retention results from an offline dump analysis.
/// </summary>
/// <remarks>
/// Initializes a new instance of the <see cref="DumpTypeSummary"/> class.
/// <c>RetainedBytes</c> is the sum of per-instance retained bytes for the type; shared subgraphs
/// are counted once per holder, so the sum is monotonic with leak size but not additive across types.
/// </remarks>
/// <param name="typeName">The runtime type name.</param>
/// <param name="instanceCount">The number of heap instances found.</param>
/// <param name="shallowBytes">The summed instance sizes in bytes.</param>
/// <param name="retainedBytes">The summed retained bytes in bytes.</param>
/// <param name="isApproximate"><see langword="true"/> when the value is a labeled approximation.</param>
/// <param name="samplePath">A rendered retention path for the first instance, when a root reaches it.</param>
/// <param name="diagnosis">The classification diagnosis for the sample path, when available.</param>
/// <exception cref="ArgumentException"><paramref name="typeName"/> is null, empty, or whitespace.</exception>
/// <exception cref="ArgumentOutOfRangeException">A count or byte total is negative.</exception>
public sealed class DumpTypeSummary(
    string typeName,
    int instanceCount,
    long shallowBytes,
    long retainedBytes,
    bool isApproximate,
    string? samplePath,
    string? diagnosis) {
    /// <summary>
    /// Gets the runtime type name.
    /// </summary>
    public string TypeName { get; } = string.IsNullOrWhiteSpace(typeName)
        ? throw new ArgumentException("Type name is required.", nameof(typeName))
        : typeName;

    /// <summary>
    /// Gets the number of heap instances found.
    /// </summary>
    public int InstanceCount { get; } = instanceCount < 0
        ? throw new ArgumentOutOfRangeException(nameof(instanceCount), instanceCount, "Instance count must be zero or greater.")
        : instanceCount;

    /// <summary>
    /// Gets the summed instance sizes in bytes.
    /// </summary>
    public long ShallowBytes { get; } = shallowBytes < 0
        ? throw new ArgumentOutOfRangeException(nameof(shallowBytes), shallowBytes, "Byte totals must be zero or greater.")
        : shallowBytes;

    /// <summary>
    /// Gets the summed retained bytes in bytes.
    /// </summary>
    public long RetainedBytes { get; } = retainedBytes < 0
        ? throw new ArgumentOutOfRangeException(nameof(retainedBytes), retainedBytes, "Byte totals must be zero or greater.")
        : retainedBytes;

    /// <summary>
    /// Gets a value indicating whether the retained size is a labeled approximation.
    /// </summary>
    public bool IsApproximate { get; } = isApproximate;

    /// <summary>
    /// Gets a rendered retention path for the first instance, or <see langword="null"/> when no root reaches it.
    /// </summary>
    public string? SamplePath { get; } = samplePath;

    /// <summary>
    /// Gets the classification diagnosis for the sample path, or <see langword="null"/> when unavailable.
    /// </summary>
    public string? Diagnosis { get; } = diagnosis;
}
