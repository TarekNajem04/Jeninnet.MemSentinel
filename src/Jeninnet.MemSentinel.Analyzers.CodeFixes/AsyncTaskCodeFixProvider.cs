//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Analyzers;

/// <summary>
/// Code fix for MEM005 that changes an async void method to async Task.
/// </summary>
/// <remarks>
/// Offered only when the signature can change without breaking callers: private or internal,
/// non-virtual, non-override, no explicit interface implementation, and not subscribed with
/// <c>+=</c>. Conventional event handlers keep their diagnostic without a fix.
/// </remarks>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(AsyncTaskCodeFixProvider))]
[Shared]
public sealed class AsyncTaskCodeFixProvider : CodeFixProvider {
    private const string TITLE = "Change return type to Task";

    /// <inheritdoc />
    public override ImmutableArray<string> FixableDiagnosticIds => [DiagnosticDescriptors.AsyncVoid.Id];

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
        SyntaxNode? target = node.FirstAncestorOrSelf<MethodDeclarationSyntax>();
        target ??= node.FirstAncestorOrSelf<LocalFunctionStatementSyntax>();

        if(target is null || GetReturnType(target) is null) {
            return;
        }

        var semanticModel = await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);
        if(semanticModel is null) {
            return;
        }

        if(semanticModel.GetDeclaredSymbol(target, context.CancellationToken) is not IMethodSymbol methodSymbol) {
            return;
        }

        if(!CanChangeSignature(semanticModel, target, methodSymbol, context.CancellationToken)) {
            return;
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                TITLE,
                ct => ApplyAsyncTaskAsync(context.Document, target, ct),
                nameof(AsyncTaskCodeFixProvider)),
            diagnostic);
    }

    private static TypeSyntax? GetReturnType(SyntaxNode target) => target switch {
        MethodDeclarationSyntax method => method.ReturnType,
        LocalFunctionStatementSyntax localFunction => localFunction.ReturnType,
        _ => null,
    };

    private static bool CanChangeSignature(SemanticModel semanticModel, SyntaxNode target, IMethodSymbol method, CancellationToken cancellationToken) {
        if(method.IsOverride || method.IsVirtual || method.ExplicitInterfaceImplementations.Any()) {
            return false;
        }

        if(target is MethodDeclarationSyntax
            && method.DeclaredAccessibility is not (Accessibility.Private or Accessibility.Internal)) {
            return false;
        }

        var typeDeclaration = target.FirstAncestorOrSelf<TypeDeclarationSyntax>();
        if(typeDeclaration is null) {
            return false;
        }

        return !typeDeclaration
            .DescendantNodes()
            .OfType<AssignmentExpressionSyntax>()
            .Where(assignment => assignment.IsKind(SyntaxKind.AddAssignmentExpression))
            .Select(assignment => assignment.Right)
            .Any(right => SymbolEqualityComparer.Default.Equals(
                semanticModel.GetSymbolInfo(right, cancellationToken).Symbol,
                method))
            && !IsConvertedToIncompatibleDelegate(semanticModel, typeDeclaration, method, cancellationToken);
    }

    private static bool IsConvertedToIncompatibleDelegate(
        SemanticModel semanticModel,
        TypeDeclarationSyntax typeDeclaration,
        IMethodSymbol method,
        CancellationToken cancellationToken) {
        foreach(var identifier in typeDeclaration.DescendantNodes().OfType<IdentifierNameSyntax>()) {
            if(!SymbolEqualityComparer.Default.Equals(semanticModel.GetSymbolInfo(identifier, cancellationToken).Symbol, method)) {
                continue;
            }

            // A method group converted to a delegate stops compiling unless the delegate
            // returns Task (async void -> Task changes the conversion).
            if(semanticModel.GetTypeInfo(identifier, cancellationToken).ConvertedType is INamedTypeSymbol { TypeKind: TypeKind.Delegate, DelegateInvokeMethod: { } invoke }
                && !string.Equals(invoke.ReturnType.ToDisplayString(), "System.Threading.Tasks.Task", StringComparison.Ordinal)) {
                return true;
            }
        }

        return false;
    }

    private static async Task<Document> ApplyAsyncTaskAsync(Document document, SyntaxNode target, CancellationToken cancellationToken) {
        var semanticModel = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        if(semanticModel is null || root is null) {
            return document;
        }

        var oldReturnType = GetReturnType(target);
        if(oldReturnType is null) {
            return document;
        }

        var needUsing = !TaskResolves(semanticModel, target);

        var taskType = SyntaxFactory.ParseTypeName("Task").WithTriviaFrom(oldReturnType);
        var newTarget = target.ReplaceNode(oldReturnType, taskType);
        var newRoot = root.ReplaceNode(target, newTarget);
        if(needUsing && newRoot is CompilationUnitSyntax compilationUnit) {
            newRoot = AddTaskUsing(compilationUnit);
        }

        return document.WithSyntaxRoot(newRoot);
    }

    private static bool TaskResolves(SemanticModel semanticModel, SyntaxNode target)
        => semanticModel.LookupSymbols(target.SpanStart, name: "Task").OfType<INamedTypeSymbol>().Any(static t => string.Equals(t.Name, "Task", StringComparison.Ordinal)
            && string.Equals(t.ContainingNamespace?.ToDisplayString(), "System.Threading.Tasks", StringComparison.Ordinal));

    private static CompilationUnitSyntax AddTaskUsing(CompilationUnitSyntax compilationUnit) {
        var taskUsing = SyntaxFactory.UsingDirective(SyntaxFactory.ParseName("System.Threading.Tasks"))
            .WithTrailingTrivia(LineEndingHelper.EndOfLine(compilationUnit));
        return compilationUnit.Usings.Any()
            ? compilationUnit.WithUsings(compilationUnit.Usings.Add(taskUsing))
            : compilationUnit.WithUsings(SyntaxFactory.SingletonList(taskUsing));
    }
}
