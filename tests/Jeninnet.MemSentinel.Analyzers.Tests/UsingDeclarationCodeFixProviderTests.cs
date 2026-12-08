//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Analyzers.Tests;

/// <summary>
/// Tests for <see cref="UsingDeclarationCodeFixProvider"/> (MEM004 fix).
/// </summary>
[TestClass]
public sealed class UsingDeclarationCodeFixProviderTests {
    /// <summary>
    /// Converts a plain local creation to a using declaration.
    /// </summary>
    [TestMethod]
    public async Task ConvertsToUsingDeclaration() {
        const string test = """
            using System.IO;

            public class Worker {
                public void Run() {
                    var {|#0:stream|} = new MemoryStream();
                    stream.WriteByte(1);
                }
            }
            """;

        const string fixedCode = """
            using System.IO;

            public class Worker {
                public void Run() {
                    using var stream = new MemoryStream();
                    stream.WriteByte(1);
                }
            }
            """;

        var expected = VerifyUsingDeclarationCodeFix.Diagnostic(DiagnosticDescriptors.UndisposedLocal)
            .WithLocation(0)
            .WithArguments("stream", "MemoryStream");
        await VerifyUsingDeclarationCodeFix.VerifyCodeFixAsync(test, expected, fixedCode);
    }
}
