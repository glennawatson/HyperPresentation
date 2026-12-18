// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Buffers;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Streams a layout's JSON through <see cref="Utf8JsonReader"/> once, from start to end. The text is encoded a chunk at a time into
/// one rented buffer, so no copy of the file is made, and each token is read once. A token's place is kept in the file's
/// characters, counted forward as the bytes pass.
/// </summary>
[DebuggerDisplay("LayoutStream: {Token} at {Span}")]
internal sealed class LayoutStream : IDisposable
{
    /// <summary>The bytes the buffer starts with.</summary>
    private const int BufferBytes = 4096;

    /// <summary>The most bytes one character takes in UTF-8; a surrogate pair takes four for its two.</summary>
    private const int MaxBytesPerChar = 3;

    /// <summary>The fewest free bytes worth encoding into: two characters at their widest.</summary>
    private const int LeastFree = MaxBytesPerChar + MaxBytesPerChar;

    /// <summary>The byte order mark an editor may leave at the start, which is not part of the JSON.</summary>
    private const char ByteOrderMark = '﻿';

    /// <summary>The bits that mark a byte that continues a character.</summary>
    private const int ContinuationMask = 0xC0;

    /// <summary>The value of a byte that continues a character, under <see cref="ContinuationMask"/>.</summary>
    private const int Continuation = 0x80;

    /// <summary>The lowest first byte of a four byte character, which is a surrogate pair of two characters.</summary>
    private const int FourByteLead = 0xF0;

    /// <summary>The bytes of a two byte character, which is also what a surrogate takes counted as half of a pair's four.</summary>
    private const int TwoBytes = 2;

    /// <summary>The characters of a surrogate pair, which one four byte character is read as.</summary>
    private const int SurrogatePairChars = 2;

    /// <summary>The bytes of the quotes around a string token.</summary>
    private const int QuoteBytes = 2;

    /// <summary>How many times larger a full buffer is made.</summary>
    private const int GrowthFactor = 2;

    /// <summary>The highest character that takes one byte.</summary>
    private const char LastOneByte = '\u007F';

    /// <summary>The highest character that takes two bytes.</summary>
    private const char LastTwoBytes = '߿';

    /// <summary>A layout is written by hand, so comments are passed over; nothing else beyond plain JSON is allowed.</summary>
    private static readonly JsonReaderOptions Options = new() { CommentHandling = JsonCommentHandling.Skip };

    /// <summary>The file's text.</summary>
    private readonly string _text;

    /// <summary>The first character of the JSON, after any byte order mark.</summary>
    private readonly int _first;

    /// <summary>The rented bytes, or empty once returned.</summary>
    private byte[] _buffer;

    /// <summary>The first byte of the buffer the reader has not read.</summary>
    private int _start;

    /// <summary>The number of bytes in the buffer.</summary>
    private int _end;

    /// <summary>The next character of the text to encode.</summary>
    private int _next;

    /// <summary>A byte of the buffer whose character is known, counted forward from as tokens pass.</summary>
    private int _markByte;

    /// <summary>The character of the file that <see cref="_markByte"/> starts.</summary>
    private int _markChar;

    /// <summary>The reader's state between tokens, carried from one reader over the buffer to the next.</summary>
    private JsonReaderState _state = new(Options);

    /// <summary>The current token's first byte in the buffer.</summary>
    private int _tokenStart;

    /// <summary>The bytes of the current token's value as written, without a string's quotes.</summary>
    private int _tokenLength;

    /// <summary>Whether the current string has escapes.</summary>
    private bool _escaped;

    /// <summary>Initializes a new instance of the <see cref="LayoutStream"/> class.</summary>
    /// <param name="text">The file's text.</param>
    internal LayoutStream(string text)
    {
        _text = text;
        _first = text.Length > 0 && text[0] == ByteOrderMark ? 1 : 0;
        _next = _first;
        _markChar = _first;
        _buffer = ArrayPool<byte>.Shared.Rent(BufferBytes);
    }

    /// <summary>Gets the current token.</summary>
    internal JsonTokenType Token { get; private set; } = JsonTokenType.None;

    /// <summary>Gets the current token's depth; an object or array ends at the depth it started.</summary>
    internal int Depth { get; private set; }

    /// <summary>Gets the current token's place in the file: a string with its quotes, or an object or array's first character.</summary>
    internal TextSpan Span { get; private set; }

    /// <inheritdoc/>
    public void Dispose()
    {
        var buffer = _buffer;
        if (buffer.Length == 0)
        {
            return;
        }

        _buffer = [];
        ArrayPool<byte>.Shared.Return(buffer);
    }

    /// <summary>Moves to the next token, encoding more of the text when the buffer runs out.</summary>
    /// <returns><see langword="true"/> on a token; <see langword="false"/> at the end of the text.</returns>
    /// <exception cref="JsonException">The text is not JSON.</exception>
    internal bool Read()
    {
        while (true)
        {
            var final = _next >= _text.Length;
            var reader = new Utf8JsonReader(new ReadOnlySpan<byte>(_buffer, _start, _end - _start), final, _state);
            if (reader.Read())
            {
                Take(reader);
                return true;
            }

            if (final)
            {
                return false;
            }

            _start += (int)reader.BytesConsumed;
            _state = reader.CurrentState;
            Fill();
        }
    }

