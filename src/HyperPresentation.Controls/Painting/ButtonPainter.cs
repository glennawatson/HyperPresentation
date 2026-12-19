// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Icons;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Painting;

/// <summary>Draws push buttons as Breeze does: a rounded frame on the button colours, its outline lit by the pointer and the keyboard.</summary>
public static class ButtonPainter
{
    /// <summary>Measures a text button.</summary>
    /// <param name="look">The look.</param>
    /// <param name="text">The label.</param>
    /// <returns>The size: never narrower than Breeze's narrowest button.</returns>
    public static ControlSize Measure(ControlLook look, string text)
    {
        ArgumentNullException.ThrowIfNull(look);
        return Frames.MeasureLabel(look, text, look.Metrics.ButtonMinWidth);
    }

    /// <summary>Measures a button with a glyph: square for the glyph alone, or the glyph before the label.</summary>
    /// <param name="look">The look.</param>
    /// <param name="text">The label; empty for the glyph alone.</param>
    /// <param name="glyph">Whether it has a glyph.</param>
    /// <returns>The size.</returns>
    public static ControlSize Measure(ControlLook look, string text, bool glyph)
    {
        ArgumentNullException.ThrowIfNull(look);
        var metrics = look.Metrics;
        if (!glyph)
        {
            return Measure(look, text);
        }

        if (string.IsNullOrEmpty(text))
        {
            return new(metrics.ControlHeight, metrics.ControlHeight);
        }

        var width = metrics.Padding + metrics.IconSize + metrics.Spacing + Labels.Width(look, text, look.Body) + metrics.Padding;
        return new(Math.Max(metrics.ButtonMinWidth, Math.Ceiling(width)), metrics.ControlHeight);
    }

    /// <summary>Draws a button with a glyph before its label, the two centred together, or either alone.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The button.</param>
    /// <param name="glyph">The glyph, or <see cref="GlyphKind.None"/>.</param>
    /// <param name="text">The label.</param>
    /// <param name="state">The state.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Draw(IFramePass pass, ControlLook look, in LayoutRect bounds, GlyphKind glyph, string text, ControlState state) =>
        Draw(pass, look, bounds, new ButtonFace(glyph, null), text, state);

    /// <summary>Draws a button with an icon or glyph before its label, the two centred together, or either alone.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The button.</param>
    /// <param name="face">The icon or glyph.</param>
    /// <param name="text">The label.</param>
    /// <param name="state">The state.</param>
    public static void Draw(IFramePass pass, ControlLook look, in LayoutRect bounds, ButtonFace face, string text, ControlState state)
    {
        ArgumentNullException.ThrowIfNull(look);
        if (face.IsEmpty || string.IsNullOrEmpty(text))
        {
            DrawEither(pass, look, bounds, face, text, state);
            return;
        }

        var colors = Shades.Button(look, state);
        var metrics = look.Metrics;
        Frames.Draw(pass, look, bounds, colors);
        var content = metrics.IconSize + metrics.Spacing + Labels.Width(look, text, look.Body);
        var left = Math.Round(bounds.X + Math.Max(metrics.Padding, (bounds.Width - content) * Ink.Half));
        GlyphIn(pass, look, new(left, bounds.Y, metrics.IconSize, bounds.Height), face, colors.Text, state);
        var start = left + metrics.IconSize + metrics.Spacing;
        Labels.Leading(pass, look, new(start, bounds.Y, Math.Max(0, bounds.Right - start), bounds.Height), text, colors.Text, look.Body);
    }

    /// <summary>Draws a text button.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The button.</param>
    /// <param name="text">The label.</param>
    /// <param name="state">The state.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Draw(IFramePass pass, ControlLook look, in LayoutRect bounds, string text, ControlState state) =>
        Frames.Labelled(pass, look, bounds, text, Shades.Button(look, state));

    /// <summary>Draws a button that shows a glyph, such as a window's close button.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The button.</param>
    /// <param name="glyph">The glyph.</param>
    /// <param name="state">The state.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Draw(IFramePass pass, ControlLook look, in LayoutRect bounds, GlyphKind glyph, ControlState state) =>
        Draw(pass, look, bounds, new ButtonFace(glyph, null), state);

    /// <summary>Draws a button that shows an icon or a glyph alone.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The button.</param>
    /// <param name="face">The icon or glyph.</param>
    /// <param name="state">The state.</param>
    public static void Draw(IFramePass pass, ControlLook look, in LayoutRect bounds, ButtonFace face, ControlState state)
    {
        var colors = Shades.Button(look, state);
        Frames.Draw(pass, look, bounds, colors);
        GlyphIn(pass, look, bounds, face, colors.Text, state);
    }

    /// <summary>Draws a glyph of icon size in the middle of an area, or smaller where the area is.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The area.</param>
    /// <param name="glyph">The glyph.</param>
    /// <param name="argb">The colour.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void GlyphIn(IFramePass pass, ControlLook look, in LayoutRect bounds, GlyphKind glyph, uint argb) =>
        GlyphIn(pass, look, bounds, new ButtonFace(glyph, null), argb);

    /// <summary>Draws an icon, or the glyph when there is none, of icon size in the middle of an area, or smaller where the area is.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The area.</param>
    /// <param name="face">The icon or glyph.</param>
    /// <param name="argb">The colour.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void GlyphIn(IFramePass pass, ControlLook look, in LayoutRect bounds, ButtonFace face, uint argb) =>
        GlyphIn(pass, look, bounds, face, argb, ControlState.None);

    /// <summary>Draws an icon, or the glyph when there is none, for a control in a state: a disabled control's icon takes the colour of its text.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The area.</param>
    /// <param name="face">The icon or glyph.</param>
    /// <param name="argb">The colour.</param>
    /// <param name="state">The control's state.</param>
    public static void GlyphIn(IFramePass pass, ControlLook look, in LayoutRect bounds, ButtonFace face, uint argb, ControlState state)
    {
        var size = Math.Max(0, Math.Min(look.Metrics.IconSize, Math.Min(bounds.Width, bounds.Height)));
        var area = new LayoutRect(bounds.X + ((bounds.Width - size) * Ink.Half), bounds.Y + ((bounds.Height - size) * Ink.Half), size, size);
        if (!IconPainter.Draw(pass, look, face.Image, area, argb, state))
        {
            ShapePainter.Glyph(pass, look.Shapes, face.Glyph, area, argb);
        }
    }

    /// <summary>Draws a button of an icon or glyph alone or a label alone.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The button.</param>
    /// <param name="face">The icon or glyph, or an empty face.</param>
    /// <param name="text">The label.</param>
    /// <param name="state">The state.</param>
    private static void DrawEither(IFramePass pass, ControlLook look, in LayoutRect bounds, ButtonFace face, string text, ControlState state)
    {
        if (face.IsEmpty)
        {
            Draw(pass, look, bounds, text, state);
            return;
        }

        Draw(pass, look, bounds, face, state);
    }
}
