// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Sheets;

/// <summary>What a screen reader reads of a sheet: its text in the order it is read, with the caret and selection in it, and its parts.</summary>
/// <param name="Text">The text.</param>
/// <param name="Parts">The parts, in reading order: headings, paragraphs, links, fields and the like.</param>
[DebuggerDisplay("SheetReading: {Text.Length} characters, {Parts.Count} parts")]
public sealed record SheetReading(string Text, IReadOnlyList<SheetReadingPart> Parts)
{
    /// <summary>Gets what the sheet is called, such as "Page 5 of 40", or empty for the view's own name.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>Gets a longer note, such as what is picked on it, or empty.</summary>
    public string Description { get; init; } = string.Empty;

    /// <summary>Gets the caret's place in the text, or -1 for none.</summary>
    public int Caret { get; init; } = -1;

    /// <summary>Gets where the selection starts in the text, or -1 for none.</summary>
    public int SelectionStart { get; init; } = -1;

    /// <summary>Gets where the selection ends, or -1 for none.</summary>
    public int SelectionEnd { get; init; } = -1;

    /// <summary>Gets the place in <see cref="Parts"/> of the one with the keyboard, or -1 for none.</summary>
    public int FocusedPart { get; init; } = -1;
}
