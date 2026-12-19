// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel.DataAnnotations;
using System.Runtime.CompilerServices;
using System.Text;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Edits a text field from the keyboard as desktop text fields do: typing replaces the selection, the arrows move by character
/// and with Control by word, Shift extends the selection, Home and End go to the ends, Backspace and Delete take the selection
/// or the character beside the caret, Control+A selects all, and Control+C, X and V copy, cut and paste.
/// </summary>
public static class ElementTextInput
{
    /// <summary>The characters of a surrogate pair, which the caret steps over as one letter.</summary>
    private const int SurrogatePairLength = 2;

    /// <summary>Inserts a character at the caret, in place of any selection, as typing does.</summary>
    /// <param name="field">The field.</param>
    /// <param name="character">The character.</param>
    public static void Insert(TextField field, Rune character)
    {
        ArgumentNullException.ThrowIfNull(field);
        Span<char> encoded = stackalloc char[2];
        var length = character.EncodeToUtf16(encoded);
        Replace(field, encoded[..length]);
    }

    /// <summary>Puts text at the caret in place of any selection, as pasting does; line breaks become spaces, as the field has one line.</summary>
    /// <param name="field">The field.</param>
    /// <param name="text">The text.</param>
    public static void Paste(TextField field, string text)
    {
        ArgumentNullException.ThrowIfNull(field);
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        var lines = text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
        Replace(field, field.Kind == TextFieldKind.MultiLine ? lines : lines.Replace('\n', ' '));
    }

    /// <summary>Gets the room a field keeps at its end: a search field's clear button while it holds text.</summary>
    /// <param name="look">The look.</param>
    /// <param name="field">The field.</param>
    /// <returns>The room in device pixels.</returns>
    public static double EndRoom(Painting.ControlLook look, TextField field)
    {
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(field);
        return field.Kind == TextFieldKind.Search && field.Text.Length > 0 ? look.Metrics.ControlHeight : 0;
    }

    /// <summary>Measures a field: one line or its rows, and the band for its error message when it has one.</summary>
    /// <param name="look">The look.</param>
    /// <param name="field">The field.</param>
    /// <returns>The size.</returns>
    public static Painting.ControlSize Measure(Painting.ControlLook look, TextField field)
    {
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(field);
        var box = field.Kind == TextFieldKind.MultiLine ? ElementTextArea.Measure(look, field) : Painting.TextFieldPainter.Measure(look, field.Columns);
        return field.Error.Length == 0 ? box : box with { Height = box.Height + ErrorHeight(look) };
    }

    /// <summary>Gets a field's states beyond the pointer and keyboard: read-only, and invalid while it has an error.</summary>
    /// <param name="field">The field.</param>
    /// <param name="state">Its other states.</param>
    /// <returns>The states.</returns>
    public static Painting.ControlState StateOf(TextField field, Painting.ControlState state)
    {
        ArgumentNullException.ThrowIfNull(field);
        state |= field.IsReadOnly ? Painting.ControlState.ReadOnly : Painting.ControlState.None;
        return field.Error.Length > 0 ? state | Painting.ControlState.Invalid : state;
    }

    /// <summary>Gets a field's box: all of it, or the part above its error message.</summary>
    /// <param name="look">The look.</param>
    /// <param name="field">The field.</param>
    /// <returns>The box.</returns>
    public static Core.Layout.LayoutRect BoxOf(Painting.ControlLook look, TextField field)
    {
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(field);
        var bounds = field.Bounds;
        return field.Error.Length == 0 ? bounds : bounds with { Height = Math.Max(0, bounds.Height - ErrorHeight(look)) };
    }

    /// <summary>Gets the height of the band an error message takes under a field.</summary>
    /// <param name="look">The look.</param>
    /// <returns>The height.</returns>
    public static double ErrorHeight(Painting.ControlLook look)
    {
        ArgumentNullException.ThrowIfNull(look);
        return look.Metrics.RowHeight;
    }

    /// <summary>Gets the box of a search field's clear button.</summary>
    /// <param name="look">The look.</param>
    /// <param name="field">The field.</param>
    /// <returns>The button's box.</returns>
    public static Core.Layout.LayoutRect ClearBounds(Painting.ControlLook look, TextField field)
    {
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(field);
        var side = look.Metrics.ControlHeight;
        var bounds = BoxOf(look, field);
        return new(bounds.Right - side, bounds.Y + ((bounds.Height - side) / Divisors.Half), side, side);
    }

    /// <summary>Lets a field use an editing key without a clipboard.</summary>
    /// <param name="field">The field.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool Key(TextField field, Key key) => Key(field, key, KeyModifiers.None, null);

    /// <summary>Lets a field use an editing key, with its host's conventions, or the running platform's when it has no host.</summary>
    /// <param name="field">The field.</param>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers held.</param>
    /// <param name="clipboard">The clipboard copy, cut and paste use, or <see langword="null"/> for none.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool Key(TextField field, Key key, KeyModifiers held, ITextClipboard? clipboard)
    {
        ArgumentNullException.ThrowIfNull(field);
        return Key(field, key, held, clipboard, ElementChanges.Owner(field)?.Conventions ?? InputConventions.Gnome);
    }

