// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperCodecs.Imaging;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Painting;

/// <summary>
/// Draws the frames and handles that stand on a picture or a gradient, where the colour next to them is not known. A normal scheme
/// gets a soft frame; a high contrast scheme gets two lines, one in the text colour and one in the background colour, so whatever the
/// colour beside them is, one of the two stands out from it by at least 3:1, and the two stand out from each other.
/// </summary>
public static class ContrastFrames
{
    /// <summary>The contrast a handle's ring keeps against the colour inside it in a normal scheme.</summary>
    private const double RingContrast = 3;

    /// <summary>Draws a frame round a gradient or a picture.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="box">The box to frame.</param>
    /// <param name="radius">The corner radius.</param>
    public static void Frame(IFramePass pass, ControlLook look, in LayoutRect box, int radius)
    {
        ArgumentNullException.ThrowIfNull(pass);
        ArgumentNullException.ThrowIfNull(look);
        var window = look.Palette.Window;
        var line = look.Metrics.Line;
        ShapePainter.Outline(pass, look.Shapes, box, radius, Shades.Separator(window), line);
        if (look.Palette.IsHighContrast)
        {
            ShapePainter.Outline(pass, look.Shapes, box.Inflate(-line, -line), Math.Max(0, radius - line), window.Background, line);
        }
    }

    /// <summary>Draws the handle of a picker: a disc of the colour it points at, ringed so it shows on any colour.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="handle">The handle's box.</param>
    /// <param name="color">The colour inside it, as ARGB.</param>
    public static void Handle(IFramePass pass, ControlLook look, in LayoutRect handle, uint color)
    {
        ArgumentNullException.ThrowIfNull(pass);
        ArgumentNullException.ThrowIfNull(look);
        var radius = look.Metrics.HandleSize >> 1;
        var ring = look.Metrics.FocusLine;
        if (!look.Palette.IsHighContrast)
        {
            ShapePainter.Box(pass, look.Shapes, handle, radius, color, ColorMath.Readable(uint.MaxValue, color, RingContrast), ring);
            return;
        }

        var window = look.Palette.Window;
        ShapePainter.Box(pass, look.Shapes, handle, radius, color, window.Foreground, ring);
        ShapePainter.Outline(pass, look.Shapes, handle.Inflate(-ring, -ring), Math.Max(0, radius - ring), window.Background, ring);
    }
}
