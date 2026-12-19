// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Elements;

/// <summary>Draws the shapes of the media buttons.</summary>
internal static class MediaGlyphShapes
{
    /// <summary>The share of the drawing's width one pause bar takes.</summary>
    private const double BarShare = 0.32;

    /// <summary>Draws the two pause bars, at the drawing's two sides.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="area">The drawing's box.</param>
    /// <param name="foreground">The colour.</param>
    internal static void DrawBars(IFramePass pass, in LayoutRect area, uint foreground)
    {
        var width = Math.Max(1, Math.Round(area.Width * BarShare));
        pass.FillRect(new(area.X, area.Y, width, area.Height), foreground);
        pass.FillRect(new(area.Right - width, area.Y, width, area.Height), foreground);
    }

    /// <summary>Draws the play triangle, pointing right, as one row of pixels at a time.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="area">The drawing's box.</param>
    /// <param name="foreground">The colour.</param>
    internal static void DrawTriangle(IFramePass pass, in LayoutRect area, uint foreground)
    {
        var rows = Math.Floor(area.Height);

        // Only rows that land in the frame are drawn, so the work is bounded by the frame however tall the box is.
        var first = Math.Max(0, Math.Floor(-area.Y));
        var visible = (int)Math.Clamp(Math.Min(rows, pass.Size.Height - area.Y) - first, 0, pass.Size.Height + 1);
        for (var index = 0; index < visible; index++)
        {
            var row = first + index;

            // The row's distance from the middle, as a share of the half height, narrows the row towards the point.
            var fromMiddle = Math.Abs(Ink.Half - ((row + Ink.Half) / rows)) / Ink.Half;
            var width = Math.Max(1, Math.Round(area.Width * (1 - fromMiddle)));
            pass.FillRect(new(area.X, area.Y + row, width, 1), foreground);
        }
    }
}
