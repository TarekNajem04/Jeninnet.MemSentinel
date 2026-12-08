//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Analyzers;

/// <summary>
/// Reports MEM007 when a static collection field is appended without eviction or reset.
/// </summary>
/// <remarks>
/// Best-effort whole-type analysis: appends (<c>Add</c>, <c>TryAdd</c>, indexer set, and similar)
/// are balanced against removals (<c>Remove</c>, <c>Clear</c>, and similar) and plain reassignment
/// anywhere in the containing type. Cross-type eviction and custom eviction helpers that hide the
/// removal call are out of scope and documented as such.
/// </remarks>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class StaticCollectionGrowthAnalyzer : DiagnosticAnalyzer {
    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [DiagnosticDescriptors.StaticCollectionGrowth];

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

        var fields = typeSymbol.GetMembers().OfType<IFieldSymbol>().Where(static f => f.IsStatic && IsTrackedCollection(f.Type)).ToList();
        if(fields.Count == 0) {
            return;
        }

        var growth = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        var relief = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        var gate = new object();

        // Concurrent operation callbacks must not corrupt the shared sets.
        context.RegisterOperationAction(ctx => { lock(gate) { CollectWrites(ctx, growth, relief); } }, OperationKind.Invocation, OperationKind.SimpleAssignment);
        context.RegisterSymbolEndAction(ctx => { lock(gate) { ReportUnboundedGrowth(ctx, fields, growth, relief); } });
    }

    private static void CollectWrites(OperationAnalysisContext context, HashSet<ISymbol> growth, HashSet<ISymbol> relief) {
        if(context.Operation is IInvocationOperation invocation) {
            CollectInvocation(invocation, growth, relief);
            return;
        }

        if(context.Operation is ISimpleAssignmentOperation assignment) {
            CollectAssignment(context, assignment, growth, relief);
        }
    }

    private static void CollectInvocation(IInvocationOperation invocation, HashSet<ISymbol> growth, HashSet<ISymbol> relief) {
        if(invocation.TargetMethod is not IMethodSymbol method) {
            return;
        }

        if(invocation.Instance is not IFieldReferenceOperation fieldReference) {
            return;
        }

        if(fieldReference.Field is not IFieldSymbol field || !field.IsStatic || !IsTrackedCollection(field.Type)) {
            return;
        }

        if(IsGrowthMethod(method.Name)) {
            growth.Add(field);
            return;
        }

        if(IsReliefMethod(method.Name)) {
            relief.Add(field);
        }
    }

    private static void CollectAssignment(OperationAnalysisContext context, ISimpleAssignmentOperation assignment, HashSet<ISymbol> growth, HashSet<ISymbol> relief) {
        if(assignment.Syntax is not AssignmentExpressionSyntax syntax) {
            return;
        }

        var semanticModel = assignment.SemanticModel;
        if(semanticModel is null) {
            return;
        }

        if(syntax.Left is ElementAccessExpressionSyntax elementAccess) {
            var elementTarget = semanticModel.GetSymbolInfo(elementAccess.Expression, context.CancellationToken).Symbol;
            if(elementTarget is IFieldSymbol { IsStatic: true } elementField
                && IsTrackedCollection(elementField.Type)
                && IsKeyedCollection(elementField.Type)) {
                // Indexer assignment appends for dictionaries; on a List it replaces an element.
                growth.Add(elementField);
            }

            return;
        }

        var target = semanticModel.GetSymbolInfo(syntax.Left, context.CancellationToken).Symbol;
        if(target is IFieldSymbol { IsStatic: true } field) {
            relief.Add(field);
        }
    }

    private static void ReportUnboundedGrowth(
        SymbolAnalysisContext context,
        List<IFieldSymbol> fields,
        HashSet<ISymbol> growth,
        HashSet<ISymbol> relief) {
        foreach(var field in fields) {
            if(!growth.Contains(field) || relief.Contains(field)) {
                continue;
            }

            var declaration = field.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax(context.CancellationToken);
            context.ReportDiagnostic(Diagnostic.Create(
                DiagnosticDescriptors.StaticCollectionGrowth,
                declaration is VariableDeclaratorSyntax declarator ? declarator.Identifier.GetLocation() : Location.None,
                field.Name,
                field.Type.Name));
        }
    }

    private static bool IsTrackedCollection(ITypeSymbol? type) {
        if(type is not INamedTypeSymbol named) {
            return false;
        }

        var ns = named.ContainingNamespace?.ToDisplayString();
        if(ns is not "System.Collections.Generic" and not "System.Collections.Concurrent") {
            return false;
        }

        return named.Name is "List" or "Dictionary" or "HashSet" or "SortedDictionary" or "SortedSet" or "Queue" or "Stack"
            or "LinkedList" or "Collection" or "ObservableCollection"
            or "ConcurrentDictionary" or "ConcurrentBag" or "ConcurrentQueue" or "ConcurrentStack" or "BlockingCollection";
    }

    private static bool IsKeyedCollection(ITypeSymbol type) => type is INamedTypeSymbol named
        && named.OriginalDefinition.ContainingNamespace?.ToDisplayString() is "System.Collections.Generic" or "System.Collections.Concurrent"
        && named.OriginalDefinition.Name is "Dictionary" or "SortedDictionary" or "ConcurrentDictionary";

    private static bool IsGrowthMethod(string name) => name is "Add" or "AddOrUpdate" or "GetOrAdd" or "TryAdd"
        or "Enqueue" or "Push" or "Insert" or "AddRange";

    private static bool IsReliefMethod(string name) => name is "Remove" or "TryRemove" or "Clear"
        or "Take" or "TryTake" or "TryDequeue" or "TryPop" or "Dequeue" or "Pop" or "RemoveAt" or "RemoveRange";
}
