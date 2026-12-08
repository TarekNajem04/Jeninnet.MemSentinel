//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Analyzers.Tests;

/// <summary>
/// Tests for <see cref="UndisposedLocalAnalyzer"/> (MEM004).
/// </summary>
[TestClass]
public sealed class UndisposedLocalAnalyzerTests {
    /// <summary>
    /// Reports a new disposable local that is never disposed, returned, or stored.
    /// </summary>
    [TestMethod]
    public async Task ReportsWhenNewLocalIsNeverDisposed() {
        const string test = """
            using System.IO;

            public class Worker {
                public void Run() {
                    var {|#0:stream|} = new MemoryStream();
                    stream.WriteByte(1);
                }
            }
            """;

        var expected = VerifyUndisposedLocalAnalyzer.Diagnostic(DiagnosticDescriptors.UndisposedLocal)
            .WithLocation(0)
            .WithArguments("stream", "MemoryStream");
        await VerifyUndisposedLocalAnalyzer.VerifyAnalyzerAsync(test, expected);
    }

    /// <summary>
    /// No diagnostic for an implicit object creation wrapped in a using declaration.
    /// </summary>
    [TestMethod]
    public async Task NoDiagnosticForUsingDeclaration() {
        const string test = """
            using System.IO;

            public class Worker {
                public void Run() {
                    using var stream = new MemoryStream();
                    stream.WriteByte(1);
                }
            }
            """;

        await VerifyUndisposedLocalAnalyzer.VerifyAnalyzerAsync(test);
    }

    /// <summary>
    /// No diagnostic when the local is explicitly disposed.
    /// </summary>
    [TestMethod]
    public async Task NoDiagnosticWhenExplicitlyDisposed() {
        const string test = """
            using System.IO;

            public class Worker {
                public void Run() {
                    var stream = new MemoryStream();
                    try {
                        stream.WriteByte(1);
                    }
                    finally {
                        stream.Dispose();
                    }
                }
            }
            """;

        await VerifyUndisposedLocalAnalyzer.VerifyAnalyzerAsync(test);
    }

    /// <summary>
    /// No diagnostic when the created object is returned to the caller.
    /// </summary>
    [TestMethod]
    public async Task NoDiagnosticWhenReturned() {
        const string test = """
            using System.IO;

            public class Worker {
                public MemoryStream Create() {
                    var stream = new MemoryStream();
                    return stream;
                }
            }
            """;

        await VerifyUndisposedLocalAnalyzer.VerifyAnalyzerAsync(test);
    }

    /// <summary>
    /// No diagnostic when the created object is stored in a field.
    /// </summary>
    [TestMethod]
    public async Task NoDiagnosticWhenStoredInField() {
        const string test = """
            using System.IO;

            public class Worker {
                private MemoryStream? _stream;

                public void Run() {
                    var stream = new MemoryStream();
                    _stream = stream;
                }
            }
            """;

        await VerifyUndisposedLocalAnalyzer.VerifyAnalyzerAsync(test);
    }

    /// <summary>
    /// No diagnostic for non-disposable locals.
    /// </summary>
    [TestMethod]
    public async Task NoDiagnosticForNonDisposable() {
        const string test = """
            using System.Collections.Generic;

            public class Worker {
                public void Run() {
                    var items = new List<int> { 1, 2, 3 };
                }
            }
            """;

        await VerifyUndisposedLocalAnalyzer.VerifyAnalyzerAsync(test);
    }

    /// <summary>
    /// Reports even when captured: the leak risk is real, only the code fix is withheld.
    /// </summary>
    [TestMethod]
    public async Task ReportsWhenCapturedInLambda() {
        const string test = """
            using System;
            using System.IO;

            public class Worker {
                public void Run() {
                    var {|#0:stream|} = new MemoryStream();
                    Action flush = () => stream.Flush();
                }
            }
            """;

        var expected = VerifyUndisposedLocalAnalyzer.Diagnostic(DiagnosticDescriptors.UndisposedLocal)
            .WithLocation(0)
            .WithArguments("stream", "MemoryStream");
        await VerifyUndisposedLocalAnalyzer.VerifyAnalyzerAsync(test, expected);
    }
}
