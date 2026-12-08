//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Analyzers.Tests;

/// <summary>
/// Tests for <see cref="AsyncTaskCodeFixProvider"/> (MEM005 fix).
/// </summary>
[TestClass]
public sealed class AsyncTaskCodeFixProviderTests {
    /// <summary>
    /// Changes a private async void method to async Task.
    /// </summary>
    [TestMethod]
    public async Task ConvertsAsyncVoidToAsyncTask() {
        const string test = """
            using System.Threading.Tasks;

            public class Worker {
                private async void {|#0:RunAsync|}() {
                    await Task.Delay(1);
                }
            }
            """;

        const string fixedCode = """
            using System.Threading.Tasks;

            public class Worker {
                private async Task RunAsync() {
                    await Task.Delay(1);
                }
            }
            """;

        var expected = VerifyAsyncTaskCodeFix.Diagnostic(DiagnosticDescriptors.AsyncVoid)
            .WithLocation(0)
            .WithArguments("RunAsync");
        await VerifyAsyncTaskCodeFix.VerifyCodeFixAsync(test, expected, fixedCode);
    }

    /// <summary>
    /// Adds the Task using when it is missing and qualifies the return type.
    /// </summary>
    [TestMethod]
    public async Task AddsTaskUsingWhenMissing() {
        const string test = """
            using System;

            public class Worker {
                private async void {|#0:RunAsync|}() {
                    await System.Threading.Tasks.Task.Delay(1);
                }
            }
            """;

        const string fixedCode = """
            using System;
            using System.Threading.Tasks;

            public class Worker {
                private async Task RunAsync() {
                    await System.Threading.Tasks.Task.Delay(1);
                }
            }
            """;

        var expected = VerifyAsyncTaskCodeFix.Diagnostic(DiagnosticDescriptors.AsyncVoid)
            .WithLocation(0)
            .WithArguments("RunAsync");
        await VerifyAsyncTaskCodeFix.VerifyCodeFixAsync(test, expected, fixedCode);
    }
}
