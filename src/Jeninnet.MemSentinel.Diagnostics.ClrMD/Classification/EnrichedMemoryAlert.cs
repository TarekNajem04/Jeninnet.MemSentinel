//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Diagnostics.ClrMD.Classification;

/// <summary>
/// Represents a memory alert enriched with retention-path classification.
/// </summary>
/// <param name="Alert">The original alert.</param>
/// <param name="Path">The retention path, when available.</param>
/// <param name="Classification">The selected classification, when available.</param>
public sealed record EnrichedMemoryAlert(
    MemoryAlert Alert,
    RetentionPath? Path,
    LeakClassification? Classification) {
    /// <summary>
    /// Gets the rendered retention path, or null when unavailable.
    /// </summary>
    public string? RenderedPath => Path?.Render();
}
