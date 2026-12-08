//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Diagnostics.ClrMD;

/// <summary>
/// Resolves retention paths on demand using ClrMD snapshots.
/// </summary>
public sealed class ClrMdRetentionResolver : IRetentionPathResolver {
    private readonly Func<int> _processIdProvider;
    private readonly TimeSpan _minInterval;
    private readonly ReverseGraphBuildOptions _graphOptions;
    private readonly RetentionPathFinderOptions _finderOptions;
    private readonly IRetentionPathClassifier _classifier;
    private readonly DominatorOptions _dominatorOptions;
#if NET9_0_OR_GREATER
    private readonly Lock _gate = new();
#else
    private readonly object _gate = new();
#endif
    private DateTimeOffset _lastAnalysisUtc = DateTimeOffset.MinValue;

    /// <summary>
    /// Initializes a new instance of the <see cref="ClrMdRetentionResolver"/> class.
    /// </summary>
    /// <param name="processIdProvider">Provides target process id. Defaults to current process.</param>
    /// <param name="minInterval">Minimum interval between analyses.</param>
    /// <param name="graphOptions">Graph build options.</param>
    /// <param name="finderOptions">Path finder options.</param>
    /// <param name="classifier">Classifier to use. Defaults to built-in classifiers.</param>
    /// <param name="dominatorOptions">Dominator analysis budgets.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="minInterval"/> is negative.</exception>
    public ClrMdRetentionResolver(
        Func<int>? processIdProvider = null,
        TimeSpan? minInterval = null,
        ReverseGraphBuildOptions? graphOptions = null,
        RetentionPathFinderOptions? finderOptions = null,
        IRetentionPathClassifier? classifier = null,
        DominatorOptions? dominatorOptions = null) {
        _processIdProvider = processIdProvider ?? (() => Environment.ProcessId);
        _minInterval = minInterval ?? TimeSpan.FromMinutes(1);
        if(_minInterval < TimeSpan.Zero) {
            throw new ArgumentOutOfRangeException(nameof(minInterval), minInterval, "Minimum interval must be zero or greater.");
        }

        _graphOptions = graphOptions ?? new ReverseGraphBuildOptions();
        _graphOptions.Validate();
        _finderOptions = finderOptions ?? new RetentionPathFinderOptions();
        _finderOptions.Validate();
        _classifier = classifier ?? CompositeRetentionPathClassifier.CreateDefault();
        _dominatorOptions = dominatorOptions ?? new DominatorOptions();
        _dominatorOptions.Validate();
    }

    /// <inheritdoc />
    public string? ResolveRetainingPath(object target) => ResolveRetainingPath(target, CancellationToken.None);

    /// <summary>
    /// Resolves a retention path for a target object on explicit request.
    /// </summary>
    /// <param name="target">The target object.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A rendered retention path and diagnosis, or <see langword="null"/> when unavailable/rate-limited.</returns>
    public string? ResolveRetainingPath(object target, CancellationToken cancellationToken) {
        ArgumentNullException.ThrowIfNull(target);
        cancellationToken.ThrowIfCancellationRequested();

        if(!TryBeginAnalysis()) {
            return null;
        }

        try {
            var typeName = target.GetType().FullName ?? target.GetType().Name;
            var processId = _processIdProvider();

            using var snapshot = ClrMdSnapshot.CreateForProcess(processId);
            cancellationToken.ThrowIfCancellationRequested();

            return RetentionReportBuilder.BuildReport(
                snapshot.Runtime.Heap, typeName, _graphOptions, _finderOptions, _classifier, _dominatorOptions, cancellationToken);
        }
        catch(OperationCanceledException) {
            throw;
        }
#pragma warning disable CA1031 // Resolver must never throw into host application.
        catch(Exception) {
            return null;
        }
#pragma warning restore CA1031
    }

    private bool TryBeginAnalysis() {
        lock(_gate) {
            var now = DateTimeOffset.UtcNow;
            if(now - _lastAnalysisUtc < _minInterval) {
                return false;
            }

            _lastAnalysisUtc = now;
            return true;
        }
    }
}
