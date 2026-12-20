// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperCodecs.Imaging;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Painting;

/// <summary>Draws the surfaces controls stand on: the window, tool bars, group frames and separators.</summary>
public static class SurfacePainter
{
    /// <summary>How much text tints the inside of a group frame, so a group reads as one without a heavy box.</summary>
    private const double GroupTint = 0.04;

    /// <summary>Fills a window's background.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The window.</param>
    public static void Window(IFramePass pass, ControlLook look, in LayoutRect bounds)
    {
        ArgumentNullException.ThrowIfNull(pass);
        ArgumentNullException.ThrowIfNull(look);
        pass.FillRect(bounds, look.Palette.Window.Background);
    }

    /// <summary>Draws a tool bar or header on the header colours, with the line that parts it from what is below.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The bar.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void HeaderBar(IFramePass pass, ControlLook look, in LayoutRect bounds) => Bar(pass, look, bounds, BarEdge.Bottom);

    /// <summary>Draws a bar on the header colours, with a line along the edge that faces the window's content.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The bar.</param>
    /// <param name="edge">The edge that faces the content, or none for a bar between others.</param>
    public static void Bar(IFramePass pass, ControlLook look, in LayoutRect bounds, BarEdge edge)
    {
        ArgumentNullException.ThrowIfNull(pass);
        ArgumentNullException.ThrowIfNull(look);
        var header = look.Palette.Header;
        pass.FillRect(bounds, header.Background);
        if (edge == BarEdge.None)
        {
            return;
        }

        var line = look.Metrics.Line;
        var y = edge == BarEdge.Top ? bounds.Y : bounds.Bottom - line;
        pass.FillRect(new(bounds.X, y, bounds.Width, line), Shades.Separator(header));
    }

    /// <summary>Draws a group frame: a faintly tinted rounded box with a thin outline.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The frame's box.</param>
    public static void Group(IFramePass pass, ControlLook look, in LayoutRect bounds)
    {
        ArgumentNullException.ThrowIfNull(look);
        ShapePainter.Box(pass, look.Shapes, bounds, look.Metrics.Radius, GroupFill(look), Shades.Separator(look.Palette.Window), look.Metrics.Line);
    }

    /// <summary>Gets the faint tint a group frame is filled with.</summary>
    /// <param name="look">The look.</param>
    /// <returns>The colour.</returns>
    public static uint GroupFill(ControlLook look)
    {
        ArgumentNullException.ThrowIfNull(look);
        var window = look.Palette.Window;
        return ColorMath.Mix(window.Background, window.Foreground, GroupTint);
    }

    /// <summary>Draws a card: a box on the view's background with a fine edge and a soft shadow under it.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The card.</param>
    public static void Card(IFramePass pass, ControlLook look, in LayoutRect bounds)
    {
        ArgumentNullException.ThrowIfNull(look);
        var radius = look.Metrics.Radius;
        ShapePainter.Shadow(pass, look.Shapes, bounds, radius, look.Metrics.Spacing, Shades.Shadow(look.Palette));
        ShapePainter.Box(pass, look.Shapes, bounds, radius, look.Palette.View.Background, Shades.Separator(look.Palette.Window), look.Metrics.Line);
    }

    /// <summary>Draws a separator line along the middle of an area: across when the area is wider than tall, else down.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The area.</param>
    public static void Separator(IFramePass pass, ControlLook look, in LayoutRect bounds)
    {
        ArgumentNullException.ThrowIfNull(pass);
        ArgumentNullException.ThrowIfNull(look);
        var line = look.Metrics.Line;
        var color = Shades.Separator(look.Palette.Window);
        if (bounds.Width >= bounds.Height)
        {
            pass.FillRect(new(bounds.X, Math.Round(bounds.Y + ((bounds.Height - line) * Ink.Half)), bounds.Width, line), color);
        }
        else
        {
            pass.FillRect(new(Math.Round(bounds.X + ((bounds.Width - line) * Ink.Half)), bounds.Y, line, bounds.Height), color);
        }
    }
}
