// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Sheets;

/// <summary>The row the last frame of a sheet view showed alone, which tells a turn to another row from a change of the layout.</summary>
/// <param name="Source">The source shown, or <see langword="null"/> before the first frame.</param>
/// <param name="Options">How it was laid out.</param>
/// <param name="Row">The row.</param>
/// <param name="X">How far across the view was scrolled.</param>
/// <param name="Y">How far down the view was scrolled.</param>
[DebuggerDisplay("SheetShown: row {Row} at ({X}, {Y})")]
public readonly record struct SheetShown(ISheetSource? Source, SheetLayoutOptions Options, int Row, double X, double Y);
