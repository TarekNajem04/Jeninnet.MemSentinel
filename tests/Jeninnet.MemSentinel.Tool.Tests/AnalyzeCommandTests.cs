//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Tool.Tests;

/// <summary>
/// Tests for the <c>analyze</c> verb: graceful degradation without a readable dump.
/// </summary>
/// <remarks>
/// Real dump analysis is covered by <c>Jeninnet.MemSentinel.Diagnostics.ClrMD.Tests</c> over
/// self-written dumps. The CLI layer never throws on missing or corrupt inputs, validates its
/// own arguments, and renders plus optionally records a real analysis.
/// <para>Serialized like the ClrMD dump tests: concurrent self-written dumps in one process
/// corrupt each other, so these tests never run in parallel.</para>
/// </remarks>
[TestClass]
[DoNotParallelize]
public sealed class AnalyzeCommandTests {
    /// <summary>
    /// A missing dump file is a usage error.
    /// </summary>
    [TestMethod]
    public async Task MissingDumpIsUsageError() {
        var output = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
        var error = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
        var code = await AnalyzeCommand.RunAsync(new AnalyzeRequest(
            Path.Combine(Path.GetTempPath(), "MemSentinel.NoDump." + Guid.NewGuid().ToString("N") + ".dmp"),
            null,
            10,
            null,
            "text",
            output,
            error)).ConfigureAwait(false);
        code.Should().Be(ExitCodes.UsageError);
    }

    /// <summary>
    /// A corrupt dump degrades to a usage error, never to a host throw.
    /// </summary>
    [TestMethod]
    public async Task CorruptDumpIsUsageError() {
        var path = Path.Combine(Path.GetTempPath(), "MemSentinel.Corrupt." + Guid.NewGuid().ToString("N") + ".dmp");
        try {
            await File.WriteAllBytesAsync(path, [0x4D, 0x44, 0x4D, 0x50, 0x00, 0x01]).ConfigureAwait(false);
            var output = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
            var error = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
            var code = await AnalyzeCommand.RunAsync(new AnalyzeRequest(path, null, 10, null, "text", output, error)).ConfigureAwait(false);
            code.Should().Be(ExitCodes.UsageError);
        }
        finally {
            TryDeleteFile(path);
        }
    }

    /// <summary>
    /// A non-positive max-types value is a usage error.
    /// </summary>
    [TestMethod]
    public async Task NonPositiveMaxTypesIsUsageError() {
        var path = Path.Combine(Path.GetTempPath(), "MemSentinel.Empty." + Guid.NewGuid().ToString("N") + ".dmp");
        try {
            await File.WriteAllBytesAsync(path, [0x4D, 0x44, 0x4D, 0x50]).ConfigureAwait(false);
            var output = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
            var error = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
            var code = await AnalyzeCommand.RunAsync(new AnalyzeRequest(path, null, 0, null, "text", output, error)).ConfigureAwait(false);
            code.Should().Be(ExitCodes.UsageError);
        }
        finally {
            TryDeleteFile(path);
        }
    }

    /// <summary>
    /// An unsupported format is a usage error.
    /// </summary>
    [TestMethod]
    public async Task UnsupportedFormatIsUsageError() {
        var path = Path.Combine(Path.GetTempPath(), "MemSentinel.Empty." + Guid.NewGuid().ToString("N") + ".dmp");
        try {
            await File.WriteAllBytesAsync(path, [0x4D, 0x44, 0x4D, 0x50]).ConfigureAwait(false);
            var output = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
            var error = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
            var code = await AnalyzeCommand.RunAsync(new AnalyzeRequest(path, null, 10, null, "yaml", output, error)).ConfigureAwait(false);
            code.Should().Be(ExitCodes.UsageError);
        }
        finally {
            TryDeleteFile(path);
        }
    }

    private static void TryDeleteFile(string path) {
        try {
            if(File.Exists(path)) {
                File.SetAttributes(path, FileAttributes.Normal);
                File.Delete(path);
            }
        }
        catch(IOException) {
            // Best effort: a locked scratch file must not fail the test run.
        }
        catch(UnauthorizedAccessException) {
            // Best effort: a locked scratch file must not fail the test run.
        }
    }

