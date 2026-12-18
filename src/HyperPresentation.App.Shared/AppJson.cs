// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace HyperPresentation.App.Description;

/// <summary>One value of the file, with where it is written.</summary>
/// <param name="kind">The kind of value.</param>
/// <param name="start">Its first character.</param>
/// <param name="text">A string's text, or a number as written.</param>
[DebuggerDisplay("AppJson: {Kind} {Text}")]
public sealed class AppJson(JsonValueKind kind, int start, string text)
{
    /// <summary>Gets the kind of value.</summary>
    public JsonValueKind Kind => kind;

    /// <summary>Gets the first character.</summary>
    public int Start => start;

    /// <summary>Gets or sets the number of characters.</summary>
    public int Length { get; set; }

    /// <summary>Gets a string's text, or a number as written.</summary>
    public string Text => text;

    /// <summary>Gets an object's members or an array's items, in order; an item's name is empty.</summary>
    public List<KeyValuePair<string, AppJson>> Items { get; } = [];

    /// <summary>Reads a file's text. Comments are passed over, since the file is written by hand.</summary>
    /// <param name="source">The text.</param>
    /// <returns>The top value.</returns>
    /// <exception cref="JsonException">The text is not one JSON value, or is nested too deeply.</exception>
    public static AppJson Parse(string source)
    {
        var bytes = Encoding.UTF8.GetBytes(source.Length > 0 && source[0] == '\uFEFF' ? source.AsSpan(1).ToString() : source);
        var skipped = source.Length - Encoding.UTF8.GetCharCount(bytes);
        var reader = new Utf8JsonReader(bytes, new JsonReaderOptions { CommentHandling = JsonCommentHandling.Skip });
        var places = new Places(bytes, skipped);
        _ = reader.Read();
        var top = Value(ref reader, places);

        // The reader refuses anything after the top value by throwing.
        _ = reader.Read();
        return top;
    }

    /// <summary>Reads the value the reader is on.</summary>
    /// <param name="reader">The reader.</param>
    /// <param name="places">Turns byte places into characters.</param>
    /// <returns>The value.</returns>
    private static AppJson Value(ref Utf8JsonReader reader, Places places)
    {
        var start = places.Of((int)reader.TokenStartIndex);
        var value = new AppJson(KindOf(reader.TokenType), start, TextOf(ref reader));
        if (reader.TokenType is JsonTokenType.StartObject or JsonTokenType.StartArray)
        {
            Contents(ref reader, places, value);
        }

        value.Length = places.Of((int)reader.BytesConsumed) - start;
        return value;
    }

    /// <summary>Reads what an object or array holds, to its end.</summary>
    /// <param name="reader">The reader, on the opening token.</param>
    /// <param name="places">Turns byte places into characters.</param>
    /// <param name="into">The object or array.</param>
    private static void Contents(ref Utf8JsonReader reader, Places places, AppJson into)
    {
        // A file that ends inside the value makes the reader throw rather than stop, so every read finds a token.
        for (_ = reader.Read(); reader.TokenType is not (JsonTokenType.EndObject or JsonTokenType.EndArray); _ = reader.Read())
        {
            var name = string.Empty;
            if (reader.TokenType == JsonTokenType.PropertyName)
            {
                name = reader.GetString()!;
                _ = reader.Read();
            }

            into.Items.Add(new(name, Value(ref reader, places)));
        }
    }

    /// <summary>Gets the kind of value a token starts.</summary>
    /// <param name="token">The token.</param>
    /// <returns>The kind.</returns>
    private static JsonValueKind KindOf(JsonTokenType token) => token switch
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
    private static string TextOf(ref Utf8JsonReader reader) => reader.TokenType switch
    {
        JsonTokenType.String => reader.GetString()!,
        JsonTokenType.Number => NumberOf(ref reader),
        _ => string.Empty,
    };

    /// <summary>Gets a number token as it is written.</summary>
    /// <param name="reader">The reader, at a number.</param>
    /// <returns>The text.</returns>
    private static string NumberOf(ref Utf8JsonReader reader)
    {
        var digits = reader.ValueSpan.ToArray();
        return Encoding.UTF8.GetString(digits);
    }

    /// <summary>Counts characters forward through the bytes, as places are asked for in order.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <param name="skipped">The characters before them.</param>
    private sealed class Places(byte[] bytes, int skipped)
    {
        /// <summary>The bytes counted.</summary>
        private int _byte;

        /// <summary>The characters they make.</summary>
        private int _character = skipped;

        /// <summary>Gets the character a byte starts.</summary>
        /// <param name="place">The byte, never before the last one asked about.</param>
        /// <returns>The character's place.</returns>
        internal int Of(int place)
        {
            _character += Encoding.UTF8.GetCharCount(bytes, _byte, place - _byte);
            _byte = place;
            return _character;
        }
    }
}
