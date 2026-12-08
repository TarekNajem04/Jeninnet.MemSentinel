//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Solution Repository: https://github.com/TarekNajem04/Jeninnet.MemSentinel
// Licensed under the MIT License.
//
namespace Jeninnet.MemSentinel.Core.Sinks;

/// <summary>
/// Shared JSON string escaping for the JSON and webhook sinks.
/// </summary>
/// <remarks>
/// One implementation keeps both sinks producing valid JSON with the same escaping rules
/// (quote, backslash, the short control escapes, and \uXXXX for the remaining control characters).
/// </remarks>
internal static class JsonText {
    /// <summary>
    /// Appends a quoted, escaped JSON string.
    /// </summary>
    /// <param name="builder">The destination builder.</param>
    /// <param name="value">The string value.</param>
    public static void AppendQuoted(StringBuilder builder, string value) {
        if(value is null) {
            throw new ArgumentNullException(nameof(value));
        }

        builder.Append('"');
        AppendEscaped(builder, value);
        builder.Append('"');
    }

    /// <summary>
    /// Appends an escaped JSON string body without surrounding quotes.
    /// </summary>
    /// <param name="builder">The destination builder.</param>
    /// <param name="value">The string value.</param>
    public static void AppendEscaped(StringBuilder builder, string value) {
        if(builder is null) {
            throw new ArgumentNullException(nameof(builder));
        }

        if(value is null) {
            throw new ArgumentNullException(nameof(value));
        }

        for(var i = 0; i < value.Length; i++) {
            var c = value[i];
            switch(c) {
                case '"':
                    builder.Append("\\\"");
                    break;
                case '\\':
                    builder.Append("\\\\");
                    break;
                case '\n':
                    builder.Append("\\n");
                    break;
                case '\r':
                    builder.Append("\\r");
                    break;
                case '\t':
                    builder.Append("\\t");
                    break;
                default:
                    if(char.IsControl(c)) {
                        builder.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                    } else {
                        builder.Append(c);
                    }

                    break;
            }
        }
    }
}
