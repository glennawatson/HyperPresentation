// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Sheets;

/// <summary>
/// Tells a screen reader what is on the sheets of a sheet view, which otherwise only draws them. Nothing is asked until something reads
/// the window, and a sheet is asked for once until the view's reading version changes. Every member is called on the window thread.
/// </summary>
public interface ISheetReader
{
    /// <summary>Reads a sheet.</summary>
    /// <param name="sheet">The sheet.</param>
    /// <returns>Its text and parts, or <see langword="null"/> while they are not known.</returns>
    SheetReading? Read(int sheet);

    /// <summary>Does what a click on a part does, such as following a link or ticking a box.</summary>
    /// <param name="sheet">The sheet.</param>
    /// <param name="part">The part's place in <see cref="SheetReading.Parts"/>.</param>
    /// <returns><see langword="true"/> when it was done.</returns>
    bool Press(int sheet, int part) => false;

    /// <summary>Gives the keyboard to a part, such as a field.</summary>
    /// <param name="sheet">The sheet.</param>
    /// <param name="part">The part's place in <see cref="SheetReading.Parts"/>.</param>
    /// <returns><see langword="true"/> when it took it.</returns>
    bool Focus(int sheet, int part) => false;

    /// <summary>Moves the caret of the sheet's text.</summary>
    /// <param name="sheet">The sheet.</param>
    /// <param name="offset">The place in <see cref="SheetReading.Text"/>.</param>
    /// <returns><see langword="true"/> when it moved.</returns>
    bool MoveCaret(int sheet, int offset) => false;
}
