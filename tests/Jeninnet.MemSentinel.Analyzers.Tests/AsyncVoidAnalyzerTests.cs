//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Analyzers.Tests;

/// <summary>
/// Tests for <see cref="AsyncVoidAnalyzer"/> (MEM005).
/// </summary>
[TestClass]
public sealed class AsyncVoidAnalyzerTests {
    /// <summary>
    /// Reports an async void method.
    /// </summary>
    [TestMethod]
    public async Task ReportsAsyncVoidMethod() {
        const string test = """
            using System.Threading.Tasks;

            public class Worker {
                private async void {|#0:RunAsync|}() {
                    await Task.Delay(1);
                }
            }
            """;

        var expected = VerifyAsyncVoidAnalyzer.Diagnostic(DiagnosticDescriptors.AsyncVoid)
            .WithLocation(0)
            .WithArguments("RunAsync");
        await VerifyAsyncVoidAnalyzer.VerifyAnalyzerAsync(test, expected);
    }

    /// <summary>
    /// No diagnostic for async Task methods.
    /// </summary>
    [TestMethod]
    public async Task NoDiagnosticForAsyncTask() {
        const string test = """
            using System.Threading.Tasks;

            public class Worker {
                private async Task RunAsync() {
                    await Task.Delay(1);
                }
            }
            """;

        await VerifyAsyncVoidAnalyzer.VerifyAnalyzerAsync(test);
    }

    /// <summary>
    /// No diagnostic for conventional event handlers: the signature is contractually fixed.
    /// </summary>
    [TestMethod]
    public async Task NoDiagnosticForEventHandlerShape() {
        const string test = """
            using System;
            using System.Threading.Tasks;

            public class Worker {
                private async void OnChanged(object sender, EventArgs e) {
                    await Task.Delay(1);
                }
            }
            """;

        await VerifyAsyncVoidAnalyzer.VerifyAnalyzerAsync(test);
    }

    /// <summary>
    /// Reports an async void local function.
    /// </summary>
    [TestMethod]
    public async Task ReportsAsyncVoidLocalFunction() {
        const string test = """
            using System.Threading.Tasks;

            public class Worker {
                public async Task RunAsync() {
                    await Task.Delay(1);
                    async void {|#0:Helper|}() {
                        await Task.Delay(1);
                    }

                    Helper();
                }
            }
            """;

        var expected = VerifyAsyncVoidAnalyzer.Diagnostic(DiagnosticDescriptors.AsyncVoid)
            .WithLocation(0)
            .WithArguments("Helper");
        await VerifyAsyncVoidAnalyzer.VerifyAnalyzerAsync(test, expected);
    }

    /// <summary>
    /// Reports an overriding async void method: the risk is real even though the fix is withheld.
    /// </summary>
    [TestMethod]
    public async Task ReportsOverrideAsyncVoid() {
        const string test = """
            using System.Threading.Tasks;

            public class Base {
                public virtual void Handle() {
                }
            }

            public class Derived : Base {
                public override async void {|#0:Handle|}() {
                    await Task.Delay(1);
                }
            }
            """;

        var expected = VerifyAsyncVoidAnalyzer.Diagnostic(DiagnosticDescriptors.AsyncVoid)
            .WithLocation(0)
            .WithArguments("Handle");
        await VerifyAsyncVoidAnalyzer.VerifyAnalyzerAsync(test, expected);
    }

    /// <summary>
    /// No diagnostic for synchronous void methods.
    /// </summary>
    [TestMethod]
    public async Task NoDiagnosticForSyncVoid() {
        const string test = """
            public class Worker {
                private void Run() {
                }
            }
            """;

        await VerifyAsyncVoidAnalyzer.VerifyAnalyzerAsync(test);
    }
}
