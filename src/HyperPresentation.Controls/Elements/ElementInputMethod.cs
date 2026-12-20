// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Elements;

/// <summary>What the desktop's input method is told about the control with the focus.</summary>
public static class ElementInputMethod
{
    /// <summary>Describes the focused control to the input method: where its text cursor is, what its text is for and how to treat it.</summary>
    /// <param name="look">The look the control was laid out with.</param>
    /// <param name="focused">The element with the focus, if any.</param>
    /// <returns>The state, or <see langword="null"/> when the element takes no typed text.</returns>
    public static TextInputState? StateOf(ControlLook look, IElement? focused)
    {
        ArgumentNullException.ThrowIfNull(look);
        return focused is null || !ElementInput.IsUsable(focused) ? null : Describe(look, focused);
    }

    /// <summary>
    /// Shows the text an input method is composing in the focused field, or ends it. A host that reads a window's compositions
    /// itself passes each one here; <see cref="Hosting.UiWindow"/> already does.
    /// </summary>
    /// <param name="host">The host.</param>
    /// <param name="composition">The composition; one with no text ends it.</param>
    public static void Compose(ElementHost host, TextComposition composition)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(composition);
        var focused = host.Focused;
        if (FieldOf(focused) is not { } field)
        {
            return;
        }

        if (field.Composed.Take(ElementInput.IsUsable(focused!) && !field.IsReadOnly ? composition : null))
        {
            field.Invalidate(false);
        }
    }

    /// <summary>Gets the box of a text field's caret.</summary>
    /// <param name="look">The look the field is drawn with.</param>
    /// <param name="field">The field.</param>
    /// <returns>The box within the window.</returns>
    public static LayoutRect CaretBoundsOf(ControlLook look, TextField field)
    {
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(field);
        return CaretOf(look, field);
    }

    /// <summary>Deletes the text an input method takes away beside the cursor. A field whose text it is not told is left alone.</summary>
    /// <param name="host">The host.</param>
    /// <param name="deletion">How much it takes.</param>
    /// <returns><see langword="true"/> when a field took it.</returns>
    internal static bool Delete(ElementHost host, SurroundingDeletion deletion)
    {
        if (Editable(host) is not { } field)
        {
            return false;
        }

        DeleteAround(field, deletion.Before, deletion.After);
        return true;
    }

    /// <summary>Selects the text an input method asks for. A field whose text it is not told is left alone.</summary>
    /// <param name="host">The host.</param>
    /// <param name="selection">The text.</param>
    /// <returns><see langword="true"/> when a field took it.</returns>
    internal static bool Select(ElementHost host, SurroundingSelection selection)
    {
        if (Editable(host) is not { } field)
        {
            return false;
        }

        var from = Math.Clamp(selection.Start, 0, field.Text.Length);
        field.Select(from, Math.Clamp(selection.End, from, field.Text.Length) - from);
        return true;
    }

    /// <summary>Removes text being composed from an element, as when it can no longer be typed into.</summary>
    /// <param name="element">The element, if any.</param>
    internal static void EndComposition(IElement? element)
    {
        if (FieldOf(element) is { } field && field.Composed.Take(null))
        {
            field.Invalidate(false);
        }
    }

    /// <summary>Gets the field with the keyboard whose text an input method may change.</summary>
    /// <param name="host">The host.</param>
    /// <returns>The field, or <see langword="null"/>.</returns>
    private static TextField? Editable(ElementHost host) =>
        host.Focused is { } focused && FieldOf(focused) is { IsReadOnly: false } field && ElementInput.IsUsable(focused) && !IsSecret(field) ? field : null;

    /// <summary>Gets the field an element's typed text goes into.</summary>
    /// <param name="element">The element, if any.</param>
    /// <returns>The field, or <see langword="null"/> when the element takes no typed text.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static TextField? FieldOf(IElement? element) => element switch
    {
        TextField field => field,
        NumberBox number => number.Editor,
        _ => null,
    };

    /// <summary>Describes a usable element.</summary>
    /// <param name="look">The look.</param>
    /// <param name="focused">The element.</param>
    /// <returns>The state, or <see langword="null"/> when it takes no typed text.</returns>
    private static TextInputState? Describe(ControlLook look, IElement focused) =>
        focused switch
        {
            TextField { IsReadOnly: false } field => Surrounded(new(AreaOf(CaretOf(look, field)), PurposeOf(field, TextContentPurpose.Normal), HintsOf(field)), field),
            TextField field => new TextInputState(AreaOf(CaretOf(look, field)), PurposeOf(field, TextContentPurpose.Normal), HintsOf(field)) { IsReadOnly = true },
            NumberBox number => Surrounded(new(AreaOf(CaretOf(look, number)), PurposeOf(number.Editor, TextContentPurpose.Number), HintsOf(number.Editor)), number.Editor),
            _ => null,
        };

    /// <summary>Gets the purpose of a field's text: what the field was given, else what its kind and characters say.</summary>
    /// <param name="field">The field.</param>
    /// <param name="otherwise">The purpose when nothing says more.</param>
    /// <returns>The purpose.</returns>
    private static TextContentPurpose PurposeOf(TextField field, TextContentPurpose otherwise) =>
        field switch
        {
            { Kind: TextFieldKind.Password, ContentPurpose: TextContentPurpose.Pin } => TextContentPurpose.Pin,
            { Kind: TextFieldKind.Password } => TextContentPurpose.Password,
            { ContentPurpose: not TextContentPurpose.Normal } => field.ContentPurpose,
            { CharacterSet: TextCharacterSet.Digits } => TextContentPurpose.Digits,
            { CharacterSet: TextCharacterSet.DecimalNumber } => TextContentPurpose.Number,
            _ => otherwise,
        };

    /// <summary>Gets how a field's text should be treated: the field's own hints, and those its kind and casing add.</summary>
    /// <param name="field">The field.</param>
    /// <returns>The hints.</returns>
    private static TextContentHints HintsOf(TextField field)
    {
        var hints = field.ContentHints | (IsSecret(field) ? TextContentHints.HiddenText | TextContentHints.SensitiveData : TextContentHints.None);
        hints |= field.Kind == TextFieldKind.MultiLine ? TextContentHints.Multiline : TextContentHints.None;
        return hints | field.Casing switch
        {
            TextCasing.Upper => TextContentHints.Uppercase,
            TextCasing.Lower => TextContentHints.Lowercase,
            _ => TextContentHints.None,
        };
    }

    /// <summary>Tells whether a field's text is kept from the input method.</summary>
    /// <param name="field">The field.</param>
    /// <returns><see langword="true"/> for a password, a PIN and text marked sensitive.</returns>
    private static bool IsSecret(TextField field) =>
        field.Kind == TextFieldKind.Password
            || field.ContentPurpose is TextContentPurpose.Password or TextContentPurpose.Pin
            || (field.ContentHints & (TextContentHints.HiddenText | TextContentHints.SensitiveData)) != 0;

    /// <summary>Adds a field's text around its cursor to what the input method is told, unless it is secret.</summary>
    /// <param name="state">What it is told.</param>
    /// <param name="field">The field.</param>
    /// <returns>The state.</returns>
    private static TextInputState Surrounded(in TextInputState state, TextField field)
    {
        if (IsSecret(field))
        {
            return state;
        }

        var caret = field.Caret;
        var anchor = caret == field.SelectionStart ? field.SelectionStart + field.SelectionLength : field.SelectionStart;
        return state with { SurroundingText = field.Text, SurroundingCursor = caret, SurroundingAnchor = anchor };
    }

    /// <summary>Deletes text on both sides of a field's cursor, as an edit the user made.</summary>
    /// <param name="field">The field.</param>
    /// <param name="before">How many characters before the cursor.</param>
    /// <param name="after">How many after it.</param>
    private static void DeleteAround(TextField field, int before, int after)
    {
        var text = field.Text;
        var caret = field.Caret;
        var from = caret - Math.Clamp(before, 0, caret);
        var to = caret + Math.Clamp(after, 0, text.Length - caret);

        // Half a surrogate pair is never left behind.
        from = from > 0 && from < text.Length && char.IsSurrogatePair(text[from - 1], text[from]) ? from - 1 : from;
        to = to > 0 && to < text.Length && char.IsSurrogatePair(text[to - 1], text[to]) ? to + 1 : to;
        if (to == from)
        {
            return;
        }

        field.Select(from, to - from);
        _ = ElementTextInput.Key(field, Core.Input.Key.Delete);
    }

    /// <summary>Gets where a field's caret is drawn.</summary>
    /// <param name="look">The look.</param>
    /// <param name="field">The field.</param>
    /// <returns>The box.</returns>
    private static LayoutRect CaretOf(ControlLook look, TextField field)
    {
        var box = ElementTextInput.BoxOf(look, field);
        return field.Kind == TextFieldKind.MultiLine
            ? ElementTextArea.CaretBounds(look, field, box)
            : CaretIn(look, TextFieldPainter.TextArea(look, box, ElementTextInput.EndRoom(look, field)), field.Composed.Text, field.Composed.Caret, field.Scroll);
    }

    /// <summary>Gets a number box's text cursor.</summary>
    /// <param name="look">The look.</param>
    /// <param name="number">The number box, which draws its editor's text beside its stepper.</param>
    /// <returns>The cursor's rectangle in device pixels.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static LayoutRect CaretOf(ControlLook look, NumberBox number) =>
        CaretIn(look, TextFieldPainter.TextArea(look, number.Bounds, StepperPainter.Width(look)), number.Editor.Composed.Text, number.Editor.Composed.Caret, 0);

    /// <summary>Gets the text cursor of one line of text.</summary>
    /// <param name="look">The look.</param>
    /// <param name="area">Where the text is drawn.</param>
    /// <param name="text">The text shown.</param>
    /// <param name="caret">The cursor's place in it.</param>
    /// <param name="scroll">How far the text is scrolled left.</param>
    /// <returns>The cursor's rectangle.</returns>
    private static LayoutRect CaretIn(ControlLook look, in LayoutRect area, string text, int caret, double scroll)
    {
        var x = area.X - scroll + look.Text.Measure(text, Math.Clamp(caret, 0, text.Length), look.Body);
        return new(x, Labels.TopOf(look, area, look.Body), look.Metrics.FocusLine, look.Text.LineHeight(look.Body));
    }

    /// <summary>Rounds a rectangle to whole device pixels.</summary>
    /// <param name="bounds">The rectangle.</param>
    /// <returns>The area.</returns>
    private static TextInputArea AreaOf(in LayoutRect bounds) =>
        new((int)Math.Round(bounds.X), (int)Math.Round(bounds.Y), (int)Math.Round(bounds.Width), (int)Math.Round(bounds.Height));
}
