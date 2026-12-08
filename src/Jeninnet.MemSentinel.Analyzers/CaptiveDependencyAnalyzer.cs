//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Analyzers;

/// <summary>
/// Reports MEM002 when a singleton registration captures a scoped dependency.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class CaptiveDependencyAnalyzer : DiagnosticAnalyzer {
    private const string ADD_SINGLETON = "AddSingleton";
    private const string TRY_ADD_SINGLETON = "TryAddSingleton";
    private const string ADD_SCOPED = "AddScoped";
    private const string TRY_ADD_SCOPED = "TryAddScoped";
    private const string DI_NAMESPACE = "Microsoft.Extensions.DependencyInjection";

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [DiagnosticDescriptors.CaptiveDependency];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context) {
        if(context is null) {
            return;
        }

        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterOperationBlockStartAction(AnalyzeOperationBlockStart);
    }

    private static void AnalyzeOperationBlockStart(OperationBlockStartAnalysisContext context) {
        var singletonRegistrations = new List<IInvocationOperation>();
        var scopedTypes = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);

        context.RegisterOperationAction(ctx => {
            if(ctx.Operation is IInvocationOperation invocation) {
                CollectRegistration(invocation, singletonRegistrations, scopedTypes);
            }
        }, OperationKind.Invocation);

        context.RegisterOperationBlockEndAction(ctx => ReportCaptiveDependencies(ctx, singletonRegistrations, scopedTypes));
    }

    private static void CollectRegistration(IInvocationOperation invocation, List<IInvocationOperation> singletonRegistrations, HashSet<INamedTypeSymbol> scopedTypes) {
        var method = invocation.TargetMethod;
        if(!IsDependencyInjectionMethod(method)) {
            return;
        }

        if(string.Equals(method.Name, ADD_SCOPED, StringComparison.Ordinal) || string.Equals(method.Name, TRY_ADD_SCOPED, StringComparison.Ordinal)) {
            AddScopedTypes(method, invocation, scopedTypes);
            return;
        }

        if((string.Equals(method.Name, ADD_SINGLETON, StringComparison.Ordinal) || string.Equals(method.Name, TRY_ADD_SINGLETON, StringComparison.Ordinal))
            && !HasFactoryArgument(invocation)) {
            singletonRegistrations.Add(invocation);
        }
    }

    private static void AddScopedTypes(IMethodSymbol method, IInvocationOperation invocation, HashSet<INamedTypeSymbol> scopedTypes) {
        if(method.IsGenericMethod) {
            foreach(var typeArg in method.TypeArguments) {
                if(typeArg is INamedTypeSymbol namedType) {
                    scopedTypes.Add(namedType);
                }
            }

            return;
        }

        foreach(var argument in invocation.Arguments) {
            if(argument.Value is ITypeOfOperation typeOfOperation && typeOfOperation.TypeOperand is INamedTypeSymbol namedType) {
                scopedTypes.Add(namedType);
            }
        }
    }

    private static void ReportCaptiveDependencies(OperationBlockAnalysisContext context, List<IInvocationOperation> singletonRegistrations, HashSet<INamedTypeSymbol> scopedTypes) {
        if(singletonRegistrations.Count == 0 || scopedTypes.Count == 0) {
            return;
        }

        foreach(var invocation in singletonRegistrations) {
            var implementationType = GetImplementationType(invocation);
            if(implementationType is null) {
                continue;
            }

            var scopedParameter = FindScopedConstructorParameter(implementationType, scopedTypes);
            if(scopedParameter is null) {
                continue;
            }

            context.ReportDiagnostic(Diagnostic.Create(
                DiagnosticDescriptors.CaptiveDependency,
                invocation.Syntax.GetLocation(),
                implementationType.Name,
                scopedParameter.Name));
        }
    }

    private static INamedTypeSymbol? GetImplementationType(IInvocationOperation invocation) {
        var method = invocation.TargetMethod;
        if(method.IsGenericMethod) {
            var typeArgs = method.TypeArguments;
            return typeArgs.Length switch {
                1 when typeArgs[0] is INamedTypeSymbol implOnly => implOnly,
                >= 2 when typeArgs[typeArgs.Length - 1] is INamedTypeSymbol implementationType => implementationType,
                _ => null
            };
        }

        INamedTypeSymbol? implementationTypeFromArg = null;
        foreach(var argument in invocation.Arguments) {
            if(argument.Value is ITypeOfOperation typeOfOperation && typeOfOperation.TypeOperand is INamedTypeSymbol namedType) {
                implementationTypeFromArg = namedType;
            }
        }

        return implementationTypeFromArg;
    }

    private static INamedTypeSymbol? FindScopedConstructorParameter(INamedTypeSymbol implementationType, HashSet<INamedTypeSymbol> scopedTypes) {
        foreach(var constructor in implementationType.InstanceConstructors) {
            if(constructor.IsImplicitlyDeclared) {
                continue;
            }

            foreach(var parameter in constructor.Parameters) {
                if(parameter.Type is not INamedTypeSymbol parameterType) {
                    continue;
                }

                if(scopedTypes.Contains(parameterType)) {
                    return parameterType;
                }
            }
        }

        return null;
    }

    private static bool HasFactoryArgument(IInvocationOperation invocation) {
        foreach(var argument in invocation.Arguments) {
            if(argument.Value is IDelegateCreationOperation or IAnonymousFunctionOperation) {
                return true;
            }

            if(argument.Parameter?.Type.TypeKind == TypeKind.Delegate && argument.Value is not ITypeOfOperation) {
                return true;
            }
        }

        return false;
    }

    private static bool IsDependencyInjectionMethod(IMethodSymbol method) {
        if(method.Name is not (ADD_SINGLETON or TRY_ADD_SINGLETON or ADD_SCOPED or TRY_ADD_SCOPED)) {
            return false;
        }

        var containingType = method.ContainingType;
        if(containingType is null) {
            return false;
        }

        var isServiceCollectionExtensions = string.Equals(containingType.Name, "ServiceCollectionServiceExtensions", StringComparison.Ordinal);
        var isDescriptorExtensions = string.Equals(containingType.Name, "ServiceCollectionDescriptorExtensions", StringComparison.Ordinal);
        if(!isServiceCollectionExtensions && !isDescriptorExtensions) {
            return false;
        }

        return string.Equals(containingType.ContainingNamespace?.ToDisplayString(), DI_NAMESPACE, StringComparison.Ordinal);
    }
}
