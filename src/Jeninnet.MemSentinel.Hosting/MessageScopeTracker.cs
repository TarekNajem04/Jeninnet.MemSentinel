//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Hosting;

/// <summary>
/// Creates per-message memory scopes for consumer workloads.
/// </summary>
/// <remarks>
/// Initializes a new instance of the <see cref="MessageScopeTracker"/> class.
/// </remarks>
/// <param name="sink">Alert sink.</param>
/// <exception cref="ArgumentNullException"><paramref name="sink"/> is <see langword="null"/>.</exception>
public sealed class MessageScopeTracker(IAlertSink sink) {
    private readonly IAlertSink _sink = sink ?? throw new ArgumentNullException(nameof(sink));

    /// <summary>
    /// Begins a memory measurement scope.
    /// </summary>
    /// <param name="name">Scope name.</param>
    /// <param name="thresholdBytes">Delta threshold in bytes.</param>
    /// <returns>A disposable scope.</returns>
    /// <exception cref="ArgumentException"><paramref name="name"/> is null or whitespace.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="thresholdBytes"/> is zero or negative.</exception>
    public MessageMemoryScope BeginScope(string name, long thresholdBytes = 1024 * 1024) => new(_sink, name, thresholdBytes);
}
