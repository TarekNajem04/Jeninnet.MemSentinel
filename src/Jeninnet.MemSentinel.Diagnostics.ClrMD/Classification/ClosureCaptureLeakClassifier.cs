//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Diagnostics.ClrMD.Classification;

/// <summary>
/// Classifies leaks caused by closure/display-class captures.
/// </summary>
public sealed class ClosureCaptureLeakClassifier : IRetentionPathClassifier {
    /// <inheritdoc />
    public string Name => "ClosureCapture";

    /// <inheritdoc />
    public LeakClassification? Classify(RetentionPath path) {
        ArgumentNullException.ThrowIfNull(path);

        for(var i = 0; i < path.Segments.Count; i++) {
            var description = path.Segments[i].Description;
            if(description.Contains("DisplayClass", StringComparison.Ordinal) ||
                description.Contains("+<>c", StringComparison.Ordinal)) {
                return new LeakClassification(
                    LeakCategory.ClosureCapture,
                    0.95,
                    "Retention path contains a compiler-generated DisplayClass/closure type, indicating captured-variable retention.",
                    Name);
            }
        }

        return null;
    }
}
