//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Analyzers;

/// <summary>
/// Code fix for MEM004 that converts the declaration to a using declaration.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(UsingDeclarationCodeFixProvider))]
[Shared]
public sealed class UsingDeclarationCodeFixProvider : CodeFixProvider {
    private const string TITLE = "Convert to using declaration";

    /// <inheritdoc />
    public override ImmutableArray<string> FixableDiagnosticIds => [DiagnosticDescriptors.UndisposedLocal.Id];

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
        var declaration = node.FirstAncestorOrSelf<LocalDeclarationStatementSyntax>();
        if(declaration is null || declaration.Declaration.Variables.Count != 1) {
            return;
        }

        var semanticModel = await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);
        if(semanticModel is null) {
            return;
        }

        if(!IsLanguageVersionSupported(context.Document)) {
            return;
        }

        var variable = declaration.Declaration.Variables[0];
        if(variable.Initializer?.Value is not ObjectCreationExpressionSyntax
            and not ImplicitObjectCreationExpressionSyntax) {
            return;
        }

        if(semanticModel.GetDeclaredSymbol(variable, context.CancellationToken) is not ILocalSymbol localSymbol) {
            return;
        }

        if(semanticModel.GetTypeInfo(variable.Initializer.Value, context.CancellationToken).Type is not INamedTypeSymbol createdType) {
            return;
        }

        var useAwait = !ImplementsDisposable(createdType);
        if(useAwait && (!ImplementsAsyncDisposable(createdType) || !IsInAsyncFunction(declaration))) {
            return;
        }

        if(!IsFixableUse(context, semanticModel, declaration, localSymbol)) {
            return;
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                TITLE,
                ct => ApplyUsingDeclarationAsync(context.Document, declaration, useAwait, ct),
                nameof(UsingDeclarationCodeFixProvider)),
            diagnostic);
    }

    private static bool IsLanguageVersionSupported(Document document) {
        if(document.Project.ParseOptions is not CSharpParseOptions parseOptions) {
            return false;
        }

        return parseOptions.LanguageVersion >= LanguageVersion.CSharp8;
    }

    private static bool ImplementsDisposable(INamedTypeSymbol typeSymbol)
        => typeSymbol.AllInterfaces.Any(static i => IsSystemInterface(i, nameof(IDisposable)));

    private static bool ImplementsAsyncDisposable(INamedTypeSymbol typeSymbol)
        => typeSymbol.AllInterfaces.Any(static i => IsSystemInterface(i, "IAsyncDisposable"));

    private static bool IsSystemInterface(INamedTypeSymbol symbol, string name) => string.Equals(symbol.Name, name, StringComparison.Ordinal)
        && string.Equals(symbol.ContainingNamespace?.ToDisplayString(), "System", StringComparison.Ordinal);

    private static bool IsInAsyncFunction(SyntaxNode node) {
        for(var current = node.Parent; current is not null; current = current.Parent) {
            if(current is BaseMethodDeclarationSyntax or AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax or AccessorDeclarationSyntax) {
                return current switch {
                    MethodDeclarationSyntax method => method.Modifiers.Any(SyntaxKind.AsyncKeyword),
                    LocalFunctionStatementSyntax localFunction => localFunction.Modifiers.Any(SyntaxKind.AsyncKeyword),
                    AnonymousFunctionExpressionSyntax anonymous => anonymous.AsyncKeyword.IsKind(SyntaxKind.AsyncKeyword),
                    AccessorDeclarationSyntax accessor => accessor.Parent?.Parent is MethodDeclarationSyntax parentMethod && parentMethod.Modifiers.Any(SyntaxKind.AsyncKeyword),
                    _ => false,
                };
            }
        }

        return false;
    }

    private static bool IsFixableUse(CodeFixContext context, SemanticModel semanticModel, LocalDeclarationStatementSyntax declaration, ILocalSymbol localSymbol) {
        var body = declaration.FirstAncestorOrSelf<BlockSyntax>();
        if(body is null) {
            return false;
        }

        var dataFlow = semanticModel.AnalyzeDataFlow(body);
        if(dataFlow is null) {
            return false;
        }

        if(dataFlow.Captured.Any(captured => SymbolEqualityComparer.Default.Equals(captured, localSymbol))) {
            return false;
        }

        return !body
            .DescendantNodes()
            .OfType<IdentifierNameSyntax>()
            .Where(identifier => SymbolEqualityComparer.Default.Equals(
                semanticModel.GetSymbolInfo(identifier, context.CancellationToken).Symbol,
                localSymbol))
            .Any(reference => IsUnsafeReference(reference, declaration));
    }

    private static bool IsUnsafeReference(IdentifierNameSyntax reference, LocalDeclarationStatementSyntax declaration) {
        for(var current = (SyntaxNode?)reference; current is not null && current != declaration; current = current.Parent) {
            if(current.Parent is AssignmentExpressionSyntax assignment
                && (assignment.Left == current || assignment.Left.Contains(current))) {
                return true;
            }

            if(current.Parent is ArgumentSyntax argument && argument.Expression == current) {
                return true;
            }
        }

        return false;
    }

    private static async Task<Document> ApplyUsingDeclarationAsync(Document document, LocalDeclarationStatementSyntax declaration, bool useAwait, CancellationToken cancellationToken) {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        if(root is null) {
            return document;
        }

        if(declaration.UsingKeyword.IsKind(SyntaxKind.UsingKeyword)) {
            return document;
        }

        var newDeclaration = BuildUsingDeclaration(declaration, useAwait);
        return document.WithSyntaxRoot(root.ReplaceNode(declaration, newDeclaration));
    }

    private static LocalDeclarationStatementSyntax BuildUsingDeclaration(LocalDeclarationStatementSyntax declaration, bool useAwait) {
        var firstToken = declaration.GetFirstToken();
        var leading = firstToken.LeadingTrivia;
        var stripped = declaration.ReplaceToken(firstToken, firstToken.WithLeadingTrivia());

        if(useAwait) {
            var awaitToken = SyntaxFactory.Token(SyntaxKind.AwaitKeyword)
                .WithLeadingTrivia(leading)
                .WithTrailingTrivia(SyntaxFactory.Space);
            var usingToken = SyntaxFactory.Token(SyntaxKind.UsingKeyword).WithTrailingTrivia(SyntaxFactory.Space);
            return stripped.WithAwaitKeyword(awaitToken).WithUsingKeyword(usingToken);
        }

        var usingOnly = SyntaxFactory.Token(SyntaxKind.UsingKeyword)
            .WithLeadingTrivia(leading)
            .WithTrailingTrivia(SyntaxFactory.Space);
        return stripped.WithUsingKeyword(usingOnly);
    }
}
