// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Declarative;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>A one-line text field.</summary>
[GeneratedElement(ElementShape.Plain)]
[DebuggerDisplay("TextField {Name}: {Text}")]
public sealed partial class TextField
{
    /// <summary>The width of a field, in average characters, when none is asked for.</summary>
    private const int DefaultColumns = 24;

    /// <summary>The lines a multi-line field shows when none are asked for.</summary>
    private const int DefaultRows = 4;

    /// <summary>The dot a password shows for each character.</summary>
    private const char MaskCharacter = '\u2022';

    /// <summary>Signals each edit the user makes.</summary>
    private readonly Signal<string> _textChanged = new();

    /// <summary>The text.</summary>
    private string _text = string.Empty;

    /// <summary>The caret, in characters.</summary>
    private int _caret;

    /// <summary>The dots last shown for a password.</summary>
    private string _bullets = string.Empty;

    /// <summary>The other end of the selection, in characters; the caret's place when nothing is selected.</summary>
    private int _anchor;

    /// <summary>Gets or sets the text. Setting it from code signals nothing and puts the caret at the end.</summary>
    [UserChanges(nameof(TextChanged))]
    public string Text
    {
        get => _text;
        set
        {
            if (!SetPaint(ref _text, Shape(value)))
            {
                return;
            }

            _caret = _text.Length;
            _anchor = _caret;

            // Text set from code shows from its top, as a document opens at its start, though the caret waits at the end.
            ScrollTop = 0;
            KeptCaret = _caret;
        }
    }

    /// <summary>Gets or sets what the field holds: plain text, a password, or a search.</summary>
    public TextFieldKind Kind
    {
        get;
        set => SetPaint(ref field, value);
    }

