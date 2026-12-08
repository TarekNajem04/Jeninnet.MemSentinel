//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Analyzers;

/// <summary>
/// Reports MEM001 when an event subscription is not matched by an unsubscribe in Dispose.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class EventSubscriptionAnalyzer : DiagnosticAnalyzer {
    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [DiagnosticDescriptors.EventSubscriptionMayLeak];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context) {
        if(context is null) {
            return;
        }

        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSymbolStartAction(AnalyzeNamedType, SymbolKind.NamedType);
    }

    private static void AnalyzeNamedType(SymbolStartAnalysisContext context) {
        if(context.Symbol is not INamedTypeSymbol typeSymbol) {
            return;
        }

        if(typeSymbol.TypeKind is not (TypeKind.Class or TypeKind.Struct)) {
            return;
        }

        var subscriptions = new List<EventSubscription>();
        var unsubscriptions = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        var gate = new object();

        // Operation callbacks for one symbol may run concurrently under EnableConcurrentExecution:
        // every access to the shared collectors is serialized.
        context.RegisterOperationAction(ctx => { lock(gate) { CollectSubscription(ctx, subscriptions); } }, OperationKind.EventAssignment);
        context.RegisterSymbolEndAction(ctx => { lock(gate) { ReportMissingUnsubscribes(ctx, typeSymbol, subscriptions, unsubscriptions); } });
        context.RegisterOperationAction(ctx => { lock(gate) { CollectUnsubscription(ctx, unsubscriptions); } }, OperationKind.EventAssignment);
    }

    private static void CollectSubscription(OperationAnalysisContext context, List<EventSubscription> subscriptions) {
        if(context.Operation is not IEventAssignmentOperation assignment) {
            return;
        }

        if(!assignment.Adds) {
            return;
        }

        if(assignment.EventReference is not IEventReferenceOperation eventReference) {
            return;
        }

        var eventSymbol = eventReference.Event;
        if(eventSymbol is null) {
            return;
        }

        var location = assignment.Syntax is AssignmentExpressionSyntax assignmentSyntax
            ? assignmentSyntax.Right.GetLocation()
            : assignment.Syntax.GetLocation();
        subscriptions.Add(new EventSubscription(eventSymbol, location));
    }

    private static void CollectUnsubscription(OperationAnalysisContext context, HashSet<ISymbol> unsubscriptions) {
        if(context.Operation is not IEventAssignmentOperation assignment) {
            return;
        }

        if(assignment.Adds) {
            return;
        }

        if(!IsInDisposeMethod(assignment.Syntax)) {
            return;
        }

        if(assignment.EventReference is not IEventReferenceOperation eventReference) {
            return;
        }

        var eventSymbol = eventReference.Event;
        if(eventSymbol is null) {
            return;
        }

        unsubscriptions.Add(eventSymbol);
    }

    private static void ReportMissingUnsubscribes(SymbolAnalysisContext context, INamedTypeSymbol typeSymbol, List<EventSubscription> subscriptions, HashSet<ISymbol> unsubscriptions) {
        if(subscriptions.Count == 0) {
            return;
        }

        var implementsDisposable = DisposableTypeHelper.ImplementsAnyDisposable(typeSymbol);
        foreach(var subscription in subscriptions) {
            if(implementsDisposable && unsubscriptions.Contains(subscription.EventSymbol)) {
                continue;
            }

            // If type is disposable but no matching -= in Dispose, report.
            // If type is not disposable at all, report.
            context.ReportDiagnostic(Diagnostic.Create(
                DiagnosticDescriptors.EventSubscriptionMayLeak,
                subscription.Location,
                subscription.EventSymbol.Name));
        }
    }

    private static bool IsInDisposeMethod(SyntaxNode node) {
        for(var current = node.Parent; current is not null; current = current.Parent) {
            if(current is LocalFunctionStatementSyntax) {
                continue;
            }

            if(current is AnonymousFunctionExpressionSyntax) {
                continue;
            }

            if(current is MethodDeclarationSyntax method) {
                return IsDisposeMethodName(method.Identifier.ValueText);
            }

            if(current is BaseMethodDeclarationSyntax) {
                return false;
            }
        }

        return false;
    }

    private static bool IsDisposeMethodName(string name) => string.Equals(name, "Dispose", StringComparison.Ordinal)
        || string.Equals(name, "DisposeAsync", StringComparison.Ordinal);

    private sealed class EventSubscription(IEventSymbol eventSymbol, Location location) {
        public IEventSymbol EventSymbol { get; } = eventSymbol;
        public Location Location { get; } = location;
    }
}
