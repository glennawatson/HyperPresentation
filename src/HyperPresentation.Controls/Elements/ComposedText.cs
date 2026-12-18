// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// What a text field shows while an input method composes in it: the text the field shows, with the composed text in place of the
/// selection. The composed text is not part of <see cref="TextField.Text"/> until the input method commits it, and a password
/// field shows it as dots. With nothing composed every member gives what the field itself does.
/// </summary>
[DebuggerDisplay("ComposedText: {Length} composed")]
public sealed class ComposedText
{
    /// <summary>The dot a password shows for each character.</summary>
    internal const char MaskCharacter = '•';

    /// <summary>The field composed in.</summary>
    private readonly TextField _field;

    /// <summary>The composition, or <see langword="null"/> while nothing is composed.</summary>
    private TextComposition? _composition;

    /// <summary>The text shown with the composition in it, or <see langword="null"/> until it is built.</summary>
    private string? _text;

    /// <summary>The field's text the built text was made from.</summary>
    private string? _from;

    /// <summary>Where in the field's text the composition went when the text was built.</summary>
    private int _at;

    /// <summary>How many selected characters the composition covered when the text was built.</summary>
    private int _over;

    /// <summary>The kind of field the text was built for.</summary>
    private TextFieldKind _kind;

    /// <summary>Initializes a new instance of the <see cref="ComposedText"/> class.</summary>
    /// <param name="field">The field composed in.</param>
    internal ComposedText(TextField field) => _field = field;

    /// <summary>Gets a value indicating whether an input method is composing in the field.</summary>
    public bool IsComposing => _composition is not null;

    /// <summary>Gets the text to draw and measure; the same string until it changes, so frames make none.</summary>
    public string Text
    {
        get
        {
            var shown = _field.Shown;
            if (_composition is not { } composition)
            {
                return shown;
            }

            var at = _field.SelectionStart;
            var over = _field.SelectionLength;
            if (_text is null || !ReferenceEquals(_from, shown) || _at != at || _over != over || _kind != _field.Kind)
            {
                _from = shown;
                _at = at;
                _over = over;
                _kind = _field.Kind;
                _text = string.Concat(shown.AsSpan(0, at), Safe(composition.Text, _field.Kind), shown.AsSpan(at + over));
            }

            return _text;
        }
    }

    /// <summary>Gets where the composed text starts, in characters of <see cref="Text"/>.</summary>
    public int Start => _composition is null ? 0 : _field.SelectionStart;

    /// <summary>Gets how many characters are composed; 0 for none.</summary>
    public int Length => _composition?.Text.Length ?? 0;

    /// <summary>Gets the cursor, in characters of <see cref="Text"/>: the input method's, or after the composed text when it gives none.</summary>
    public int Caret
    {
        get
        {
            if (_composition is not { } composition)
            {
                return _field.Caret;
            }

            var cursor = composition.CursorEnd < 0 ? composition.Text.Length : Math.Min(composition.CursorEnd, composition.Text.Length);
            return _field.SelectionStart + cursor;
        }
    }

    /// <summary>Gets where the highlight starts in <see cref="Text"/>: the field's selection, or the part of the composition being converted.</summary>
    public int SelectionStart => _composition is null ? _field.SelectionStart : _field.SelectionStart + Math.Min(From, To);

    /// <summary>Gets how many characters are highlighted; 0 for none.</summary>
    public int SelectionLength => _composition is null ? _field.SelectionLength : Math.Abs(To - From);

    /// <summary>Gets one end of the input method's highlight, within the composed text.</summary>
    private int From => _composition is { CursorStart: >= 0, CursorEnd: >= 0 } composition ? Math.Min(composition.CursorStart, composition.Text.Length) : 0;

    /// <summary>Gets the other end of the input method's highlight, within the composed text.</summary>
    private int To => _composition is { CursorStart: >= 0, CursorEnd: >= 0 } composition ? Math.Min(composition.CursorEnd, composition.Text.Length) : 0;

    /// <summary>Gives the place in the field's own text of a place in <see cref="Text"/>.</summary>
    /// <param name="index">The place in the shown text; a place inside the composition is where the composition goes.</param>
    /// <returns>The place in the field's text.</returns>
    public int TextIndexOf(int index)
    {
        if (_composition is null || index <= _field.SelectionStart)
        {
            return index;
        }

        return index < _field.SelectionStart + Length ? _field.SelectionStart : index - Length + _field.SelectionLength;
    }

    /// <summary>Takes the input method's composition, or ends it.</summary>
    /// <param name="composition">The composition; one with no text, or <see langword="null"/>, ends it.</param>
    /// <returns><see langword="true"/> when what the field shows changed.</returns>
    internal bool Take(TextComposition? composition)
    {
        var taken = string.IsNullOrEmpty(composition?.Text) ? null : composition;
        if (Equals(taken, _composition))
        {
            return false;
        }

        _composition = taken;
        _text = null;
        return true;
    }

    /// <summary>Makes composed text safe to show: dots in a password field, and no control characters but a multi-line field's breaks.</summary>
    /// <param name="composed">The composed text, which another program gave.</param>
    /// <param name="kind">The field's kind.</param>
    /// <returns>Text of the same length, so positions in it still hold.</returns>
    private static string Safe(string composed, TextFieldKind kind)
    {
        if (kind == TextFieldKind.Password)
        {
            return new(MaskCharacter, composed.Length);
        }

        return string.Create(composed.Length, new ComposedSource(composed, kind == TextFieldKind.MultiLine), static (shown, source) =>
        {
            for (var i = 0; i < shown.Length; i++)
            {
                var character = source.Text[i];
                shown[i] = char.IsControl(character) && !(source.Lines && character == '\n') ? ' ' : character;
            }
        });
    }

    /// <summary>What composed text is made safe from.</summary>
    /// <param name="Text">The composed text.</param>
    /// <param name="Lines">Whether line breaks are kept.</param>
    private readonly record struct ComposedSource(string Text, bool Lines);
}
