//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Tracking;

/// <summary>
/// Represents a tracked object registration.
/// </summary>
public sealed class TrackedObjectEntry {
    /// <summary>
    /// Initializes a new instance of the <see cref="TrackedObjectEntry"/> class.
    /// </summary>
    /// <param name="reference">The weak reference to the tracked object.</param>
    /// <param name="typeName">The tracked object type name.</param>
    /// <param name="tag">An optional diagnostic tag.</param>
    /// <param name="registeredAt">The UTC registration timestamp.</param>
    /// <param name="maxSurvivedGen2Collections">The maximum allowed Gen2 survivals before alerting.</param>
    /// <param name="initialGen2Count">The Gen2 collection count observed at registration.</param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="reference"/> or <paramref name="typeName"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="maxSurvivedGen2Collections"/> is less than or equal to zero.
    /// </exception>
    public TrackedObjectEntry(
        WeakReference<object> reference,
        string typeName,
        string? tag,
        DateTimeOffset registeredAt,
        int maxSurvivedGen2Collections,
        int initialGen2Count) {
        if(reference is null) {
            throw new ArgumentNullException(nameof(reference));
        }

        if(typeName is null) {
            throw new ArgumentNullException(nameof(typeName));
        }

        if(maxSurvivedGen2Collections <= 0) {
            throw new ArgumentOutOfRangeException(nameof(maxSurvivedGen2Collections), maxSurvivedGen2Collections, "Max survived Gen2 collections must be greater than zero.");
        }

        Reference = reference;
        TypeName = typeName;
        Tag = tag;
        RegisteredAt = registeredAt;
        MaxSurvivedGen2Collections = maxSurvivedGen2Collections;
        InitialGen2Count = initialGen2Count;
    }

    /// <summary>
    /// Gets the weak reference to the tracked object.
    /// </summary>
    public WeakReference<object> Reference { get; }

    /// <summary>
    /// Gets the tracked object type name.
    /// </summary>
    public string TypeName { get; }

    /// <summary>
    /// Gets the optional diagnostic tag.
    /// </summary>
    public string? Tag { get; }

    /// <summary>
    /// Gets the UTC registration timestamp.
    /// </summary>
    public DateTimeOffset RegisteredAt { get; }

    /// <summary>
    /// Gets the maximum allowed Gen2 survivals before alerting.
    /// </summary>
    public int MaxSurvivedGen2Collections { get; }

    /// <summary>
    /// Gets the Gen2 collection count observed at registration.
    /// </summary>
    public int InitialGen2Count { get; }
}
