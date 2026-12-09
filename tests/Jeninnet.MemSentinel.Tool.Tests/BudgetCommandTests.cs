//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
using Jeninnet.MemSentinel.Diagnostics.ClrMD.Graph;

namespace Jeninnet.MemSentinel.Tool.Tests;

/// <summary>
/// Tests for the <c>budget</c> verb and the snapshot file format.
/// </summary>
[TestClass]
public sealed class BudgetCommandTests {
    /// <summary>
    /// Identical snapshots hold the budget with zero new bytes.
    /// </summary>
    [TestMethod]
    public async Task IdenticalSnapshotsHoldBudget() {
        var baseline = NewFile();
        var current = NewFile();
        try {
            SnapshotStore.TrySave(baseline, SampleSnapshot(), out _).Should().BeTrue();
            SnapshotStore.TrySave(current, SampleSnapshot(), out _).Should().BeTrue();
            var output = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
            var error = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
            var code = await BudgetCommand.RunAsync(baseline, current, 0, "text", output, error).ConfigureAwait(false);
            code.Should().Be(ExitCodes.Success);
            output.ToString().Should().Contain("OK");
        }
        finally {
            TryDeleteFile(baseline);
            TryDeleteFile(current);
        }
    }

    /// <summary>
    /// The same inputs always produce the same verdict.
    /// </summary>
    [TestMethod]
    public void ComparisonIsDeterministic() {
        var baseline = SampleSnapshot();
        var current = SampleSnapshot();
        current.Types.Add(new HeapTypeEntry { Type = "Sample.New", InstanceCount = 1, ShallowBytes = 512, RetainedBytes = 512 });
        var first = BudgetCommand.Compare(baseline, current, 4096);
        var second = BudgetCommand.Compare(baseline, current, 4096);
        first.NewBytes.Should().Be(second.NewBytes);
        (first.Exceeded == second.Exceeded).Should().BeTrue();
        first.NewTypes.Should().Be(1);
    }

    /// <summary>
    /// Growth beyond the budget fails with violations found and the expected byte count.
    /// </summary>
    [TestMethod]
    public async Task GrowthBeyondBudgetFails() {
        var baseline = NewFile();
        var current = NewFile();
        try {
            SnapshotStore.TrySave(baseline, SampleSnapshot(), out _).Should().BeTrue();
            var grown = SampleSnapshot();
            grown.Types.Add(new HeapTypeEntry { Type = "Sample.New", InstanceCount = 1, ShallowBytes = 512, RetainedBytes = 512 });
            SnapshotStore.TrySave(current, grown, out _).Should().BeTrue();
            var output = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
            var error = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
            var code = await BudgetCommand.RunAsync(baseline, current, 0, "text", output, error).ConfigureAwait(false);
            code.Should().Be(ExitCodes.ViolationsFound);
            output.ToString().Should().Contain("EXCEEDED");
        }
        finally {
            TryDeleteFile(baseline);
            TryDeleteFile(current);
        }
    }

    /// <summary>
    /// A negative budget is rejected without comparing anything.
    /// </summary>
    [TestMethod]
    public void CompareRejectsNegativeBudget() {
        ArgumentOutOfRangeException? caught = null;
        try {
            _ = BudgetCommand.Compare(SampleSnapshot(), SampleSnapshot(), -1);
        }
        catch(ArgumentOutOfRangeException ex) {
            caught = ex;
        }

        caught.Should().NotBeNull();
        caught!.ParamName.Should().Be("maxNewBytes");
    }

    /// <summary>
    /// Saturating sums clamp gigantic growth at long.MaxValue instead of wrapping.
    /// </summary>
    [TestMethod]
    public void GrowthSaturatesAtLongMaxValue() {
        var baseline = SampleSnapshot();
        var current = SampleSnapshot();
        current.Types.Add(new HeapTypeEntry { Type = "Sample.HugeA", InstanceCount = 1, ShallowBytes = long.MaxValue, RetainedBytes = long.MaxValue });
        current.Types.Add(new HeapTypeEntry { Type = "Sample.HugeB", InstanceCount = 1, ShallowBytes = long.MaxValue, RetainedBytes = long.MaxValue });

        var result = BudgetCommand.Compare(baseline, current, long.MaxValue);

        result.NewBytes.Should().Be(long.MaxValue);
        result.Exceeded.Should().BeFalse();
    }

