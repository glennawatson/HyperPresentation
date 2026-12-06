// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Sheets;

/// <summary>A point of a sheet held at a point of the view while the layout changes under it.</summary>
/// <param name="Sheet">The sheet.</param>
/// <param name="ShareX">The point across the sheet, as a share of its width.</param>
/// <param name="ShareY">The point down the sheet, as a share of its height.</param>
/// <param name="AnchorX">The point across the view it is held at.</param>
/// <param name="AnchorY">The point down the view it is held at.</param>
[DebuggerDisplay("SheetHold: {Sheet} at ({AnchorX}, {AnchorY})")]
public readonly record struct SheetHold(int Sheet, double ShareX, double ShareY, double AnchorX, double AnchorY);
