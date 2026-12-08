//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Analyzers;

/// <summary>
/// Reports MEM004 when a local created with new is never disposed, returned, or stored.
/// </summary>
/// <remarks>
/// Best-effort and conservative: only <c>new</c> expressions are analyzed because factory or
/// method results carry unclear ownership. Non-disposable types, using declarations, explicit
/// disposal, returns, and stores into fields or out parameters are all excluded. The matching
/// code fix additionally requires a single declarator, no capture, and no reassignment.
/// </remarks>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class UndisposedLocalAnalyzer : DiagnosticAnalyzer {
    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [DiagnosticDescriptors.UndisposedLocal];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context) {
        if(context is null) {
            return;
        }

        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeDeclaration, SyntaxKind.LocalDeclarationStatement);
    }

    private static void AnalyzeDeclaration(SyntaxNodeAnalysisContext context) {
        if(context.Node is not LocalDeclarationStatementSyntax declaration) {
            return;
        }

        if(declaration.UsingKeyword.IsKind(SyntaxKind.UsingKeyword)) {
            return;
        }

        foreach(var variable in declaration.Declaration.Variables) {
            AnalyzeVariable(context, variable);
        }
    }

    private static void AnalyzeVariable(SyntaxNodeAnalysisContext context, VariableDeclaratorSyntax variable) {
        if(variable.Initializer?.Value is not ObjectCreationExpressionSyntax
            and not ImplicitObjectCreationExpressionSyntax) {
            return;
        }

        if(context.SemanticModel.GetTypeInfo(variable.Initializer.Value, context.CancellationToken).Type is not INamedTypeSymbol createdType
            || !DisposableTypeHelper.ImplementsAnyDisposable(createdType)) {
            return;
        }

        if(context.SemanticModel.GetDeclaredSymbol(variable, context.CancellationToken) is not ILocalSymbol localSymbol) {
            return;
        }

        if(IsDisposedOrEscaped(context, variable, localSymbol)) {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            DiagnosticDescriptors.UndisposedLocal,
            variable.Identifier.GetLocation(),
            localSymbol.Name,
            createdType.Name));
    }

    private static bool IsDisposedOrEscaped(SyntaxNodeAnalysisContext context, VariableDeclaratorSyntax variable, ILocalSymbol localSymbol) {
        var scope = FindScopeRoot(variable);
        if(scope is null) {
            return true;
        }

        var references = scope
            .DescendantNodes()
            .OfType<IdentifierNameSyntax>()
            .Where(identifier => SymbolEquals(context.SemanticModel.GetSymbolInfo(identifier, context.CancellationToken).Symbol, localSymbol))
            .ToList();

        foreach(var reference in references) {
            if(IsExplicitDispose(reference)) {
                return true;
            }

            if(IsEscapingUse(reference)) {
                return true;
            }
        }

        return false;
    }

    private static bool SymbolEquals(ISymbol? first, ILocalSymbol second)
        => first is ILocalSymbol local && SymbolEqualityComparer.Default.Equals(local, second);

    private static SyntaxNode? FindScopeRoot(SyntaxNode node) {
        for(var current = node.Parent; current is not null; current = current.Parent) {
            if(current is BlockSyntax or SwitchSectionSyntax) {
                return current;
            }

            // Top-level statements share one scope across the compilation unit: a local declared
            // in one global statement can be used (and disposed) in a later sibling statement.
            if(current is CompilationUnitSyntax) {
                return current;
            }
        }

        return null;
    }

    private static bool IsExplicitDispose(IdentifierNameSyntax reference) {
        if(reference.Parent is MemberAccessExpressionSyntax memberAccess
            && memberAccess.Expression == reference
            && memberAccess.Parent is InvocationExpressionSyntax) {
            var name = memberAccess.Name.Identifier.ValueText;
            return string.Equals(name, nameof(IDisposable.Dispose), StringComparison.Ordinal)
                || string.Equals(name, "DisposeAsync", StringComparison.Ordinal);
        }

        return false;
    }

    private static bool IsEscapingUse(IdentifierNameSyntax reference) {
        if(reference.Parent is EqualsValueClauseSyntax equalsValue && equalsValue.Value == reference) {
            return true;
        }

        for(var current = (SyntaxNode?)reference; current is not null; current = current.Parent) {
            if(current is ReturnStatementSyntax or ThrowStatementSyntax) {
                return true;
            }

            if(current is AssignmentExpressionSyntax assignment && assignment.Right.Contains(reference)) {
                return true;
            }

            if(current is ArgumentSyntax argument && argument.RefKindKeyword.Kind() is SyntaxKind.RefKeyword or SyntaxKind.OutKeyword or SyntaxKind.InKeyword) {
                return true;
            }
        }

        return false;
    }
}