    /// <summary>
    /// Shrinks never offset growth elsewhere: a growing cache cannot hide behind a shrinking buffer.
    /// </summary>
    [TestMethod]
    public void ShrinksDoNotOffsetGrowth() {
        var baseline = new HeapSnapshot {
            OptionsHash = "hash",
            CapturedAt = DateTimeOffset.UtcNow,
            Types = [
                new HeapTypeEntry { Type = "Sample.A", InstanceCount = 1, ShallowBytes = 100, RetainedBytes = 100 },
                new HeapTypeEntry { Type = "Sample.B", InstanceCount = 1, ShallowBytes = 100, RetainedBytes = 100 },
            ],
        };
        var current = new HeapSnapshot {
            OptionsHash = "hash",
            CapturedAt = DateTimeOffset.UtcNow,
            Types = [
                new HeapTypeEntry { Type = "Sample.A", InstanceCount = 1, ShallowBytes = 50, RetainedBytes = 50 },
                new HeapTypeEntry { Type = "Sample.B", InstanceCount = 1, ShallowBytes = 150, RetainedBytes = 150 },
            ],
        };
        var result = BudgetCommand.Compare(baseline, current, 49);
        result.NewBytes.Should().Be(50);
        result.Exceeded.Should().BeTrue();
    }

    /// <summary>
    /// Snapshots captured under different budgets are not comparable.
    /// </summary>
    [TestMethod]
    public async Task OptionsHashMismatchIsUsageError() {
        var baseline = NewFile();
        var current = NewFile();
        try {
            var left = SampleSnapshot();
            left.OptionsHash = "left";
            var right = SampleSnapshot();
            right.OptionsHash = "right";
            SnapshotStore.TrySave(baseline, left, out _).Should().BeTrue();
            SnapshotStore.TrySave(current, right, out _).Should().BeTrue();
            var output = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
            var error = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
            var code = await BudgetCommand.RunAsync(baseline, current, 0, "text", output, error).ConfigureAwait(false);
            code.Should().Be(ExitCodes.UsageError);
        }
        finally {
            TryDeleteFile(baseline);
            TryDeleteFile(current);
        }
    }

    /// <summary>
    /// A missing snapshot file is a usage error.
    /// </summary>
    [TestMethod]
    public async Task MissingSnapshotIsUsageError() {
        var current = NewFile();
        try {
            SnapshotStore.TrySave(current, SampleSnapshot(), out _).Should().BeTrue();
            var output = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
            var error = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
            var code = await BudgetCommand.RunAsync(
                Path.Combine(Path.GetTempPath(), "MemSentinel.Missing." + Guid.NewGuid().ToString("N") + ".json"),
                current,
                0,
                "text",
                output,
                error).ConfigureAwait(false);
            code.Should().Be(ExitCodes.UsageError);
        }
        finally {
            TryDeleteFile(current);
        }
    }

    /// <summary>
    /// A corrupt snapshot file is a usage error, never a host throw.
    /// </summary>
    [TestMethod]
    public async Task CorruptSnapshotIsUsageError() {
        var corrupt = NewFile();
        var current = NewFile();
        try {
            await File.WriteAllTextAsync(corrupt, "{ not json").ConfigureAwait(false);
            SnapshotStore.TrySave(current, SampleSnapshot(), out _).Should().BeTrue();
            var output = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
            var error = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
            var code = await BudgetCommand.RunAsync(corrupt, current, 0, "text", output, error).ConfigureAwait(false);
            code.Should().Be(ExitCodes.UsageError);
        }
        finally {
            TryDeleteFile(corrupt);
            TryDeleteFile(current);
        }
    }

    /// <summary>
    /// Save and load round-trips entries and sorts them by type for deterministic files.
    /// </summary>
    [TestMethod]
    public void SnapshotRoundTripSortsByType() {
        var path = NewFile();
        try {
            var snapshot = new HeapSnapshot {
                OptionsHash = "hash",
                CapturedAt = DateTimeOffset.UtcNow,
                Types = [
                    new HeapTypeEntry { Type = "Sample.B", InstanceCount = 2, ShallowBytes = 200, RetainedBytes = 200 },
                    new HeapTypeEntry { Type = "Sample.A", InstanceCount = 1, ShallowBytes = 100, RetainedBytes = 100 },
                ],
            };
            SnapshotStore.TrySave(path, snapshot, out _).Should().BeTrue();
            SnapshotStore.TryLoad(path, out var loaded, out _).Should().BeTrue();
            loaded.Should().NotBeNull();
            loaded!.Types.Count.Should().Be(2);
            loaded.Types[0].Type.Should().Be("Sample.A");
            loaded.Types[1].Type.Should().Be("Sample.B");
        }
        finally {
            TryDeleteFile(path);
        }
    }

    /// <summary>
    /// The options hash is stable for the same budgets and changes when a budget changes.
    /// </summary>
    [TestMethod]
    public void OptionsHashIsStableAndBudgetSensitive() {
        var first = SnapshotFormat.ComputeOptionsHash(new DumpAnalysisOptions());
        var second = SnapshotFormat.ComputeOptionsHash(new DumpAnalysisOptions());
        first.Should().Be(second);
        first.Length.Should().Be(64);
        var changed = new DumpAnalysisOptions();
        changed.Graph.MaxNodes = 1;
        SnapshotFormat.ComputeOptionsHash(changed).Should().NotBe(first);
    }

