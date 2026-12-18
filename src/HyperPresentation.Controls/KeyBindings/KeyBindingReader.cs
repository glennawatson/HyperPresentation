// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using System.Text.Json;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.KeyBindings;

/// <summary>Reads a <c>.key.json</c> file straight from UTF-8 bytes with no reflection and no copy of the text.</summary>
/// <remarks>Internal: the parser of one file format, behind the public KeyBindingJson; its scratch-state parameters would fix the parser's design.</remarks>
internal static class KeyBindingReader
{
    /// <summary>How the reader treats comments and trailing commas, which a person editing the file may leave in.</summary>
    private static readonly JsonReaderOptions Options = new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

    /// <summary>Reads a file.</summary>
    /// <param name="data">The UTF-8 bytes.</param>
    /// <param name="errors">Where problems go.</param>
    /// <param name="lenient">Whether to skip an entry with a problem and go on; otherwise reading stops at the first problem.</param>
    /// <returns>The file, holding the entries that could be read.</returns>
    internal static KeyBindingFile Parse(ReadOnlySpan<byte> data, List<KeyBindingError> errors, bool lenient)
    {
        var entries = ImmutableArray.CreateBuilder<KeyBindingEntry>();
        var version = 0;
        var reader = new Utf8JsonReader(data, Options);
        try
        {
            _ = reader.Read();
            if (reader.TokenType == JsonTokenType.StartObject)
            {
                version = ReadRoot(ref reader, data, errors, lenient, entries);
            }
            else
            {
                errors.Add(At(data, 0, "The file must hold one JSON object with a \"version\" and a \"bindings\" list.", string.Empty));
            }
        }
        catch (JsonException exception)
        {
            var line = (int)(exception.LineNumber ?? 0) + 1;
            var column = (int)(exception.BytePositionInLine ?? 0) + 1;
            errors.Add(new("This is not valid JSON, so it cannot be read. Check the commas, quotes and brackets near here.", line, column, string.Empty));
        }
        catch (InvalidOperationException)
        {
            // The reader refuses to turn a string that is not valid UTF-8 into text.
            errors.Add(At(data, reader.TokenStartIndex, "This text is not valid UTF-8, so it cannot be read. Save the file as UTF-8.", string.Empty));
        }

        return new(version, entries.ToImmutable());
    }

    /// <summary>Gets the line and column of a place in the bytes.</summary>
    /// <param name="data">The bytes.</param>
    /// <param name="index">The byte's position.</param>
    /// <param name="message">The problem.</param>
    /// <param name="action">The action's id, or empty.</param>
    /// <returns>The error.</returns>
    internal static KeyBindingError At(ReadOnlySpan<byte> data, long index, string message, string action)
    {
        var before = data[..(int)Math.Min(index, data.Length)];
        var line = before.Count((byte)'\n') + 1;
        var column = before.Length - before.LastIndexOf((byte)'\n');
        return new(message, line, column, action);
    }

    /// <summary>Reads the members of the file's object.</summary>
    /// <param name="reader">The reader, on the start of the object.</param>
    /// <param name="data">The bytes.</param>
    /// <param name="errors">Where problems go.</param>
    /// <param name="lenient">Whether to go on after a problem.</param>
    /// <param name="entries">Where entries go.</param>
    /// <returns>The version, or 0 when the file names none.</returns>
    private static int ReadRoot(
        ref Utf8JsonReader reader,
        ReadOnlySpan<byte> data,
        List<KeyBindingError> errors,
        bool lenient,
        ImmutableArray<KeyBindingEntry>.Builder entries)
    {
        var version = 0;
        while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName && (lenient || errors.Count == 0))
        {
            if (reader.ValueTextEquals("version"u8))
            {
                version = ReadVersion(ref reader, data, errors);
            }
            else if (reader.ValueTextEquals("bindings"u8))
            {
                ReadBindings(ref reader, data, errors, lenient, entries);
            }
            else
            {
                _ = reader.Read();
                reader.Skip();
            }
        }

        if (version == 0 && errors.Count == 0)
        {
            errors.Add(At(data, 0, "The file has no \"version\". Add \"version\": 1 at the top.", string.Empty));
        }

