//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Diagnostics.ClrMD.Tests;

/// <summary>
/// Tests for offline crash-dump import and analysis.
/// </summary>
/// <remarks>
/// Serialized: writing a dump suspends the whole process, and any ClrMD snapshot attached by a
/// concurrently running test in the same host makes <c>createdump</c> fail. This is resource
/// ownership, not a weaker assertion.
/// </remarks>
[TestClass]
[DoNotParallelize]
public sealed class DumpImportTests {
    private static DumpProbe? _dumpRoot;

    /// <summary>
    /// An imported self-dump yields a graph and a rendered retention path end to end.
    /// </summary>
    [TestMethod]
    public void ImportedDumpYieldsGraphAndRetentionPath() {
        var probe = new DumpProbe();
        var touched = probe.Touch();
        (touched > 0).Should().BeTrue();
        _dumpRoot = probe;
        var dumpPath = NewDumpPath();
        try {
            // Collect dead objects first: the graph scan is bounded, and the test host heap
            // carries the garbage of every earlier test. The probe stays rooted in _dumpRoot.
#pragma warning disable S1215 // A clean dump is required so the bounded scan reaches the rooted probe.
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
#pragma warning restore S1215
            new DiagnosticsClient(Environment.ProcessId).WriteDump(DumpType.WithHeap, dumpPath, false);
            GC.KeepAlive(_dumpRoot);

            var graphOptions = new ReverseGraphBuildOptions {
                MaxObjectsScanned = 2_000_000,
                MaxNodes = 500_000,
                MaxEdges = 4_000_000,
                MaxDuration = TimeSpan.FromSeconds(60),
            };
            using var snapshot = ClrMdSnapshot.CreateForDumpFile(dumpPath);
            var graph = ReverseReferenceGraphBuilder.Build(
                snapshot.Runtime.Heap, typeof(DumpProbe).FullName!, graphOptions, CancellationToken.None);
            (graph.Targets.Count > 0).Should().BeTrue();

            var target = graph.Targets[0].Address;
            var roots = new Dictionary<ulong, RetentionRoot> {
                [target] = new RetentionRoot(target, "Test", "DumpProbe"),
            };
            var paths = RetentionPathFinder.FindShortestPaths(target, graph, roots);
            (paths.Count > 0).Should().BeTrue();
            paths[0].Render().Should().Contain("DumpProbe");

            var analysisOptions = new DumpAnalysisOptions();
            analysisOptions.Graph.MaxObjectsScanned = graphOptions.MaxObjectsScanned;
            analysisOptions.Graph.MaxNodes = graphOptions.MaxNodes;
            analysisOptions.Graph.MaxEdges = graphOptions.MaxEdges;
            analysisOptions.Graph.MaxDuration = graphOptions.MaxDuration;
            var report = DumpRetentionAnalyzer.Analyze(dumpPath, typeof(DumpProbe).FullName!, analysisOptions);
            report.Should().NotBeNull();
            report.Should().Contain("DumpProbe");
            report.Should().Contain(".cs");
        }
        finally {
            _dumpRoot = null;
            TryDelete(dumpPath);
        }
    }

    /// <summary>
    /// A corrupt dump fails gracefully: no snapshot, no report, no host throw.
    /// </summary>
    [TestMethod]
    public void CorruptDumpFailsGracefully() {
        var dumpPath = NewDumpPath();
        try {
            File.WriteAllBytes(dumpPath, [0x4D, 0x44, 0x4D, 0x50, 0x00, 0x01]);

            ClrMdSnapshot.TryCreateForDumpFile(dumpPath, out var snapshot, out _).Should().BeFalse();
            snapshot.Should().BeNull();
            DumpRetentionAnalyzer.Analyze(dumpPath, "System.Object").Should().BeNull();
        }
        finally {
            TryDelete(dumpPath);
        }
    }

    /// <summary>
    /// A missing dump fails gracefully: no snapshot, no report, no host throw.
    /// </summary>
    [TestMethod]
    public void MissingDumpFailsGracefully() {
        var dumpPath = NewDumpPath();

        ClrMdSnapshot.TryCreateForDumpFile(dumpPath, out var snapshot, out _).Should().BeFalse();
        snapshot.Should().BeNull();
        DumpRetentionAnalyzer.Analyze(dumpPath, "System.Object").Should().BeNull();
    }

    /// <summary>
    /// The dump-file factory rejects empty paths at the boundary.
    /// </summary>
    [TestMethod]
    public void CreateForDumpFileRejectsEmptyPath() {
        ArgumentException? caught = null;
        try {
            ClrMdSnapshot.CreateForDumpFile(string.Empty);
        }
        catch(ArgumentException ex) {
            caught = ex;
        }

        caught.Should().NotBeNull();
        caught!.ParamName.Should().Be("dumpPath");
    }

    private static string NewDumpPath() =>
        Path.Combine(Path.GetTempPath(), "MemSentinel.Dump." + Guid.NewGuid().ToString("N") + ".dmp");

    private static void TryDelete(string path) {
        try {
            if(File.Exists(path)) {
                File.SetAttributes(path, FileAttributes.Normal);
                File.Delete(path);
            }
        }
        catch(IOException) {
            // Best effort: a locked dump file must not fail the test run.
        }
        catch(UnauthorizedAccessException) {
            // Best effort: a locked dump file must not fail the test run.
        }
    }

    /// <summary>
    /// Test-only probe type retained by a static root in dump tests.
    /// </summary>
    private sealed class DumpProbe {
        /// <summary>
        /// Touches the probe so the method has sequence points in the test PDB.
        /// </summary>
        /// <returns>The touch count.</returns>
        public int Touch() {
            GC.KeepAlive(this);
            return 1;
        }
    }
}
