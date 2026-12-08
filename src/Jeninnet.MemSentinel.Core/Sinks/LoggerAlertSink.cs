//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Sinks;

/// <summary>
/// Writes memory alerts to an <see cref="ILogger"/>.
/// </summary>
public sealed class LoggerAlertSink : IAlertSink {
    private static readonly Action<ILogger, string, LeakSeverity, LeakCategory, string, string, string?, Exception?> _logAlertAction =
        LoggerMessage.Define<string, LeakSeverity, LeakCategory, string, string, string?>(
            LogLevel.Warning,
            new EventId(1001, "MemSentinelAlert"),
            "MemSentinel alert: {TargetName} severity={Severity} category={Category} timestamp={Timestamp} description={Description} retentionPath={RetentionPath}");

    private readonly ILogger _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="LoggerAlertSink"/> class.
    /// </summary>
    /// <param name="logger">The logger to write alerts to.</param>
    /// <exception cref="ArgumentNullException"><paramref name="logger"/> is <see langword="null"/>.</exception>
    public LoggerAlertSink(ILogger logger) {
        if(logger is null) {
            throw new ArgumentNullException(nameof(logger));
        }

        _logger = logger;
    }

    /// <inheritdoc />
    public void Publish(MemoryAlert alert) {
        if(alert is null) {
            throw new ArgumentNullException(nameof(alert));
        }

        try {
            _logAlertAction(
                _logger,
                alert.TargetName,
                alert.Severity,
                alert.Category,
                alert.Timestamp.ToString("O"),
                alert.Description,
                alert.RetentionPath,
                null);
        }
#pragma warning disable CA1031, RCS1075 // Logging failures must not break the watchdog.
        catch(Exception) {
            // Intentionally swallowed: sink isolation is a constitutional invariant.
        }
#pragma warning restore CA1031, RCS1075
    }
}
