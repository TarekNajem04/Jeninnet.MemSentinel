//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Analyzers;

/// <summary>
/// Helpers for preserving a document's own line ending in generated trivia.
/// </summary>
internal static class LineEndingHelper {
    /// <summary>
    /// Returns the end-of-line trivia that matches the first line ending of the given syntax root.
    /// </summary>
    /// <remarks>
    /// Code fixes must reuse the document's line ending: a fix that inserts <c>\n</c> into a CRLF
    /// document leaves mixed line endings behind, which the formatter then rewrites. Documents
    /// without any line ending default to CRLF, the family convention for C# sources.
    /// </remarks>
    /// <param name="root">The syntax root of the document being fixed.</param>
    /// <returns>CRLF trivia for CRLF documents; otherwise LF trivia.</returns>
    internal static SyntaxTrivia EndOfLine(SyntaxNode root) {
        var text = root.ToFullString();
        var index = text.IndexOf('\n');
        if(index < 0) {
            return SyntaxFactory.CarriageReturnLineFeed;
        }

        return index > 0 && text[index - 1] == '\r'
            ? SyntaxFactory.CarriageReturnLineFeed
            : SyntaxFactory.LineFeed;
    }
}