    /// <summary>
    /// A real self-written dump analyzes successfully and records a loadable snapshot.
    /// </summary>
    [TestMethod]
    public async Task RealDumpAnalyzesAndRecordsSnapshot() {
        var dumpPath = WriteSelfDump();
        var snapshotPath = Path.Combine(Path.GetTempPath(), "MemSentinel." + Guid.NewGuid().ToString("N") + ".snapshot.json");
        try {
            var output = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
            var error = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
            var code = await AnalyzeCommand.RunAsync(
                new AnalyzeRequest(dumpPath, null, 10, snapshotPath, "text", output, error)).ConfigureAwait(false);

            code.Should().Be(ExitCodes.Success);
            output.ToString().Should().Contain("type(s) analyzed");
            error.ToString().Should().BeEmpty();
            SnapshotStore.TryLoad(snapshotPath, out var snapshot, out _).Should().BeTrue();
            snapshot.Should().NotBeNull();
            snapshot!.Types.Count.Should().BeGreaterThan(0);
        }
        finally {
            TryDeleteFile(dumpPath);
            TryDeleteFile(snapshotPath);
        }
    }

    /// <summary>
    /// A real self-written dump analyzes successfully in JSON format.
    /// </summary>
    [TestMethod]
    public async Task RealDumpAnalyzesAsJson() {
        var dumpPath = WriteSelfDump();
        try {
            var output = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
            var error = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
            var code = await AnalyzeCommand.RunAsync(
                new AnalyzeRequest(dumpPath, null, 5, null, "json", output, error)).ConfigureAwait(false);

            code.Should().Be(ExitCodes.Success);
            error.ToString().Should().BeEmpty();
            output.ToString().Should().Contain("retainedBytes");
        }
        finally {
            TryDeleteFile(dumpPath);
        }
    }

    /// <summary>
    /// A blank target type is a usage error, never a host throw.
    /// </summary>
    [TestMethod]
    public async Task BlankTargetTypeIsUsageError() {
        var dumpPath = WriteSelfDump();
        try {
            var output = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
            var error = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
            var code = await AnalyzeCommand.RunAsync(
                new AnalyzeRequest(dumpPath, [" "], 10, null, "text", output, error)).ConfigureAwait(false);

            code.Should().Be(ExitCodes.UsageError);
            error.ToString().Should().Contain("Unable to analyze");
        }
        finally {
            TryDeleteFile(dumpPath);
        }
    }

    /// <summary>
    /// An unwritable snapshot path is a usage error, never a host throw.
    /// </summary>
    [TestMethod]
    public async Task UnwritableSnapshotPathIsUsageError() {
        var dumpPath = WriteSelfDump();
        try {
            var output = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
            var error = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
            var missingDir = Path.Combine(Path.GetTempPath(), "MemSentinel.NoSuchDir." + Guid.NewGuid().ToString("N"));
            var code = await AnalyzeCommand.RunAsync(
                new AnalyzeRequest(dumpPath, null, 10, Path.Combine(missingDir, "s.json"), "text", output, error)).ConfigureAwait(false);

            code.Should().Be(ExitCodes.UsageError);
            error.ToString().Should().Contain("Unable to write snapshot");
        }
        finally {
            TryDeleteFile(dumpPath);
        }
    }

    private static string WriteSelfDump() {
        var dumpPath = Path.Combine(Path.GetTempPath(), "MemSentinel." + Guid.NewGuid().ToString("N") + ".dmp");
        new Microsoft.Diagnostics.NETCore.Client.DiagnosticsClient(Environment.ProcessId)
            .WriteDump(Microsoft.Diagnostics.NETCore.Client.DumpType.WithHeap, dumpPath, false);
        return dumpPath;
    }

    /// <summary>
    /// The text renderer prints the sample path and diagnosis lines when present.
    /// </summary>
    /// <remarks>
    /// Rendered directly because real dumps rarely carry both annotations on one finding.
    /// </remarks>
    [TestMethod]
    public async Task RenderPrintsSamplePathAndDiagnosis() {
        var render = typeof(AnalyzeCommand).GetMethod(
            "RenderAsync",
            System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!;
        var findings = new List<AnalyzeFinding> {
            new() {
                Type = "Sample.Cache",
                InstanceCount = 3,
                ShallowBytes = 100,
                RetainedBytes = 200,
                IsApproximate = true,
                SamplePath = "Sample.cs:12",
                Diagnosis = "check Dispose",
            },
        };
        var output = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
        var error = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);

        await ((Task)render.Invoke(null, [findings, new AnalyzeRequest("dump.dmp", null, 1, null, "text", output, error)])!).ConfigureAwait(false);

        var text = output.ToString();
        text.Should().Contain("Sample.Cache");
        text.Should().Contain("Sample.cs:12");
        text.Should().Contain("check Dispose");
        text.Should().Contain("approximate");
    }
}
