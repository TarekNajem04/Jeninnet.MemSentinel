//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Architecture.Tests;

/// <summary>
/// Enforces package dependency and layer boundaries.
/// </summary>
[TestClass]
public sealed class DependencyRulesTests {
    private static string RepoRoot => FindRepoRoot();

    /// <summary>
    /// Core must not depend on integration/diagnostics/analyzer packages.
    /// </summary>
    [TestMethod]
    public void CoreHasNoForbiddenDependencies() {
        var core = ReadProject("src/Jeninnet.MemSentinel.Core/Jeninnet.MemSentinel.Core.csproj");

        core.Should().NotContain("Jeninnet.MemSentinel.Diagnostics.ClrMD");
        core.Should().NotContain("Jeninnet.MemSentinel.AspNetCore");
        core.Should().NotContain("Jeninnet.MemSentinel.Blazor");
        core.Should().NotContain("Jeninnet.MemSentinel.Hosting");
        core.Should().NotContain("Jeninnet.MemSentinel.Desktop");
        core.Should().NotContain("Jeninnet.MemSentinel.Analyzers");
        core.Should().NotContain("Microsoft.Diagnostics.Runtime");
    }

    /// <summary>
    /// Integration packages may depend on Core only (not on each other).
    /// </summary>
    [TestMethod]
    public void IntegrationPackagesDependOnlyOnCore() {
        string[] projects = [
            "src/Jeninnet.MemSentinel.Diagnostics.ClrMD/Jeninnet.MemSentinel.Diagnostics.ClrMD.csproj",
            "src/Jeninnet.MemSentinel.AspNetCore/Jeninnet.MemSentinel.AspNetCore.csproj",
            "src/Jeninnet.MemSentinel.Blazor/Jeninnet.MemSentinel.Blazor.csproj",
            "src/Jeninnet.MemSentinel.Hosting/Jeninnet.MemSentinel.Hosting.csproj",
            "src/Jeninnet.MemSentinel.Desktop/Jeninnet.MemSentinel.Desktop.csproj"
        ];

        foreach(var project in projects) {
            var content = ReadProject(project);
            content.Should().Contain("Jeninnet.MemSentinel.Core");
            content.Should().NotContain("Jeninnet.MemSentinel.AspNetCore.csproj");
            content.Should().NotContain("Jeninnet.MemSentinel.Blazor.csproj");
            content.Should().NotContain("Jeninnet.MemSentinel.Hosting.csproj");
            content.Should().NotContain("Jeninnet.MemSentinel.Desktop.csproj");
            content.Should().NotContain("Jeninnet.MemSentinel.Analyzers.csproj");

            if(!project.Contains("Diagnostics.ClrMD", StringComparison.Ordinal)) {
                content.Should().NotContain("Microsoft.Diagnostics.Runtime");
            }
        }
    }

    /// <summary>
    /// Analyzer package must not depend on runtime packages.
    /// </summary>
    [TestMethod]
    public void AnalyzersHaveNoRuntimeDependencies() {
        var analyzers = ReadProject("src/Jeninnet.MemSentinel.Analyzers/Jeninnet.MemSentinel.Analyzers.csproj");

        analyzers.Should().NotContain("Jeninnet.MemSentinel.Core");
        analyzers.Should().NotContain("Jeninnet.MemSentinel.Diagnostics.ClrMD");
        analyzers.Should().NotContain("Microsoft.Diagnostics.Runtime");
    }

    /// <summary>
    /// Every packable package has PublicAPI baseline files with accurate content.
    /// </summary>
    /// <remarks>
    /// Baselines are generated via reflection over exported types (see task notes).
    /// Shipped stays minimal before 1.0; Unshipped must list the package surface.
    /// </remarks>
    [TestMethod]
    public void PackagesHavePublicApiBaselines() {
        (string Package, string Namespace, string[] Anchors)[] packages = [
            ("src/Jeninnet.MemSentinel.Core", "Jeninnet.MemSentinel.Core.", ["Jeninnet.MemSentinel.Core.Abstractions.IMemSentinel", "Jeninnet.MemSentinel.Core.Engine.CoreSentinelEngine", "Jeninnet.MemSentinel.Core.Models.MemoryAlert"]),
            ("src/Jeninnet.MemSentinel.Diagnostics.ClrMD", "Jeninnet.MemSentinel.Diagnostics.ClrMD.", ["Jeninnet.MemSentinel.Diagnostics.ClrMD.ClrMdSnapshot"]),
            ("src/Jeninnet.MemSentinel.AspNetCore", "Jeninnet.MemSentinel.AspNetCore.", ["Jeninnet.MemSentinel.AspNetCore.MemSentinelMiddleware", "Jeninnet.MemSentinel.AspNetCore.RequestBoundaryLeakTracker"]),
            ("src/Jeninnet.MemSentinel.Blazor", "Jeninnet.MemSentinel.Blazor.", ["Jeninnet.MemSentinel.Blazor.ComponentLifecycleWatcher"]),
            ("src/Jeninnet.MemSentinel.Hosting", "Jeninnet.MemSentinel.Hosting.", ["Jeninnet.MemSentinel.Hosting.WorkerLoopWatchdog"]),
            ("src/Jeninnet.MemSentinel.Desktop", "Jeninnet.MemSentinel.Desktop.", ["Jeninnet.MemSentinel.Desktop.WinFormsLifecycleTracker"]),
            ("src/Jeninnet.MemSentinel.Analyzers", "Jeninnet.MemSentinel.Analyzers.", ["Jeninnet.MemSentinel.Analyzers.EventSubscriptionAnalyzer", "Jeninnet.MemSentinel.Analyzers.CaptiveDependencyAnalyzer", "Jeninnet.MemSentinel.Analyzers.AsyncLoopCaptureAnalyzer"]),
            ("src/Jeninnet.MemSentinel.Testing", "Jeninnet.MemSentinel.Testing.", ["Jeninnet.MemSentinel.Testing.MemoryLeakProbe", "Jeninnet.MemSentinel.Testing.MemorySnapshot"]),
            ("src/Jeninnet.MemSentinel.Testing.MSTest", "Jeninnet.MemSentinel.Testing.MSTest.", ["Jeninnet.MemSentinel.Testing.MSTest.MemoryAssertions"]),
            ("src/Jeninnet.MemSentinel.Maui", "Jeninnet.MemSentinel.Maui.", ["Jeninnet.MemSentinel.Maui.PageLifecycleTracker", "Jeninnet.MemSentinel.Maui.MauiPageExtensions"])
        ];

        foreach(var (package, ns, anchors) in packages) {
            var shipped = Path.Combine(RepoRoot, package, "PublicAPI.Shipped.txt");
            var unshipped = Path.Combine(RepoRoot, package, "PublicAPI.Unshipped.txt");
            File.Exists(shipped).Should().BeTrue();
            File.Exists(unshipped).Should().BeTrue();

            var content = File.ReadAllText(unshipped);
            content.Should().Contain("#nullable enable");
            content.Split('\n', StringSplitOptions.RemoveEmptyEntries).Length.Should().BeGreaterThan(5);
            content.Should().Contain(ns);
            foreach(var anchor in anchors) {
                content.Should().Contain(anchor);
            }
        }
    }

    private static string ReadProject(string relativePath) {
        var path = Path.Combine(RepoRoot, relativePath);
        File.Exists(path).Should().BeTrue();
        return File.ReadAllText(path);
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