    /// <summary>Moves to the next member of the object the stream is in.</summary>
    /// <returns><see langword="true"/> on the member's name; <see langword="false"/> on the object's end.</returns>
    internal bool NextMember()
    {
        // Inside an object or array the reader always gives another token, or throws when the text ends first.
        _ = Read();
        return Token == JsonTokenType.PropertyName;
    }

    /// <summary>Moves to the next item of the array the stream is in.</summary>
    /// <returns><see langword="true"/> on the item's first token; <see langword="false"/> on the array's end.</returns>
    internal bool NextItem()
    {
        _ = Read();
        return Token != JsonTokenType.EndArray;
    }

    /// <summary>Moves from a value's first token to its last, so the next read goes on after it.</summary>
    internal void Skip()
    {
        if (Token is not (JsonTokenType.StartObject or JsonTokenType.StartArray))
        {
            return;
        }

        var depth = Depth;
        do
        {
            _ = Read();
        }
        while (Depth != depth || Token is not (JsonTokenType.EndObject or JsonTokenType.EndArray));
    }

    /// <summary>
    /// Looks ahead, in the file's text, for the first member name of the object the stream is on, without moving the stream. The
    /// name is given as written, escapes and all.
    /// </summary>
    /// <returns>The name, or empty for an object with no members.</returns>
    internal string FirstMemberName()
    {
        var at = PastBlank(_text, Span.Start + 1);
        if (at >= _text.Length || _text[at] != '"')
        {
            return string.Empty;
        }

        var end = _text.IndexOf('"', at + 1);
        return end < 0 ? string.Empty : _text.Substring(at + 1, end - at - 1);
    }

    /// <summary>Gets which of some ASCII names the current member name is, without making a string.</summary>
    /// <param name="keys">The names.</param>
    /// <returns>The name matched, or <see langword="null"/> for none.</returns>
    internal string? Key(string[] keys)
    {
        foreach (var key in keys)
        {
            if (Is(key))
            {
                return key;
            }
        }

        return null;
    }

    /// <summary>Moves past the rest of the object the stream is in, to its end.</summary>
    internal void SkipMembers()
    {
        while (NextMember())
        {
            _ = Read();
            Skip();
        }
    }

    /// <summary>Moves past the rest of the array the stream is in, to its end.</summary>
    internal void SkipItems()
    {
        while (NextItem())
        {
            Skip();
        }
    }

    /// <summary>Gets the text of the current string or member name.</summary>
    /// <returns>The text, unescaped.</returns>
    internal string Text()
    {
        if (!_escaped)
        {
            return Encoding.UTF8.GetString(_buffer, _tokenStart + 1, _tokenLength);
        }

        // An escaped string is read again on its own, quotes and all, so the reader unescapes it.
        var alone = new Utf8JsonReader(new ReadOnlySpan<byte>(_buffer, _tokenStart, _tokenLength + QuoteBytes), Options);
        _ = alone.Read();

        // The unescaped text is never longer than the written one.
        var unescaped = new char[_tokenLength];
        return new(unescaped, 0, alone.CopyString(unescaped));
    }

    /// <summary>Reads the value the stream is on, passing over an object or array whole.</summary>
    /// <returns>The value's kind, text and place.</returns>
    internal WrittenValue Value()
    {
        var kind = Token;
        var span = Span;
        var text = kind switch
        {
            JsonTokenType.String => Text(),
            JsonTokenType.Number => Raw(),
            JsonTokenType.True => "true",
            JsonTokenType.False => "false",
            _ => string.Empty,
        };

        Skip();
        return new(kind, text, span);
    }

    /// <summary>Reads one member of the object the stream is on and passes over the rest, or passes over a value that is no object.</summary>
    /// <param name="name">The member's name.</param>
    /// <returns>The member's value, or <see langword="null"/> when the value is no object or has no such member.</returns>
    internal WrittenValue? ValueOf(string name)
    {
        if (Token != JsonTokenType.StartObject)
        {
            Skip();
            return null;
        }

        WrittenValue? found = null;
        while (NextMember())
        {
            var match = Is(name);
            _ = Read();
            var value = Value();
            found = match ? value : found;
        }

        return found;
    }

    /// <summary>Gets the current token as written, such as a number's digits.</summary>
    /// <returns>The text.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal string Raw() => Encoding.UTF8.GetString(_buffer, _tokenStart, _tokenLength);

