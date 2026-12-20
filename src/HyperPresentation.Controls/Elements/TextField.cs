// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Shared;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>A one-line text field.</summary>
[DebuggerDisplay("TextField {Name}: {Text}")]
public sealed partial class TextField : IGenerated
{
    /// <summary>The width of a field, in average characters, when none is asked for.</summary>
    private const int DefaultColumns = 24;

    /// <summary>The lines a multi-line field shows when none are asked for.</summary>
    private const int DefaultRows = 4;

    /// <summary>Signals each edit the user makes.</summary>
    private readonly Signal<string> _textChanged = new();

    /// <summary>The signal of text finished with Enter.</summary>
    private readonly Signal<string> _submitted = new();

    /// <summary>The text.</summary>
    private string _text = string.Empty;

    /// <summary>The caret, in characters.</summary>
    private int _caret;

    /// <summary>The dots last shown for a password.</summary>
    private string _bullets = string.Empty;

    /// <summary>The other end of the selection, in characters; the caret's place when nothing is selected.</summary>
    private int _anchor;

    /// <summary>The characters <see cref="AllowedCharacters"/> allows, or <see langword="null"/> for any.</summary>
    private CharacterRanges? _allowed;

    /// <summary>Whether a refusal has been spoken and no edit has been taken since.</summary>
    private int _refusing;

    /// <summary>Gets or sets the text. Setting it from code signals nothing and puts the caret at the end.</summary>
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

    /// <summary>Gets or sets what the text is for, told to the desktop's input method. A password field says so by its kind.</summary>
    public TextContentPurpose ContentPurpose
    {
        get;
        set => SetPaint(ref field, value);
    }

    /// <summary>Gets or sets how the input method should treat the text, beside what the field's kind and casing already say.</summary>
    public TextContentHints ContentHints
    {
        get;
        set => SetPaint(ref field, value);
    }

    /// <summary>Gets or sets the hint shown while the field is empty.</summary>
    [System.ComponentModel.Localizable(true)]
    public string Placeholder
    {
        get;
        set => SetPaint(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>Gets or sets the width of the field in average characters, used when it is measured.</summary>
    [Range(1, int.MaxValue)]
    public int Columns
    {
        get;
        set => SetLayout(ref field, Math.Max(1, value));
    } = DefaultColumns;

    /// <summary>Gets or sets a value indicating whether the field takes the keyboard each time it comes into view in an open window, as the box of a find bar does.</summary>
    public bool TakesFocusWhenShown
    {
        get;
        set => SetValue(ref field, value);
    }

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
    [System.ComponentModel.Localizable(true)]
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
    /// Gets or sets the runs of text drawn underlined in the error colour, as a spell checker marks the words it does not know. The
    /// field draws them under its text as it is, a single line or many; it does not check anything itself, so a checker sets the
    /// runs again whenever the text changes. A run outside the text is cut to it. Empty draws none.
    /// </summary>
    [System.ComponentModel.Browsable(false)]
    public IReadOnlyList<TextUnderline> Underlines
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
            Retune();
        }
    } = string.Empty;

    /// <summary>
    /// Gets or sets the most text elements the text holds, a text element being what a reader sees as one character, such as a letter
    /// with its accents or a character outside the Basic Multilingual Plane. Typing and pasting stop at the limit, and text set from
    /// code is cut to it. 0 or less for no limit. A mask fixes the length itself, so the limit is not used while there is one.
    /// </summary>
    [Range(0, int.MaxValue)]
    public int MaxLength
    {
        get;
        set
        {
            if (SetLayout(ref field, Math.Max(0, value)))
            {
                Retune();
            }
        }
    }

    /// <summary>Gets or sets the case letters are given as they are put in, by the invariant culture. Text set from code is given it too.</summary>
    public TextCasing Casing
    {
        get;
        set
        {
            if (SetLayout(ref field, value))
            {
                Retune();
            }
        }
    }

    /// <summary>
    /// Gets or sets the named set of characters the text takes. A character outside it is left out of what is typed, pasted or dropped,
    /// and out of text set from code. It applies as well as <see cref="AllowedCharacters"/> and the mask. Line breaks in a field of
    /// several lines are always taken.
    /// </summary>
    public TextCharacterSet CharacterSet
    {
        get;
        set
        {
            if (SetLayout(ref field, value))
            {
                Retune();
            }
        }
    }

    /// <summary>
    /// Gets or sets the characters the text takes, written as the characters themselves and runs such as <c>a-z0-9_</c>. A backslash
    /// makes the next character stand for itself, as in <c>0-9\-</c>, and a dash first or last is a dash. It applies as well as
    /// <see cref="CharacterSet"/> and the mask. Empty takes any.
    /// </summary>
    public string AllowedCharacters
    {
        get;
        set
        {
            if (!SetLayout(ref field, value ?? string.Empty))
            {
                return;
            }

            _allowed = field.Length == 0 ? null : CharacterRanges.Parse(field);
            Retune();
        }
    } = string.Empty;

