//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Diagnostics.ClrMD;

/// <summary>
/// Represents a read-only ClrMD snapshot session attached to a process.
/// </summary>
public sealed class ClrMdSnapshot : IDisposable {
    private readonly DataTarget _dataTarget;

    private ClrMdSnapshot(DataTarget dataTarget, ClrRuntime runtime) {
        _dataTarget = dataTarget;
        Runtime = runtime;
    }

    /// <summary>
    /// Gets the CLR runtime for the snapshot.
    /// </summary>
    public ClrRuntime Runtime { get; }

    /// <summary>
    /// Gets the CLR version string.
    /// </summary>
    public string RuntimeVersion => Runtime.ClrInfo.Version.ToString();

    /// <summary>
    /// Creates a snapshot of the current process.
    /// </summary>
    /// <returns>A snapshot session.</returns>
    public static ClrMdSnapshot CreateForCurrentProcess() => CreateForProcess(Environment.ProcessId);

    /// <summary>
    /// Creates a read-only snapshot of a process.
    /// </summary>
    /// <param name="processId">The target process ID.</param>
    /// <returns>A snapshot session.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The process ID is invalid.</exception>
    /// <exception cref="InvalidOperationException">No CLR runtime was found in the target process.</exception>
    public static ClrMdSnapshot CreateForProcess(int processId) {
        if(processId <= 0) {
            throw new ArgumentOutOfRangeException(nameof(processId), processId, "Process ID must be greater than zero.");
        }

        DataTarget? dataTarget = null;
        try {
            dataTarget = DataTarget.CreateSnapshotAndAttach(processId);
            if(dataTarget.ClrVersions.Length == 0) {
                throw new InvalidOperationException("No CLR runtime was found in the target process.");
            }

            var runtime = dataTarget.ClrVersions[0].CreateRuntime();
            var snapshot = new ClrMdSnapshot(dataTarget, runtime);
            dataTarget = null;
            return snapshot;
        }
        finally {
            dataTarget?.Dispose();
        }
    }

    /// <summary>
    /// Tries to create a read-only snapshot of a process.
    /// </summary>
    /// <param name="processId">The target process ID.</param>
    /// <param name="snapshot">The snapshot session when successful.</param>
    /// <param name="error">The error message when unsuccessful.</param>
    /// <returns><see langword="true"/> when a snapshot was created; otherwise <see langword="false"/>.</returns>
    public static bool TryCreateForProcess(int processId, out ClrMdSnapshot? snapshot, out string? error) {
        try {
            snapshot = CreateForProcess(processId);
            error = null;
            return true;
        }
        catch(OperationCanceledException) {
            snapshot = null;
            error = "Snapshot creation was canceled.";
            return false;
        }
#pragma warning disable CA1031 // API boundary: snapshot attach must not crash host.
        catch(Exception ex) {
            snapshot = null;
            error = ex.Message;
            return false;
        }
#pragma warning restore CA1031
    }

    /// <summary>
    /// Opens a read-only snapshot from an external crash-dump file.
    /// </summary>
    /// <param name="dumpPath">The full path of the <c>.dmp</c> file.</param>
    /// <returns>A snapshot session over the dump.</returns>
    /// <exception cref="ArgumentException"><paramref name="dumpPath"/> is null, empty, or whitespace.</exception>
    /// <exception cref="InvalidOperationException">No CLR runtime was found in the dump file.</exception>
    /// <remarks>
    /// Windows minidumps and Linux core dumps written by the runtime (for example with
    /// <c>dotnet-dump</c> or <c>DiagnosticsClient.WriteDump</c>) both open here when they carry
    /// the DAC and heap memory. The <c>memsentinel analyze</c> verb opens dumps through
    /// <see cref="DumpRetentionAnalyzer"/> instead of calling this directly.
    /// </remarks>
    public static ClrMdSnapshot CreateForDumpFile(string dumpPath) {
        if(string.IsNullOrWhiteSpace(dumpPath)) {
            throw new ArgumentException("Dump file path is required.", nameof(dumpPath));
        }

        DataTarget? dataTarget = null;
        try {
            dataTarget = DataTarget.LoadDump(dumpPath);
            if(dataTarget.ClrVersions.Length == 0) {
                throw new InvalidOperationException("No CLR runtime was found in the dump file.");
            }

            var runtime = dataTarget.ClrVersions[0].CreateRuntime();
            var snapshot = new ClrMdSnapshot(dataTarget, runtime);
            dataTarget = null;
            return snapshot;
        }
        finally {
            dataTarget?.Dispose();
        }
    }

    /// <summary>
    /// Tries to open a read-only snapshot from an external crash-dump file.
    /// </summary>
    /// <param name="dumpPath">The full path of the <c>.dmp</c> file.</param>
    /// <param name="snapshot">The snapshot session when successful.</param>
    /// <param name="error">The error message when unsuccessful.</param>
    /// <returns><see langword="true"/> when the dump was opened; otherwise <see langword="false"/>.</returns>
    public static bool TryCreateForDumpFile(string dumpPath, out ClrMdSnapshot? snapshot, out string? error) {
        try {
            snapshot = CreateForDumpFile(dumpPath);
            error = null;
            return true;
        }
        catch(OperationCanceledException) {
            snapshot = null;
            error = "Dump import was canceled.";
            return false;
        }
#pragma warning disable CA1031 // API boundary: dump import must not crash host.
        catch(Exception ex) {
            snapshot = null;
            error = ex.Message;
            return false;
        }
#pragma warning restore CA1031
    }

    /// <inheritdoc />
    public void Dispose() {
        Runtime.Dispose();
        _dataTarget.Dispose();
    }
}
