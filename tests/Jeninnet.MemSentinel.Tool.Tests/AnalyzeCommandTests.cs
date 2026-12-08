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
/// self-written dumps. The CLI layer only needs to prove it never throws on missing or
/// corrupt inputs and validates its own arguments.
/// </remarks>
[TestClass]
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
}
