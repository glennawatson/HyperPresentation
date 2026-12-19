// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Painting;

/// <summary>Draws and measures the rounded frame that buttons, fields and lists share.</summary>
public static class Frames
{
    /// <summary>Draws a control's rounded frame in its colours; one with no outline is square, so it meets what it is docked against.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The control.</param>
    /// <param name="colors">The fill, outline and line width.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Draw(IFramePass pass, ControlLook look, in LayoutRect bounds, in FrameColors colors) =>
        ShapePainter.Box(pass, look.Shapes, bounds, colors.Line > 0 ? look.Metrics.Radius : 0, colors.Fill, colors.Outline, colors.Line);

    /// <summary>Draws a control's rounded frame with its label centred inside.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The control.</param>
    /// <param name="text">The label.</param>
    /// <param name="colors">The frame and label colours.</param>
    public static void Labelled(IFramePass pass, ControlLook look, in LayoutRect bounds, string text, in FrameColors colors)
    {
        Draw(pass, look, bounds, colors);
        Labels.Centered(pass, look, bounds, text, colors.Text, look.Body);
    }

    /// <summary>Measures a framed label: the label with padding either side, no narrower than a least width, one control high.</summary>
    /// <param name="look">The look.</param>
    /// <param name="text">The label.</param>
    /// <param name="least">The narrowest the control may be.</param>
    /// <returns>The size.</returns>
    public static ControlSize MeasureLabel(ControlLook look, string text, double least)
    {
        ArgumentNullException.ThrowIfNull(look);
        var metrics = look.Metrics;
        var width = Labels.Width(look, text, look.Body) + metrics.Padding + metrics.Padding;
        return new(Math.Max(least, Math.Ceiling(width)), metrics.ControlHeight);
    }
}
