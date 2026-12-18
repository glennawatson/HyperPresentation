// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>Keeps the text an X input method is composing from what its preedit callbacks say, and publishes it.</summary>
/// <remarks>
/// <para>
/// Source: Xlib - C Language X Interface, chapter 13, "Preedit Callbacks": <c>XIMPreeditDrawCallbackStruct</c>,
/// <c>XIMPreeditCaretCallbackStruct</c> and <c>XIMText</c>. Places and lengths count characters.
/// </para>
/// <para>
/// Internal: the callbacks only change the text kept, and the window publishes it after Xlib has returned, so no subscriber runs
/// inside an Xlib call.
/// </para>
/// </remarks>
[DebuggerDisplay("X11Preedit: {_text.Count} characters")]
internal sealed class X11Preedit : IDisposable
{
    /// <summary>The offset of the caret in XIMPreeditDrawCallbackStruct.</summary>
    private const int DrawCaretOffset = 0;

    /// <summary>The offset of the first character changed.</summary>
    private const int DrawFirstOffset = 4;

    /// <summary>The offset of the number of characters changed.</summary>
    private const int DrawLengthOffset = 8;

    /// <summary>The offset of the XIMText pointer.</summary>
    private const int DrawTextOffset = 16;

    /// <summary>The offset of the encoding flag in XIMText.</summary>
    private const int TextWideOffset = 16;

    /// <summary>The offset of the string pointer in XIMText.</summary>
    private const int TextStringOffset = 24;

    /// <summary>The offset of the direction in XIMPreeditCaretCallbackStruct.</summary>
    private const int CaretDirectionOffset = 4;

    /// <summary>The XIMCaretDirection that moves a character forward.</summary>
    private const int ForwardChar = 0;

    /// <summary>The XIMCaretDirection that moves a character back.</summary>
    private const int BackwardChar = 1;

    /// <summary>The XIMCaretDirection that moves to the start of the line.</summary>
    private const int LineStart = 8;

    /// <summary>The XIMCaretDirection that moves to the end of the line.</summary>
    private const int LineEnd = 9;

    /// <summary>The XIMCaretDirection that names a place.</summary>
    private const int AbsolutePosition = 10;

    /// <summary>The most characters kept.</summary>
    private const int MostCharacters = 4096;

    /// <summary>Carries the text being composed.</summary>
    private readonly Signal<TextComposition> _compositions = new();

    /// <summary>The characters being composed.</summary>
    private readonly List<Rune> _text = [];

    /// <summary>The caret's place among the characters.</summary>
    private int _caret;

    /// <summary>Whether the text changed since it was published.</summary>
    private bool _changed;

    /// <summary>Whether the last text published was not empty.</summary>
    private bool _showing;

    /// <summary>Gets a value indicating whether the composition changed since it was last published.</summary>
    internal bool HasChanged => _changed;

    /// <summary>Gets the text being composed. A composition with empty text means it ended.</summary>
    internal IObservable<TextComposition> Compositions => _compositions;

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => _compositions.Dispose();

    /// <summary>Starts a composition, or ends one: either way nothing is composed yet.</summary>
    internal void Reset()
    {
        _changed |= _text.Count > 0;
        _text.Clear();
        _caret = 0;
    }

    /// <summary>Replaces characters as a draw callback says.</summary>
    /// <param name="callData">An XIMPreeditDrawCallbackStruct, or 0.</param>
    internal void Draw(nint callData)
    {
        if (callData == 0)
        {
            return;
        }

        var first = Math.Clamp(Marshal.ReadInt32(callData, DrawFirstOffset), 0, _text.Count);
        var length = Math.Clamp(Marshal.ReadInt32(callData, DrawLengthOffset), 0, _text.Count - first);
        var text = Marshal.ReadIntPtr(callData, DrawTextOffset);

        // A text with no string only changes how the characters look.
        if (text == 0 || Marshal.ReadIntPtr(text, TextStringOffset) != 0)
        {
            _text.RemoveRange(first, length);
            Insert(first, text);
        }

        _caret = Math.Clamp(Marshal.ReadInt32(callData, DrawCaretOffset), 0, _text.Count);
        _changed = true;
    }

    /// <summary>Moves the caret as a caret callback says, and writes back where it is.</summary>
    /// <param name="callData">An XIMPreeditCaretCallbackStruct, or 0.</param>
    internal void Move(nint callData)
    {
        if (callData == 0)
        {
            return;
        }

        var position = Marshal.ReadInt32(callData);
        var caret = Marshal.ReadInt32(callData, CaretDirectionOffset) switch
        {
            ForwardChar => _caret + 1,
            BackwardChar => _caret - 1,
            LineStart => 0,
            LineEnd => _text.Count,
            AbsolutePosition => position,
            _ => _caret,
        };
        caret = Math.Clamp(caret, 0, _text.Count);
        _changed |= caret != _caret;
        _caret = caret;
        Marshal.WriteInt32(callData, caret);
    }

    /// <summary>Publishes the text when it changed since the last time.</summary>
    internal void Publish()
    {
        if (!_changed)
        {
            return;
        }

        _changed = false;
        if (_text.Count == 0)
        {
            if (_showing)
            {
                _showing = false;
                _compositions.OnNext(new(string.Empty, -1, -1));
            }

            return;
        }

        var builder = new StringBuilder();
        var cursor = 0;
        for (var i = 0; i < _text.Count; i++)
        {
            cursor += i < _caret ? _text[i].Utf16SequenceLength : 0;
            _ = builder.Append(_text[i].ToString());
        }

        _showing = true;
        _compositions.OnNext(new(builder.ToString(), cursor, cursor));
    }

    /// <summary>Inserts the characters of an XIMText.</summary>
    /// <param name="at">Where they go.</param>
    /// <param name="text">The XIMText, or 0 for none.</param>
    private void Insert(int at, nint text)
    {
        if (text == 0)
        {
            return;
        }

        var count = Math.Min((ushort)Marshal.ReadInt16(text), MostCharacters - _text.Count);
        var characters = Marshal.ReadIntPtr(text, TextStringOffset);
        if (Marshal.ReadInt32(text, TextWideOffset) != 0)
        {
            // wchar_t holds a whole scalar value on Linux.
            for (var i = 0; i < count; i++)
            {
                var value = Marshal.ReadInt32(characters, i * sizeof(int));
                _text.Insert(at + i, Rune.IsValid(value) ? new(value) : Rune.ReplacementChar);
            }

            return;
        }

        var added = 0;
        foreach (var rune in (Marshal.PtrToStringUTF8(characters)!).EnumerateRunes())
        {
            if (added >= count)
            {
                return;
            }

            _text.Insert(at + added, rune);
            added++;
        }
    }
}
