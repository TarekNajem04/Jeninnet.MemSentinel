//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Architecture.Tests;

/// <summary>
/// Enforces build-output hygiene rules that protect test discovery and deterministic runs.
/// </summary>
[TestClass]
public sealed partial class BuildHygieneTests {
    private static string RepoRoot => FindRepoRoot();

    // Compiled once at build time instead of constructing a Regex per call (SYSLIB1045).
    [GeneratedRegex("<RuntimeTargetFrameworks>([^<]+)</RuntimeTargetFrameworks>")]
    private static partial Regex RuntimeTargetFrameworksPattern();

    /// <summary>
    /// Multi-targeted test projects must not share one output folder across target frameworks.
    /// </summary>
    /// <remarks>
    /// The global build policy disables the per-framework output suffix for package output. When a
    /// multi-targeted test project inherits that, the last built TFM overwrites the others'
    /// runtimeconfig/deps.json and VS test discovery loads a net11 dependency graph under the net8
    /// test host, failing with "Could not load System.Collections.Immutable, Version=10.0.0.0".
    /// Every project with a plural <c>TargetFrameworks</c> under tests/ must opt back in.
    /// </remarks>
    [TestMethod]
    public void MultiTargetedTestProjectsKeepPerFrameworkOutput() {
        var multiTargeted = Directory
            .EnumerateFiles(Path.Combine(RepoRoot, "tests"), "*.csproj", SearchOption.AllDirectories)
            .Where(static path => File.ReadAllText(path).Contains("<TargetFrameworks>", StringComparison.Ordinal))
            .ToList();

        (multiTargeted.Count > 0).Should().BeTrue();
        foreach(var project in multiTargeted) {
            var content = File.ReadAllText(project);
            content.Should().Contain(
                "<AppendTargetFrameworkToOutputPath>true</AppendTargetFrameworkToOutputPath>",
                $"'{Path.GetFileName(project)}' is multi-targeted and must keep one output folder per TFM");
        }
    }

    /// <summary>
    /// The standard runtime set is defined once in Directory.Build.props; no project may hardcode it.
    /// </summary>
    /// <remarks>
    /// Centralizing the set keeps a future runtime change to one line. A project that needs exactly
    /// the standard set must use <c>$(RuntimeTargetFrameworks)</c>; projects with fewer or extra
    /// frameworks keep an explicit list and a comment. This guard fails on the literal list, so a
    /// blind copy cannot reintroduce it.
    /// </remarks>
    [TestMethod]
    public void StandardRuntimeTargetFrameworksIsNotHardcoded() {
        var buildProps = File.ReadAllText(Path.Combine(RepoRoot, "Directory.Build.props"));
        var match = RuntimeTargetFrameworksPattern().Match(buildProps);
        match.Success.Should().BeTrue("Directory.Build.props must define RuntimeTargetFrameworks");
        var standard = match.Groups[1].Value.Trim();
        standard.Should().NotBeEmpty();

        foreach(var project in Directory.EnumerateFiles(RepoRoot, "*.csproj", SearchOption.AllDirectories)) {
            var text = File.ReadAllText(project);
            text.Should().NotContain(
                "<TargetFrameworks>" + standard + "</TargetFrameworks>",
                $"'{Path.GetFileName(project)}' hardcodes the standard runtime set; use $(RuntimeTargetFrameworks)");
        }
    }

    private static string FindRepoRoot() {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while(dir is not null) {
            if(File.Exists(Path.Combine(dir.FullName, "Jeninnet.MemSentinel.slnx"))) {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Repository root not found.");
    }
}
