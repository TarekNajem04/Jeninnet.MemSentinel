//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Analyzers;

/// <summary>
/// Shared helpers for code fixes that implement the Dispose pattern.
/// </summary>
internal static class DisposePatternHelper {
    /// <summary>
    /// Finds a parameterless Dispose method with a body, when present.
    /// </summary>
    /// <param name="typeDeclaration">The type declaration to inspect.</param>
    /// <returns>The Dispose method, or <see langword="null"/> when absent.</returns>
    internal static MethodDeclarationSyntax? FindParameterlessDispose(TypeDeclarationSyntax typeDeclaration) {
        if(typeDeclaration is null) {
            return null;
        }

        return typeDeclaration.Members
            .OfType<MethodDeclarationSyntax>()
            .FirstOrDefault(static m => string.Equals(m.Identifier.ValueText, "Dispose", StringComparison.Ordinal)
                && !m.ParameterList.Parameters.Any()
                && m.Body is not null);
    }

    /// <summary>
    /// Finds a parameterless expression-bodied Dispose method, when present.
    /// </summary>
    /// <remarks>Fixes withhold instead of adding a second parameterless Dispose (CS0111).</remarks>
    /// <param name="typeDeclaration">The type declaration to inspect.</param>
    /// <returns>The arrow-bodied Dispose method, or <see langword="null"/> when absent.</returns>
    internal static MethodDeclarationSyntax? FindArrowParameterlessDispose(TypeDeclarationSyntax typeDeclaration) {
        if(typeDeclaration is null) {
            return null;
        }

        return typeDeclaration.Members
            .OfType<MethodDeclarationSyntax>()
            .FirstOrDefault(static m => string.Equals(m.Identifier.ValueText, "Dispose", StringComparison.Ordinal)
                && !m.ParameterList.Parameters.Any()
                && m.Body is null
                && m.ExpressionBody is not null);
    }

    /// <summary>
    /// Creates a public parameterless Dispose method with the given statement.
    /// </summary>
    /// <remarks>
    /// The method is arrow-bodied: with no braces and explicit end-of-line trivia copied from
    /// the document there is nothing for a formatter to split or rewrite, and the inserted text
    /// never mixes line endings with the surrounding code.
    /// </remarks>
    /// <param name="memberIndent">The member-level indentation (for example four spaces).</param>
    /// <param name="statement">The Dispose body statement; leading trivia is ignored.</param>
    /// <param name="endOfLine">The end-of-line trivia used by the generated member.</param>
    /// <returns>The Dispose method declaration.</returns>
    internal static MethodDeclarationSyntax CreateDisposeMethod(string memberIndent, ExpressionStatementSyntax statement, SyntaxTrivia endOfLine) {
        var invocation = statement.Expression.WithoutLeadingTrivia().WithoutTrailingTrivia();
        var arrow = SyntaxFactory.ArrowExpressionClause(
            SyntaxFactory.Token(SyntaxKind.EqualsGreaterThanToken).WithLeadingTrivia(SyntaxFactory.Space).WithTrailingTrivia(SyntaxFactory.Space),
            invocation);
        var semicolon = SyntaxFactory.Token(SyntaxKind.SemicolonToken).WithTrailingTrivia(endOfLine);

        return SyntaxFactory.MethodDeclaration(
                SyntaxFactory.PredefinedType(SyntaxFactory.Token(SyntaxKind.VoidKeyword).WithTrailingTrivia(SyntaxFactory.Space)),
                SyntaxFactory.Identifier("Dispose"))
            .AddModifiers(SyntaxFactory.Token(SyntaxKind.PublicKeyword).WithTrailingTrivia(SyntaxFactory.Space))
            .WithParameterList(SyntaxFactory.ParameterList())
            .WithExpressionBody(arrow)
            .WithSemicolonToken(semicolon)
            .WithLeadingTrivia(endOfLine, SyntaxFactory.Whitespace(memberIndent));
    }

    /// <summary>
    /// Extracts the indentation prefix from a member's leading trivia.
    /// </summary>
    /// <param name="node">The member node.</param>
    /// <returns>The trailing whitespace run of the last leading line, or four spaces.</returns>
    internal static string MemberIndent(SyntaxNode node) {
        var leading = node.GetLeadingTrivia().ToString();
        var lines = leading.Split('\n');
        var lastLine = lines[lines.Length - 1].TrimEnd('\r');
        var indent = new string([.. lastLine.TakeWhile(static c => c is ' ' or '\t')]);
        return indent.Length == 0 ? "    " : indent;
    }

    /// <summary>
    /// Adds System.IDisposable to the base list when not already present.
    /// </summary>
    /// <param name="typeDeclaration">The type declaration to update.</param>
    /// <returns>The updated type declaration.</returns>
    internal static TypeDeclarationSyntax EnsureImplementsIDisposable(TypeDeclarationSyntax typeDeclaration) {
        if(typeDeclaration.BaseList?.Types.Any(static t => t.Type.ToString() is "IDisposable" or "System.IDisposable") == true) {
            return typeDeclaration;
        }

        var idisposableType = SyntaxFactory.SimpleBaseType(SyntaxFactory.ParseTypeName("System.IDisposable"));
        TypeDeclarationSyntax updated;
        if(typeDeclaration.BaseList is null) {
            var colon = SyntaxFactory.Token(SyntaxKind.ColonToken).WithTrailingTrivia(SyntaxFactory.Space);
            var types = SyntaxFactory.SingletonSeparatedList<BaseTypeSyntax>(idisposableType);
            updated = typeDeclaration.WithBaseList(SyntaxFactory.BaseList(colon, types));
        } else {
            updated = typeDeclaration.WithBaseList(typeDeclaration.BaseList.AddTypes(idisposableType));
        }

        var openBrace = updated.OpenBraceToken;
        var leading = openBrace.LeadingTrivia;
        if(!leading.Any() || (!leading.Last().IsKind(SyntaxKind.WhitespaceTrivia) && !leading.Last().IsKind(SyntaxKind.EndOfLineTrivia))) {
            updated = updated.WithOpenBraceToken(openBrace.WithLeadingTrivia(leading.Add(SyntaxFactory.Space)));
        }

        return updated;
    }
}
