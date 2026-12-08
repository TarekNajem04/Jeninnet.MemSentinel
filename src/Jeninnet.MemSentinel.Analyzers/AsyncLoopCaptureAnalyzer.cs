//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Analyzers;

/// <summary>
/// Reports MEM003 when a local may be captured across an awaited unbounded loop.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class AsyncLoopCaptureAnalyzer : DiagnosticAnalyzer {
    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [DiagnosticDescriptors.AsyncLoopCapture];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context) {
        if(context is null) {
            return;
        }

        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeMethod, SyntaxKind.MethodDeclaration, SyntaxKind.LocalFunctionStatement);
    }

    private static void AnalyzeMethod(SyntaxNodeAnalysisContext context) {
        var body = GetBody(context.Node);
        if(body is null || !IsAsync(context.Node)) {
            return;
        }

        foreach(var loop in FindAwaitedLoops(body)) {
            if(HasProvableExitPath(loop)) {
                continue;
            }

            ReportCapturedLocals(context, body, loop);
        }
    }

    private static IEnumerable<StatementSyntax> FindAwaitedLoops(SyntaxNode body) =>
        body.DescendantNodes()
            .OfType<StatementSyntax>()
            .Where(static node => node is WhileStatementSyntax or ForStatementSyntax or ForEachStatementSyntax or DoStatementSyntax)
            .Where(ContainsAwait);

    private static void ReportCapturedLocals(SyntaxNodeAnalysisContext context, SyntaxNode body, StatementSyntax loop) {
        var declaredBeforeLoop = body.DescendantNodes()
            .OfType<LocalDeclarationStatementSyntax>()
            .Where(s => s.SpanStart < loop.SpanStart)
            .SelectMany(static s => s.Declaration.Variables)
            .ToList();

        foreach(var variable in declaredBeforeLoop) {
            var symbol = context.SemanticModel.GetDeclaredSymbol(variable, context.CancellationToken);
            if(symbol is not ILocalSymbol localSymbol) {
                continue;
            }

            if(!IsCapturedInLoop(context.SemanticModel, loop, localSymbol, context.CancellationToken)) {
                continue;
            }

            context.ReportDiagnostic(Diagnostic.Create(
                DiagnosticDescriptors.AsyncLoopCapture,
                variable.Identifier.GetLocation(),
                localSymbol.Name,
                GetMethodName(context.Node)));
        }
    }

    private static bool IsAsync(SyntaxNode node) => node switch {
        MethodDeclarationSyntax method => method.Modifiers.Any(SyntaxKind.AsyncKeyword),
        LocalFunctionStatementSyntax localFunction => localFunction.Modifiers.Any(SyntaxKind.AsyncKeyword),
        _ => false,
    };

    private static string GetMethodName(SyntaxNode node) => node switch {
        MethodDeclarationSyntax method => method.Identifier.ValueText,
        LocalFunctionStatementSyntax localFunction => localFunction.Identifier.ValueText,
        _ => "unknown",
    };

    private static SyntaxNode? GetBody(SyntaxNode node) => node switch {
        MethodDeclarationSyntax method => (SyntaxNode?)method.Body ?? method.ExpressionBody,
        LocalFunctionStatementSyntax localFunction => (SyntaxNode?)localFunction.Body ?? localFunction.ExpressionBody,
        _ => null,
    };

    private static bool ContainsAwait(SyntaxNode node) => node.DescendantNodesAndSelf().OfType<AwaitExpressionSyntax>().Any();

    private static bool IsCapturedInLoop(SemanticModel semanticModel, SyntaxNode loop, ILocalSymbol localSymbol, CancellationToken cancellationToken)
        => loop.DescendantNodes().OfType<IdentifierNameSyntax>()
            .Select(identifier => semanticModel.GetSymbolInfo(identifier, cancellationToken).Symbol)
            .Any(symbol => SymbolEqualityComparer.Default.Equals(symbol, localSymbol));

    private static bool HasProvableExitPath(StatementSyntax loop) {
        if(loop is ForStatementSyntax forStatement) {
            return forStatement.Condition switch {
                not null when !IsAlwaysTrue(forStatement.Condition) => true,
                // A missing or always-true condition never ends through the incrementors.
                _ => ContainsExitStatement(loop)
            };
        }

        if(loop is WhileStatementSyntax whileStatement) {
            if(!IsAlwaysTrue(whileStatement.Condition)) {
                return true;
            }

            return ContainsExitStatement(loop);
        }

        if(loop is DoStatementSyntax doStatement) {
            if(!IsAlwaysTrue(doStatement.Condition)) {
                return true;
            }

            return ContainsExitStatement(loop);
        }

        // foreach is bounded by enumerator in normal cases.
        return true;
    }

    private static bool IsAlwaysTrue(ExpressionSyntax expression)
        => expression is LiteralExpressionSyntax literal && literal.IsKind(SyntaxKind.TrueLiteralExpression);

    private static bool ContainsExitStatement(SyntaxNode loop)
        => loop.DescendantNodes().Any(static node => node is BreakStatementSyntax or ReturnStatementSyntax or ThrowStatementSyntax);
}
