//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Sinks;

/// <summary>
/// Writes memory alerts as JSON lines to a text writer.
/// </summary>
/// <remarks>
/// Initializes a new instance of the <see cref="JsonAlertSink"/> class.
/// </remarks>
/// <param name="writer">The output writer. When <see langword="null"/>, <see cref="Console.Out"/> is used.</param>
public sealed class JsonAlertSink(TextWriter? writer = null) : IAlertSink {
    private readonly TextWriter _writer = writer ?? Console.Out;
#if NET9_0_OR_GREATER
    private readonly Lock _sync = new();
#else
    private readonly object _sync = new();
#endif
    /// <inheritdoc />
    public void Publish(MemoryAlert alert) {
        if(alert is null) {
            throw new ArgumentNullException(nameof(alert));
        }

        var json = Format(alert);
        try {
            lock(_sync) {
                _writer.WriteLine(json);
            }
        }
        catch(ObjectDisposedException) {
            // Output writer is unavailable; sink failures must not break the watchdog.
        }
        catch(IOException) {
            // Output writer is unavailable; sink failures must not break the watchdog.
        }
    }

    internal static string Format(MemoryAlert alert) {
        var sb = new StringBuilder(256);
        sb.Append('{');
        AppendStringProperty(sb, "timestamp", alert.Timestamp.ToString("O", CultureInfo.InvariantCulture), first: true);
        AppendStringProperty(sb, "severity", alert.Severity.ToString(), first: false);
        AppendStringProperty(sb, "category", alert.Category.ToString(), first: false);
        AppendStringProperty(sb, "targetName", alert.TargetName, first: false);
        AppendStringProperty(sb, "description", alert.Description, first: false);
        AppendNullableStringProperty(sb, "retentionPath", alert.RetentionPath, first: false);
        sb.Append('}');
        return sb.ToString();
    }

    private static void AppendStringProperty(StringBuilder sb, string name, string value, bool first) {
        if(!first) {
            sb.Append(',');
        }

        JsonText.AppendQuoted(sb, name);
        sb.Append(':');
        JsonText.AppendQuoted(sb, value);
    }

    private static void AppendNullableStringProperty(StringBuilder sb, string name, string? value, bool first) {
        if(!first) {
            sb.Append(',');
        }

        JsonText.AppendQuoted(sb, name);
        sb.Append(':');
        if(value is null) {
            sb.Append("null");
        } else {
            JsonText.AppendQuoted(sb, value);
        }
    }
}
