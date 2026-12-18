// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Sheets;

/// <summary>How a mark over a sheet is drawn.</summary>
public enum SheetMarkKind
{
    /// <summary>A soft fill in the selection colour, such as every match of a search.</summary>
    Found = 0,

    /// <summary>A strong fill in the selection colour with a focus edge, such as the match in hand or the word being read aloud.</summary>
    Current = 1,

    /// <summary>A focus edge with no fill, such as a chosen area.</summary>
    Outline = 2,

    /// <summary>
    /// A text caret: a bar in the focus colour as thick as the focus line, as high as the mark and at its left edge. The mark's width
    /// is not used, so a caret of no width is drawn. A reader blinks it by taking the mark away and putting it back.
    /// </summary>
    Caret = 3,
}
