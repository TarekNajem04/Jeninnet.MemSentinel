//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Sinks;

/// <summary>
/// Writes memory alerts as human-readable lines to a text writer.
/// </summary>
/// <remarks>
/// Initializes a new instance of the <see cref="ConsoleAlertSink"/> class.
/// </remarks>
/// <param name="writer">The output writer. When <see langword="null"/>, <see cref="Console.Error"/> is used.</param>
public sealed class ConsoleAlertSink(TextWriter? writer = null) : IAlertSink {
    private readonly TextWriter _writer = writer ?? Console.Error;

    /// <inheritdoc />
    public void Publish(MemoryAlert alert) {
        if(alert is null) {
            throw new ArgumentNullException(nameof(alert));
        }

        var line = Format(alert);
        try {
            _writer.WriteLine(line);
        }
        catch(ObjectDisposedException) {
            // Output writer is unavailable; sink failures must not break the watchdog.
        }
        catch(IOException) {
            // Output writer is unavailable; sink failures must not break the watchdog.
        }
    }

    internal static string Format(MemoryAlert alert) => $"[MemSentinel][{alert.Severity}][{alert.Category}] {alert.Timestamp:O} target={alert.TargetName} desc=\"{alert.Description}\" retention={alert.RetentionPath ?? "none"}";
}
