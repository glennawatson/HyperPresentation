// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Sheets;

/// <summary>Finds the rows sheets are laid out in.</summary>
internal static class SheetRows
{
    /// <summary>The sheets in a row of a spread.</summary>
    private const int SpreadSheets = 2;

    /// <summary>Gets the rows an arrangement makes of a number of sheets.</summary>
    /// <param name="arrangement">The arrangement.</param>
    /// <param name="count">The sheets.</param>
    /// <returns>The rows.</returns>
    internal static int RowsOf(SheetArrangement arrangement, int count) => arrangement switch
    {
        _ when count == 0 => 0,
        SheetArrangement.Spread => (count + 1) / SpreadSheets,
        SheetArrangement.CoveredSpread => 1 + (count / SpreadSheets),
        SheetArrangement.Row => 1,
        _ => count,
    };

    /// <summary>Gets the first sheet of a row.</summary>
    /// <param name="arrangement">The arrangement.</param>
    /// <param name="row">The row.</param>
    /// <returns>The sheet.</returns>
    internal static int FirstOf(SheetArrangement arrangement, int row) => arrangement switch
    {
        SheetArrangement.Spread => row * SpreadSheets,
        SheetArrangement.CoveredSpread => Math.Max(0, (row * SpreadSheets) - 1),
        SheetArrangement.Row => 0,
        _ => row,
    };
}
