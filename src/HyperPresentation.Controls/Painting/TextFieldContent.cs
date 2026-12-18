// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Painting;

/// <summary>What a text field shows.</summary>
/// <param name="Text">The text typed.</param>
/// <param name="Placeholder">The hint shown while the field is empty.</param>
/// <param name="Caret">Where the caret is, in characters, or -1 to show none.</param>
/// <param name="SelectionStart">Where the selection starts, in characters.</param>
/// <param name="SelectionLength">How many characters are selected; 0 for none.</param>
/// <param name="Scroll">How far the text is scrolled left to keep the caret in view, in device pixels.</param>
[DebuggerDisplay("TextFieldContent: {Text}")]
public readonly record struct TextFieldContent(string Text, string Placeholder, int Caret, int SelectionStart, int SelectionLength, double Scroll)
{
    /// <summary>Gets the text; a default value, or one made with none, has none.</summary>
    public string Text
    {
        // A default value never runs the initializer, so the field can hold null whatever its type says.
        get => field ?? string.Empty;
        init;
    } = Text;

    /// <summary>Gets the hint shown while the field is empty; a default value, or one made with none, has none.</summary>
    public string Placeholder
    {
        get => field ?? string.Empty;
        init;
    } = Placeholder;

    /// <summary>Gets the room kept clear at the field's end for a button, such as a search field's clear button, in device pixels.</summary>
    public double EndRoom { get; init; }

    /// <summary>Gets where the text an input method is composing starts, in characters.</summary>
    public int ComposedStart { get; init; }

    /// <summary>Gets how many characters are being composed, which are underlined; 0 for none.</summary>
    public int ComposedLength { get; init; }

    /// <summary>Gets the runs of text drawn underlined in the error colour, as a spell checker marks words; a default value has none.</summary>
    public IReadOnlyList<Elements.TextUnderline> Underlines
    {
        get => field ?? [];
        init;
    }
}
