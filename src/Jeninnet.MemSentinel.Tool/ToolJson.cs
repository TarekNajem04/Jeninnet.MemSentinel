//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Tool;

/// <summary>
/// Shared JSON options for machine-readable output and snapshot files.
/// </summary>
internal static class ToolJson {
    /// <summary>
    /// Gets the shared serializer options: camelCase names, indented for humans, tolerant reads.
    /// </summary>
    public static JsonSerializerOptions Options { get; } = new JsonSerializerOptions {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
    };

    /// <summary>
    /// Serializes a value to indented camelCase JSON.
    /// </summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="value">The value to serialize.</param>
    /// <returns>The JSON document.</returns>
    public static string Serialize<T>(T value) => System.Text.Json.JsonSerializer.Serialize(value, Options);

    /// <summary>
    /// Deserializes a JSON document, tolerating property-name casing.
    /// </summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="json">The JSON document.</param>
    /// <returns>The value, or <see langword="null"/> when the document is empty.</returns>
    public static T? Deserialize<T>(string json) => System.Text.Json.JsonSerializer.Deserialize<T>(json, Options);
}
