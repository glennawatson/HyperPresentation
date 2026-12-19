// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Sheets;

/// <summary>How a sheet view sets its sheets out.</summary>
public enum SheetArrangement
{
    /// <summary>One sheet a row, down a column.</summary>
    Column = 0,

    /// <summary>Two sheets a row, side by side, as a book open flat.</summary>
    Spread = 1,

    /// <summary>The first sheet alone, as a cover, then two a row.</summary>
    CoveredSpread = 2,

    /// <summary>Every sheet side by side in one row, scrolling across.</summary>
    Row = 3,

    /// <summary>As many sheets a row as fit across the view, then the next row, as tiles fill a window.</summary>
    Wrapped = 4,
}