    /// <summary>Gets whether the current string or member name is a given ASCII name, without making a string.</summary>
    /// <param name="name">The name.</param>
    /// <returns><see langword="true"/> when they match.</returns>
    internal bool Is(string name)
    {
        if (_escaped)
        {
            return Text() == name;
        }

        if (_tokenLength != name.Length)
        {
            return false;
        }

        var bytes = _buffer;
        for (var i = 0; i < name.Length; i++)
        {
            if (bytes[_tokenStart + 1 + i] != name[i])
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Gets the place a reader's error names by line and byte.</summary>
    /// <param name="failure">The error.</param>
    /// <returns>The place in the file.</returns>
    internal TextSpan Place(JsonException failure)
    {
        // A failure that wraps another is one this stream found in the current token, and names no line.
        if (failure.InnerException is InvalidOperationException)
        {
            return Span;
        }

        var at = _first;
        for (var line = failure.LineNumber ?? 0; line > 0 && at < _text.Length; at++)
        {
            if (_text[at] == '\n')
            {
                line--;
            }
        }

        for (var bytes = failure.BytePositionInLine ?? 0; bytes > 0 && at < _text.Length; at++)
        {
            bytes -= Utf8Length(_text[at]);
        }

        return new(Math.Min(at, _text.Length), 0);
    }

    /// <summary>Gets the first character at or after a place that is no white space and no part of a comment.</summary>
    /// <param name="text">The text.</param>
    /// <param name="at">The place.</param>
    /// <returns>The place of the character, or the text's length.</returns>
    private static int PastBlank(string text, int at)
    {
        while (at < text.Length)
        {
            if (char.IsWhiteSpace(text[at]))
            {
                at++;
                continue;
            }

            var next = at + 1;
            if (text[at] != '/' || next >= text.Length)
            {
                return at;
            }

            var block = text[next] == '*';
            var close = block ? "*/" : "\n";
            var end = text.IndexOf(close, next + 1, StringComparison.Ordinal);
            at = end < 0 ? text.Length : end + close.Length;
        }

        return text.Length;
    }

    /// <summary>Gets the bytes a character takes in UTF-8, counting a surrogate as half of a pair's four.</summary>
    /// <param name="character">The character.</param>
    /// <returns>The bytes.</returns>
    private static int Utf8Length(char character)
    {
        if (character <= LastOneByte)
        {
            return 1;
        }

        return character <= LastTwoBytes || char.IsSurrogate(character) ? TwoBytes : MaxBytesPerChar;
    }

    /// <summary>Notes the token a reader is on and moves past it.</summary>
    /// <param name="reader">The reader, on the token.</param>
    private void Take(Utf8JsonReader reader)
    {
        _tokenStart = _start + (int)reader.TokenStartIndex;
        _tokenLength = reader.ValueSpan.Length;
        _escaped = reader.ValueIsEscaped;
        Token = reader.TokenType;
        Depth = reader.CurrentDepth;
        _start += (int)reader.BytesConsumed;
        _state = reader.CurrentState;
        var bytes = Token is JsonTokenType.String or JsonTokenType.PropertyName ? _tokenLength + QuoteBytes : Math.Max(_tokenLength, 1);
        var first = CharacterAt(_tokenStart);
        Span = TextSpan.FromBounds(first, CharacterAt(_tokenStart + bytes));
        if (_escaped)
        {
            CheckEscapes();
        }
    }

    /// <summary>Refuses a string whose escapes give half of a surrogate pair, which the reader passes over until the string is read.</summary>
    /// <exception cref="JsonException">The string is not text.</exception>
    private void CheckEscapes()
    {
        try
        {
            _ = Text();
        }
        catch (InvalidOperationException failure)
        {
            throw new JsonException(failure.Message, failure);
        }
    }

    /// <summary>Gets the character of the file a byte of the buffer starts, counting forward from the last place found.</summary>
    /// <param name="index">The byte, at or after the last place found.</param>
    /// <returns>The character.</returns>
    private int CharacterAt(int index)
    {
        var bytes = _buffer;
        for (; _markByte < index; _markByte++)
        {
            var value = bytes[_markByte];
            if ((value & ContinuationMask) != Continuation)
            {
                _markChar += value >= FourByteLead ? SurrogatePairChars : 1;
            }
        }

        return _markChar;
    }

    /// <summary>Moves the unread bytes to the front of the buffer and encodes more of the text after them.</summary>
    private void Fill()
    {
        _ = CharacterAt(_start);
        var unread = _end - _start;
        Buffer.BlockCopy(_buffer, _start, _buffer, 0, unread);
        _markByte -= _start;
        _start = 0;
        _end = unread;
        if (_buffer.Length - _end < LeastFree)
        {
            Grow();
        }

        var count = Math.Min((_buffer.Length - _end) / MaxBytesPerChar, _text.Length - _next);

        // A surrogate pair is encoded whole, so a chunk never ends between its two halves.
        if (_next + count < _text.Length && char.IsHighSurrogate(_text[_next + count - 1]))
        {
            count--;
        }

        _end += Encoding.UTF8.GetBytes(_text, _next, count, _buffer, _end);
        _next += count;
    }

    /// <summary>Rents a buffer twice the size for a token longer than the buffer, and returns the old one.</summary>
    private void Grow()
    {
        var old = _buffer;
        var larger = ArrayPool<byte>.Shared.Rent(old.Length * GrowthFactor);
        Buffer.BlockCopy(old, 0, larger, 0, _end);
        _buffer = larger;
        ArrayPool<byte>.Shared.Return(old);
    }
}
