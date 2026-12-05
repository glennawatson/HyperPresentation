// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperUI.Controls.Declarative;
using ReactiveUI.Primitives.Signals;

namespace HyperUI.Controls.Elements;

/// <summary>A one-line text field.</summary>
[DebuggerDisplay("TextField {Name}: {Text}")]
public sealed class TextField : Element
{
    /// <summary>The width of a field, in average characters, when none is asked for.</summary>
    private const int DefaultColumns = 24;

    /// <summary>Signals each edit the user makes.</summary>
    private readonly Signal<string> _textChanged = new();

    /// <summary>The text.</summary>
    private string _text = string.Empty;

    /// <summary>The caret, in characters.</summary>
    private int _caret;

    /// <summary>Gets or sets the text. Setting it from code signals nothing and puts the caret at the end.</summary>
    [UserChanges(nameof(TextChanged))]
    public string Text
    {
        get => _text;
        set
        {
            if (SetPaint(ref _text, value ?? string.Empty))
            {
                _caret = _text.Length;
            }
        }
    }

    /// <summary>Gets or sets the hint shown while the field is empty.</summary>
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

    /// <summary>Gets the caret, in characters from the start.</summary>
    public int Caret => Math.Min(_caret, _text.Length);

    /// <summary>Gets the edits the user makes, with the new text. Text set from code is not signalled, so a binding never echoes.</summary>
    public IObservable<string> TextChanged => _textChanged;

    /// <summary>Gets or sets how far the text is scrolled to keep the caret in view, in device pixels.</summary>
    internal double Scroll { get; set; }

    /// <summary>Replaces the text as the user would, signalling the edit, and places the caret.</summary>
    /// <param name="text">The new text.</param>
    /// <param name="caret">The caret, in characters.</param>
    public void Edit(string text, int caret)
    {
        if (!IsEnabled)
        {
            return;
        }

        var changed = SetPaint(ref _text, text ?? string.Empty);
        MoveCaret(caret);
        if (!changed)
        {
            return;
        }

        _textChanged.OnNext(_text);
    }

    /// <summary>Moves the caret.</summary>
    /// <param name="caret">The caret, in characters; kept within the text.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void MoveCaret(int caret) => SetPaint(ref _caret, Math.Clamp(caret, 0, _text.Length));

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (!disposing)
        {
            return;
        }

        _textChanged.OnCompleted();
        _textChanged.Dispose();
    }
}
