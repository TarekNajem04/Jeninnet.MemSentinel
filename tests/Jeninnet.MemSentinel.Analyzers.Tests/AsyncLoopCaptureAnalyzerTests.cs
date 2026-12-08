//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Analyzers.Tests;

/// <summary>
/// Tests for <see cref="AsyncLoopCaptureAnalyzer"/> (MEM003).
/// </summary>
[TestClass]
public sealed class AsyncLoopCaptureAnalyzerTests {
    /// <summary>
    /// Reports when a local declared before an awaited unbounded loop is captured inside the loop.
    /// </summary>
    [TestMethod]
    public async Task ReportsWhenLocalCapturedInAwaitedUnboundedLoop() {
        const string test = """
            using System.Threading.Tasks;

            public class Worker {
                public async Task RunAsync() {
                    byte[] {|#0:buffer|} = new byte[1024];
                    while (true) {
                        await Task.Delay(10);
                        Use(buffer);
                    }
                }

                private static void Use(byte[] value) { }
            }
            """;

        var expected = VerifyAsyncLoopCaptureAnalyzer.Diagnostic(DiagnosticDescriptors.AsyncLoopCapture)
            .WithLocation(0)
            .WithArguments("buffer", "RunAsync");
        await VerifyAsyncLoopCaptureAnalyzer.VerifyAnalyzerAsync(test, expected);
    }

    /// <summary>
    /// No diagnostic when the local is scoped inside the loop.
    /// </summary>
    [TestMethod]
    public async Task NoDiagnosticWhenLocalScopedInsideLoop() {
        const string test = """
            using System.Threading.Tasks;

            public class Worker {
                public async Task RunAsync() {
                    while (true) {
                        byte[] buffer = new byte[1024];
                        await Task.Delay(10);
                        Use(buffer);
                    }
                }

                private static void Use(byte[] value) { }
            }
            """;

        await VerifyAsyncLoopCaptureAnalyzer.VerifyAnalyzerAsync(test);
    }

    /// <summary>
    /// No diagnostic when the loop has a provable exit path.
    /// </summary>
    [TestMethod]
    public async Task NoDiagnosticWhenLoopHasProvableExitPath() {
        const string test = """
            using System.Threading.Tasks;

            public class Worker {
                public async Task RunAsync() {
                    byte[] buffer = new byte[1024];
                    var i = 0;
                    while (i < 10) {
                        await Task.Delay(10);
                        Use(buffer);
                        i++;
                    }
                }

                private static void Use(byte[] value) { }
            }
            """;

        await VerifyAsyncLoopCaptureAnalyzer.VerifyAnalyzerAsync(test);
    }
}
