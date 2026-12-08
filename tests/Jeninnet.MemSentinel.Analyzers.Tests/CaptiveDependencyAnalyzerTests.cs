//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Analyzers.Tests;

/// <summary>
/// Tests for <see cref="CaptiveDependencyAnalyzer"/> (MEM002).
/// </summary>
[TestClass]
public sealed class CaptiveDependencyAnalyzerTests {
    private const string DI_STUBS = """
        namespace Microsoft.Extensions.DependencyInjection {
            public interface IServiceCollection { }
            public static class ServiceCollectionServiceExtensions {
                public static IServiceCollection AddSingleton<TService>(this IServiceCollection services) => services;
                public static IServiceCollection AddSingleton<TService, TImplementation>(this IServiceCollection services) where TService : class where TImplementation : class, TService => services;
                public static IServiceCollection AddScoped<TService>(this IServiceCollection services) => services;
                public static IServiceCollection AddScoped<TService, TImplementation>(this IServiceCollection services) where TService : class where TImplementation : class, TService => services;
                public static IServiceCollection AddSingleton<TService>(this IServiceCollection services, System.Func<System.IServiceProvider, TService> implementationFactory) where TService : class => services;
            }
        }
        """;

    /// <summary>
    /// Reports when a singleton service captures a scoped dependency.
    /// </summary>
    [TestMethod]
    public async Task ReportsWhenSingletonCapturesScopedDependency() {
        const string test = """
            using Microsoft.Extensions.DependencyInjection;

            public interface IScopedDep { }
            public sealed class ScopedDep : IScopedDep { }
            public sealed class MySingleton {
                public MySingleton(IScopedDep dep) { }
            }

            public static class Registration {
                public static void Register(IServiceCollection services) {
                    services.AddScoped<IScopedDep, ScopedDep>();
                    {|#0:services.AddSingleton<MySingleton>()|};
                }
            }
            """ + "\n" + DI_STUBS;

        var expected = VerifyCaptiveDependencyAnalyzer.Diagnostic(DiagnosticDescriptors.CaptiveDependency)
            .WithLocation(0)
            .WithArguments("MySingleton", "IScopedDep");
        await VerifyCaptiveDependencyAnalyzer.VerifyAnalyzerAsync(test, expected);
    }

    /// <summary>
    /// No diagnostic when singleton registration uses a factory.
    /// </summary>
    [TestMethod]
    public async Task NoDiagnosticWhenFactoryRegistrationUsed() {
        const string test = """
            using Microsoft.Extensions.DependencyInjection;

            public interface IScopedDep { }
            public sealed class ScopedDep : IScopedDep { }
            public sealed class MySingleton {
                public MySingleton(IScopedDep dep) { }
            }

            public static class Registration {
                public static void Register(IServiceCollection services) {
                    services.AddScoped<IScopedDep, ScopedDep>();
                    services.AddSingleton<MySingleton>(sp => new MySingleton((IScopedDep)sp.GetService(typeof(IScopedDep))!));
                }
            }
            """ + "\n" + DI_STUBS;

        await VerifyCaptiveDependencyAnalyzer.VerifyAnalyzerAsync(test);
    }

    /// <summary>
    /// No diagnostic when rule is disabled.
    /// </summary>
    [TestMethod]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Major Code Smell", "S2699:Add at least one assertion to this test case", Justification = "RunAsync() is the Roslyn analyzer test harness verification.")]
    public async Task NoDiagnosticWhenRuleDisabled() {
        const string test = """
            using Microsoft.Extensions.DependencyInjection;

            public interface IScopedDep { }
            public sealed class ScopedDep : IScopedDep { }
            public sealed class MySingleton {
                public MySingleton(IScopedDep dep) { }
            }

            public static class Registration {
                public static void Register(IServiceCollection services) {
                    services.AddScoped<IScopedDep, ScopedDep>();
                    services.AddSingleton<MySingleton>();
                }
            }
            """ + "\n" + DI_STUBS;

        var testRun = new CSharpAnalyzerTest<CaptiveDependencyAnalyzer, DefaultVerifier> {
            TestCode = test,
        };
        testRun.DisabledDiagnostics.Add(DiagnosticDescriptors.CaptiveDependency.Id);
        await testRun.RunAsync();
    }
}
