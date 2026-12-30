// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Text;
using System.Text.Json;

namespace HyperPresentation.App.Description;

/// <summary>Tells the parts of an app description's JSON apart.</summary>
internal static class AppJsonTokens
{
    /// <summary>Reads what an object or array holds, to its end.</summary>
    /// <param name="reader">The reader, on the opening token.</param>
    /// <param name="places">Turns byte places into characters.</param>
    /// <param name="into">The object or array.</param>
    internal static void Contents(ref Utf8JsonReader reader, Places places, AppJson into)
    {
        // A file that ends inside the value makes the reader throw rather than stop, so every read finds a token.
        for (_ = reader.Read(); reader.TokenType is not (JsonTokenType.EndObject or JsonTokenType.EndArray); _ = reader.Read())
        {
            var name = string.Empty;
            if (reader.TokenType == JsonTokenType.PropertyName)
            {
                name = StringOf(ref reader);
                _ = reader.Read();
            }

            into.Items.Add(new(name, AppJson.Value(ref reader, places)));
        }
    }

    /// <summary>Gets the kind of value a token starts.</summary>
    /// <param name="token">The token.</param>
    /// <returns>The kind.</returns>
    internal static JsonValueKind KindOf(JsonTokenType token) => token switch
    {
        JsonTokenType.StartObject => JsonValueKind.Object,
        JsonTokenType.StartArray => JsonValueKind.Array,
        JsonTokenType.String => JsonValueKind.String,
        JsonTokenType.Number => JsonValueKind.Number,
        JsonTokenType.True => JsonValueKind.True,
        JsonTokenType.False => JsonValueKind.False,
        _ => JsonValueKind.Null,
    };

    /// <summary>Gets the text a string or number token holds.</summary>
    /// <param name="reader">The reader.</param>
    /// <returns>The text, or empty for any other token.</returns>
    internal static string TextOf(ref Utf8JsonReader reader) => reader.TokenType switch
    {
        JsonTokenType.String => StringOf(ref reader),
        JsonTokenType.Number => NumberOf(ref reader),
        _ => string.Empty,
    };

    /// <summary>Gets a number token as it is written.</summary>
    /// <param name="reader">The reader, at a number.</param>
    /// <returns>The text.</returns>
    internal static string NumberOf(ref Utf8JsonReader reader)
    {
        var digits = reader.ValueSpan.ToArray();
        return Encoding.UTF8.GetString(digits);
    }

    /// <summary>Decodes a property name or string value.</summary>
    /// <param name="reader">The reader at the string or property name.</param>
    /// <returns>The decoded text.</returns>
    /// <exception cref="JsonException">A Unicode escape contains an unpaired surrogate.</exception>
    private static string StringOf(ref Utf8JsonReader reader)
    {
        try
        {
            return reader.GetString()!;
        }
        catch (InvalidOperationException error) when (reader.ValueIsEscaped)
        {
            // The reader accepts unpaired surrogate escapes until GetString decodes them.
            throw new JsonException(error.Message, error);
        }
    }
}
