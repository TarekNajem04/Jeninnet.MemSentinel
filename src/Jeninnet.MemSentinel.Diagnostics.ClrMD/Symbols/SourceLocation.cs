//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Diagnostics.ClrMD.Symbols;

/// <summary>
/// Represents a source-code location resolved from a portable PDB.
/// </summary>
/// <remarks>
/// Initializes a new instance of the <see cref="SourceLocation"/> class.
/// Locations are produced by <see cref="PdbSourceAttributor"/>: method-level locations are exact
/// (first visible sequence point), while type-level locations point into the type's file via its
/// first attributed method and are therefore approximate. Rendering uses <see cref="FileName"/>
/// only so diagnostics never leak developer-machine directories.
/// </remarks>
/// <param name="filePath">The full source file path recorded in the PDB.</param>
/// <param name="line">The 1-based source line.</param>
/// <exception cref="ArgumentException"><paramref name="filePath"/> is null, empty, or whitespace.</exception>
/// <exception cref="ArgumentOutOfRangeException"><paramref name="line"/> is less than 1.</exception>
public sealed class SourceLocation(string filePath, int line) {
    /// <summary>
    /// Gets the full source file path recorded in the PDB.
    /// </summary>
    public string FilePath { get; } = string.IsNullOrWhiteSpace(filePath)
        ? throw new ArgumentException("Source file path is required.", nameof(filePath))
        : filePath;

    /// <summary>
    /// Gets the 1-based source line.
    /// </summary>
    public int Line { get; } = line < 1
        ? throw new ArgumentOutOfRangeException(nameof(line), line, "Source line is 1-based and must be positive.")
        : line;

    /// <summary>
    /// Gets the source file name without directories, for privacy-safe rendering.
    /// </summary>
    /// <remarks>Both separators are honored: a Windows-built PDB may be analyzed on Linux.</remarks>
    public string FileName {
        get {
            var normalized = FilePath.Replace('\\', '/');
            var separator = normalized.LastIndexOf('/');
            return separator >= 0 ? normalized[(separator + 1)..] : normalized;
        }
    }
}
