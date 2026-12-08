//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Diagnostics.ClrMD.Classification;

/// <summary>
/// Classifies leaks caused by async state machine retention.
/// </summary>
public sealed class AsyncStateMachineLeakClassifier : IRetentionPathClassifier {
    /// <inheritdoc />
    public string Name => "AsyncStateMachine";

    /// <inheritdoc />
    public LeakClassification? Classify(RetentionPath path) {
        ArgumentNullException.ThrowIfNull(path);

        for(var i = 0; i < path.Segments.Count; i++) {
            var description = path.Segments[i].Description;
            if(description.Contains("AsyncStateMachine", StringComparison.Ordinal) ||
                (description.Contains("+<", StringComparison.Ordinal) && description.Contains(">d__", StringComparison.Ordinal))) {
                return new LeakClassification(
                    LeakCategory.ClosureCapture,
                    0.90,
                    "Retention path contains an async state machine type, indicating an awaited/captured async operation is retaining the object.",
                    Name);
            }
        }

        return null;
    }
}
