// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Globalization;
using HyperPresentation.Controls.Generator.Pooling;
using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Controls.Generator.Json;

/// <summary>
/// Reads JSON with each value's place in the file kept. Comments written as in C#, line or block, are allowed, since a layout is
/// written by hand and is clearer with notes in it.
/// </summary>
internal sealed class JsonParser
{
    /// <summary>The digits of a <c>\u</c> escape.</summary>
    private const int EscapeDigits = 4;

    /// <summary>The text.</summary>
    private readonly string _text;

    /// <summary>The next character to read.</summary>
    private int _at;

    /// <summary>Initializes a new instance of the <see cref="JsonParser"/> class.</summary>
    /// <param name="text">The text.</param>
    private JsonParser(string text) => _text = text;

    /// <summary>Gets or sets the place the reader is at, so a look-ahead can return to where it started.</summary>
    internal int Position
    {
        get => _at;
        set => _at = value;
    }

    /// <summary>Opens a reader over a layout's text, to read it forward one part at a time.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The reader.</returns>
    internal static JsonParser Open(string text) => new(text);

    /// <summary>Gets the first character of the next value, after space and comments, without reading it.</summary>
    /// <returns>The character, or '\0' at the end.</returns>
    internal char PeekValue()
    {
        SkipSpace();
        return Peek();
    }

    /// <summary>Reads the opening of an object.</summary>
    /// <returns>Where the object starts.</returns>
    internal int StartObject()
    {
        SkipSpace();
        var start = _at;
        Expect('{');
        return start;
    }

    /// <summary>Reads up to the next member's value, or the end of the object.</summary>
    /// <param name="first">Whether no member has been read yet, so no comma comes first.</param>
    /// <param name="name">The member's name.</param>
    /// <param name="nameSpan">Where the name is.</param>
    /// <returns><see langword="true"/> before a member's value; <see langword="false"/> after the object's closing brace.</returns>
    internal bool NextMember(bool first, out string name, out TextSpan nameSpan)
    {
        name = string.Empty;
        nameSpan = default;
        if (!Continues(first, '}'))
        {
            return false;
        }

        SkipSpace();
        var start = _at;
        var key = StringValue();
        name = key.Text;
        nameSpan = TextSpan.FromBounds(start, key.Span.End);
        SkipSpace();
        Expect(':');
        return true;
    }

    /// <summary>Reads the opening of an array.</summary>
    internal void StartArray()
    {
        SkipSpace();
        Expect('[');
    }

    /// <summary>Reads up to the next item, or the end of the array.</summary>
    /// <param name="first">Whether no item has been read yet, so no comma comes first.</param>
    /// <returns><see langword="true"/> before an item; <see langword="false"/> after the array's closing bracket.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    internal bool NextItem(bool first) => Continues(first, ']');

    /// <summary>Reads one value whole. Used only for a member's own value, such as a literal or a binding, never for elements.</summary>
    /// <returns>The value.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    internal JsonNode ReadValue() => Value();

    /// <summary>Passes over a value without building anything from it.</summary>
    /// <exception cref="FormatException">The value is not JSON.</exception>
    internal void SkipValue()
    {
        var c = PeekValue();
        if (c is not ('{' or '['))
        {
            _ = Value();
            return;
        }

        var depth = 0;
        do
        {
            depth += SkipPart();
        }
        while (depth > 0 && _at < _text.Length);

        if (depth > 0)
        {
            throw new FormatException("The file ends before its value does.");
        }
    }

    /// <summary>Checks that nothing but space and comments follows the layout.</summary>
    /// <exception cref="FormatException">Something follows.</exception>
    internal void End()
    {
        SkipSpace();
        if (_at < _text.Length)
        {
            throw new FormatException("Nothing may follow the layout's object.");
        }
    }

    /// <summary>Passes over one part of an object or array being skipped: a string whole, or one character.</summary>
    /// <returns>How the nesting changes: 1 into an object or array, -1 out of one, 0 otherwise.</returns>
    private int SkipPart()
    {
        SkipSpace();
        var c = Peek();
        if (c == '"')
        {
            _ = StringValue();
            return 0;
        }

        _at++;
        if (c is '{' or '[')
        {
            return 1;
        }

        return c is '}' or ']' ? -1 : 0;
    }

