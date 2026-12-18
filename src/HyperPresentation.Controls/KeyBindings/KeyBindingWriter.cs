// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.Text.Json;

namespace HyperPresentation.Controls.KeyBindings;

/// <summary>Writes a <c>.key.json</c> file as UTF-8 with no reflection and no string for the whole text.</summary>
/// <remarks>Internal: the writer of one file format, behind the public KeyBindingJson, which already takes any buffer writer.</remarks>
internal static class KeyBindingWriter
{
    /// <summary>The options of the writer: indented so a person can read and edit the file.</summary>
    private static readonly JsonWriterOptions Options = new() { Indented = true };

    /// <summary>Writes a file.</summary>
    /// <param name="file">The file.</param>
    /// <param name="destination">Where the bytes go.</param>
    internal static void Write(KeyBindingFile file, IBufferWriter<byte> destination)
    {
        using var writer = new Utf8JsonWriter(destination, Options);
        writer.WriteStartObject();
        writer.WriteNumber("version"u8, file.Version);
        writer.WriteStartArray("bindings"u8);
        foreach (var entry in file.Entries)
        {
            WriteEntry(writer, entry);
        }

        writer.WriteEndArray();
        writer.WriteEndObject();
    }

    /// <summary>Writes one entry.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="entry">The entry.</param>
    private static void WriteEntry(Utf8JsonWriter writer, KeyBindingEntry entry)
    {
        writer.WriteStartObject();
        writer.WriteString("action"u8, entry.Action);
        WriteOptional(writer, "label"u8, entry.Label);
        WriteOptional(writer, "category"u8, entry.Category);
        WriteOptional(writer, "description"u8, entry.Description);
        WriteOptional(writer, "scope"u8, entry.Scope);
        if (entry.Chords is { } chords)
        {
            writer.WriteStartArray("chords"u8);
            Span<char> text = stackalloc char[KeyChordText.LongestChord];
            foreach (var chord in chords)
            {
                if (KeyChordText.TryFormat(chord, text, out var written))
                {
                    writer.WriteStringValue(text[..written]);
                }
            }

            writer.WriteEndArray();
        }

        writer.WriteEndObject();
    }

    /// <summary>Writes a text member when it has a value.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="name">The member's name.</param>
    /// <param name="value">The value, or <see langword="null"/> to write nothing.</param>
    private static void WriteOptional(Utf8JsonWriter writer, ReadOnlySpan<byte> name, string? value)
    {
        if (value is not null)
        {
            writer.WriteString(name, value);
        }
    }
}
