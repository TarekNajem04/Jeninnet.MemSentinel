//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Diagnostics.ClrMD.Tests;

/// <summary>
/// Tests for portable-PDB source-line attribution of retention paths.
/// </summary>
/// <remarks>
/// Serialized like <see cref="DumpHeapAnalyzerTests"/>: the end-to-end test attaches to the live
/// process, and a concurrent attach corrupts the snapshot on loaded runners.
/// </remarks>
[TestClass]
[DoNotParallelize]
public sealed class PdbSourceAttributionTests {
    private static SourceProbe? _retained;

    /// <summary>
    /// A known method token in the test assembly resolves to this file and a positive line.
    /// </summary>
    [TestMethod]
    public void KnownMethodTokenResolvesToSourceFileAndLine() {
        var assemblyPath = typeof(PdbSourceAttributionTests).Assembly.Location;
        var token = typeof(SourceProbe).GetMethod(nameof(SourceProbe.Touch))!.MetadataToken;

        var location = PdbSourceAttributor.TryGetMethodSourceLocation(assemblyPath, token);

        location.Should().NotBeNull();
        location!.FileName.Should().Be("PdbSourceAttributionTests.cs");
        (location.Line > 0).Should().BeTrue();
    }

    /// <summary>
    /// Tokens outside the MethodDef table or row range resolve to null.
    /// </summary>
    [TestMethod]
    public void InvalidTokenReturnsNull() {
        var assemblyPath = typeof(PdbSourceAttributionTests).Assembly.Location;

        PdbSourceAttributor.TryGetMethodSourceLocation(assemblyPath, 0).Should().BeNull();
        PdbSourceAttributor.TryGetMethodSourceLocation(assemblyPath, 0x06000000).Should().BeNull();
        PdbSourceAttributor.TryGetMethodSourceLocation(assemblyPath, 0x06FFFFFF).Should().BeNull();
        PdbSourceAttributor.TryGetMethodSourceLocation(assemblyPath, 0x02000001).Should().BeNull();
    }

    /// <summary>
    /// Missing assemblies and empty paths resolve to null without throwing.
    /// </summary>
    [TestMethod]
    public void MissingAssemblyReturnsNull() {
        var token = typeof(SourceProbe).GetMethod(nameof(SourceProbe.Touch))!.MetadataToken;

        PdbSourceAttributor.TryGetMethodSourceLocation("Z:\\no-such-dir\\NoSuch.dll", token).Should().BeNull();
        PdbSourceAttributor.TryGetMethodSourceLocation(string.Empty, token).Should().BeNull();
    }

    /// <summary>
    /// An assembly without an adjacent PDB resolves to null (isolated copy, no PDB copied).
    /// </summary>
    [TestMethod]
    public void MissingPdbReturnsNull() {
        var source = typeof(PdbSourceAttributionTests).Assembly.Location;
        var isolated = Path.Combine(Path.GetTempPath(), "MemSentinel.NoPdb." + Guid.NewGuid().ToString("N") + ".dll");
        try {
            File.Copy(source, isolated);
            var token = typeof(SourceProbe).GetMethod(nameof(SourceProbe.Touch))!.MetadataToken;

            PdbSourceAttributor.TryGetMethodSourceLocation(isolated, token).Should().BeNull();
        }
        finally {
            File.Delete(isolated);
        }
    }

    /// <summary>
    /// The first attributable token wins; invalid tokens are skipped and null input is safe.
    /// </summary>
    [TestMethod]
    public void FirstAttributedMethodWins() {
        var assemblyPath = typeof(PdbSourceAttributionTests).Assembly.Location;
        int[] tokens = [0, typeof(SourceProbe).GetMethod(nameof(SourceProbe.Touch))!.MetadataToken];

        var location = PdbSourceAttributor.TryGetFirstMethodSourceLocation(assemblyPath, tokens);

        location.Should().NotBeNull();
        location!.FileName.Should().Be("PdbSourceAttributionTests.cs");
        PdbSourceAttributor.TryGetFirstMethodSourceLocation(assemblyPath, null!).Should().BeNull();
        PdbSourceAttributor.TryGetFirstMethodSourceLocation(assemblyPath, []).Should().BeNull();
    }

