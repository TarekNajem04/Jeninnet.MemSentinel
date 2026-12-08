//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Analyzers;

/// <summary>
/// Reports MEM006 when a System.Threading.Timer stored in a field captures the owning instance.
/// </summary>
/// <remarks>
/// Best-effort and conservative: only <c>System.Threading.Timer</c> constructions assigned to a
/// field are analyzed, and only non-disposable owners are reported. Locals are excluded (a local
/// timer is either disposed, which MEM004 owns, or self-limiting), as are static callbacks,
/// types implementing <c>IDisposable</c>/<c>IAsyncDisposable</c>, and unresolvable callables.
/// Field initializers cannot capture the instance by language rule, so only assignments qualify.
/// </remarks>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class TimerCaptureAnalyzer : DiagnosticAnalyzer {
    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [DiagnosticDescriptors.TimerCapture];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context) {
        if(context is null) {
            return;
        }

        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeCreation, SyntaxKind.ObjectCreationExpression, SyntaxKind.ImplicitObjectCreationExpression);
    }

    private static void AnalyzeCreation(SyntaxNodeAnalysisContext context) {
        if(context.Node is not ObjectCreationExpressionSyntax and not ImplicitObjectCreationExpressionSyntax) {
            return;
        }

        var createdType = context.SemanticModel.GetTypeInfo(context.Node, context.CancellationToken).Type as INamedTypeSymbol;
        if(!IsThreadingTimer(createdType)) {
            return;
        }

        var arguments = context.Node switch {
            ObjectCreationExpressionSyntax creation => creation.ArgumentList?.Arguments,
            ImplicitObjectCreationExpressionSyntax implicitCreation => implicitCreation.ArgumentList?.Arguments,
            _ => null,
        };

        if(arguments is not { Count: >= 2 }) {
            return;
        }

        var owner = context.ContainingSymbol?.ContainingType;
        if(owner is null || owner.TypeKind != TypeKind.Class || DisposableTypeHelper.ImplementsAnyDisposable(owner)) {
            return;
        }

        var fieldAssignment = FindFieldAssignment(context, owner);
        if(fieldAssignment is null) {
            return;
        }

        if(!CapturesInstance(context, arguments.Value[0].Expression, owner)
            && !CapturesInstance(context, arguments.Value[1].Expression, owner)) {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            DiagnosticDescriptors.TimerCapture,
            context.Node.GetLocation(),
            ImmutableDictionary<string, string?>.Empty.Add("FieldName", fieldAssignment.Value.FieldName),
            fieldAssignment.Value.FieldName,
            owner.Name));
    }

    private static bool IsThreadingTimer(INamedTypeSymbol? type) => type is not null
        && string.Equals(type.Name, "Timer", StringComparison.Ordinal)
        && string.Equals(type.ContainingNamespace?.ToDisplayString(), "System.Threading", StringComparison.Ordinal);

    private static (string FieldName, IFieldSymbol Field)? FindFieldAssignment(SyntaxNodeAnalysisContext context, INamedTypeSymbol owner) {
        for(var current = context.Node.Parent; current is not null; current = current.Parent) {
            if(current is EqualsValueClauseSyntax) {
                continue;
            }

            if(current is AssignmentExpressionSyntax assignment) {
                if(context.SemanticModel.GetSymbolInfo(assignment.Left, context.CancellationToken).Symbol is IFieldSymbol field
                    && SymbolEqualityComparer.Default.Equals(field.ContainingType, owner)) {
                    return (field.Name, field);
                }

                return null;
            }

            if(current is VariableDeclaratorSyntax or StatementSyntax or ArgumentSyntax) {
                return null;
            }
        }

        return null;
    }

    private static bool CapturesInstance(SyntaxNodeAnalysisContext context, ExpressionSyntax? expression, INamedTypeSymbol owner) {
        if(expression is null) {
            return false;
        }

        if(expression is ThisExpressionSyntax) {
            return true;
        }

        if(expression is AnonymousFunctionExpressionSyntax anonymous) {
            return anonymous.Body?.DescendantNodesAndSelf().OfType<ThisExpressionSyntax>().Any() == true
                || anonymous.Body?.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>().Any(identifier => IsOwnerInstanceMember(context, identifier, owner)) == true;
        }

        var symbol = context.SemanticModel.GetSymbolInfo(expression, context.CancellationToken).Symbol;
        return symbol is IMethodSymbol method
            && !method.IsStatic
            && SymbolEqualityComparer.Default.Equals(method.ContainingType, owner);
    }

    private static bool IsOwnerInstanceMember(SyntaxNodeAnalysisContext context, IdentifierNameSyntax identifier, INamedTypeSymbol owner) {
        var symbol = context.SemanticModel.GetSymbolInfo(identifier, context.CancellationToken).Symbol;
        return symbol switch {
            IFieldSymbol field => !field.IsStatic && SymbolEqualityComparer.Default.Equals(field.ContainingType, owner),
            IPropertySymbol property => !property.IsStatic && SymbolEqualityComparer.Default.Equals(property.ContainingType, owner),
            IMethodSymbol method => !method.IsStatic && SymbolEqualityComparer.Default.Equals(method.ContainingType, owner),
            IEventSymbol @event => !@event.IsStatic && SymbolEqualityComparer.Default.Equals(@event.ContainingType, owner),
            _ => false,
        };
    }
}
