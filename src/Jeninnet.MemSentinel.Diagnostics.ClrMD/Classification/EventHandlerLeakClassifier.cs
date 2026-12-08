//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Diagnostics.ClrMD.Classification;

/// <summary>
/// Classifies leaks caused by event handler/delegate retention.
/// </summary>
public sealed class EventHandlerLeakClassifier : IRetentionPathClassifier {
    /// <inheritdoc />
    public string Name => "EventHandler";

    /// <inheritdoc />
    public LeakClassification? Classify(RetentionPath path) {
        ArgumentNullException.ThrowIfNull(path);

        for(var i = 0; i < path.Segments.Count; i++) {
            var description = path.Segments[i].Description;
            if(description.Contains("EventHandler", StringComparison.Ordinal) ||
                description.Contains("MulticastDelegate", StringComparison.Ordinal) ||
                description.EndsWith("Delegate", StringComparison.Ordinal)) {
                return new LeakClassification(
                    LeakCategory.EventSubscription,
                    0.90,
                    "Retention path contains an event handler/delegate segment, indicating a likely unsubscribed event handler.",
                    Name);
            }
        }

        return null;
    }
}
