// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Globalization;
using System.Text;
using Microsoft.CodeAnalysis.Text;

namespace HyperUI.Controls.Generator.Json;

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

    /// <summary>Reads a file.</summary>
    /// <param name="text">The text.</param>
    /// <param name="root">The value the file holds, when it is JSON.</param>
    /// <param name="problem">Why it is not, when it is not.</param>
    /// <returns><see langword="true"/> when the file is JSON.</returns>
    internal static bool TryParse(string text, out JsonNode? root, out JsonProblem? problem)
    {
        var parser = new JsonParser(text);
        root = null;
        try
        {
            root = parser.Root();
            problem = null;
            return true;
        }
        catch (FormatException failure)
        {
            problem = new(failure.Message, Math.Min(parser._at, text.Length));
            return false;
        }
    }

    /// <summary>Reads the file's one value, with nothing after it.</summary>
    /// <returns>The value.</returns>
    /// <exception cref="FormatException">The text is not JSON here.</exception>
    private JsonNode Root()
    {
        var value = Value();
        SkipSpace();
        if (_at < _text.Length)
        {
            throw new FormatException("Nothing may follow the layout's object.");
        }

        return value;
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
        var members = new System.Collections.Generic.List<JsonMember>();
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
        var node = new JsonNode(JsonKind.Object, TextSpan.FromBounds(start, _at), string.Empty);
        node.Members.AddRange(members);
        return node;
    }

    /// <summary>Reads an array.</summary>
    /// <returns>The array.</returns>
    private JsonNode ArrayValue()
    {
        var start = _at;
        _at++;
        var items = new System.Collections.Generic.List<JsonNode>();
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
        var node = new JsonNode(JsonKind.Array, TextSpan.FromBounds(start, _at), string.Empty);
        node.Items.AddRange(items);
        return node;
    }

    /// <summary>Reads a string.</summary>
    /// <returns>The string.</returns>
    /// <exception cref="FormatException">The text is not JSON here.</exception>
    private JsonNode StringValue()
    {
        var start = _at;
        Expect('"');
        var text = new StringBuilder();
        while (true)
        {
            if (_at >= _text.Length || _text[_at] == '\n')
            {
                throw new FormatException("A string is not closed.");
            }

            var c = _text[_at];
            _at++;
            if (c == '"')
            {
                return new(JsonKind.String, TextSpan.FromBounds(start, _at), text.ToString());
            }

            _ = c == '\\' ? text.Append(Escape()) : text.Append(c);
        }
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
