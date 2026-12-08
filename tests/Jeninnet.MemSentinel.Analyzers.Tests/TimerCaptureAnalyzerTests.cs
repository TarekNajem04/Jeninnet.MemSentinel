//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Analyzers.Tests;

/// <summary>
/// Tests for <see cref="TimerCaptureAnalyzer"/> (MEM006).
/// </summary>
[TestClass]
public sealed class TimerCaptureAnalyzerTests {
    /// <summary>
    /// Reports a field timer whose instance-method callback captures the owning type.
    /// </summary>
    [TestMethod]
    public async Task ReportsFieldTimerCapturingThis() {
        const string test = """
            using System.Threading;

            public class Owner {
                private Timer? _timer;

                public void Start() {
                    _timer = {|#0:new Timer(Tick, null, 0, 1000)|};
                }

                private void Tick(object? state) {
                }
            }
            """;

        var expected = VerifyTimerCaptureAnalyzer.Diagnostic(DiagnosticDescriptors.TimerCapture)
            .WithLocation(0)
            .WithArguments("_timer", "Owner");
        await VerifyTimerCaptureAnalyzer.VerifyAnalyzerAsync(test, expected);
    }

    /// <summary>
    /// No diagnostic when the callback is static and the state carries no instance.
    /// </summary>
    [TestMethod]
    public async Task NoDiagnosticWhenCallbackIsStatic() {
        const string test = """
            using System.Threading;

            public class Owner {
                private Timer? _timer;

                public void Start() {
                    _timer = new Timer(static state => { }, null, 0, 1000);
                }
            }
            """;

        await VerifyTimerCaptureAnalyzer.VerifyAnalyzerAsync(test);
    }

    /// <summary>
    /// No diagnostic when the owning type is disposable.
    /// </summary>
    [TestMethod]
    public async Task NoDiagnosticWhenDisposable() {
        const string test = """
            using System;
            using System.Threading;

            public class Owner : IDisposable {
                private Timer? _timer;

                public void Start() {
                    _timer = new Timer(Tick, null, 0, 1000);
                }

                private void Tick(object? state) {
                }

                public void Dispose() {
                }
            }
            """;

        await VerifyTimerCaptureAnalyzer.VerifyAnalyzerAsync(test);
    }

    /// <summary>
    /// No diagnostic for a method-local timer: locals are MEM004 territory.
    /// </summary>
    [TestMethod]
    public async Task NoDiagnosticForLocalTimer() {
        const string test = """
            using System.Threading;

            public class Owner {
                public void Start() {
                    var timer = new Timer(Tick, null, 0, 1000);
                }

                private void Tick(object? state) {
                }
            }
            """;

        await VerifyTimerCaptureAnalyzer.VerifyAnalyzerAsync(test);
    }

    /// <summary>
    /// Reports when the state argument captures the instance even with a static callback.
    /// </summary>
    [TestMethod]
    public async Task ReportsStateCapture() {
        const string test = """
            using System.Threading;

            public class Owner {
                private Timer? _timer;

                public void Start() {
                    _timer = {|#0:new Timer(static state => Work(), this, 0, 1000)|};
                }

                private static void Work() {
                }
            }
            """;

        var expected = VerifyTimerCaptureAnalyzer.Diagnostic(DiagnosticDescriptors.TimerCapture)
            .WithLocation(0)
            .WithArguments("_timer", "Owner");
        await VerifyTimerCaptureAnalyzer.VerifyAnalyzerAsync(test, expected);
    }

    /// <summary>
    /// No diagnostic for same-named types outside System.Threading.
    /// </summary>
    [TestMethod]
    public async Task NoDiagnosticForUnrelatedTimerType() {
        const string test = """
            public class Timer {
                public Timer(object? callback, object? state, int a, int b) {
                }
            }

            public class Owner {
                private Timer? _timer;

                public void Start() {
                    _timer = new Timer(null, null, 0, 1000);
                }
            }
            """;

        await VerifyTimerCaptureAnalyzer.VerifyAnalyzerAsync(test);
    }
}
