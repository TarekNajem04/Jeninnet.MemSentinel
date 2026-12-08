//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Models;

/// <summary>
/// Represents an immutable memory-leak alert produced by the watchdog engine.
/// </summary>
/// <remarks>
/// Initializes a new instance of the <see cref="MemoryAlert"/> class.
/// </remarks>
/// <param name="timestamp">The UTC timestamp when the alert was produced.</param>
/// <param name="severity">The alert severity.</param>
/// <param name="category">The leak category.</param>
/// <param name="targetName">The tracked target name or type name.</param>
/// <param name="description">A human-readable description of the detected issue.</param>
/// <param name="retentionPath">An optional retention path from the target to a GC root.</param>
/// <exception cref="ArgumentNullException"><paramref name="targetName"/> or <paramref name="description"/> is <see langword="null"/>.</exception>
public sealed class MemoryAlert(
    DateTimeOffset timestamp,
    LeakSeverity severity,
    LeakCategory category,
    string targetName,
    string description,
    string? retentionPath = null) {

    /// <summary>
    /// Gets the UTC timestamp when the alert was produced.
    /// </summary>
    public DateTimeOffset Timestamp { get; } = timestamp;

    /// <summary>
    /// Gets the alert severity.
    /// </summary>
    public LeakSeverity Severity { get; } = severity;

    /// <summary>
    /// Gets the leak category.
    /// </summary>
    public LeakCategory Category { get; } = category;

    /// <summary>
    /// Gets the tracked target name or type name.
    /// </summary>
    public string TargetName { get; } = targetName ?? throw new ArgumentNullException(nameof(targetName));

    /// <summary>
    /// Gets a human-readable description of the detected issue.
    /// </summary>
    public string Description { get; } = description ?? throw new ArgumentNullException(nameof(description));

    /// <summary>
    /// Gets the optional retention path from the target to a GC root.
    /// </summary>
    public string? RetentionPath { get; } = retentionPath;
}