    /// <summary>Lets a field use an editing key.</summary>
    /// <param name="field">The field.</param>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers held.</param>
    /// <param name="clipboard">The clipboard copy, cut and paste use, or <see langword="null"/> for none.</param>
    /// <param name="conventions">The platform's conventions: which modifier moves by word, and whether Command with an arrow goes to an end.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    public static bool Key(TextField field, Key key, KeyModifiers held, ITextClipboard? clipboard, in InputConventions conventions)
    {
        ArgumentNullException.ThrowIfNull(field);
        if ((held & KeyModifiers.Control) != 0 && Command(field, key, clipboard))
        {
            return true;
        }

        if (key == Core.Input.Key.Escape && field.Kind == TextFieldKind.Search && field.Text.Length > 0)
        {
            field.Edit(string.Empty, 0);
            return true;
        }

        // Control with Enter is left to the default button, so a form with a field of several lines is finished from the keyboard.
        if (key == Core.Input.Key.Enter && field.Kind == TextFieldKind.MultiLine && (held & KeyModifiers.Control) == 0)
        {
            Replace(field, "\n");
            return true;
        }

        return Move(field, key, held, conventions) || Delete(field, key);
    }

    /// <summary>Gets the characters of the code point after the caret: two for a surrogate pair, else one.</summary>
    /// <param name="text">The text.</param>
    /// <param name="caret">The caret, from the start of the text to its end.</param>
    /// <returns>The characters.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The caret is outside the text.</exception>
    public static int StepForward(string text, [Range(0, int.MaxValue)] int caret)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentOutOfRangeException.ThrowIfNegative(caret);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(caret, text.Length);
        return caret + 1 < text.Length && char.IsHighSurrogate(text[caret]) && char.IsLowSurrogate(text[caret + 1]) ? SurrogatePairLength : 1;
    }

    /// <summary>Gets what a single line of a field draws, with any text being composed in it.</summary>
    /// <param name="field">The field.</param>
    /// <param name="placeholder">The hint shown while it is empty.</param>
    /// <param name="scroll">How far it is scrolled.</param>
    /// <param name="endRoom">The room kept at its end.</param>
    /// <returns>The content.</returns>
    internal static Painting.TextFieldContent ContentOf(TextField field, string placeholder, double scroll, double endRoom)
    {
        var shown = field.Composed;
        return new(shown.Text, placeholder, shown.Caret, shown.SelectionStart, shown.SelectionLength, scroll)
        {
            EndRoom = endRoom,
            ComposedStart = shown.Start,
            ComposedLength = shown.Length,
            Underlines = field.Underlines,
        };
    }

    /// <summary>Handles the Control shortcuts: select all, copy, cut and paste.</summary>
    /// <param name="field">The field.</param>
    /// <param name="key">The key.</param>
    /// <param name="clipboard">The clipboard.</param>
    /// <returns><see langword="true"/> when the key was a shortcut.</returns>
    private static bool Command(TextField field, Key key, ITextClipboard? clipboard)
    {
        switch (key)
        {
            case Core.Input.Key.A:
            {
                field.Select(0, field.Text.Length);
                return true;
            }

            case Core.Input.Key.C or Core.Input.Key.X:
            {
                // A password is never put on the clipboard, where other apps could read it.
                if (clipboard is not null && field.SelectionLength > 0 && field.Kind != TextFieldKind.Password)
                {
                    clipboard.SetText(field.SelectedText);
                    if (key == Core.Input.Key.X)
                    {
                        Replace(field, []);
                    }
                }

                return true;
            }

            case Core.Input.Key.V:
            {
                if (clipboard?.GetText() is { } text)
                {
                    Paste(field, text);
                }

                return true;
            }

            default:
            {
                return false;
            }
        }
    }

    /// <summary>
    /// Moves the caret for the arrows, Home and End; the platform's word modifier moves by word, Command with an arrow goes to an end
    /// on macOS, and Shift extends the selection.
    /// </summary>
    /// <param name="field">The field.</param>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers held.</param>
    /// <param name="conventions">The platform's conventions.</param>
    /// <returns><see langword="true"/> when the key moves the caret.</returns>
    private static bool Move(TextField field, Key key, KeyModifiers held, in InputConventions conventions)
    {
        var text = field.Text;
        var caret = field.Caret;
        var toEnd = conventions.CommandArrows && (held & KeyModifiers.Control) != 0;
        var byWord = !toEnd && (held & conventions.Word) != 0;
        var extend = (held & KeyModifiers.Shift) != 0;
        int? to = EndKey(key, toEnd) switch
        {
            Core.Input.Key.Left when !extend && field.SelectionLength > 0 => field.SelectionStart,
            Core.Input.Key.Right when !extend && field.SelectionLength > 0 => field.SelectionStart + field.SelectionLength,
            Core.Input.Key.Left => byWord ? WordBefore(text, caret) : caret - StepBack(text, caret),
            Core.Input.Key.Right => byWord ? WordAfter(text, caret) : caret + StepForward(text, caret),
            Core.Input.Key.Home => 0,
            Core.Input.Key.End => text.Length,
            _ => null,
        };
        if (to is not { } place)
        {
            return false;
        }

        field.MoveCaret(place, extend);
        return true;
    }

    /// <summary>Turns Command with Left or Right into Home or End, as macOS does.</summary>
    /// <param name="key">The key.</param>
    /// <param name="toEnd">Whether Command is held where it goes to an end.</param>
    /// <returns>The key to act on.</returns>
    private static Key EndKey(Key key, bool toEnd) => (toEnd, key) switch
    {
        (true, Core.Input.Key.Left) => Core.Input.Key.Home,
        (true, Core.Input.Key.Right) => Core.Input.Key.End,
        _ => key,
    };

    /// <summary>Deletes the selection, or the character before the caret for Backspace or after it for Delete.</summary>
    /// <param name="field">The field.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the key was one of the two.</returns>
    private static bool Delete(TextField field, Key key)
    {
        if (key is not (Core.Input.Key.Back or Core.Input.Key.Delete))
        {
            return false;
        }

        if (field.MaskSlots.Length > 0)
        {
            TextMasks.Delete(field, key == Core.Input.Key.Back);
            return true;
        }

        if (field.SelectionLength > 0)
        {
            Replace(field, []);
            return true;
        }

        var text = field.Text;
        var caret = field.Caret;
        if (key == Core.Input.Key.Back && caret > 0)
        {
            var back = StepBack(text, caret);
            field.Commit(string.Concat(text.AsSpan(0, caret - back), text.AsSpan(caret)), caret - back);
        }
        else if (key == Core.Input.Key.Delete && caret < text.Length)
        {
            field.Commit(string.Concat(text.AsSpan(0, caret), text.AsSpan(caret + StepForward(text, caret))), caret);
        }

        return true;
    }

    /// <summary>Puts text in place of the selection, or at the caret, and leaves the caret after it.</summary>
    /// <param name="field">The field.</param>
    /// <param name="insert">The text.</param>
    private static void Replace(TextField field, ReadOnlySpan<char> insert)
    {
        if (!field.Rules.IsActive)
        {
            Place(field, insert);
            return;
        }

        // The rules shape what goes in, so the caret lands after what was kept, and a character the rules refuse leaves the selection alone.
        Span<char> stack = stackalloc char[ShapedInsert.StackLength];
        var end = field.SelectionStart + field.SelectionLength;
        var room = TextInputRules.Room(field.Rules, field.Text, field.SelectionStart, end, insert.Length);
        using var shaped = ShapedInsert.Of(field.Rules, insert, field.Kind == TextFieldKind.MultiLine, room, stack);
        if (shaped.Text.IsEmpty && shaped.Refusal != TextRefusal.None)
        {
            field.Refuse(shaped.Refusal);
            return;
        }

        Place(field, shaped.Text);
        if (shaped.Refusal != TextRefusal.None)
        {
            field.Refuse(shaped.Refusal);
        }
    }

    /// <summary>Puts text, already shaped by the rules, in place of the selection, or at the caret.</summary>
    /// <param name="field">The field.</param>
    /// <param name="insert">The text.</param>
    private static void Place(TextField field, ReadOnlySpan<char> insert)
    {
        if (field.MaskSlots.Length > 0)
        {
            TextMasks.Replace(field, insert);
            return;
        }

        var text = field.Text;
        var start = field.SelectionStart;
        var end = start + field.SelectionLength;
        field.Commit(string.Concat(text.AsSpan(0, start), insert, text.AsSpan(end)), start + insert.Length);
    }

    /// <summary>Gets the start of the word before the caret, past any spaces.</summary>
    /// <param name="text">The text.</param>
    /// <param name="caret">The caret.</param>
    /// <returns>The place.</returns>
    private static int WordBefore(string text, int caret)
    {
        var at = caret;
        while (at > 0 && char.IsWhiteSpace(text[at - 1]))
        {
            at--;
        }

        while (at > 0 && !char.IsWhiteSpace(text[at - 1]))
        {
            at--;
        }

        return at;
    }

    /// <summary>Gets the end of the word after the caret, past any spaces.</summary>
    /// <param name="text">The text.</param>
    /// <param name="caret">The caret.</param>
    /// <returns>The place.</returns>
    private static int WordAfter(string text, int caret)
    {
        var at = caret;
        while (at < text.Length && char.IsWhiteSpace(text[at]))
        {
            at++;
        }

        while (at < text.Length && !char.IsWhiteSpace(text[at]))
        {
            at++;
        }

        return at;
    }

    /// <summary>Gets the characters of the code point before the caret: two for a surrogate pair, else one.</summary>
    /// <param name="text">The text.</param>
    /// <param name="caret">The caret.</param>
    /// <returns>The characters.</returns>
    private static int StepBack(string text, int caret) =>
        caret > 1 && char.IsLowSurrogate(text[caret - 1]) && char.IsHighSurrogate(text[caret - SurrogatePairLength]) ? SurrogatePairLength : 1;
}
