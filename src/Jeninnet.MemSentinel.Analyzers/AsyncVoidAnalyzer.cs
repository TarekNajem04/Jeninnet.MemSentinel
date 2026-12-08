//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Analyzers;

/// <summary>
/// Reports MEM005 when a method or local function is async void.
/// </summary>
/// <remarks>
/// Conventional event handlers (two parameters with an <see cref="EventArgs"/>-derived second
/// parameter) are exempt: their signatures are contractually fixed. Overrides, virtuals, and
/// interface implementations are still reported — the risk is real — but the matching code fix is
/// withheld because the signature cannot change. Lambdas are not analyzed (documented boundary).
/// </remarks>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class AsyncVoidAnalyzer : DiagnosticAnalyzer {
    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [DiagnosticDescriptors.AsyncVoid];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context) {
        if(context is null) {
            return;
        }

        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeDeclaration, SyntaxKind.MethodDeclaration, SyntaxKind.LocalFunctionStatement);
    }

    private static void AnalyzeDeclaration(SyntaxNodeAnalysisContext context) {
        if(!IsAsyncVoid(context.Node)) {
            return;
        }

        if(IsEventHandlerShape(context)) {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            DiagnosticDescriptors.AsyncVoid,
            GetIdentifier(context.Node).GetLocation(),
            GetName(context.Node)));
    }

    private static bool IsAsyncVoid(SyntaxNode node) => node switch {
        MethodDeclarationSyntax method => IsAsync(method.Modifiers) && IsVoid(method.ReturnType),
        LocalFunctionStatementSyntax localFunction => IsAsync(localFunction.Modifiers) && IsVoid(localFunction.ReturnType),
        _ => false,
    };

    private static bool IsAsync(SyntaxTokenList modifiers) => modifiers.Any(SyntaxKind.AsyncKeyword);

    private static bool IsVoid(TypeSyntax? returnType) => returnType is PredefinedTypeSyntax predefined
        && predefined.Keyword.IsKind(SyntaxKind.VoidKeyword);

    private static bool IsEventHandlerShape(SyntaxNodeAnalysisContext context) {
        var parameters = context.Node switch {
            MethodDeclarationSyntax method => method.ParameterList.Parameters,
            LocalFunctionStatementSyntax localFunction => localFunction.ParameterList.Parameters,
            _ => default,
        };

        if(parameters.Count != 2 || parameters[1].Type is not TypeSyntax secondType) {
            return false;
        }

        var second = context.SemanticModel.GetTypeInfo(secondType, context.CancellationToken).Type as INamedTypeSymbol;
        return second is not null && DerivesFromEventArgs(second);
    }

    private static bool DerivesFromEventArgs(INamedTypeSymbol type) {
        for(var current = type; current is not null; current = current.BaseType) {
            if(string.Equals(current.Name, nameof(EventArgs), StringComparison.Ordinal)
                && string.Equals(current.ContainingNamespace?.ToDisplayString(), "System", StringComparison.Ordinal)) {
                return true;
            }
        }

        return false;
    }

    private static SyntaxToken GetIdentifier(SyntaxNode node) => node switch {
        MethodDeclarationSyntax method => method.Identifier,
        LocalFunctionStatementSyntax localFunction => localFunction.Identifier,
        _ => default,
    };

    private static string GetName(SyntaxNode node) => node switch {
        MethodDeclarationSyntax method => method.Identifier.ValueText,
        LocalFunctionStatementSyntax localFunction => localFunction.Identifier.ValueText,
        _ => "unknown",
    };
}
