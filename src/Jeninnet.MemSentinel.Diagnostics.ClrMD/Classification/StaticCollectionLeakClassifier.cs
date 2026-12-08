//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Diagnostics.ClrMD.Classification;

/// <summary>
/// Classifies leaks caused by static collection roots retaining objects.
/// </summary>
public sealed class StaticCollectionLeakClassifier : IRetentionPathClassifier {
    private static readonly string[] _collectionTokens = [
        "Dictionary",
        "List`",
        "HashSet`",
        "ConcurrentDictionary",
        "ConcurrentBag",
        "ObservableCollection",
        "Collection`",
        "Queue`",
        "Stack`",
        "Hashtable",
        "ArrayList"
    ];

    /// <inheritdoc />
    public string Name => "StaticCollection";

    /// <inheritdoc />
    public LeakClassification? Classify(RetentionPath path) {
        ArgumentNullException.ThrowIfNull(path);
        if(path.Segments.Count == 0) {
            return null;
        }

        var hasStaticRoot = IsStaticRoot(path.Segments[0].Description);
        if(!hasStaticRoot) {
            return null;
        }

        if(HasCollectionSegment(path)) {
            return new LeakClassification(
                LeakCategory.StaticCollectionGrowth,
                0.85,
                "Retention path starts at a static root and passes through a collection type, indicating a static collection leak.",
                Name);
        }

        return null;
    }

    private static bool IsStaticRoot(string description) => description.StartsWith("Static Field", StringComparison.Ordinal) ||
               description.StartsWith("Static field", StringComparison.Ordinal) ||
               description.StartsWith("StaticVar", StringComparison.Ordinal) ||
               description.StartsWith("ThreadStatic", StringComparison.Ordinal);

    private static bool HasCollectionSegment(RetentionPath path) {
        for(var i = 0; i < path.Segments.Count; i++) {
            var description = path.Segments[i].Description;
            for(var j = 0; j < _collectionTokens.Length; j++) {
                if(description.Contains(_collectionTokens[j], StringComparison.Ordinal)) {
                    return true;
                }
            }
        }

        return false;
    }
}
