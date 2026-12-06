// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Shapes;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Painting;

/// <summary>Draws an on or off switch: a rounded track that fills with the accent when on, a round knob at the end the switch is at, and the label after.</summary>
public static class SwitchPainter
{
    /// <summary>The parts of the track's height its width is.</summary>
    private const int TrackParts = 2;

    /// <summary>Measures a switch with its label.</summary>
    /// <param name="look">The look.</param>
    /// <param name="text">The label.</param>
    /// <returns>The size.</returns>
    public static ControlSize Measure(ControlLook look, string text)
    {
        ArgumentNullException.ThrowIfNull(look);
        var metrics = look.Metrics;
        var label = Labels.Width(look, text, look.Body);
        return new((metrics.CheckSize * TrackParts) + (label > 0 ? metrics.Spacing + Math.Ceiling(label) : 0), Math.Max(metrics.CheckSize, metrics.RowHeight));
    }

    /// <summary>Gets the track's box, at the start of the switch and centred down it.</summary>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The switch.</param>
    /// <returns>The track.</returns>
    public static LayoutRect TrackBounds(ControlLook look, in LayoutRect bounds)
    {
        ArgumentNullException.ThrowIfNull(look);
        var height = look.Metrics.CheckSize;
        return new(Math.Round(bounds.X), Math.Round(bounds.Y + ((bounds.Height - height) * Ink.Half)), height * TrackParts, height);
    }

    /// <summary>Draws a switch.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The switch, label included.</param>
    /// <param name="text">The label.</param>
    /// <param name="on">Whether it is on.</param>
    /// <param name="state">The state.</param>
    public static void Draw(IFramePass pass, ControlLook look, in LayoutRect bounds, string text, bool on, ControlState state)
    {
        ArgumentNullException.ThrowIfNull(look);
        var track = TrackBounds(look, bounds);
        var round = (int)track.Height >> 1;
        var colors = Shades.Check(look, on ? state | ControlState.Checked : state & ~ControlState.Checked);
        var fill = on ? colors.Fill : Shades.Groove(look.Palette.Window);
        ShapePainter.Box(pass, look.Shapes, track, round, fill, colors.Outline, colors.Line);
        var inset = look.Metrics.Line + look.Metrics.Line;
        var knobSide = track.Height - inset - inset;
        var knobX = on ? track.Right - inset - knobSide : track.X + inset;
        var knob = new LayoutRect(knobX, track.Y + inset, knobSide, knobSide);
        var knobFill = on ? colors.Text : look.Palette.Button.Background;
        ShapePainter.Box(pass, look.Shapes, knob, (int)knobSide >> 1, knobFill, on ? 0 : Shades.Separator(look.Palette.Button), look.Metrics.Line);
        var window = look.Palette.Window;
        var ink = Shades.Has(state, ControlState.Disabled) ? window.InactiveForeground : window.Foreground;
        var left = track.Right + look.Metrics.Spacing;
        Labels.Leading(pass, look, new(left, bounds.Y, Math.Max(0, bounds.Right - left), bounds.Height), text, ink, look.Body);
    }
}