    /// <summary>
    /// The committed CLI sample snapshots carry the defaults options hash and stay within the CI budget.
    /// </summary>
    [TestMethod]
    public async Task CommittedSampleSnapshotsMatchDefaultsHashAndHoldCiBudget() {
        var root = FindRepoRoot();
        var baseline = Path.Combine(root, "src", "shared", "SampleFixtures", "Snapshots", "baseline.json");
        var current = Path.Combine(root, "src", "shared", "SampleFixtures", "Snapshots", "current.json");
        File.Exists(baseline).Should().BeTrue();
        File.Exists(current).Should().BeTrue();
        SnapshotStore.TryLoad(baseline, out var baselineSnapshot, out _).Should().BeTrue();
        baselineSnapshot.Should().NotBeNull();
        baselineSnapshot!.OptionsHash.Should().Be(SnapshotFormat.ComputeOptionsHash(new DumpAnalysisOptions()));
        var output = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
        var error = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
        var code = await BudgetCommand.RunAsync(baseline, current, 4096, "text", output, error).ConfigureAwait(false);
        code.Should().Be(ExitCodes.Success);
        var tight = await BudgetCommand.RunAsync(
            baseline,
            current,
            1024,
            "text",
            new StringWriter(System.Globalization.CultureInfo.InvariantCulture),
            new StringWriter(System.Globalization.CultureInfo.InvariantCulture)).ConfigureAwait(false);
        tight.Should().Be(ExitCodes.ViolationsFound);
    }

    /// <summary>
    /// A negative budget is a usage error before any file is touched.
    /// </summary>
    [TestMethod]
    public async Task NegativeMaxNewBytesIsUsageError() {
        var output = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
        var error = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
        var code = await BudgetCommand.RunAsync("baseline.json", "current.json", -1, "text", output, error).ConfigureAwait(false);

        code.Should().Be(ExitCodes.UsageError);
        error.ToString().Should().Contain("--max-new-bytes");
    }

    /// <summary>
    /// An unsupported format is a usage error.
    /// </summary>
    [TestMethod]
    public async Task UnsupportedFormatIsUsageError() {
        var baseline = NewFile();
        var current = NewFile();
        try {
            SnapshotStore.TrySave(baseline, SampleSnapshot(), out _).Should().BeTrue();
            SnapshotStore.TrySave(current, SampleSnapshot(), out _).Should().BeTrue();
            var output = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
            var error = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
            var code = await BudgetCommand.RunAsync(baseline, current, 0, "yaml", output, error).ConfigureAwait(false);

            code.Should().Be(ExitCodes.UsageError);
            error.ToString().Should().Contain("Unsupported format");
        }
        finally {
            TryDeleteFile(baseline);
            TryDeleteFile(current);
        }
    }

    /// <summary>
    /// A missing current snapshot file is a usage error.
    /// </summary>
    [TestMethod]
    public async Task MissingCurrentSnapshotIsUsageError() {
        var baseline = NewFile();
        try {
            SnapshotStore.TrySave(baseline, SampleSnapshot(), out _).Should().BeTrue();
            var output = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
            var error = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
            var code = await BudgetCommand.RunAsync(
                baseline,
                Path.Combine(Path.GetTempPath(), "MemSentinel.Missing." + Guid.NewGuid().ToString("N") + ".json"),
                0,
                "text",
                output,
                error).ConfigureAwait(false);
            code.Should().Be(ExitCodes.UsageError);
        }
        finally {
            TryDeleteFile(baseline);
        }
    }

    /// <summary>
    /// JSON format reports the machine-readable comparison.
    /// </summary>
    [TestMethod]
    public async Task JsonFormatReportsResult() {
        var baseline = NewFile();
        var current = NewFile();
        try {
            SnapshotStore.TrySave(baseline, SampleSnapshot(), out _).Should().BeTrue();
            SnapshotStore.TrySave(current, SampleSnapshot(), out _).Should().BeTrue();
            var output = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
            var error = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
            var code = await BudgetCommand.RunAsync(baseline, current, 0, "json", output, error).ConfigureAwait(false);

            code.Should().Be(ExitCodes.Success);
            error.ToString().Should().BeEmpty();
            output.ToString().Should().Contain("newBytes");
        }
        finally {
            TryDeleteFile(baseline);
            TryDeleteFile(current);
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

    private static HeapSnapshot SampleSnapshot() => new() {
        OptionsHash = SnapshotFormat.ComputeOptionsHash(new DumpAnalysisOptions()),
        CapturedAt = DateTimeOffset.UtcNow,
        Types = [
                new HeapTypeEntry { Type = "Sample.Cache", InstanceCount = 200, ShallowBytes = 13107200, RetainedBytes = 13107200 },
            ],
    };

    private static string NewFile() =>
        Path.Combine(Path.GetTempPath(), "MemSentinel.Snapshot." + Guid.NewGuid().ToString("N") + ".json");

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
