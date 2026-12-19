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

    /// <summary>Gets a layout box in the window.</summary>
    /// <param name="box">The box in the layout.</param>
    /// <returns>The box in the window.</returns>
    public LayoutRect ToWindow(in LayoutRect box)
    {
        var placed = box with { X = box.X + OffsetX, Y = box.Y + OffsetY };
        return Shift == default ? placed : Shift.Apply(placed);
    }
}
