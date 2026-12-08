//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Diagnostics.ClrMD.Classification;

/// <summary>
/// Classifies a retention path into a leak diagnosis.
/// </summary>
public interface IRetentionPathClassifier {
    /// <summary>
    /// Gets the classifier name.
    /// </summary>
    string Name { get; }

    /// <summary>
    /// Attempts to classify a retention path.
    /// </summary>
    /// <param name="path">The retention path.</param>
    /// <returns>A classification when the pattern matches; otherwise <see langword="null"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="path"/> is <see langword="null"/>.</exception>
    LeakClassification? Classify(RetentionPath path);
}
