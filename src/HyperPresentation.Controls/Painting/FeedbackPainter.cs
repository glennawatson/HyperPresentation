// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperCodecs.Imaging;
using HyperPresentation.Controls.Icons;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Painting;

/// <summary>Draws the quiet feedback parts: a ring of progress, a meter, a badge, and the glyph, title and help of an empty view.</summary>
public static class FeedbackPainter
{
    /// <summary>The dots of a progress ring.</summary>
    private const int RingDots = 12;

    /// <summary>The parts of the ring's side a dot is.</summary>
    private const int DotParts = 6;

    /// <summary>The icon sizes a ring is across.</summary>
    private const double RingIcons = 1.5;

    /// <summary>The grooves thick a meter is.</summary>
    private const int MeterGrooves = 3;

    /// <summary>How much of the text colour an empty view's glyph takes, so it sits back behind the title.</summary>
    private const double GlyphMix = 0.35;

    /// <summary>The icon sizes an empty view's glyph is across.</summary>
    private const int EmptyIcons = 3;

    /// <summary>Measures a progress ring.</summary>
    /// <param name="look">The look.</param>
    /// <returns>The size.</returns>
    /// <remarks>A progress ring takes the room of a busy indicator, so the two can stand in for each other.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ControlSize MeasureRing(ControlLook look) => BusyPainter.Measure(look);

    /// <summary>Draws a progress ring: the dots up to the progress in the accent, the rest as the groove.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The ring's box.</param>
    /// <param name="fraction">How far the work has gone, from 0 to 1.</param>
    /// <param name="state">The state.</param>
    public static void Ring(IFramePass pass, ControlLook look, in LayoutRect bounds, double fraction, ControlState state)
    {
        ArgumentNullException.ThrowIfNull(look);
        var window = look.Palette.Window;
        var side = Math.Ceiling(look.Metrics.IconSize * RingIcons);
        var dot = Math.Max(BusyPainter.LeastDot, Math.Round(side / DotParts));
        var centreX = bounds.X + (side * Ink.Half);
        var centreY = bounds.Y + (bounds.Height * Ink.Half);
        var radius = (side - dot) * Ink.Half;
        var lit = (int)Math.Round(Math.Clamp(fraction, 0, 1) * RingDots);
        var accent = Shades.Has(state, ControlState.Disabled) ? Shades.Fade(look.Palette.Accent, window.Background) : look.Palette.Accent;
        var groove = Shades.Groove(window);
        for (var i = 0; i < RingDots; i++)
        {
            var angle = Math.Tau * i / RingDots;
            var x = Math.Round(centreX + (radius * Math.Sin(angle)) - (dot * Ink.Half));
            var y = Math.Round(centreY - (radius * Math.Cos(angle)) - (dot * Ink.Half));
            ShapePainter.Fill(pass, look.Shapes, new(x, y, dot, dot), (int)dot >> 1, i < lit ? accent : groove);
        }
    }

    /// <summary>Measures a meter.</summary>
    /// <param name="look">The look.</param>
    /// <returns>The size.</returns>
    public static ControlSize MeasureMeter(ControlLook look)
    {
        ArgumentNullException.ThrowIfNull(look);
        return new(look.Metrics.ButtonMinWidth + look.Metrics.ButtonMinWidth, look.Metrics.RowHeight);
    }

    /// <summary>Draws a meter: a thick groove filled to the level in its colour.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The meter.</param>
    /// <param name="fraction">The level as a share of the most.</param>
    /// <param name="kind">The level's kind: success, warning or error.</param>
    /// <param name="state">The state.</param>
    public static void Meter(IFramePass pass, ControlLook look, in LayoutRect bounds, double fraction, int kind, ControlState state)
    {
        ArgumentNullException.ThrowIfNull(look);
        var thickness = look.Metrics.GrooveThickness * MeterGrooves;
        var groove = new LayoutRect(bounds.X, Math.Round(bounds.Y + ((bounds.Height - thickness) * Ink.Half)), bounds.Width, thickness);
        var window = look.Palette.Window;
        var radius = look.Metrics.SmallRadius;
        ShapePainter.Fill(pass, look.Shapes, groove, radius, Shades.Groove(window));
        var done = Math.Round(groove.Width * Math.Clamp(fraction, 0, 1));
        if (done <= 0)
        {
            return;
        }

        var color = InfoBarPainter.ToneOf(look, kind);
        color = Shades.Has(state, ControlState.Disabled) ? Shades.Fade(color, window.Background) : color;
        ShapePainter.Fill(pass, look.Shapes, groove with { Width = Math.Max(done, radius + radius) }, radius, color);
    }

