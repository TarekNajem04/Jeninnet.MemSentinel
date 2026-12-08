//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Analyzers.Tests;

/// <summary>
/// Tests for <see cref="HttpClientAnalyzer"/> (MEM008).
/// </summary>
[TestClass]
public sealed class HttpClientAnalyzerTests {
    /// <summary>
    /// Reports a client created inside a method.
    /// </summary>
    [TestMethod]
    public async Task ReportsNewClientInMethod() {
        const string test = """
            using System.Net.Http;

            public class Fetcher {
                public string Get(string url) {
                    using var client = {|#0:new HttpClient()|};
                    return client.GetStringAsync(url).Result;
                }
            }
            """;

        var expected = VerifyHttpClientAnalyzer.Diagnostic(DiagnosticDescriptors.PerRequestHttpClient)
            .WithLocation(0)
            .WithArguments("HttpClient", "Get");
        await VerifyHttpClientAnalyzer.VerifyAnalyzerAsync(test, expected);
    }

    /// <summary>
    /// No diagnostic for a shared static client.
    /// </summary>
    [TestMethod]
    public async Task NoDiagnosticForSharedStaticClient() {
        const string test = """
            using System.Net.Http;

            public class Fetcher {
                private static readonly HttpClient Shared = new HttpClient();

                public string Get(string url) {
                    return Shared.GetStringAsync(url).Result;
                }
            }
            """;

        await VerifyHttpClientAnalyzer.VerifyAnalyzerAsync(test);
    }

    /// <summary>
    /// No diagnostic when the creation is stored in a static field.
    /// </summary>
    [TestMethod]
    public async Task NoDiagnosticWhenAssignedToStaticField() {
        const string test = """
            using System.Net.Http;

            public class Fetcher {
                private static HttpClient? _shared;

                public static void WarmUp() {
                    _shared = new HttpClient();
                }
            }
            """;

        await VerifyHttpClientAnalyzer.VerifyAnalyzerAsync(test);
    }

    /// <summary>
    /// No diagnostic for unrelated creations.
    /// </summary>
    [TestMethod]
    public async Task NoDiagnosticForNonHttpTypes() {
        const string test = """
            using System.Text;

            public class Builder {
                public string Build() {
                    var builder = new StringBuilder();
                    return builder.ToString();
                }
            }
            """;

        await VerifyHttpClientAnalyzer.VerifyAnalyzerAsync(test);
    }

    /// <summary>
    /// Reports a handler created inside a method.
    /// </summary>
    [TestMethod]
    public async Task ReportsHandlerInMethod() {
        const string test = """
            using System.Net.Http;

            public class Fetcher {
                public void WarmUp() {
                    using var handler = {|#0:new HttpClientHandler()|};
                }
            }
            """;

        var expected = VerifyHttpClientAnalyzer.Diagnostic(DiagnosticDescriptors.PerRequestHttpClient)
            .WithLocation(0)
            .WithArguments("HttpClientHandler", "WarmUp");
        await VerifyHttpClientAnalyzer.VerifyAnalyzerAsync(test, expected);
    }

    /// <summary>
    /// No diagnostic for creations inside a static constructor.
    /// </summary>
    [TestMethod]
    public async Task NoDiagnosticInStaticConstructor() {
        const string test = """
            using System.Net.Http;

            public class Fetcher {
                private static readonly HttpClient Shared;

                static Fetcher() {
                    Shared = new HttpClient();
                }
            }
            """;

        await VerifyHttpClientAnalyzer.VerifyAnalyzerAsync(test);
    }

    /// <summary>
    /// A handler nested in a client creation reports only the outer client.
    /// </summary>
    [TestMethod]
    public async Task NestedHandlerReportsOuterClientOnly() {
        const string test = """
            using System.Net.Http;

            public class Fetcher {
                public void WarmUp() {
                    using var client = {|#0:new HttpClient(new HttpClientHandler())|};
                }
            }
            """;

        var expected = VerifyHttpClientAnalyzer.Diagnostic(DiagnosticDescriptors.PerRequestHttpClient)
            .WithLocation(0)
            .WithArguments("HttpClient", "WarmUp");
        await VerifyHttpClientAnalyzer.VerifyAnalyzerAsync(test, expected);
    }
}
