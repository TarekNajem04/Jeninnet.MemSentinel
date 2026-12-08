//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Tool;

/// <summary>
/// Loads and saves versioned heap snapshot files.
/// </summary>
public static class SnapshotStore {
    /// <summary>
    /// Saves a snapshot with types sorted by name so files are deterministic.
    /// </summary>
    /// <param name="path">The destination file path.</param>
    /// <param name="snapshot">The snapshot to save.</param>
    /// <param name="error">The failure reason on error.</param>
    /// <returns><see langword="true"/> on success; otherwise <see langword="false"/> with an error.</returns>
    public static bool TrySave(string path, HeapSnapshot snapshot, out string? error) {
        error = null;
        if(string.IsNullOrWhiteSpace(path)) {
            error = "Snapshot output path is required.";
            return false;
        }

        if(snapshot is null) {
            error = "Snapshot is required.";
            return false;
        }

        try {
            snapshot.FormatVersion = SnapshotFormat.Version;
            snapshot.Types.Sort(static (left, right) => string.CompareOrdinal(left?.Type, right?.Type));
            File.WriteAllText(path, ToolJson.Serialize(snapshot));
            return true;
        }
#pragma warning disable CA1031 // Snapshot IO must degrade to a CLI usage error, never throw.
        catch(Exception ex) {
            error = "Unable to write snapshot '" + path + "': " + ex.Message;
            return false;
        }
#pragma warning restore CA1031
    }

    /// <summary>
    /// Loads and validates a snapshot file.
    /// </summary>
    /// <param name="path">The snapshot file path.</param>
    /// <param name="snapshot">The loaded snapshot on success.</param>
    /// <param name="error">The failure reason on error.</param>
    /// <returns><see langword="true"/> when the file holds a valid snapshot.</returns>
    public static bool TryLoad(string path, out HeapSnapshot? snapshot, out string? error) {
        snapshot = null;
        error = null;
        if(string.IsNullOrWhiteSpace(path)) {
            error = "Snapshot path is required.";
            return false;
        }

        string json;
        try {
            json = File.ReadAllText(path);
        }
#pragma warning disable CA1031 // Snapshot IO must degrade to a CLI usage error, never throw.
        catch(Exception ex) {
            error = "Unable to read snapshot '" + path + "': " + ex.Message;
            return false;
        }
#pragma warning restore CA1031

        HeapSnapshot? parsed;
        try {
            parsed = ToolJson.Deserialize<HeapSnapshot>(json);
        }
#pragma warning disable CA1031 // Corrupt snapshots are a usage error, never a host throw.
        catch(Exception ex) {
            error = "Unable to parse snapshot '" + path + "': " + ex.Message;
            return false;
        }
#pragma warning restore CA1031

        if(parsed is null) {
            error = "Snapshot '" + path + "' is empty.";
            return false;
        }

        error = Validate(parsed);
        if(error is not null) {
            return false;
        }

        parsed.Types.Sort(static (left, right) => string.CompareOrdinal(left?.Type, right?.Type));
        snapshot = parsed;
        return true;
    }

    private static string? Validate(HeapSnapshot snapshot) {
        if(snapshot.FormatVersion != SnapshotFormat.Version) {
            return "Unsupported snapshot format version " + snapshot.FormatVersion.ToString(System.Globalization.CultureInfo.InvariantCulture)
                + "; this tool reads version " + SnapshotFormat.Version.ToString(System.Globalization.CultureInfo.InvariantCulture) + ".";
        }

        if(string.IsNullOrWhiteSpace(snapshot.OptionsHash)) {
            return "Snapshot options hash is required.";
        }

        if(snapshot.Types is null) {
            return "Snapshot types are required.";
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach(var entry in snapshot.Types) {
            if(entry is null || string.IsNullOrWhiteSpace(entry.Type)) {
                return "Snapshot type names must not be null, empty, or whitespace.";
            }

            if(!seen.Add(entry.Type)) {
                return "Snapshot contains duplicate type '" + entry.Type + "'.";
            }

            if(entry.InstanceCount < 0 || entry.ShallowBytes < 0 || entry.RetainedBytes < 0) {
                return "Snapshot counts and byte totals for '" + entry.Type + "' must be zero or greater.";
            }
        }

        return null;
    }
}
