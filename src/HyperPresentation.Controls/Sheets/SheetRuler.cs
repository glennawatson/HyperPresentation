// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Sheets;

/// <summary>The rulers along the top and left edges of a sheet view, measured from the top left corner of the sheet in the middle of it.</summary>
/// <param name="Interval">The sheet units between labelled ticks.</param>
/// <param name="Divisions">The equal steps between labelled ticks, each with a short tick.</param>
/// <param name="Labels">The label of each labelled tick, from the corner on. Ticks past the last have none.</param>
[DebuggerDisplay("SheetRuler: every {Interval} in {Divisions}")]
public sealed record SheetRuler(double Interval, int Divisions, IReadOnlyList<string> Labels)
{
    /// <summary>Gets a value indicating whether the ruler has steps to draw.</summary>
    internal bool IsUsable => Interval > 0 && double.IsFinite(Interval) && Divisions > 0;
}
