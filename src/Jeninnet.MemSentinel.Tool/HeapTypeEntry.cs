//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Tool;

/// <summary>
/// A single type row in a memsentinel heap snapshot file.
/// </summary>
public sealed class HeapTypeEntry {
    /// <summary>
    /// Gets or sets the runtime type name.
    /// </summary>
    public string Type { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the number of heap instances observed for the type.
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
}
