//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Analyzers.Tests;

/// <summary>
/// Tests for <see cref="DbContextCaptureAnalyzer"/> (MEM009).
/// </summary>
[TestClass]
public sealed class DbContextCaptureAnalyzerTests {
    /// <summary>
    /// Reports a context field assigned in a constructor of a non-disposable type.
    /// </summary>
    [TestMethod]
    public async Task ReportsFieldHeldContextInNonDisposable() {
        const string test = """
            namespace Microsoft.EntityFrameworkCore {
                public class DbContext : System.IDisposable {
                    public void Dispose() {
                    }
                }
            }

            public class AppDbContext : Microsoft.EntityFrameworkCore.DbContext {
            }

            public class Repository {
                private readonly AppDbContext {|#0:_db|};

                public Repository(AppDbContext db) {
                    _db = db;
                }
            }
            """;

        var expected = VerifyDbContextCaptureAnalyzer.Diagnostic(DiagnosticDescriptors.DbContextCapture)
            .WithLocation(0)
            .WithArguments("_db", "Repository");
        await VerifyDbContextCaptureAnalyzer.VerifyAnalyzerAsync(test, expected);
    }

    /// <summary>
    /// No diagnostic when the owner disposes the field.
    /// </summary>
    [TestMethod]
    public async Task NoDiagnosticWhenOwnerDisposesField() {
        const string test = """
            using System;

            namespace Microsoft.EntityFrameworkCore {
                public class DbContext : System.IDisposable {
                    public void Dispose() {
                    }
                }
            }

            public class AppDbContext : Microsoft.EntityFrameworkCore.DbContext {
            }

            public class Repository : IDisposable {
                private readonly AppDbContext _db;

                public Repository(AppDbContext db) {
                    _db = db;
                }

                public void Dispose() {
                    _db.Dispose();
                }
            }
            """;

        await VerifyDbContextCaptureAnalyzer.VerifyAnalyzerAsync(test);
    }

    /// <summary>
    /// No diagnostic for method-local contexts: MEM004 owns undisposed locals.
    /// </summary>
    [TestMethod]
    public async Task NoDiagnosticForMethodLocal() {
        const string test = """
            namespace Microsoft.EntityFrameworkCore {
                public class DbContext : System.IDisposable {
                    public void Dispose() {
                    }
                }
            }

            public class AppDbContext : Microsoft.EntityFrameworkCore.DbContext {
            }

            public class Repository {
                public void Query() {
                    using var db = new AppDbContext();
                }
            }
            """;

        await VerifyDbContextCaptureAnalyzer.VerifyAnalyzerAsync(test);
    }

    /// <summary>
    /// No diagnostic for fields that are never assigned.
    /// </summary>
    [TestMethod]
    public async Task NoDiagnosticForUnassignedField() {
        const string test = """
            namespace Microsoft.EntityFrameworkCore {
                public class DbContext : System.IDisposable {
                    public void Dispose() {
                    }
                }
            }

            public class AppDbContext : Microsoft.EntityFrameworkCore.DbContext {
            }

            public class Repository {
                private AppDbContext? _db;
            }
            """;

        await VerifyDbContextCaptureAnalyzer.VerifyAnalyzerAsync(test);
    }

    /// <summary>
    /// Reports a context created inline and stored in a field.
    /// </summary>
    [TestMethod]
    public async Task ReportsInlineCreatedContext() {
        const string test = """
            namespace Microsoft.EntityFrameworkCore {
                public class DbContext : System.IDisposable {
                    public void Dispose() {
                    }
                }
            }

            public class AppDbContext : Microsoft.EntityFrameworkCore.DbContext {
            }

            public class Repository {
                private AppDbContext {|#0:_db|};

                public void Connect() {
                    _db = new AppDbContext();
                }
            }
            """;

        var expected = VerifyDbContextCaptureAnalyzer.Diagnostic(DiagnosticDescriptors.DbContextCapture)
            .WithLocation(0)
            .WithArguments("_db", "Repository");
        await VerifyDbContextCaptureAnalyzer.VerifyAnalyzerAsync(test, expected);
    }
}
