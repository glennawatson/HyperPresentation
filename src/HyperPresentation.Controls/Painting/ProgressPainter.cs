// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Shapes;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Painting;

/// <summary>Draws a progress bar: a rounded groove filled with the accent as far as the work has gone.</summary>
public static class ProgressPainter
{
    /// <summary>The share of the bar the sliding segment of unknown progress takes.</summary>
    private const double SegmentShare = 1.0 / 3.0;

    /// <summary>The sweeps along the bar each second.</summary>
    private const double SweepsPerSecond = 0.6;

    /// <summary>Measures a progress bar.</summary>
    /// <param name="look">The look.</param>
    /// <returns>The size.</returns>
    public static ControlSize Measure(ControlLook look)
    {
        ArgumentNullException.ThrowIfNull(look);
        return new(look.Metrics.ButtonMinWidth + look.Metrics.ButtonMinWidth, look.Metrics.RowHeight);
    }

    /// <summary>Draws a progress bar.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The bar.</param>
    /// <param name="fraction">How far the work has gone, from 0 to 1.</param>
    /// <param name="state">The state.</param>
    public static void Draw(IFramePass pass, ControlLook look, in LayoutRect bounds, double fraction, ControlState state)
    {
        ArgumentNullException.ThrowIfNull(look);
        var thickness = look.Metrics.GrooveThickness;
        var groove = new LayoutRect(bounds.X, Math.Round(bounds.Y + ((bounds.Height - thickness) * Ink.Half)), bounds.Width, thickness);
        var window = look.Palette.Window;
        ShapePainter.Fill(pass, look.Shapes, groove, thickness >> 1, Shades.Groove(window));
        var done = Math.Round(groove.Width * Math.Clamp(fraction, 0, 1));
        if (done <= 0)
        {
            return;
        }

        var accent = Shades.Has(state, ControlState.Disabled) ? Shades.Fade(look.Palette.Accent, window.Background) : look.Palette.Accent;
        ShapePainter.Fill(pass, look.Shapes, groove with { Width = Math.Max(done, thickness) }, thickness >> 1, accent);
    }

    /// <summary>Draws a progress bar whose progress is not known: a segment a third of the bar long slides along it, or rests in its middle with motion reduced.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The bar.</param>
    /// <param name="seconds">The moment, in seconds.</param>
    /// <param name="state">The state.</param>
    public static void DrawRunning(IFramePass pass, ControlLook look, in LayoutRect bounds, double seconds, ControlState state)
    {
        ArgumentNullException.ThrowIfNull(look);
        var thickness = look.Metrics.GrooveThickness;
        var groove = new LayoutRect(bounds.X, Math.Round(bounds.Y + ((bounds.Height - thickness) * Ink.Half)), bounds.Width, thickness);
        var window = look.Palette.Window;
        ShapePainter.Fill(pass, look.Shapes, groove, thickness >> 1, Shades.Groove(window));
        var length = groove.Width * SegmentShare;
        var start = look.ReduceMotion ? (groove.Width - length) * Ink.Half : ((((seconds * SweepsPerSecond) + SegmentShare) % 1) * (groove.Width + length)) - length;
        var left = Math.Round(Math.Max(0, start));
        var right = Math.Round(Math.Min(groove.Width, start + length));
        if (right - left < thickness)
        {
            return;
        }

        var accent = Shades.Has(state, ControlState.Disabled) ? Shades.Fade(look.Palette.Accent, window.Background) : look.Palette.Accent;
        ShapePainter.Fill(pass, look.Shapes, new(groove.X + left, groove.Y, right - left, thickness), thickness >> 1, accent);
    }
}