    /// <summary>
    /// A TypeDef token resolves through its own metadata methods, without heap enumeration.
    /// </summary>
    [TestMethod]
    public void TypeTokenResolvesToFileViaFirstAttributedMethod() {
        var assemblyPath = typeof(PdbSourceAttributionTests).Assembly.Location;
        var typeToken = typeof(SourceProbe).MetadataToken;

        var location = PdbSourceAttributor.TryGetTypeSourceLocation(assemblyPath, typeToken);

        location.Should().NotBeNull();
        location!.FileName.Should().Be("PdbSourceAttributionTests.cs");
        (location.Line > 0).Should().BeTrue();

        PdbSourceAttributor.TryGetTypeSourceLocation(assemblyPath, 0).Should().BeNull();
        PdbSourceAttributor.TryGetTypeSourceLocation(assemblyPath, 0x06000001).Should().BeNull();
        PdbSourceAttributor.TryGetTypeSourceLocation("Z:\\no-such-dir\\NoSuch.dll", typeToken).Should().BeNull();
    }

    /// <summary>
    /// Attributed segments render with a file:line suffix; unattributed segments render as before.
    /// </summary>
    [TestMethod]
    public void SegmentRenderIncludesSourceWhenPresent() {
        List<RetentionPathSegment> plain = [new RetentionPathSegment(1, "MyApp.Cache")];
        new RetentionPath(plain).Render().Should().Be("MyApp.Cache");

        var sourceFile = Path.Combine("src", "Cache.cs");
        List<RetentionPathSegment> located = [new RetentionPathSegment(1, "MyApp.Cache", new SourceLocation(sourceFile, 12))];
        new RetentionPath(located).Render().Should().Be("MyApp.Cache (at Cache.cs:12)");
    }

    /// <summary>
    /// Garbage inputs never throw; attribution is best-effort by contract.
    /// </summary>
    [TestMethod]
    public void AttributionNeverThrowsOnGarbage() {
        PdbSourceAttributor.TryGetMethodSourceLocation(null!, 0).Should().BeNull();
        PdbSourceAttributor.TryGetMethodSourceLocation("not-a-path", -1).Should().BeNull();
        PdbSourceAttributor.TryGetFirstMethodSourceLocation("not-a-path", []).Should().BeNull();
    }

    /// <summary>
    /// End to end: a statically rooted probe resolves with a source-annotated segment.
    /// </summary>
    [TestMethod]
    public void ResolverAttachesSourceLocationsWhenPdbPresent() {
        var probe = new SourceProbe();
        _retained = probe;
        try {
#pragma warning disable S1215 // Compact the ambient heap so the bounded scan reaches the rooted probe deterministically.
            GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
            GC.WaitForPendingFinalizers();
            GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
#pragma warning restore S1215

            // The coverage-instrumented test host heap is large; the default scan budget can be
            // exhausted before the probe is reached. Raise it so the test proves attribution,
            // not heap size luck.
            var graphOptions = new ReverseGraphBuildOptions {
                MaxObjectsScanned = 2_000_000,
                MaxNodes = 500_000,
                MaxEdges = 4_000_000,
                MaxDuration = TimeSpan.FromSeconds(60),
            };
            var resolver = new ClrMdRetentionResolver(minInterval: TimeSpan.Zero, graphOptions: graphOptions);
            var result = resolver.ResolveRetainingPath(probe);
            GC.KeepAlive(_retained);

            result.Should().NotBeNull();
            result.Should().Contain("PdbSourceAttributionTests.cs");
        }
        finally {
            _retained = null;
        }
    }

    /// <summary>
    /// Test-only probe type with an explicitly compiled method (guaranteed sequence points).
    /// </summary>
    private sealed class SourceProbe {
        private int _touched;

        /// <summary>
        /// Touches the probe so the method has sequence points in the test PDB.
        /// </summary>
        /// <returns>The touch count.</returns>
        public int Touch() {
            _touched++;
            GC.KeepAlive(this);
            return _touched;
        }
    }
}
