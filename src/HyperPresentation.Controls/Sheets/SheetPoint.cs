// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Controls.Sheets;

/// <summary>A point on a sheet, in the sheet's own units, as the source measures it.</summary>
/// <param name="Sheet">The sheet, or -1 when the point is on no sheet.</param>
/// <param name="X">Across from the sheet's left.</param>
/// <param name="Y">Down from the sheet's top.</param>
[DebuggerDisplay("SheetPoint: {Sheet} ({X}, {Y})")]
public readonly record struct SheetPoint(int Sheet, double X, double Y)
{
    /// <summary>Gets a value indicating whether the point is on a sheet.</summary>
    public bool IsOnSheet => Sheet >= 0;

    /// <summary>Gets how many presses in the same place came just before the one that made the point: 0 for a click, 1 for a double click, 2 for a triple.</summary>
    public int Repeats { get; init; }

    /// <summary>Gets the modifier keys held when the point was pressed.</summary>
    public KeyModifiers Held { get; init; }
}
