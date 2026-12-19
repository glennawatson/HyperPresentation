// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Sheets;

/// <summary>What one frame of a sheet view is drawn from.</summary>
/// <param name="Pass">The frame.</param>
/// <param name="Source">The sheets.</param>
/// <param name="Renderer">The tiles' threads and cache.</param>
/// <param name="Viewport">The part of the layout in view.</param>
/// <param name="OffsetX">What turns a layout x into a window x.</param>
/// <param name="OffsetY">What turns a layout y into a window y.</param>
/// <param name="Generation">The render generation of the frame's requests.</param>
/// <param name="Tone">The paper and ink.</param>
[DebuggerDisplay("SheetFrame: generation {Generation}")]
public readonly record struct SheetFrame(IFramePass Pass, ISheetSource Source, SheetRenderer Renderer, LayoutRect Viewport, double OffsetX, double OffsetY, int Generation, SheetTone Tone)
{
    /// <summary>Gets how far from their place the sheets are drawn while a turn moves them.</summary>
    public SheetShift Shift { get; init; }

    /// <summary>Gets how the sheets are turned.</summary>
    public SheetRotation Rotation { get; init; }

    /// <summary>Gets a layout box in the window.</summary>
    /// <param name="box">The box in the layout.</param>
    /// <returns>The box in the window.</returns>
    public LayoutRect ToWindow(in LayoutRect box)
    {
        var placed = box with { X = box.X + OffsetX, Y = box.Y + OffsetY };
        return Shift == default ? placed : Shift.Apply(placed);
    }

    /// <summary>Gets the key of one of the frame's tiles.</summary>
    /// <param name="sheet">The sheet.</param>
    /// <param name="scaleKey">The quantised scale.</param>
    /// <param name="column">The tile's column.</param>
    /// <param name="row">The tile's row.</param>
    /// <returns>The key.</returns>
    internal TileKey KeyOf(int sheet, int scaleKey, int column, int row) => new(Source.Id, sheet, scaleKey, Tone.Id, (short)column, (short)row) { Rotation = Rotation };

    /// <summary>Gets the key of a sheet's preview.</summary>
    /// <param name="sheet">The sheet.</param>
    /// <returns>The key.</returns>
    internal TileKey PreviewKeyOf(int sheet) => TileKey.Preview(Source.Id, sheet, Tone.Id) with { Rotation = Rotation };
}