    /// <summary>Moves past the comma before the next part of an object or array, or past its close.</summary>
    /// <param name="first">Whether no part has been read yet.</param>
    /// <param name="close">The closing character.</param>
    /// <returns><see langword="true"/> when another part follows.</returns>
    private bool Continues(bool first, char close)
    {
        SkipSpace();
        if (TryTake(close))
        {
            return false;
        }

        if (!first)
        {
            Expect(',');
        }

        return true;
    }

    /// <summary>Reads a value.</summary>
    /// <returns>The value.</returns>
    /// <exception cref="FormatException">The text is not JSON here.</exception>
    private JsonNode Value()
    {
        SkipSpace();
        var c = Peek();
        return c switch
        {
            '{' => ObjectValue(),
            '[' => ArrayValue(),
            '"' => StringValue(),
            't' => Word("true", JsonKind.True),
            'f' => Word("false", JsonKind.False),
            'n' => Word("null", JsonKind.Null),
            _ when c == '-' || char.IsDigit(c) => NumberValue(),
            _ => throw new FormatException(_at < _text.Length ? $"Unexpected '{c}'." : "The file ends before its value does."),
        };
    }

    /// <summary>Reads an object.</summary>
    /// <returns>The object.</returns>
    private JsonNode ObjectValue()
    {
        var start = _at;
        _at++;
        using var members = new ArrayBuilder<JsonMember>();
        SkipSpace();
        if (Peek() != '}')
        {
            do
            {
                SkipSpace();
                var nameStart = _at;
                var name = StringValue();
                SkipSpace();
                Expect(':');
                members.Add(new(name.Text, TextSpan.FromBounds(nameStart, name.Span.End), Value()));
                SkipSpace();
            }
            while (TryTake(','));
        }

        Expect('}');
        return new(TextSpan.FromBounds(start, _at), members.ToArray());
    }

    /// <summary>Reads an array.</summary>
    /// <returns>The array.</returns>
    private JsonNode ArrayValue()
    {
        var start = _at;
        _at++;
        using var items = new ArrayBuilder<JsonNode>();
        SkipSpace();
        if (Peek() != ']')
        {
            do
            {
                items.Add(Value());
                SkipSpace();
            }
            while (TryTake(','));
        }

        Expect(']');
        return new(TextSpan.FromBounds(start, _at), items.ToArray());
    }

    /// <summary>Reads a string.</summary>
    /// <returns>The string.</returns>
    /// <exception cref="FormatException">The text is not JSON here.</exception>
    private JsonNode StringValue()
    {
        var start = _at;
        Expect('"');
        var content = _at;

        // Most strings hold no escape, so they are cut straight from the file and only an escaped one is built up.
        while (true)
        {
            var c = Next();
            if (c == '"')
            {
                return new(JsonKind.String, TextSpan.FromBounds(start, _at), _text.Substring(content, _at - 1 - content));
            }

            if (c != '\\')
            {
                continue;
            }

            _at--;
            return EscapedString(start, content);
        }
    }

    /// <summary>Reads the rest of a string that holds an escape, into a rented buffer.</summary>
    /// <param name="start">Where the string's opening quote is.</param>
    /// <param name="content">Where its text starts.</param>
    /// <returns>The string.</returns>
    /// <exception cref="FormatException">The text is not JSON here.</exception>
    private JsonNode EscapedString(int start, int content)
    {
        using var text = new PooledStringBuilder();
        _ = text.Append(_text, content, _at - content);
        while (true)
        {
            var c = Next();
            if (c == '"')
            {
                return new(JsonKind.String, TextSpan.FromBounds(start, _at), text.ToString());
            }

            _ = c == '\\' ? text.Append(Escape()) : text.Append(c);
        }
    }

    /// <summary>Takes the next character of a string.</summary>
    /// <returns>The character.</returns>
    /// <exception cref="FormatException">The string ends at a line break or the end of the file.</exception>
    private char Next()
    {
        if (_at >= _text.Length || _text[_at] == '\n')
        {
            throw new FormatException("A string is not closed.");
        }

        var c = _text[_at];
        _at++;
        return c;
    }

