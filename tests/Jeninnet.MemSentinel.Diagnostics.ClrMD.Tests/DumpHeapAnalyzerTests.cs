namespace Jeninnet.MemSentinel.Diagnostics.ClrMD.Tests;

/// <summary>
/// Tests for whole-dump type analysis (<see cref="DumpHeapAnalyzer"/>) and its summary model.
/// </summary>
/// <remarks>
/// Serialized for the same reason as <see cref="DumpImportTests"/>: writing a dump suspends the
/// process, and a concurrent ClrMD attach makes <c>createdump</c> fail.
/// </remarks>
[TestClass]
[DoNotParallelize]
public sealed class DumpHeapAnalyzerTests {
    private static HeapProbe? _root;

    /// <summary>
    /// An explicit type list resolves a rooted type with retention, path, and diagnosis; an empty
    /// list falls back to the top-type inventory; duplicates collapse.
    /// </summary>
    [TestMethod]
    public void AnalyzeTypesFindsRootedTypeAndInventory() {
        _root = new HeapProbe();
        _root.Touch().Should().Be(1);
        var dumpPath = NewDumpPath();
        try {
            ForceCollect();
            new DiagnosticsClient(Environment.ProcessId).WriteDump(DumpType.WithHeap, dumpPath, false);
            GC.KeepAlive(_root);
            var options = CreateOptions();

            var explicitResult = DumpHeapAnalyzer.AnalyzeTypes(dumpPath, [typeof(HeapProbe).FullName!], options, maxTypes: 5);

            explicitResult.Should().NotBeNull();
            explicitResult!.Count.Should().Be(1);
            var summary = explicitResult[0];
            summary.TypeName.Should().Be(typeof(HeapProbe).FullName);
            summary.InstanceCount.Should().BeGreaterThan(0);
            summary.ShallowBytes.Should().BeGreaterThan(0);
            summary.RetainedBytes.Should().BeGreaterThan(0);
            summary.SamplePath.Should().Contain("HeapProbe");

            var inventory = DumpHeapAnalyzer.AnalyzeTypes(dumpPath, [], options, maxTypes: 1);
            inventory.Should().NotBeNull();
            inventory!.Count.Should().Be(1);

            var deduplicated = DumpHeapAnalyzer.AnalyzeTypes(
                dumpPath,
                [typeof(HeapProbe).FullName!, typeof(HeapProbe).FullName!],
                options);
            deduplicated!.Count.Should().Be(1);

            Catch<ArgumentException>(() => DumpHeapAnalyzer.AnalyzeTypes(dumpPath, [" "])).Should().NotBeNull();
        }
        finally {
            _root = null;
            TryDelete(dumpPath);
        }
    }

    /// <summary>
    /// Invalid arguments are rejected and an unreadable dump degrades to null.
    /// </summary>
    [TestMethod]
    public void AnalyzeTypesRejectsInvalidArgumentsAndDegrades() {
        Catch<ArgumentException>(() => DumpHeapAnalyzer.AnalyzeTypes(" ")).Should().NotBeNull();
        Catch<ArgumentOutOfRangeException>(() => DumpHeapAnalyzer.AnalyzeTypes("x.dmp", null, null, maxTypes: 0)).Should().NotBeNull();
        DumpHeapAnalyzer.AnalyzeTypes(NewDumpPath()).Should().BeNull();
    }

    /// <summary>
    /// The summary validates its inputs and exposes every value.
    /// </summary>
    [TestMethod]
    public void SummaryValidatesInputsAndExposesValues() {
        var summary = new DumpTypeSummary("Sample.Type", 2, 100, 200, true, "root -> Sample.Type", "diagnosis");

        summary.TypeName.Should().Be("Sample.Type");
        summary.InstanceCount.Should().Be(2);
        summary.ShallowBytes.Should().Be(100);
        summary.RetainedBytes.Should().Be(200);
        summary.IsApproximate.Should().BeTrue();
        summary.SamplePath.Should().Be("root -> Sample.Type");
        summary.Diagnosis.Should().Be("diagnosis");

        CatchCreation<ArgumentException>(() => new DumpTypeSummary(" ", 1, 0, 0, false, null, null)).Should().NotBeNull();
        CatchCreation<ArgumentOutOfRangeException>(() => new DumpTypeSummary("T", -1, 0, 0, false, null, null)).Should().NotBeNull();
        CatchCreation<ArgumentOutOfRangeException>(() => new DumpTypeSummary("T", 1, -1, 0, false, null, null)).Should().NotBeNull();
        CatchCreation<ArgumentOutOfRangeException>(() => new DumpTypeSummary("T", 1, 0, -1, false, null, null)).Should().NotBeNull();
    }

    private static DumpAnalysisOptions CreateOptions() {
        var options = new DumpAnalysisOptions();
        options.Graph.MaxObjectsScanned = 2_000_000;
        options.Graph.MaxNodes = 500_000;
        options.Graph.MaxEdges = 4_000_000;
        options.Graph.MaxDuration = TimeSpan.FromSeconds(60);
        return options;
    }

    private static TException? Catch<TException>(Action action)
        where TException : Exception {
        try {
            action();
        }
        catch(TException ex) {
            return ex;
        }

        return null;
    }

    private static TException? CatchCreation<TException>(Func<object> factory)
        where TException : Exception {
        try {
            var created = factory();
            GC.KeepAlive(created);
        }
        catch(TException ex) {
            return ex;
        }

        return null;
    }

    private static void ForceCollect() {
#pragma warning disable S1215 // A clean dump is required so the bounded scan reaches the rooted probe.
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
#pragma warning restore S1215
    }

    private static string NewDumpPath() =>
        Path.Combine(Path.GetTempPath(), "MemSentinel.Heap." + Guid.NewGuid().ToString("N") + ".dmp");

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
    private sealed class HeapProbe {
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