    /// <summary>Gets or sets the hint shown while the field is empty.</summary>
    [DisplayText]
    public string Placeholder
    {
        get;
        set => SetPaint(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>Gets or sets the width of the field in average characters, used when it is measured.</summary>
    public int Columns
    {
        get;
        set => SetLayout(ref field, Math.Max(1, value));
    } = DefaultColumns;

    /// <summary>Gets or sets a value indicating whether the user can select and copy the text but not change it.</summary>
    public bool IsReadOnly
    {
        get;
        set => SetPaint(ref field, value);
    }

    /// <summary>
    /// Gets or sets why the text is not valid, shown under the field in the warning colour with the field outlined, and read to screen
    /// readers; empty when it is valid.
    /// </summary>
    [DisplayText]
    public string Error
    {
        get;
        set => SetLayout(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>
    /// Gets or sets the suggestions offered as the user types: those that hold the text open in a list under the field, as an
    /// auto-complete box or an editable combo box does. Empty offers none.
    /// </summary>
    public IReadOnlyList<string> Suggestions
    {
        get;
        set => SetPaint(ref field, value ?? []);
    } = [];

    /// <summary>
    /// Gets or sets the mask the text keeps to, as a masked text box's: <c>0</c> a digit and <c>9</c> an optional one, <c>L</c> a letter
    /// and <c>?</c> an optional one, <c>A</c> a letter or digit and <c>a</c> an optional one, <c>&amp;</c> any character and <c>C</c> an
    /// optional one, <c>\</c> before a character to write it as it is, and any other character written as it is. Empty places show
    /// <c>_</c>. Empty for no mask.
    /// </summary>
    public string Mask
    {
        get;
        set
        {
            if (!SetLayout(ref field, value ?? string.Empty))
            {
                return;
            }

            MaskSlots = TextMasks.Parse(field);
            _text = Shape(_text);
            _caret = Math.Min(_caret, _text.Length);
            _anchor = Math.Min(_anchor, _text.Length);
        }
    } = string.Empty;

    /// <summary>Gets or sets the number of lines a multi-line field shows before it scrolls.</summary>
    public int Rows
    {
        get;
        set => SetLayout(ref field, Math.Max(1, value));
    } = DefaultRows;

    /// <summary>Gets the caret, in characters from the start.</summary>
    public int Caret => Math.Min(_caret, _text.Length);

    /// <summary>Gets where the selection starts, in characters; the caret when nothing is selected.</summary>
    public int SelectionStart => Math.Min(Math.Min(_anchor, _text.Length), Caret);

    /// <summary>Gets how many characters are selected.</summary>
    public int SelectionLength => Math.Abs(Math.Min(_anchor, _text.Length) - Caret);

    /// <summary>Gets the selected text, or empty.</summary>
    public string SelectedText => SelectionLength == 0 ? string.Empty : _text.Substring(SelectionStart, SelectionLength);

    /// <summary>Gets a value indicating whether every place of the mask the user must fill holds a character; always true with no mask.</summary>
    public bool IsMaskComplete => MaskSlots.Length == 0 || TextMasks.IsComplete(MaskSlots, _text);

    /// <summary>Gets the characters typed into the mask's places, without its literals or empty places; the text itself with no mask.</summary>
    public string EnteredText => MaskSlots.Length == 0 ? _text : TextMasks.Entered(MaskSlots, _text);

    /// <summary>Gets the edits the user makes, with the new text. Text set from code is not signalled, so a binding never echoes.</summary>
    public IObservable<string> TextChanged => _textChanged;

    /// <summary>Gets the text as drawn and measured: dots for a password, kept until the text changes so frames make no strings.</summary>
    public string Shown
    {
        get
        {
            if (Kind != TextFieldKind.Password)
            {
                return _text;
            }

            if (_bullets.Length != _text.Length)
            {
                _bullets = new(MaskCharacter, _text.Length);
            }

            return _bullets;
        }
    }

    /// <summary>Gets how far the text is scrolled to keep the caret in view, in device pixels.</summary>
    public double Scroll { get; internal set; }

    /// <summary>Gets how far a multi-line field is scrolled down its lines.</summary>
    public double ScrollTop { get; internal set; }

    /// <summary>Gets the caret position a multi-line field last scrolled into view, so the wheel can scroll away from a caret that has not moved.</summary>
    public int KeptCaret { get; internal set; } = -1;

    /// <summary>Gets the places of the mask, read once each time it changes; empty with no mask.</summary>
    public MaskSlot[] MaskSlots { get; private set; } = [];

    /// <summary>Gets the list the matching suggestions open in, under the field.</summary>
    public ListView SuggestionList => field ??= ElementChanges.Adopt(new ListView(), this);

    /// <summary>Gets the suggestions that match the text now, kept so typing reuses one list.</summary>
    public List<string> Matches { get; } = [];

    /// <summary>Gets a multi-line field's wrapped lines.</summary>
    public TextLines Lines { get; } = new();

    /// <summary>Replaces the text as the user would, signalling the edit, and places the caret.</summary>
    /// <param name="text">The new text.</param>
    /// <param name="caret">The caret, in characters.</param>
    public void Edit(string text, int caret)
    {
        if (!IsEnabled || IsReadOnly)
        {
            return;
        }

        var changed = SetPaint(ref _text, Shape(text));
        MoveCaret(caret, false);
        if (!changed)
        {
            return;
        }

        _textChanged.OnNext(_text);
    }

    /// <summary>Moves the caret, letting go of any selection.</summary>
    /// <param name="caret">The caret, in characters; kept within the text.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void MoveCaret(int caret) => MoveCaret(caret, false);

    /// <summary>Moves the caret, keeping the selection's other end where it is when <paramref name="extend"/> is set, as Shift does.</summary>
    /// <param name="caret">The caret, in characters; kept within the text.</param>
    /// <param name="extend">Whether to select from the selection's other end to the new caret.</param>
    public void MoveCaret(int caret, bool extend)
    {
        _caret = Math.Clamp(caret, 0, _text.Length);
        _anchor = extend ? Math.Min(_anchor, _text.Length) : _caret;
        Invalidate(false);
    }

    /// <summary>Selects a run of the text, with the caret at its end.</summary>
    /// <param name="start">The first character.</param>
    /// <param name="length">The characters selected.</param>
    public void Select(int start, int length)
    {
        var from = Math.Clamp(start, 0, _text.Length);
        _anchor = from;
        _caret = Math.Clamp(from + Math.Max(0, length), 0, _text.Length);
        Invalidate(false);
    }

    /// <summary>Puts text into the shape of the mask, when there is one.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The text to keep.</returns>
    private string Shape(string? text) => MaskSlots.Length == 0 ? text ?? string.Empty : TextMasks.Apply(MaskSlots, text ?? string.Empty);

    /// <summary>Completes the element's change signals once it is disposed.</summary>
    private void Release()
    {
        _textChanged.OnCompleted();
        _textChanged.Dispose();
    }
}
