//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Diagnostics.ClrMD.Classification;

/// <summary>
/// Runs multiple classifiers and selects the highest-confidence match.
/// </summary>
public sealed class CompositeRetentionPathClassifier : IRetentionPathClassifier {
    /// <summary>
    /// Initializes a new instance of the <see cref="CompositeRetentionPathClassifier"/> class.
    /// </summary>
    /// <param name="classifiers">The classifiers to run.</param>
    /// <exception cref="ArgumentNullException"><paramref name="classifiers"/> is <see langword="null"/>.</exception>
    public CompositeRetentionPathClassifier(IReadOnlyList<IRetentionPathClassifier> classifiers) {
        ArgumentNullException.ThrowIfNull(classifiers);
        Classifiers = classifiers;
    }

    /// <inheritdoc />
    public string Name => "Composite";

    /// <summary>
    /// Gets the configured classifiers.
    /// </summary>
    public IReadOnlyList<IRetentionPathClassifier> Classifiers { get; }

    /// <summary>
    /// Creates the default classifier set.
    /// </summary>
    /// <returns>A composite classifier with built-in classifiers.</returns>
    public static CompositeRetentionPathClassifier CreateDefault() => new([
            new EventHandlerLeakClassifier(),
            new ClosureCaptureLeakClassifier(),
            new AsyncStateMachineLeakClassifier(),
            new StaticCollectionLeakClassifier(),
        ]);

    /// <inheritdoc />
    public LeakClassification? Classify(RetentionPath path) {
        ArgumentNullException.ThrowIfNull(path);

        LeakClassification? best = null;
        for(var i = 0; i < Classifiers.Count; i++) {
            var candidate = Classifiers[i].Classify(path);
            if(candidate is null) {
                continue;
            }

            if(!double.IsFinite(candidate.Confidence) || candidate.Confidence is < 0 or > 1) {
                throw new InvalidOperationException($"Classifier '{Classifiers[i].Name}' returned an invalid confidence value.");
            }

            if(best is null || candidate.Confidence > best.Confidence) {
                best = candidate;
            }
        }

        return best;
    }

    /// <summary>
    /// Enriches an alert with a retention-path classification.
    /// </summary>
    /// <param name="alert">The original alert.</param>
    /// <param name="path">The retention path.</param>
    /// <param name="classifier">The classifier to use; defaults to the built-in set.</param>
    /// <returns>An enriched alert.</returns>
    public static EnrichedMemoryAlert Enrich(MemoryAlert alert, RetentionPath? path, IRetentionPathClassifier? classifier = null) {
        ArgumentNullException.ThrowIfNull(alert);

        if(path is null) {
            return new EnrichedMemoryAlert(alert, null, null);
        }

        var selected = classifier ?? CreateDefault();
        var classification = selected.Classify(path);
        return new EnrichedMemoryAlert(alert, path, classification);
    }
}
