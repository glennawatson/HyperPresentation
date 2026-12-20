// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Sheets;

/// <summary>How a mark over a sheet is drawn.</summary>
public enum SheetMarkKind
{
    /// <summary>A soft fill in the selection colour, such as every match of a search.</summary>
    Found = 0,

    /// <summary>A strong fill in the selection colour with a focus edge round its outside, such as the match in hand or the word being read aloud.</summary>
    Current = 1,

    /// <summary>A focus edge with no fill, such as a chosen area.</summary>
    Outline = 2,

    /// <summary>
    /// A text caret: a bar in the focus colour as thick as the focus line, as high as the mark and at its left edge. The mark's width
    /// is not used, so a caret of no width is drawn. A reader blinks it by taking the mark away and putting it back.
    /// </summary>
    Caret = 3,

    /// <summary>A line from the mark's corner, as far across and down as the mark is wide and high; either may be nothing or run back.</summary>
    Line = 4,

    /// <summary>The edge of an ellipse that fills the mark.</summary>
    Ellipse = 5,

    /// <summary>An edge with a grip at each corner and in the middle of each side, such as a chosen object that can be resized. <see cref="SheetGrips"/> finds the grip under a point.</summary>
    Handles = 6,

    /// <summary>A line along the foot of the mark, such as under the line being read.</summary>
    Underline = 7,

    /// <summary>A cover over every sheet but the mark, such as a reading guide that dims the lines not being read.</summary>
    Surround = 8,

    /// <summary>A plain fill, such as a dot of ink being drawn.</summary>
    Fill = 9,

    /// <summary>The mark's text in a small box with its corner at the mark's, such as a length being measured.</summary>
    Label = 10,

    /// <summary>The mark's text as tall as the mark, so it grows and shrinks with the sheet, such as a name being placed on it.</summary>
    Text = 11,

    /// <summary>The mark's picture, stretched to fill the mark, such as a stamp being placed.</summary>
    Picture = 12,
}
