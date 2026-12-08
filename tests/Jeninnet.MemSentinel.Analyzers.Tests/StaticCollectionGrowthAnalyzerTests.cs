//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Analyzers.Tests;

/// <summary>
/// Tests for <see cref="StaticCollectionGrowthAnalyzer"/> (MEM007).
/// </summary>
[TestClass]
public sealed class StaticCollectionGrowthAnalyzerTests {
    /// <summary>
    /// Reports a static list that is appended without eviction.
    /// </summary>
    [TestMethod]
    public async Task ReportsStaticListAppendWithoutEviction() {
        const string test = """
            using System.Collections.Generic;

            public class Cache {
                private static List<string> {|#0:_items|} = new List<string>();

                public static void Add(string item) {
                    _items.Add(item);
                }
            }
            """;

        var expected = VerifyStaticCollectionGrowthAnalyzer.Diagnostic(DiagnosticDescriptors.StaticCollectionGrowth)
            .WithLocation(0)
            .WithArguments("_items", "List");
        await VerifyStaticCollectionGrowthAnalyzer.VerifyAnalyzerAsync(test, expected);
    }

    /// <summary>
    /// No diagnostic when the collection is evicted.
    /// </summary>
    [TestMethod]
    public async Task NoDiagnosticWhenEvictionPresent() {
        const string test = """
            using System.Collections.Generic;

            public class Cache {
                private static List<string> _items = new List<string>();

                public static void Add(string item) {
                    _items.Add(item);
                }

                public static void Evict(string item) {
                    _items.Remove(item);
                }
            }
            """;

        await VerifyStaticCollectionGrowthAnalyzer.VerifyAnalyzerAsync(test);
    }

    /// <summary>
    /// No diagnostic when the field is reset by reassignment.
    /// </summary>
    [TestMethod]
    public async Task NoDiagnosticWhenReassigned() {
        const string test = """
            using System.Collections.Generic;

            public class Cache {
                private static List<string> _items = new List<string>();

                public static void Add(string item) {
                    _items.Add(item);
                }

                public static void Reset() {
                    _items = new List<string>();
                }
            }
            """;

        await VerifyStaticCollectionGrowthAnalyzer.VerifyAnalyzerAsync(test);
    }

    /// <summary>
    /// No diagnostic for instance collections: they die with the owning instance.
    /// </summary>
    [TestMethod]
    public async Task NoDiagnosticForInstanceCollection() {
        const string test = """
            using System.Collections.Generic;

            public class Cache {
                private readonly List<string> _items = new List<string>();

                public void Add(string item) {
                    _items.Add(item);
                }
            }
            """;

        await VerifyStaticCollectionGrowthAnalyzer.VerifyAnalyzerAsync(test);
    }

    /// <summary>
    /// No diagnostic for non-collection static state.
    /// </summary>
    [TestMethod]
    public async Task NoDiagnosticForNonCollectionStatic() {
        const string test = """
            public class Counter {
                private static int _count;

                public static void Increment() {
                    _count++;
                }
            }
            """;

        await VerifyStaticCollectionGrowthAnalyzer.VerifyAnalyzerAsync(test);
    }

    /// <summary>
    /// Reports a concurrent dictionary with appends but no removal.
    /// </summary>
    [TestMethod]
    public async Task ReportsConcurrentDictionaryWithoutEviction() {
        const string test = """
            using System.Collections.Concurrent;

            public class Cache {
                private static ConcurrentDictionary<string, string> {|#0:_items|} = new ConcurrentDictionary<string, string>();

                public static void Add(string key, string value) {
                    _items.TryAdd(key, value);
                }
            }
            """;

        var expected = VerifyStaticCollectionGrowthAnalyzer.Diagnostic(DiagnosticDescriptors.StaticCollectionGrowth)
            .WithLocation(0)
            .WithArguments("_items", "ConcurrentDictionary");
        await VerifyStaticCollectionGrowthAnalyzer.VerifyAnalyzerAsync(test, expected);
    }

    /// <summary>
    /// Clearing counts as eviction.
    /// </summary>
    [TestMethod]
    public async Task NoDiagnosticWhenCleared() {
        const string test = """
            using System.Collections.Generic;

            public class Cache {
                private static List<string> _items = new List<string>();

                public static void Add(string item) {
                    _items.Add(item);
                }

                public static void Reset() {
                    _items.Clear();
                }
            }
            """;

        await VerifyStaticCollectionGrowthAnalyzer.VerifyAnalyzerAsync(test);
    }
}