    /// <summary>
    /// Gets or sets the words a screen reader speaks when part of an edit is kept out, once for each run of refused edits. Empty uses
    /// plain words for the cause, such as "Only digits are allowed."; set it to speak in the reader's language.
    /// </summary>
    [System.ComponentModel.Localizable(true)]
    public string RefusalMessage
    {
        get;
        set => SetPaint(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>
    /// Gets or sets the handler asked about each edit that changes the text, after the mask and the rules have shaped it and before it
    /// lands: it can accept the edit, refuse it, or replace its inserted text. <see langword="null"/> asks nothing. A view model gives
    /// it with a binding.
    /// </summary>
    public TextEditHandler? EditHandler
    {
        get;
        set => SetValue(ref field, value);
    }

    /// <summary>Gets or sets the number of lines a multi-line field shows before it scrolls.</summary>
    [Range(1, int.MaxValue)]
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

    /// <summary>
    /// Gets the text each time the user presses Enter in a field of one line, as a search box or a page number box needs. Enter does
    /// not press the window's default button while something follows this.
    /// </summary>
    public IObservable<string> Submitted => _submitted;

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
                _bullets = new(ComposedText.MaskCharacter, _text.Length);
            }

            return _bullets;
        }
    }

    /// <summary>Gets what the field shows while an input method composes in it.</summary>
    public ComposedText Composed => field ??= new(this);

    /// <summary>Gets the list the matching suggestions open in, under the field.</summary>
    public ListView SuggestionList => field ??= ElementChanges.Adopt(new ListView(), this);

    /// <summary>Gets a multi-line field's wrapped lines.</summary>
    public TextLines Lines { get; } = new();

    /// <summary>Gets the rules the text keeps to, read once each time one changes.</summary>
    public TextRules Rules { get; private set; } = TextRules.None;

    /// <summary>Gets the places of the mask, read once each time it changes; empty with no mask.</summary>
    public MaskSlot[] MaskSlots { get; private set; } = [];

    /// <summary>Gets the suggestions that match the text now, kept so typing reuses one list.</summary>
    public List<string> Matches { get; } = [];

    /// <summary>Gets or sets how far the text is scrolled to keep the caret in view, in device pixels.</summary>
    [System.ComponentModel.Browsable(false)]
    public double Scroll
    {
        get;
        set => SetValue(ref field, value);
    }

    /// <summary>Gets or sets how far a multi-line field is scrolled down its lines.</summary>
    [System.ComponentModel.Browsable(false)]
    public double ScrollTop { get; set; }

    /// <summary>Gets or sets the caret position a multi-line field last scrolled into view, so the wheel can scroll away from a caret that has not moved.</summary>
    [System.ComponentModel.Browsable(false)]
    public int KeptCaret { get; set; } = -1;

    /// <summary>
    /// Replaces the text as the user would, signalling the edit, and places the caret. The text is put through the mask and the
    /// rules first, as text set from code is, then the <see cref="EditHandler"/> is asked; when it refuses, nothing changes.
    /// </summary>
    /// <param name="text">The new text.</param>
    /// <param name="caret">The caret, in characters.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Edit(string text, int caret) => Commit(Shape(text), caret);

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

    /// <summary>
    /// Lands a text that is already in the shape of the mask and the rules, as an edit: the handler is asked first, and the caret moves
    /// whether or not the text changed. Nothing happens in a field that is disabled or read-only.
    /// </summary>
    /// <param name="shaped">The text, as <see cref="Shape"/> gives it.</param>
    /// <param name="caret">The caret, in characters.</param>
    public void Commit(string shaped, int caret)
    {
        ArgumentNullException.ThrowIfNull(shaped);
        if (!IsEnabled || IsReadOnly)
        {
            return;
        }

        var review = EditHandler is { } handler && !string.Equals(_text, shaped, StringComparison.Ordinal)
            ? TextEditing.Review(this, handler, _text, shaped, caret)
            : new TextReview(shaped, caret);
        if (review.Text is not { } kept)
        {
            Refuse(TextRefusal.Handler);
            return;
        }

        var changed = SetPaint(ref _text, kept, nameof(Text));
        MoveCaret(review.Caret, false);
        if (!changed)
        {
            return;
        }

        Volatile.Write(ref _refusing, 0);
        _textChanged.OnNext(_text);
    }

    /// <summary>Has a screen reader speak that part of an edit was kept out, once until an edit is taken.</summary>
    /// <param name="cause">What was kept out.</param>
    public void Refuse(TextRefusal cause)
    {
        if (Interlocked.Exchange(ref _refusing, 1) != 0)
        {
            return;
        }

        ElementChanges.Owner(this)?.Reader?.Announce(TextRefusals.MessageFor(this, cause));
    }

    /// <summary>Signals the text as finished, as Enter does.</summary>
    /// <returns><see langword="true"/> when something follows <see cref="Submitted"/>.</returns>
    public bool Submit()
    {
        if (!IsEnabled || !_submitted.HasObservers)
        {
            return false;
        }

        _submitted.OnNext(_text);
        return true;
    }

    /// <summary>Puts text into the shape of the mask and the rules, when there are any.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The text to keep.</returns>
    public string Shape(string? text)
    {
        var value = text ?? string.Empty;
        return MaskSlots.Length == 0 ? TextInputRules.Shape(Rules, value, Kind == TextFieldKind.MultiLine) : TextMasks.Apply(MaskSlots, value, Rules);
    }

    /// <summary>Reads the rules again after one changed, and puts the text, the caret and the selection into their shape.</summary>
    private void Retune()
    {
        // A mask fixes the length of the text itself.
        Rules = new(MaskSlots.Length == 0 ? MaxLength : 0, Casing, CharacterSet, _allowed);
        var text = Shape(_text);
        _caret = Math.Min(_caret, text.Length);
        _anchor = Math.Min(_anchor, text.Length);
        _ = SetValue(ref _text, text, nameof(Text));
    }

    /// <summary>Completes the element's change signals once it is disposed.</summary>
    private void Release()
    {
        _textChanged.CompleteAndDispose();
        _submitted.CompleteAndDispose();
    }
}