    /// <summary>Reads the character an escape stands for.</summary>
    /// <returns>The character.</returns>
    /// <exception cref="FormatException">The text is not JSON here.</exception>
    private char Escape()
    {
        var c = Peek();
        _at++;
        return c switch
        {
            '"' or '\\' or '/' => c,
            'b' => '\b',
            'f' => '\f',
            'n' => '\n',
            'r' => '\r',
            't' => '\t',
            'u' => Unicode(),
            _ => throw new FormatException($"'\\{c}' is not a JSON escape."),
        };
    }

    /// <summary>Reads the four hex digits of a <c>\u</c> escape.</summary>
    /// <returns>The character.</returns>
    /// <exception cref="FormatException">The text is not JSON here.</exception>
    private char Unicode()
    {
        if (_at + EscapeDigits > _text.Length || !ushort.TryParse(_text.Substring(_at, EscapeDigits), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var code))
        {
            throw new FormatException("A \\u escape needs four hex digits.");
        }

        _at += EscapeDigits;
        return (char)code;
    }

    /// <summary>Reads a number, keeping its digits as written.</summary>
    /// <returns>The number.</returns>
    private JsonNode NumberValue()
    {
        var start = _at;
        _ = TryTake('-');
        Digits();
        if (TryTake('.'))
        {
            Digits();
        }

        if (Peek() is 'e' or 'E')
        {
            _at++;
            _ = TryTake('+') || TryTake('-');
            Digits();
        }

        var text = _text.Substring(start, _at - start);
        return new(JsonKind.Number, TextSpan.FromBounds(start, _at), text);
    }

    /// <summary>Reads one or more digits.</summary>
    /// <exception cref="FormatException">The text is not JSON here.</exception>
    private void Digits()
    {
        if (!char.IsDigit(Peek()))
        {
            throw new FormatException("A number needs a digit here.");
        }

        while (char.IsDigit(Peek()))
        {
            _at++;
        }
    }

    /// <summary>Reads a literal word.</summary>
    /// <param name="word">The word.</param>
    /// <param name="kind">The kind it stands for.</param>
    /// <returns>The value.</returns>
    /// <exception cref="FormatException">The text is not JSON here.</exception>
    private JsonNode Word(string word, JsonKind kind)
    {
        var start = _at;
        if (string.CompareOrdinal(_text, _at, word, 0, word.Length) != 0)
        {
            throw new FormatException($"Expected '{word}'.");
        }

        _at += word.Length;
        return new(kind, new(start, word.Length), string.Empty);
    }

    /// <summary>Skips white space and comments.</summary>
    private void SkipSpace()
    {
        while (_at < _text.Length)
        {
            if (char.IsWhiteSpace(_text[_at]))
            {
                _at++;
            }
            else if (!SkipComment())
            {
                return;
            }
        }
    }

    /// <summary>Skips a comment at the read position.</summary>
    /// <returns><see langword="true"/> when there was one.</returns>
    /// <exception cref="FormatException">The text is not JSON here.</exception>
    private bool SkipComment()
    {
        if (Peek() != '/' || _at + 1 >= _text.Length)
        {
            return false;
        }

        var next = _text[_at + 1];
        if (next == '/')
        {
            var end = _text.IndexOf('\n', _at);
            _at = end < 0 ? _text.Length : end + 1;
            return true;
        }

        if (next != '*')
        {
            return false;
        }

        var close = _text.IndexOf("*/", _at + 1 + 1, StringComparison.Ordinal);
        if (close < 0)
        {
            throw new FormatException("A comment is not closed.");
        }

        _at = close + 1 + 1;
        return true;
    }

    /// <summary>Reads an expected character.</summary>
    /// <param name="c">The character.</param>
    /// <exception cref="FormatException">The text is not JSON here.</exception>
    private void Expect(char c)
    {
        if (!TryTake(c))
        {
            throw new FormatException(_at < _text.Length ? $"Expected '{c}' but found '{_text[_at]}'." : $"Expected '{c}' but the file ends.");
        }
    }

    /// <summary>Reads a character when it is next.</summary>
    /// <param name="c">The character.</param>
    /// <returns><see langword="true"/> when it was read.</returns>
    private bool TryTake(char c)
    {
        if (Peek() != c)
        {
            return false;
        }

        _at++;
        return true;
    }

    /// <summary>Gets the next character without reading it.</summary>
    /// <returns>The character, or NUL at the end.</returns>
    private char Peek() => _at < _text.Length ? _text[_at] : '\0';
}
