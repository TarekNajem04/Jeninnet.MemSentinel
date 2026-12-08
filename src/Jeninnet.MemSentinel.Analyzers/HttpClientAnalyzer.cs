//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Analyzers;

/// <summary>
/// Reports MEM008 when HttpClient, HttpClientHandler, or SocketsHttpHandler is created in a method.
/// </summary>
/// <remarks>
/// Best-effort per-operation detection: handing a fresh client or handler to every call exhausts
/// sockets and defeats connection pooling. Shared instances are exempt: creations assigned to a
/// static field, created in a static constructor, or nested inside another client or handler
/// creation (the outer instance owns disposal). Whether the local is disposed does not matter —
/// disposing per request is the same anti-pattern with a different symptom.
/// </remarks>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class HttpClientAnalyzer : DiagnosticAnalyzer {
    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [DiagnosticDescriptors.PerRequestHttpClient];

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
        if(context.SemanticModel.GetTypeInfo(context.Node, context.CancellationToken).Type is not INamedTypeSymbol createdType
            || !IsHttpClientFamily(createdType)) {
            return;
        }

        if(IsNestedInClientCreation(context, context.Node)) {
            return;
        }

        var method = context.Node.FirstAncestorOrSelf<BaseMethodDeclarationSyntax>();
        if(method is null) {
            return;
        }

        if(IsStaticConstructor(method)) {
            return;
        }

        if(IsAssignedToStaticField(context, context.Node)) {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            DiagnosticDescriptors.PerRequestHttpClient,
            context.Node.GetLocation(),
            createdType.Name,
            GetMethodName(method)));
    }

    /// <summary>
    /// Determines whether a type is a per-request client or handler type.
    /// </summary>
    /// <remarks>Names are matched as strings: SocketsHttpHandler does not exist on netstandard2.0.</remarks>
    /// <param name="type">The type symbol to check.</param>
    /// <returns><see langword="true"/> for the System.Net.Http client family.</returns>
    private static bool IsHttpClientFamily(INamedTypeSymbol? type) {
        if(type is null) {
            return false;
        }

        if(!string.Equals(type.ContainingNamespace?.ToDisplayString(), "System.Net.Http", StringComparison.Ordinal)) {
            return false;
        }

        return string.Equals(type.Name, "HttpClient", StringComparison.Ordinal)
            || string.Equals(type.Name, "HttpClientHandler", StringComparison.Ordinal)
            || string.Equals(type.Name, "SocketsHttpHandler", StringComparison.Ordinal);
    }

    private static bool IsNestedInClientCreation(SyntaxNodeAnalysisContext context, SyntaxNode node) {
        for(var current = node.Parent; current is not null; current = current.Parent) {
            if(current is AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax) {
                return false;
            }

            if(current is ObjectCreationExpressionSyntax or ImplicitObjectCreationExpressionSyntax) {
                // Only a nested client/handler is exempt: the outer instance owns its disposal.
                // A wrapper such as new Wrapper(new HttpClient()) must still report.
                var enclosingType = context.SemanticModel.GetTypeInfo(current, context.CancellationToken).Type as INamedTypeSymbol;
                return IsHttpClientFamily(enclosingType);
            }

            if(current is StatementSyntax or BaseMethodDeclarationSyntax) {
                return false;
            }
        }

        return false;
    }

    private static bool IsStaticConstructor(BaseMethodDeclarationSyntax method)
        => method is ConstructorDeclarationSyntax constructor && constructor.Modifiers.Any(SyntaxKind.StaticKeyword);

    private static bool IsAssignedToStaticField(SyntaxNodeAnalysisContext context, SyntaxNode node) {
        for(var current = node.Parent; current is not null; current = current.Parent) {
            if(current is EqualsValueClauseSyntax) {
                continue;
            }

            if(current is AssignmentExpressionSyntax assignment && assignment.Right.Contains(node)) {
                return context.SemanticModel.GetSymbolInfo(assignment.Left, context.CancellationToken).Symbol is IFieldSymbol { IsStatic: true };
            }

            return false;
        }

        return false;
    }

    private static string GetMethodName(BaseMethodDeclarationSyntax method) => method switch {
        MethodDeclarationSyntax regular => regular.Identifier.ValueText,
        ConstructorDeclarationSyntax => ".ctor",
        _ => "unknown",
    };
}
