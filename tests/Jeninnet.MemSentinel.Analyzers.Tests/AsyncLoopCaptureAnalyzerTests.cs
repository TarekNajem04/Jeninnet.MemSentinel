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

    /// <summary>
    /// Reports when an async local function captures a local across an awaited loop.
    /// </summary>
    [TestMethod]
    public async Task ReportsWhenLocalFunctionCapturesAcrossAwaitedLoop() {
        const string test = """
            using System.Threading.Tasks;

            public class Worker {
                public async Task RunAsync() {
                    await PollAsync();
                    return;

                    async Task PollAsync() {
                        byte[] {|#0:buffer|} = new byte[1024];
                        while (true) {
                            await Task.Delay(10);
                            Use(buffer);
                        }
                    }
                }

                private static void Use(byte[] value) { }
            }
            """;

        // Both enclosing functions are analyzed independently: the capture is reported once
        // for the local function and once for the containing method whose body includes it.
        var methodDiagnostic = VerifyAsyncLoopCaptureAnalyzer.Diagnostic(DiagnosticDescriptors.AsyncLoopCapture)
            .WithLocation(0)
            .WithArguments("buffer", "RunAsync");
        var localDiagnostic = VerifyAsyncLoopCaptureAnalyzer.Diagnostic(DiagnosticDescriptors.AsyncLoopCapture)
            .WithLocation(0)
            .WithArguments("buffer", "PollAsync");
        await VerifyAsyncLoopCaptureAnalyzer.VerifyAnalyzerAsync(test, methodDiagnostic, localDiagnostic);
    }

    /// <summary>
    /// Reports when a do loop without an exit captures a local across await.
    /// </summary>
    [TestMethod]
    public async Task ReportsWhenDoLoopCapturesAcrossAwait() {
        const string test = """
            using System.Threading.Tasks;

            public class Worker {
                public async Task RunAsync() {
                    byte[] {|#0:buffer|} = new byte[1024];
                    do {
                        await Task.Delay(10);
                        Use(buffer);
                    } while (true);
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
    /// Reports when a conditionless for loop without an exit captures a local across await.
    /// </summary>
    [TestMethod]
    public async Task ReportsWhenConditionlessForLoopCaptures() {
        const string test = """
            using System.Threading.Tasks;

            public class Worker {
                public async Task RunAsync() {
                    byte[] {|#0:buffer|} = new byte[1024];
                    for (;;) {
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
    /// No diagnostic when a foreach enumerates: it is bounded by the enumerator.
    /// </summary>
    [TestMethod]
    public async Task NoDiagnosticWhenForeachEnumerates() {
        const string test = """
            using System.Threading.Tasks;

            public class Worker {
                public async Task RunAsync() {
                    foreach (var item in GetItems()) {
                        await Task.Delay(10);
                        Use(item);
                    }
                }

                private static byte[][] GetItems() => [];
                private static void Use(byte[] value) { }
            }
            """;

        await VerifyAsyncLoopCaptureAnalyzer.VerifyAnalyzerAsync(test);
    }

    /// <summary>
    /// No diagnostic when the endless loop exits through break.
    /// </summary>
    [TestMethod]
    public async Task NoDiagnosticWhenLoopExitsThroughBreak() {
        const string test = """
            using System.Threading.Tasks;

            public class Worker {
                public async Task RunAsync() {
                    byte[] buffer = new byte[1024];
                    while (true) {
                        await Task.Delay(10);
                        Use(buffer);
                        break;
                    }
                }

                private static void Use(byte[] value) { }
            }
            """;

        await VerifyAsyncLoopCaptureAnalyzer.VerifyAnalyzerAsync(test);
    }

    /// <summary>
    /// No diagnostic in a synchronous method: nothing can be captured across await.
    /// </summary>
    [TestMethod]
    public async Task NoDiagnosticWhenMethodIsNotAsync() {
        const string test = """
            using System.Threading.Tasks;

            public class Worker {
                public void Run() {
                    byte[] buffer = new byte[1024];
                    while (true) {
                        Task.Delay(10).Wait();
                        Use(buffer);
                        break;
                    }
                }

                private static void Use(byte[] value) { }
            }
            """;

        await VerifyAsyncLoopCaptureAnalyzer.VerifyAnalyzerAsync(test);
    }

    /// <summary>
    /// No diagnostic when a for loop has a non-trivial exit condition.
    /// </summary>
    [TestMethod]
    public async Task NoDiagnosticWhenForLoopHasProvableExit() {
        const string test = """
            using System.Threading.Tasks;

            public class Worker {
                public async Task RunAsync() {
                    byte[] buffer = new byte[1024];
                    for (var i = 0; i < 10; i++) {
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
    /// No diagnostic when a do loop exits through a non-constant condition.
    /// </summary>
    [TestMethod]
    public async Task NoDiagnosticWhenDoLoopHasProvableExit() {
        const string test = """
            using System.Threading.Tasks;

            public class Worker {
                public async Task RunAsync(bool more) {
                    byte[] buffer = new byte[1024];
                    do {
                        await Task.Delay(10);
                        Use(buffer);
                    } while (more);
                }

                private static void Use(byte[] value) { }
            }
            """;

        await VerifyAsyncLoopCaptureAnalyzer.VerifyAnalyzerAsync(test);
    }

    /// <summary>
    /// A null analysis context is ignored instead of throwing.
    /// </summary>
    [TestMethod]
    public void InitializeIgnoresNullContext() {
        Exception? caught = null;
        try {
            new AsyncLoopCaptureAnalyzer().Initialize(null!);
        }
        catch(Exception ex) {
            caught = ex;
        }

        caught.Should().BeNull();
    }
}
