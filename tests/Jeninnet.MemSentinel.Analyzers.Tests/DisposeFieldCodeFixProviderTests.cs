//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Analyzers.Tests;

/// <summary>
/// Tests for <see cref="DisposeFieldCodeFixProvider"/> (MEM006 and MEM009 fix).
/// </summary>
[TestClass]
public sealed class DisposeFieldCodeFixProviderTests {
    /// <summary>
    /// Implements IDisposable and disposes the capturing timer.
    /// </summary>
    [TestMethod]
    public async Task DisposesFieldTimerInNewDispose() {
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

        const string fixedCode = """
            using System.Threading;

            public class Owner : System.IDisposable {
                private Timer? _timer;

                public void Start() {
                    _timer = new Timer(Tick, null, 0, 1000);
                }

                private void Tick(object? state) {
                }

                public void Dispose() => _timer.Dispose();
            }
            """;

        var expected = VerifyDisposeFieldCodeFix.Diagnostic(DiagnosticDescriptors.TimerCapture)
            .WithLocation(0)
            .WithArguments("_timer", "Owner");
        await VerifyDisposeFieldCodeFix.VerifyCodeFixAsync(test, expected, fixedCode);
    }

    /// <summary>
    /// Implements IDisposable and disposes the held DbContext.
    /// </summary>
    [TestMethod]
    public async Task DisposesFieldDbContextInNewDispose() {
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

        const string fixedCode = """
            namespace Microsoft.EntityFrameworkCore {
                public class DbContext : System.IDisposable {
                    public void Dispose() {
                    }
                }
            }

            public class AppDbContext : Microsoft.EntityFrameworkCore.DbContext {
            }

            public class Repository : System.IDisposable {
                private readonly AppDbContext _db;

                public Repository(AppDbContext db) {
                    _db = db;
                }

                public void Dispose() => _db.Dispose();
            }
            """;

        var expected = VerifyDisposeDbContextCodeFix.Diagnostic(DiagnosticDescriptors.DbContextCapture)
            .WithLocation(0)
            .WithArguments("_db", "Repository");
        await VerifyDisposeDbContextCodeFix.VerifyCodeFixAsync(test, expected, fixedCode);
    }
}
