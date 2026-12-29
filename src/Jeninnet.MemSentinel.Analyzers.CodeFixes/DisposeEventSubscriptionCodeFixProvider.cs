//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Analyzers;

/// <summary>
/// Code fix for MEM001 that adds missing event unsubscription in Dispose.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(DisposeEventSubscriptionCodeFixProvider))]
[Shared]
public sealed class DisposeEventSubscriptionCodeFixProvider : CodeFixProvider {
    private const string TITLE = "Unsubscribe event in Dispose";

    /// <inheritdoc />
    public override ImmutableArray<string> FixableDiagnosticIds => [DiagnosticDescriptors.EventSubscriptionMayLeak.Id];

    /// <inheritdoc />
    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    /// <inheritdoc />
    public override async Task RegisterCodeFixesAsync(CodeFixContext context) {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        if(root is null) {
            return;
        }

        var diagnostic = context.Diagnostics[0];
        var node = root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true);
        var assignment = node.FirstAncestorOrSelf<AssignmentExpressionSyntax>();
        if(assignment?.IsKind(SyntaxKind.AddAssignmentExpression) != true) {
            return;
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                TITLE,
                ct => AddUnsubscribeAsync(context.Document, assignment, ct),
                nameof(DisposeEventSubscriptionCodeFixProvider)),
            diagnostic);
    }

    private static async Task<Document> AddUnsubscribeAsync(Document document, AssignmentExpressionSyntax assignment, CancellationToken cancellationToken) {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        if(root is null) {
            return document;
        }

        var typeDeclaration = assignment.FirstAncestorOrSelf<TypeDeclarationSyntax>();
        if(typeDeclaration is null) {
            return document;
        }

        var unsubscribeStatement = SyntaxFactory.ExpressionStatement(
            SyntaxFactory.AssignmentExpression(
                SyntaxKind.SubtractAssignmentExpression,
                assignment.Left.WithoutTrivia(),
                assignment.Right.WithoutTrivia()))
            .WithTriviaFrom(assignment.Parent as StatementSyntax ?? SyntaxFactory.EmptyStatement());

        var disposeMethod = DisposePatternHelper.FindParameterlessDispose(typeDeclaration);
        if(disposeMethod is null && DisposePatternHelper.FindArrowParameterlessDispose(typeDeclaration) is not null) {
            // Withhold: adding a second parameterless Dispose would not compile (CS0111).
            return document;
        }

        TypeDeclarationSyntax newTypeDeclaration;
        if(disposeMethod is not null) {
            if(ContainsEquivalentUnsubscribe(disposeMethod, unsubscribeStatement)) {
                return document;
            }

            var newDisposeMethod = disposeMethod.AddBodyStatements(unsubscribeStatement);
            newTypeDeclaration = typeDeclaration.ReplaceNode(disposeMethod, newDisposeMethod);
        } else {
            var anchor = assignment.Parent ?? typeDeclaration;
            var dispose = DisposePatternHelper.CreateDisposeMethod(
                DisposePatternHelper.MemberIndent(anchor),
                unsubscribeStatement,
                LineEndingHelper.EndOfLine(root));

            newTypeDeclaration = DisposePatternHelper.EnsureImplementsIDisposable(typeDeclaration);
            newTypeDeclaration = newTypeDeclaration.AddMembers(dispose);
        }

        var newRoot = root.ReplaceNode(typeDeclaration, newTypeDeclaration);
        return document.WithSyntaxRoot(newRoot);
    }

    private static bool ContainsEquivalentUnsubscribe(MethodDeclarationSyntax disposeMethod, ExpressionStatementSyntax unsubscribeStatement) {
        var desired = unsubscribeStatement.ToString();
        return disposeMethod.Body?.Statements.OfType<ExpressionStatementSyntax>().Any(s => string.Equals(s.ToString(), desired, StringComparison.Ordinal)) == true;
    }
}
