//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Analyzers;

/// <summary>
/// Code fix for MEM006 and MEM009 that disposes a captured field in Dispose.
/// </summary>
/// <remarks>
/// Mirrors <see cref="DisposeEventSubscriptionCodeFixProvider"/>: reuses an existing parameterless
/// Dispose when present, otherwise creates one and adds <c>System.IDisposable</c> to the base list.
/// The diagnostic carries the field name in its properties; the fix disposes exactly that field.
/// A single provider serves both rules because the repair shape is identical.
/// </remarks>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(DisposeFieldCodeFixProvider))]
[Shared]
public sealed class DisposeFieldCodeFixProvider : CodeFixProvider {
    private const string TITLE = "Dispose field in Dispose";
    private const string FIELD_NAME_PROPERTY = "FieldName";

    /// <inheritdoc />
    public override ImmutableArray<string> FixableDiagnosticIds => [DiagnosticDescriptors.TimerCapture.Id, DiagnosticDescriptors.DbContextCapture.Id];

    /// <inheritdoc />
    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    /// <inheritdoc />
    public override async Task RegisterCodeFixesAsync(CodeFixContext context) {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        if(root is null) {
            return;
        }

        var diagnostic = context.Diagnostics[0];
        if(!diagnostic.Properties.TryGetValue(FIELD_NAME_PROPERTY, out var fieldName)) {
            return;
        }

        if(fieldName is null || string.IsNullOrWhiteSpace(fieldName)) {
            return;
        }

        var node = root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true);
        var typeDeclaration = node.FirstAncestorOrSelf<TypeDeclarationSyntax>();
        if(typeDeclaration is null) {
            return;
        }

        if(DisposePatternHelper.FindParameterlessDispose(typeDeclaration) is null
            && DisposePatternHelper.FindArrowParameterlessDispose(typeDeclaration) is not null) {
            // Arrow-bodied Dispose cannot be extended here: do not offer a fix that would no-op.
            return;
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                TITLE,
                ct => ApplyDisposeFieldAsync(context.Document, typeDeclaration, fieldName, ct),
                nameof(DisposeFieldCodeFixProvider)),
            diagnostic);
    }

    private static async Task<Document> ApplyDisposeFieldAsync(
        Document document,
        TypeDeclarationSyntax typeDeclaration,
        string fieldName,
        CancellationToken cancellationToken) {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        if(root is null) {
            return document;
        }

        var endOfLine = LineEndingHelper.EndOfLine(root);

        var fieldDeclaration = typeDeclaration.Members
            .OfType<FieldDeclarationSyntax>()
            .FirstOrDefault(field => field.Declaration.Variables.Any(variable => string.Equals(variable.Identifier.ValueText, fieldName, StringComparison.Ordinal)));
        if(fieldDeclaration is null) {
            return document;
        }

        var memberIndent = DisposePatternHelper.MemberIndent(fieldDeclaration);
        var disposeStatement = SyntaxFactory.ExpressionStatement(
                SyntaxFactory.InvocationExpression(
                    SyntaxFactory.MemberAccessExpression(
                        SyntaxKind.SimpleMemberAccessExpression,
                        SyntaxFactory.IdentifierName(fieldName),
                        SyntaxFactory.IdentifierName("Dispose"))))
            .WithLeadingTrivia(SyntaxFactory.Whitespace(memberIndent + "    "))
            .WithTrailingTrivia(endOfLine);

        var disposeMethod = DisposePatternHelper.FindParameterlessDispose(typeDeclaration)
            ?? DisposePatternHelper.FindArrowParameterlessDispose(typeDeclaration);
        if(disposeMethod is not null && disposeMethod.Body is null) {
            return document;
        }

        TypeDeclarationSyntax newTypeDeclaration;
        if(disposeMethod is not null) {
            if(ContainsEquivalentDispose(disposeMethod, disposeStatement)) {
                return document;
            }

            var newDisposeMethod = disposeMethod.AddBodyStatements(disposeStatement);
            newTypeDeclaration = typeDeclaration.ReplaceNode(disposeMethod, newDisposeMethod);
        } else {
            var dispose = DisposePatternHelper.CreateDisposeMethod(memberIndent, disposeStatement, endOfLine);
            newTypeDeclaration = DisposePatternHelper.EnsureImplementsIDisposable(typeDeclaration);
            newTypeDeclaration = newTypeDeclaration.AddMembers(dispose);
        }

        var newRoot = root.ReplaceNode(typeDeclaration, newTypeDeclaration);
        return document.WithSyntaxRoot(newRoot);
    }

    private static bool ContainsEquivalentDispose(MethodDeclarationSyntax disposeMethod, ExpressionStatementSyntax disposeStatement) {
        var desired = disposeStatement.WithoutTrivia().ToString();
        return disposeMethod.Body?.Statements.OfType<ExpressionStatementSyntax>().Any(s => string.Equals(s.WithoutTrivia().ToString(), desired, StringComparison.Ordinal)) == true;
    }
}
