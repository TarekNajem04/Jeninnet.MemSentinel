//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Testing;

/// <summary>
/// Describes an object that survived a full collection round while being weakly tracked.
/// </summary>
/// <remarks>
/// Only metadata is kept: the probe never holds a strong reference to the tracked object,
/// otherwise it would create the leak it is supposed to detect.
/// </remarks>
public sealed class LeakedObject {
    internal LeakedObject(string typeName, string? tag, int survivedCollections) {
        if(string.IsNullOrWhiteSpace(typeName)) {
            throw new ArgumentException("Type name is required.", nameof(typeName));
        }

        if(survivedCollections < 0) {
            throw new ArgumentOutOfRangeException(nameof(survivedCollections), survivedCollections, "Survived collections must be zero or greater.");
        }

        TypeName = typeName;
        Tag = tag;
        SurvivedCollections = survivedCollections;
    }

    /// <summary>
    /// Gets the runtime type name of the surviving object.
    /// </summary>
    public string TypeName { get; }

    /// <summary>
    /// Gets the optional diagnostic tag supplied when the object was tracked.
    /// </summary>
    public string? Tag { get; }

    /// <summary>
    /// Gets the number of Gen2 collections survived since the object was tracked.
    /// </summary>
    public int SurvivedCollections { get; }

    internal string Key => TypeName + "\u0000" + (Tag ?? string.Empty);
}