    /// <summary>Measures a badge.</summary>
    /// <param name="look">The look.</param>
    /// <param name="text">The count or word.</param>
    /// <returns>The size.</returns>
    public static ControlSize MeasureBadge(ControlLook look, string text)
    {
        ArgumentNullException.ThrowIfNull(look);
        var metrics = look.Metrics;
        var height = look.Text.LineHeight(look.Strong) + metrics.Line + metrics.Line;
        return new(Math.Ceiling(Math.Max(height, Labels.Width(look, text, look.Strong) + metrics.Padding + metrics.Padding)), height);
    }

    /// <summary>Draws a badge: a pill in its kind's colour with its text in the window's colour, centred down its box.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The badge's box.</param>
    /// <param name="text">The count or word.</param>
    /// <param name="kind">The kind.</param>
    public static void Badge(IFramePass pass, ControlLook look, in LayoutRect bounds, string text, int kind)
    {
        ArgumentNullException.ThrowIfNull(look);
        var size = MeasureBadge(look, text);
        var pill = new LayoutRect(bounds.X, Math.Round(bounds.Y + ((bounds.Height - size.Height) * Ink.Half)), Math.Min(bounds.Width, size.Width), size.Height);
        ShapePainter.Fill(pass, look.Shapes, pill, (int)pill.Height >> 1, InfoBarPainter.ToneOf(look, kind));
        Labels.Centered(pass, look, pill, text, look.Palette.Window.Background, look.Strong);
    }

    /// <summary>Measures an empty view's glyph, title and help.</summary>
    /// <param name="look">The look.</param>
    /// <param name="title">The title.</param>
    /// <param name="message">The help.</param>
    /// <returns>The size.</returns>
    public static ControlSize MeasureEmpty(ControlLook look, string title, string message)
    {
        ArgumentNullException.ThrowIfNull(look);
        var metrics = look.Metrics;
        var text = Math.Max(Labels.Width(look, title, look.Strong), Labels.Width(look, message, look.Body));

        // The picture above the text is wider than short text, and must not reach past the measured sides.
        var width = Math.Max(text, metrics.IconSize * EmptyIcons) + metrics.Margin + metrics.Margin;
        var height = (metrics.IconSize * EmptyIcons) + metrics.Spacing + (metrics.RowHeight << 1) + metrics.Margin + metrics.Margin;
        return new(Math.Ceiling(width), height);
    }

    /// <summary>Draws an empty view: the glyph, the title and the help, centred together in the box.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The box.</param>
    /// <param name="glyph">The glyph, or <see cref="GlyphKind.None"/>.</param>
    /// <param name="title">The title.</param>
    /// <param name="message">The help.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Empty(IFramePass pass, ControlLook look, in LayoutRect bounds, GlyphKind glyph, string title, string message) =>
        Empty(pass, look, bounds, new ButtonFace(glyph, null), title, message);

    /// <summary>Draws an empty view: the icon or glyph, the title and the help, centred together in the box.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The box.</param>
    /// <param name="face">The icon or glyph, or an empty face.</param>
    /// <param name="title">The title.</param>
    /// <param name="message">The help.</param>
    public static void Empty(IFramePass pass, ControlLook look, in LayoutRect bounds, ButtonFace face, string title, string message)
    {
        ArgumentNullException.ThrowIfNull(look);
        var metrics = look.Metrics;
        var window = look.Palette.Window;
        var icon = face.IsEmpty ? 0 : (metrics.IconSize * EmptyIcons) + metrics.Spacing;
        var y = Math.Round(bounds.Y + ((bounds.Height - icon - (metrics.RowHeight << 1)) * Ink.Half));
        if (icon > 0)
        {
            var side = metrics.IconSize * EmptyIcons;
            var area = new LayoutRect(Math.Round(bounds.X + ((bounds.Width - side) * Ink.Half)), y, side, side);
            var ink = ColorMath.Mix(window.Background, window.Foreground, GlyphMix);
            if (!IconPainter.Draw(pass, look, face.Image, area, ink))
            {
                ShapePainter.Glyph(pass, look.Shapes, face.Glyph, area, ink);
            }
        }

        var row = bounds with { Y = y + icon, Height = metrics.RowHeight };
        Labels.Centered(pass, look, row, title, window.Foreground, look.Strong);
        Labels.Centered(pass, look, row with { Y = row.Bottom }, message, window.InactiveForeground, look.Body);
    }
}
