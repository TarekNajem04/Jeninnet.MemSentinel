//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Tool.Tests;

/// <summary>
/// Tests for verb dispatch: usage, version, and unknown verbs.
/// </summary>
[TestClass]
public sealed class ProgramTests {
    /// <summary>
    /// No arguments print usage and succeed.
    /// </summary>
    [TestMethod]
    public async Task NoArgumentsPrintUsageAndSucceed() {
        var code = await Program.Main([]).ConfigureAwait(false);
        code.Should().Be(ExitCodes.Success);
    }

    /// <summary>
    /// An unknown verb is a usage error.
    /// </summary>
    [TestMethod]
    public async Task UnknownVerbIsUsageError() {
        var code = await Program.Main(["inspect"]).ConfigureAwait(false);
        code.Should().Be(ExitCodes.UsageError);
    }

    /// <summary>
    /// The version flag succeeds.
    /// </summary>
    [TestMethod]
    public async Task VersionFlagSucceeds() {
        var code = await Program.Main(["--version"]).ConfigureAwait(false);
        code.Should().Be(ExitCodes.Success);
    }

    /// <summary>
    /// Unknown options are usage errors for every verb.
    /// </summary>
    [TestMethod]
    public async Task UnknownOptionsAreUsageErrors() {
        (await Program.Main(["check", "path", "--bogus"])).Should().Be(ExitCodes.UsageError);
        (await Program.Main(["budget", "a", "b", "--bogus"])).Should().Be(ExitCodes.UsageError);
        (await Program.Main(["analyze", "x.dmp", "--bogus"])).Should().Be(ExitCodes.UsageError);
    }

    /// <summary>
    /// Invalid numeric option values are usage errors.
    /// </summary>
    [TestMethod]
    public async Task InvalidOptionValuesAreUsageErrors() {
        (await Program.Main(["budget", "a", "b", "--max-new-bytes", "abc"])).Should().Be(ExitCodes.UsageError);
        (await Program.Main(["analyze", "x.dmp", "--max-types", "abc"])).Should().Be(ExitCodes.UsageError);
    }

    /// <summary>
    /// An option without a value is a usage error.
    /// </summary>
    [TestMethod]
    public async Task OptionWithoutValueIsUsageError() {
        (await Program.Main(["check", "path", "--format"])).Should().Be(ExitCodes.UsageError);
    }

    /// <summary>
    /// Unsupported formats are usage errors on every verb.
    /// </summary>
    [TestMethod]
    public async Task UnsupportedFormatsAreUsageErrors() {
        (await Program.Main(["check", "--format", "yaml", "path"])).Should().Be(ExitCodes.UsageError);
        (await Program.Main(["budget", "a", "b", "--format", "yaml"])).Should().Be(ExitCodes.UsageError);
        (await Program.Main(["analyze", "x.dmp", "--format", "yaml"])).Should().Be(ExitCodes.UsageError);
    }

    /// <summary>
    /// The short help flag succeeds.
    /// </summary>
    [TestMethod]
    public async Task ShortHelpFlagSucceeds() {
        (await Program.Main(["-h"])).Should().Be(ExitCodes.Success);
    }

    /// <summary>
    /// A bare check verb without a target is a usage error.
    /// </summary>
    [TestMethod]
    public async Task BareCheckVerbIsUsageError() {
        var code = await Program.Main(["check"]).ConfigureAwait(false);
        code.Should().Be(ExitCodes.UsageError);
    }

    /// <summary>
    /// A bare budget verb without snapshots is a usage error.
    /// </summary>
    [TestMethod]
    public async Task BareBudgetVerbIsUsageError() {
        var code = await Program.Main(["budget"]).ConfigureAwait(false);
        code.Should().Be(ExitCodes.UsageError);
    }

    /// <summary>
    /// A bare analyze verb without a dump is a usage error.
    /// </summary>
    [TestMethod]
    public async Task BareAnalyzeVerbIsUsageError() {
        var code = await Program.Main(["analyze"]).ConfigureAwait(false);
        code.Should().Be(ExitCodes.UsageError);
    }
}
