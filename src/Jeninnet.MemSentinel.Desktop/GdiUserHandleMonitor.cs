//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Desktop;

/// <summary>
/// Monitors GDI and USER handle growth for the current process.
/// </summary>
/// <remarks>
/// Initializes a new instance of the <see cref="GdiUserHandleMonitor"/> class.
/// </remarks>
/// <param name="sink">Alert sink.</param>
/// <exception cref="ArgumentNullException"><paramref name="sink"/> is <see langword="null"/>.</exception>
public sealed partial class GdiUserHandleMonitor(IAlertSink sink) {
    private readonly IAlertSink _sink = sink ?? throw new ArgumentNullException(nameof(sink));

    /// <summary>
    /// Gets current GDI handle count.
    /// </summary>
    /// <returns>Handle count.</returns>
    public static int GetGdiHandleCount() {
        using var process = Process.GetCurrentProcess();
        return GetGuiResources(process.Handle, 0);
    }

    /// <summary>
    /// Gets current USER handle count.
    /// </summary>
    /// <returns>Handle count.</returns>
    public static int GetUserHandleCount() {
        using var process = Process.GetCurrentProcess();
        return GetGuiResources(process.Handle, 1);
    }

    /// <summary>
    /// Compares handle counts against a baseline and reports growth.
    /// </summary>
    /// <param name="baselineGdi">Baseline GDI count.</param>
    /// <param name="baselineUser">Baseline USER count.</param>
    /// <param name="threshold">Allowed growth threshold.</param>
    public void CheckGrowth(int baselineGdi, int baselineUser, int threshold = 50) {
        var gdi = GetGdiHandleCount();
        var user = GetUserHandleCount();
        var gdiDelta = gdi - baselineGdi;
        var userDelta = user - baselineUser;

        if(gdiDelta >= threshold) {
            _sink.Publish(new MemoryAlert(
                DateTimeOffset.UtcNow,
                LeakSeverity.Warning,
                LeakCategory.UnmanagedMemoryGrowth,
                "GDI handles",
                "GDI handle count grew by " + gdiDelta + " (baseline " + baselineGdi + ", current " + gdi + ")."));
        }

        if(userDelta >= threshold) {
            _sink.Publish(new MemoryAlert(
                DateTimeOffset.UtcNow,
                LeakSeverity.Warning,
                LeakCategory.UnmanagedMemoryGrowth,
                "USER handles",
                "USER handle count grew by " + userDelta + " (baseline " + baselineUser + ", current " + user + ")."));
        }
    }

    [LibraryImport("user32.dll", SetLastError = true)]
    private static partial int GetGuiResources(nint hProcess, int uiFlags);
}
