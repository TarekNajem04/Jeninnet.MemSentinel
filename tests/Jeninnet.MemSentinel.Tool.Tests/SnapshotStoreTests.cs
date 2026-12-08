namespace Jeninnet.MemSentinel.Tool.Tests;

/// <summary>
/// Tests for snapshot file validation.
/// </summary>
[TestClass]
public sealed class SnapshotStoreTests {
    /// <summary>
    /// Invalid versions, missing hashes, duplicate types, and negative totals are rejected.
    /// </summary>
    [TestMethod]
    public void LoadRejectsInvalidSnapshots() {
        var path = Path.Combine(Path.GetTempPath(), "MemSentinel.Invalid." + Guid.NewGuid().ToString("N") + ".json");
        try {
            File.WriteAllText(path, "{\"formatVersion\":99,\"optionsHash\":\"h\",\"types\":[]}");
            SnapshotStore.TryLoad(path, out _, out var versionError).Should().BeFalse();
            versionError.Should().Contain("format version");

            File.WriteAllText(path, "{\"formatVersion\":1,\"optionsHash\":\"\",\"types\":[]}");
            SnapshotStore.TryLoad(path, out _, out var hashError).Should().BeFalse();
            hashError.Should().Contain("options hash");

            File.WriteAllText(path, "{\"formatVersion\":1,\"optionsHash\":\"h\",\"types\":[{\"type\":\"A\"},{\"type\":\"A\"}]}");
            SnapshotStore.TryLoad(path, out _, out var duplicateError).Should().BeFalse();
            duplicateError.Should().Contain("duplicate");

            File.WriteAllText(path, "{\"formatVersion\":1,\"optionsHash\":\"h\",\"types\":[{\"type\":\"A\",\"shallowBytes\":-1}]}");
            SnapshotStore.TryLoad(path, out _, out var negativeError).Should().BeFalse();
            negativeError.Should().Contain("zero or greater");

            File.WriteAllText(path, "{\"formatVersion\":1,\"optionsHash\":\"h\",\"types\":[{\"type\":\" \"}]}");
            SnapshotStore.TryLoad(path, out _, out var nameError).Should().BeFalse();
            nameError.Should().Contain("type names");
        }
        finally {
            TryDelete(path);
        }
    }

    /// <summary>
    /// An empty file is a usage error, not a crash.
    /// </summary>
    [TestMethod]
    public void LoadRejectsEmptyFile() {
        var path = Path.Combine(Path.GetTempPath(), "MemSentinel.Empty." + Guid.NewGuid().ToString("N") + ".json");
        try {
            File.WriteAllText(path, "null");
            SnapshotStore.TryLoad(path, out var snapshot, out var error).Should().BeFalse();
            snapshot.Should().BeNull();
            error.Should().NotBeNull();
        }
        finally {
            TryDelete(path);
        }
    }

    private static void TryDelete(string path) {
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
