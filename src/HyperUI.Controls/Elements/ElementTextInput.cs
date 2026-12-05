// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using HyperUI.Core.Input;

namespace HyperUI.Controls.Elements;

/// <summary>Edits a text field from the keyboard: typing at the caret, deleting either side of it, and moving it.</summary>
public static class ElementTextInput
{
    /// <summary>Inserts a character at the caret, as typing does.</summary>
    /// <param name="field">The field.</param>
    /// <param name="character">The character.</param>
    public static void Insert(TextField field, Rune character)
    {
        ArgumentNullException.ThrowIfNull(field);
        Span<char> encoded = stackalloc char[2];
        var length = character.EncodeToUtf16(encoded);
        var caret = field.Caret;
        var text = field.Text;
        field.Edit(string.Concat(text.AsSpan(0, caret), encoded[..length], text.AsSpan(caret)), caret + length);
    }

    /// <summary>Lets a field use an editing key.</summary>
    /// <param name="field">The field.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    public static bool Key(TextField field, Key key)
    {
        ArgumentNullException.ThrowIfNull(field);
        var caret = field.Caret;
        var text = field.Text;
        switch (key)
        {
            case Core.Input.Key.Left:
            {
                field.MoveCaret(caret - StepBack(text, caret));
                return true;
            }

            case Core.Input.Key.Right:
            {
                field.MoveCaret(caret + StepForward(text, caret));
                return true;
            }

            case Core.Input.Key.Home:
            {
                field.MoveCaret(0);
                return true;
            }

            case Core.Input.Key.End:
            {
                field.MoveCaret(text.Length);
                return true;
            }

            default:
            {
                return Delete(field, key, text, caret);
            }
        }
    }

    /// <summary>Deletes the character before the caret for Backspace, or after it for Delete.</summary>
    /// <param name="field">The field.</param>
    /// <param name="key">The key.</param>
    /// <param name="text">The text.</param>
    /// <param name="caret">The caret.</param>
    /// <returns><see langword="true"/> when the key was one of the two.</returns>
    private static bool Delete(TextField field, Key key, string text, int caret)
    {
        if (key == Core.Input.Key.Back && caret > 0)
        {
            var back = StepBack(text, caret);
            field.Edit(string.Concat(text.AsSpan(0, caret - back), text.AsSpan(caret)), caret - back);
            return true;
        }

        if (key == Core.Input.Key.Delete && caret < text.Length)
        {
            field.Edit(string.Concat(text.AsSpan(0, caret), text.AsSpan(caret + StepForward(text, caret))), caret);
            return true;
        }

        return key is Core.Input.Key.Back or Core.Input.Key.Delete;
    }

    /// <summary>Gets the characters of the code point before the caret: two for a surrogate pair, else one.</summary>
    /// <param name="text">The text.</param>
    /// <param name="caret">The caret.</param>
    /// <returns>The characters.</returns>
    private static int StepBack(string text, int caret) =>
        caret > 1 && char.IsLowSurrogate(text[caret - 1]) && char.IsHighSurrogate(text[caret - 1 - 1]) ? 1 + 1 : 1;

    /// <summary>Gets the characters of the code point after the caret: two for a surrogate pair, else one.</summary>
    /// <param name="text">The text.</param>
    /// <param name="caret">The caret.</param>
    /// <returns>The characters.</returns>
    private static int StepForward(string text, int caret) =>
        caret + 1 < text.Length && char.IsHighSurrogate(text[caret]) && char.IsLowSurrogate(text[caret + 1]) ? 1 + 1 : 1;
}
