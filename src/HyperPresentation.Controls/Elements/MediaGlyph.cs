// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Elements;

/// <summary>The play triangle or the pause bars on a <see cref="MediaBar"/>'s button, drawn from filled rows so nothing is allocated.</summary>
[DebuggerDisplay("MediaGlyph {IsPause}")]
public sealed class MediaGlyph : IToolIcon
{
    /// <summary>The share of the icon's square left empty on each side.</summary>
    private const double Margin = 0.2;

    /// <summary>The share of the drawing's width one pause bar takes.</summary>
    private const double BarShare = 0.32;

    /// <summary>Initializes a new instance of the <see cref="MediaGlyph"/> class.</summary>
    /// <param name="isPause">Whether to draw the pause bars rather than the play triangle.</param>
    public MediaGlyph(bool isPause) => IsPause = isPause;

    /// <summary>Gets a value indicating whether the glyph is the pause bars.</summary>
    public bool IsPause { get; }

    /// <inheritdoc/>
    void IToolIcon.Paint(IFramePass pass, in LayoutRect bounds, uint foreground)
    {
        var inset = Math.Round(Math.Min(bounds.Width, bounds.Height) * Margin);
        var area = new LayoutRect(bounds.X + inset, bounds.Y + inset, Math.Max(0, bounds.Width - inset - inset), Math.Max(0, bounds.Height - inset - inset));

        // Bars and rows are at least a pixel wide, so a box with no room would still be marked, beside it.
        if (!(area.Width > 0 && area.Height > 0))
        {
            return;
        }

        if (IsPause)
        {
            DrawBars(pass, area, foreground);
        }
        else
        {
            DrawTriangle(pass, area, foreground);
        }
    }

    /// <summary>Draws the two pause bars, at the drawing's two sides.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="area">The drawing's box.</param>
    /// <param name="foreground">The colour.</param>
    private static void DrawBars(IFramePass pass, in LayoutRect area, uint foreground)
    {
        var width = Math.Max(1, Math.Round(area.Width * BarShare));
        pass.FillRect(new(area.X, area.Y, width, area.Height), foreground);
        pass.FillRect(new(area.Right - width, area.Y, width, area.Height), foreground);
    }

    /// <summary>Draws the play triangle, pointing right, as one row of pixels at a time.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="area">The drawing's box.</param>
    /// <param name="foreground">The colour.</param>
    private static void DrawTriangle(IFramePass pass, in LayoutRect area, uint foreground)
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
