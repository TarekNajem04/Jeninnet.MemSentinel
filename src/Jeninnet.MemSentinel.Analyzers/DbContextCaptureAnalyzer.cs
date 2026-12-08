//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Analyzers;

/// <summary>
/// Reports MEM009 when a DbContext field is held by a type that never disposes it.
/// </summary>
/// <remarks>
/// Best-effort whole-type analysis mirroring MEM006: a field whose type derives from the Entity
/// Framework <c>DbContext</c> (EF6 or EF Core) is reported when the field is assigned anywhere in
/// the containing type and no <c>Dispose</c>/<c>DisposeAsync</c> method disposes it. Method-local
/// contexts are out of scope (MEM004 owns undisposed locals); <c>IQueryable</c> projections and
/// factory-created contexts with unclear ownership are out of scope as well.
/// </remarks>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class DbContextCaptureAnalyzer : DiagnosticAnalyzer {
    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [DiagnosticDescriptors.DbContextCapture];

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
        if(context.Symbol is not INamedTypeSymbol typeSymbol || typeSymbol.TypeKind != TypeKind.Class) {
            return;
        }

        var fields = typeSymbol.GetMembers().OfType<IFieldSymbol>().Where(static f => DerivesFromDbContext(f.Type)).ToList();
        if(fields.Count == 0) {
            return;
        }

        var assigned = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        var disposed = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        var gate = new object();

        // Concurrent operation callbacks must not corrupt the shared sets.
        context.RegisterOperationAction(ctx => { lock(gate) { CollectFieldWrites(ctx, assigned); } }, OperationKind.SimpleAssignment);
        context.RegisterOperationAction(ctx => { lock(gate) { CollectFieldInitializers(ctx, assigned); } }, OperationKind.FieldInitializer);
        context.RegisterOperationAction(ctx => { lock(gate) { CollectDisposals(ctx, disposed); } }, OperationKind.Invocation);
        context.RegisterSymbolEndAction(ctx => { lock(gate) { ReportCapturedContexts(ctx, fields, assigned, disposed); } });
    }

    private static void CollectFieldInitializers(OperationAnalysisContext context, HashSet<ISymbol> assigned) {
        if(context.Operation is IFieldInitializerOperation initializer) {
            foreach(var field in initializer.InitializedFields) {
                assigned.Add(field);
            }
        }
    }

    private static void CollectFieldWrites(OperationAnalysisContext context, HashSet<ISymbol> assigned) {
        if(context.Operation is not ISimpleAssignmentOperation assignment) {
            return;
        }

        if(assignment.Target is IFieldReferenceOperation fieldReference && fieldReference.Field is not null) {
            assigned.Add(fieldReference.Field);
        }
    }

    private static void CollectDisposals(OperationAnalysisContext context, HashSet<ISymbol> disposed) {
        if(context.Operation is not IInvocationOperation invocation) {
            return;
        }

        if(IsDisposeMethod(invocation.TargetMethod) && invocation.Instance is IFieldReferenceOperation fieldReference && fieldReference.Field is not null) {
            disposed.Add(fieldReference.Field);
        }
    }

    private static void ReportCapturedContexts(
        SymbolAnalysisContext context,
        List<IFieldSymbol> fields,
        HashSet<ISymbol> assigned,
        HashSet<ISymbol> disposed) {
        foreach(var field in fields) {
            if(!assigned.Contains(field) || disposed.Contains(field)) {
                continue;
            }

            var declaration = field.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax(context.CancellationToken);
            context.ReportDiagnostic(Diagnostic.Create(
                DiagnosticDescriptors.DbContextCapture,
                declaration is VariableDeclaratorSyntax declarator ? declarator.Identifier.GetLocation() : Location.None,
                ImmutableDictionary<string, string?>.Empty.Add("FieldName", field.Name),
                field.Name,
                field.ContainingType.Name));
        }
    }

    private static bool IsDisposeMethod(IMethodSymbol? method) => method is not null
        && (string.Equals(method.Name, nameof(IDisposable.Dispose), StringComparison.Ordinal)
            || string.Equals(method.Name, "DisposeAsync", StringComparison.Ordinal))
        && method.Parameters.IsEmpty;

    private static bool DerivesFromDbContext(ITypeSymbol? type) {
        var current = type as INamedTypeSymbol;
        while(current is not null) {
            if(string.Equals(current.Name, "DbContext", StringComparison.Ordinal)
                && (string.Equals(current.ContainingNamespace?.ToDisplayString(), "System.Data.Entity", StringComparison.Ordinal)
                    || string.Equals(current.ContainingNamespace?.ToDisplayString(), "Microsoft.EntityFrameworkCore", StringComparison.Ordinal))) {
                return true;
            }

            current = current.BaseType;
        }

        return false;
    }
}
