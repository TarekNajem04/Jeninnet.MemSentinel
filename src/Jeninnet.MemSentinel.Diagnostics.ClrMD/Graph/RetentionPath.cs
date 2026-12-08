//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Diagnostics.ClrMD.Graph;

/// <summary>
/// Represents a retention path from a GC root to a target object.
/// </summary>
public sealed class RetentionPath {
    /// <summary>
    /// Initializes a new instance of the <see cref="RetentionPath"/> class.
    /// </summary>
    /// <param name="segments">Path segments ordered from root to target.</param>
    /// <exception cref="ArgumentNullException"><paramref name="segments"/> is <see langword="null"/>.</exception>
    public RetentionPath(IReadOnlyList<RetentionPathSegment> segments) {
        ArgumentNullException.ThrowIfNull(segments);
        Segments = segments;
    }

    /// <summary>
    /// Gets path segments ordered from root to target.
    /// </summary>
    public IReadOnlyList<RetentionPathSegment> Segments { get; }

    /// <summary>
    /// Gets the path length in hops.
    /// </summary>
    public int Length => Segments.Count == 0 ? 0 : Segments.Count - 1;

    /// <summary>
    /// Renders the path as a readable root-to-target string.
    /// </summary>
    /// <returns>The rendered path, with <c> (at file:line) </c> suffixes on attributed segments.</returns>
    public string Render() {
        if(Segments.Count == 0) {
            return string.Empty;
        }

        var sb = new StringBuilder();
        for(var i = 0; i < Segments.Count; i++) {
            if(i > 0) {
                sb.Append(" -> ");
            }

            var segment = Segments[i];
            sb.Append(segment.Description);
            if(segment.Source is not null) {
                sb.Append(" (at ").Append(segment.Source.FileName).Append(':').Append(segment.Source.Line).Append(')');
            }
        }

        return sb.ToString();
    }

    /// <inheritdoc />
    public override string ToString() => Render();
}
