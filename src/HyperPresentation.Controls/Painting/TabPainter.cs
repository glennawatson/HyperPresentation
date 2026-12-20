// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperCodecs.Imaging;
using HyperPresentation.Controls.Icons;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Painting;

/// <summary>
/// Draws a tab strip as Plasma does: tabs on the header colours, the chosen tab on the window colour so it joins the page under
/// it, marked with a line in the accent along its foot, so which tab is open never rests on colour alone.
/// </summary>
public static class TabPainter
{
    /// <summary>Measures a tab.</summary>
    /// <param name="look">The look.</param>
    /// <param name="text">The label.</param>
    /// <returns>The size.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ControlSize Measure(ControlLook look, string text) => Measure(look, text, false);

    /// <summary>Measures a tab, with room for its close button when it has one.</summary>
    /// <param name="look">The look.</param>
    /// <param name="text">The label.</param>
    /// <param name="closable">Whether it has a close button.</param>
    /// <returns>The size.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ControlSize Measure(ControlLook look, string text, bool closable) => Measure(look, new TabFace(text, null, closable));

    /// <summary>Measures a tab: one with only an icon is as narrow as a tool button, others have room for a short word.</summary>
    /// <param name="look">The look.</param>
    /// <param name="face">What it shows.</param>
    /// <returns>The size.</returns>
    public static ControlSize Measure(ControlLook look, in TabFace face)
    {
        ArgumentNullException.ThrowIfNull(look);
        var metrics = look.Metrics;
        var label = Labels.Width(look, face.Text, look.Strong);
        var alone = label <= 0 && face.Image is not null;
        var icon = face.Image is null ? 0 : metrics.IconSize + (alone ? 0 : metrics.Spacing);
        var width = label + icon + metrics.Padding + metrics.Padding + (face.IsClosable ? metrics.IconSize + metrics.Spacing : 0);
        return new(Math.Max(alone ? metrics.ControlHeight : metrics.ButtonMinWidth, Math.Ceiling(width)), metrics.ControlHeight + metrics.MarkLine);
    }

    /// <summary>Gets a closable tab's close button.</summary>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The tab.</param>
    /// <returns>The button.</returns>
    public static LayoutRect CloseBounds(ControlLook look, in LayoutRect bounds)
    {
        ArgumentNullException.ThrowIfNull(look);
        var metrics = look.Metrics;
        var side = metrics.IconSize;
        return new(bounds.Right - metrics.Padding - side, Math.Round(bounds.Y + ((bounds.Height - metrics.MarkLine - side) * Ink.Half)), side, side);
    }

    /// <summary>Draws the strip behind the tabs, with the line that parts it from the page.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The strip.</param>
    public static void Strip(IFramePass pass, ControlLook look, in LayoutRect bounds)
    {
        ArgumentNullException.ThrowIfNull(pass);
        ArgumentNullException.ThrowIfNull(look);
        var header = look.Palette.Header;
        var line = look.Metrics.Line;
        pass.FillRect(bounds with { Height = bounds.Height - line }, header.Background);
        pass.FillRect(new(bounds.X, bounds.Bottom - line, bounds.Width, line), Shades.Separator(header));
    }

    /// <summary>Draws a tab.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The tab.</param>
    /// <param name="text">The label.</param>
    /// <param name="state">The state; <see cref="ControlState.Checked"/> marks the open tab.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Draw(IFramePass pass, ControlLook look, in LayoutRect bounds, string text, ControlState state) => Draw(pass, look, bounds, text, false, state);

    /// <summary>Draws a tab, with a close button at its end when it has one.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The tab.</param>
    /// <param name="text">The label.</param>
    /// <param name="closable">Whether it has a close button.</param>
    /// <param name="state">The state; <see cref="ControlState.Checked"/> marks the open tab.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Draw(IFramePass pass, ControlLook look, in LayoutRect bounds, string text, bool closable, ControlState state) =>
        Draw(pass, look, bounds, new TabFace(text, null, closable), state);

    /// <summary>Draws a tab with what it shows.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The tab.</param>
    /// <param name="face">The icon, label and close button.</param>
    /// <param name="state">The state; <see cref="ControlState.Checked"/> marks the open tab.</param>
    public static void Draw(IFramePass pass, ControlLook look, in LayoutRect bounds, in TabFace face, ControlState state)
    {
        ArgumentNullException.ThrowIfNull(pass);
        ArgumentNullException.ThrowIfNull(look);
        var palette = look.Palette;
        var mark = look.Metrics.MarkLine;
        var chosen = Shades.Has(state, ControlState.Checked);
        if (chosen)
        {
            pass.FillRect(bounds, palette.Window.Background);
            pass.FillRect(new(bounds.X, bounds.Bottom - mark, bounds.Width, mark), palette.Accent);
        }
        else if (Shades.Has(state, ControlState.Hovered))
        {
            pass.FillRect(bounds, ColorMath.Mix(palette.Header.Background, palette.Header.HoverDecoration, Shades.HoverMix));
            pass.FillRect(new(bounds.X, bounds.Bottom - look.Metrics.Line, bounds.Width, look.Metrics.Line), palette.Header.HoverDecoration);
        }

        if (Shades.Has(state, ControlState.Focused))
        {
            ShapePainter.Outline(pass, look.Shapes, bounds.Inflate(-look.Metrics.Line, -look.Metrics.Line), look.Metrics.SmallRadius, palette.Header.FocusDecoration, look.Metrics.FocusLine);
        }

        var set = chosen ? palette.Window : palette.Header;
        var ink = Shades.Has(state, ControlState.Disabled) ? set.InactiveForeground : set.Foreground;
        var label = bounds with { Height = bounds.Height - mark };
        if (face.IsClosable)
        {
            var close = CloseBounds(look, bounds);
            ShapePainter.Glyph(pass, look.Shapes, GlyphKind.Close, close, set.InactiveForeground);
            label = label with { Width = Math.Max(0, close.X - label.X) + look.Metrics.Padding };
        }

        if (face.Image is not null)
        {
            var side = look.Metrics.IconSize;
            var alone = string.IsNullOrEmpty(face.Text);
            var left = alone ? Math.Round(label.X + ((label.Width - side) * Ink.Half)) : label.X + look.Metrics.Padding;
            _ = IconPainter.Draw(pass, look, face.Image, new(left, label.Y, side, label.Height), ink);
            label = new(left + side, label.Y, Math.Max(0, label.Right - left - side), label.Height);
        }

        Labels.Centered(pass, look, label, face.Text, ink, chosen ? look.Strong : look.Body);
    }
}
