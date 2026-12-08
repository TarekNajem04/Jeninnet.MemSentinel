//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Tool.Tests;

/// <summary>
/// Tests for the <c>check</c> verb: MEM001 through MEM009 over C# sources without a build.
/// </summary>
[TestClass]
public sealed class CheckCommandTests {
    /// <summary>
    /// A clean source reports no findings and exits zero.
    /// </summary>
    [TestMethod]
    public async Task CleanSourceReportsNoFindings() {
        var directory = NewDirectory();
        try {
            await File.WriteAllTextAsync(Path.Combine(directory, "Clean.cs"), "namespace SampleCheck;\n\ninternal static class Clean {\n    public static int Answer() {\n        return 42;\n    }\n}\n").ConfigureAwait(false);
            var output = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
            var error = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
            var code = await CheckCommand.RunAsync(directory, "text", output, error).ConfigureAwait(false);
            code.Should().Be(ExitCodes.Success);
            output.ToString().Should().Contain("0 MEM finding(s).");
        }
        finally {
            TryDeleteDirectory(directory);
        }
    }

    /// <summary>
    /// A per-request HttpClient reports MEM008 and exits with violations found.
    /// </summary>
    [TestMethod]
    public async Task PerRequestHttpClientReportsMem008() {
        var directory = NewDirectory();
        try {
            await File.WriteAllTextAsync(
                Path.Combine(directory, "Leaky.cs"),
                "using System.Net.Http;\nusing System.Threading;\nusing System.Threading.Tasks;\n\nnamespace SampleCheck;\n\ninternal sealed class Leaky {\n    public Task<string> GetAsync(string url, CancellationToken cancellationToken) {\n        var client = new HttpClient();\n        return client.GetStringAsync(url, cancellationToken);\n    }\n}\n").ConfigureAwait(false);
            var output = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
            var error = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
            var code = await CheckCommand.RunAsync(directory, "text", output, error).ConfigureAwait(false);
            code.Should().Be(ExitCodes.ViolationsFound);
            output.ToString().Should().Contain("MEM008");
        }
        finally {
            TryDeleteDirectory(directory);
        }
    }

    /// <summary>
    /// JSON output carries the finding identifiers in machine-readable form.
    /// </summary>
    [TestMethod]
    public async Task JsonOutputCarriesFindingIdentifiers() {
        var directory = NewDirectory();
        try {
            await File.WriteAllTextAsync(
                Path.Combine(directory, "Leaky.cs"),
                "using System.Net.Http;\nusing System.Threading;\nusing System.Threading.Tasks;\n\nnamespace SampleCheck;\n\ninternal sealed class Leaky {\n    public Task<string> GetAsync(string url, CancellationToken cancellationToken) {\n        var client = new HttpClient();\n        return client.GetStringAsync(url, cancellationToken);\n    }\n}\n").ConfigureAwait(false);
            var output = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
            var error = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
            var code = await CheckCommand.RunAsync(directory, "json", output, error).ConfigureAwait(false);
            code.Should().Be(ExitCodes.ViolationsFound);
            output.ToString().Should().Contain("MEM008");
        }
        finally {
            TryDeleteDirectory(directory);
        }
    }

    /// <summary>
    /// A missing target is a usage error, never a host throw.
    /// </summary>
    [TestMethod]
    public async Task MissingTargetIsUsageError() {
        var output = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
        var error = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
        var code = await CheckCommand.RunAsync(
            Path.Combine(Path.GetTempPath(), "MemSentinel.NoSuch." + Guid.NewGuid().ToString("N")),
            "text",
            output,
            error).ConfigureAwait(false);
        code.Should().Be(ExitCodes.UsageError);
    }

    /// <summary>
    /// A non-C# file target is a usage error.
    /// </summary>
    [TestMethod]
    public async Task NonCSharpFileIsUsageError() {
        var path = Path.Combine(Path.GetTempPath(), "MemSentinel.Note." + Guid.NewGuid().ToString("N") + ".txt");
        try {
            await File.WriteAllTextAsync(path, "not C#").ConfigureAwait(false);
            var output = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
            var error = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
            var code = await CheckCommand.RunAsync(path, "text", output, error).ConfigureAwait(false);
            code.Should().Be(ExitCodes.UsageError);
        }
        finally {
            TryDeleteFile(path);
        }
    }

    private static string NewDirectory() {
        var directory = Path.Combine(Path.GetTempPath(), "MemSentinel.Check." + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        return directory;
    }

    private static void TryDeleteDirectory(string directory) {
        try {
            if(Directory.Exists(directory)) {
                Directory.Delete(directory, true);
            }
        }
        catch(IOException) {
            // Best effort: a locked scratch directory must not fail the test run.
        }
        catch(UnauthorizedAccessException) {
            // Best effort: a locked scratch directory must not fail the test run.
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
