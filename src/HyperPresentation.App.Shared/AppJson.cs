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
    internal static AppJson Value(ref Utf8JsonReader reader, Places places)
    {
        var start = places.Of((int)reader.TokenStartIndex);
        var value = new AppJson(AppJsonTokens.KindOf(reader.TokenType), start, AppJsonTokens.TextOf(ref reader));
        if (reader.TokenType is JsonTokenType.StartObject or JsonTokenType.StartArray)
        {
            AppJsonTokens.Contents(ref reader, places, value);
        }

        value.Length = places.Of((int)reader.BytesConsumed) - start;
        return value;
    }
}