        return version;
    }

    /// <summary>Reads the version.</summary>
    /// <param name="reader">The reader, on the name.</param>
    /// <param name="data">The bytes.</param>
    /// <param name="errors">Where problems go.</param>
    /// <returns>The version, or 0 when it is not valid.</returns>
    private static int ReadVersion(ref Utf8JsonReader reader, ReadOnlySpan<byte> data, List<KeyBindingError> errors)
    {
        _ = reader.Read();
        var start = reader.TokenStartIndex;
        if (reader.TokenType != JsonTokenType.Number || !reader.TryGetInt32(out var version) || version < 1)
        {
            reader.Skip();
            errors.Add(At(data, start, "The \"version\" must be a whole number, such as 1.", string.Empty));
            return 0;
        }

        if (version > KeyBindingJson.CurrentVersion)
        {
            errors.Add(At(data, start, $"This file is version {version}; this program reads up to version {KeyBindingJson.CurrentVersion}. Use an older file.", string.Empty));
        }

        return version;
    }

    /// <summary>Reads the list of entries.</summary>
    /// <param name="reader">The reader, on the name.</param>
    /// <param name="data">The bytes.</param>
    /// <param name="errors">Where problems go.</param>
    /// <param name="lenient">Whether to go on after a problem.</param>
    /// <param name="entries">Where entries go.</param>
    private static void ReadBindings(
        ref Utf8JsonReader reader,
        ReadOnlySpan<byte> data,
        List<KeyBindingError> errors,
        bool lenient,
        ImmutableArray<KeyBindingEntry>.Builder entries)
    {
        _ = reader.Read();
        if (reader.TokenType != JsonTokenType.StartArray)
        {
            errors.Add(At(data, reader.TokenStartIndex, "\"bindings\" must be a list of entries between [ and ].", string.Empty));
            reader.Skip();
            return;
        }

        while (reader.Read() && reader.TokenType != JsonTokenType.EndArray && (lenient || errors.Count == 0))
        {
            if (reader.TokenType != JsonTokenType.StartObject)
            {
                errors.Add(At(data, reader.TokenStartIndex, "Each entry must be an object between { and }.", string.Empty));
                reader.Skip();
                continue;
            }

            if (ReadEntry(ref reader, data, errors) is { } entry)
            {
                entries.Add(entry);
            }
        }
    }

    /// <summary>Reads one entry.</summary>
    /// <param name="reader">The reader, on the start of the entry's object.</param>
    /// <param name="data">The bytes.</param>
    /// <param name="errors">Where problems go.</param>
    /// <returns>The entry, or <see langword="null"/> when it has a problem.</returns>
    private static KeyBindingEntry? ReadEntry(ref Utf8JsonReader reader, ReadOnlySpan<byte> data, List<KeyBindingError> errors)
    {
        var start = reader.TokenStartIndex;
        var problem = new EntryProblem();
        var fields = new EntryFields();
        for (_ = reader.Read(); reader.TokenType == JsonTokenType.PropertyName; _ = reader.Read())
        {
            ReadField(ref reader, data, fields, problem);
        }

        if (string.IsNullOrEmpty(fields.Action))
        {
            errors.Add(At(data, start, "Every entry needs an \"action\", the id of the action it sets.", string.Empty));
            return null;
        }

        if (problem.Message is { } message)
        {
            errors.Add(new(message, problem.Line, problem.Column, fields.Action));
            return null;
        }

        return new(fields.Action, fields.Chords, fields.Label, fields.Category, fields.Description, fields.Scope);
    }

    /// <summary>Reads one member of an entry, skipping a member it does not know.</summary>
    /// <param name="reader">The reader, on the member's name.</param>
    /// <param name="data">The bytes.</param>
    /// <param name="fields">Where the member goes.</param>
    /// <param name="problem">Where a problem goes.</param>
    private static void ReadField(ref Utf8JsonReader reader, ReadOnlySpan<byte> data, EntryFields fields, EntryProblem problem)
    {
        if (reader.ValueTextEquals("action"u8))
        {
            fields.Action = ReadText(ref reader, data, problem);
        }
        else if (reader.ValueTextEquals("chords"u8))
        {
            fields.Chords = ReadChords(ref reader, data, problem);
        }
        else if (reader.ValueTextEquals("label"u8))
        {
            fields.Label = ReadText(ref reader, data, problem);
        }
        else if (reader.ValueTextEquals("category"u8))
        {
            fields.Category = ReadText(ref reader, data, problem);
        }
        else if (reader.ValueTextEquals("description"u8))
        {
            fields.Description = ReadText(ref reader, data, problem);
        }
        else if (reader.ValueTextEquals("scope"u8))
        {
            fields.Scope = ReadText(ref reader, data, problem);
        }
        else
        {
            _ = reader.Read();
            reader.Skip();
        }
    }

    /// <summary>Reads a text value, which may be null.</summary>
    /// <param name="reader">The reader, on the name.</param>
    /// <param name="data">The bytes.</param>
    /// <param name="problem">Where a problem goes.</param>
    /// <returns>The text, or <see langword="null"/>.</returns>
    private static string? ReadText(ref Utf8JsonReader reader, ReadOnlySpan<byte> data, EntryProblem problem)
    {
        _ = reader.Read();
        if (reader.TokenType == JsonTokenType.String)
        {
            return reader.GetString();
        }

        if (reader.TokenType != JsonTokenType.Null)
        {
            var wrong = At(data, reader.TokenStartIndex, "This must be text between quotes.", string.Empty);
            problem.Note(wrong.Message, wrong.Line, wrong.Column);
            reader.Skip();
        }

        return null;
    }

    /// <summary>Reads the list of chords.</summary>
    /// <param name="reader">The reader, on the name.</param>
    /// <param name="data">The bytes.</param>
    /// <param name="problem">Where a problem goes.</param>
    /// <returns>The chords, or <see langword="null"/> when there is no list.</returns>
    private static ImmutableArray<KeyChord>? ReadChords(ref Utf8JsonReader reader, ReadOnlySpan<byte> data, EntryProblem problem)
    {
        _ = reader.Read();
        if (reader.TokenType == JsonTokenType.Null)
        {
            return null;
        }

        if (reader.TokenType != JsonTokenType.StartArray)
        {
            var wrong = At(data, reader.TokenStartIndex, "\"chords\" must be a list of texts such as [\"Ctrl+S\"].", string.Empty);
            problem.Note(wrong.Message, wrong.Line, wrong.Column);
            reader.Skip();
            return null;
        }

        var chords = ImmutableArray.CreateBuilder<KeyChord>();
        for (_ = reader.Read(); reader.TokenType != JsonTokenType.EndArray; _ = reader.Read())
        {
            if (TryChord(ref reader, out var chord))
            {
                chords.Add(chord);
                continue;
            }

            var text = reader.TokenType == JsonTokenType.String ? reader.GetString() : reader.TokenType.ToString();
            var bad = At(data, reader.TokenStartIndex, $"\"{text}\" is not a key chord. Join the keys with plus signs, such as \"Ctrl+Shift+S\".", string.Empty);
            problem.Note(bad.Message, bad.Line, bad.Column);
            reader.Skip();
        }

        return chords.ToImmutable();
    }

    /// <summary>Reads a chord from the current string token without allocating when it has no escapes.</summary>
    /// <param name="reader">The reader.</param>
    /// <param name="chord">The chord.</param>
    /// <returns><see langword="true"/> when the token is a string holding a chord.</returns>
    private static bool TryChord(ref Utf8JsonReader reader, out KeyChord chord)
    {
        chord = default;
        if (reader.TokenType != JsonTokenType.String)
        {
            return false;
        }

        if (!reader.ValueIsEscaped)
        {
            return KeyChordText.TryParse(reader.ValueSpan, out chord);
        }

        if (reader.ValueSpan.Length > KeyChordText.LongestChord)
        {
            return false;
        }

        // The unescaped text is never longer than the escaped text, so it fits.
        Span<byte> unescaped = stackalloc byte[KeyChordText.LongestChord];
        var count = reader.CopyString(unescaped);
        return KeyChordText.TryParse(unescaped[..count], out chord);
    }
}
