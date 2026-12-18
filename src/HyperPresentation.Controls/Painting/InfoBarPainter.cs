// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Painting;

/// <summary>Draws a notice: a box tinted by its tone with a stripe of the tone along its start, its heading and message, and a close button.</summary>
public static class InfoBarPainter
{
    /// <summary>How much of the tone tints the box.</summary>
    private const double Tint = 0.12;

    /// <summary>How much of the tone colours the outline.</summary>
    private const double Edge = 0.45;

    /// <summary>Measures a notice.</summary>
    /// <param name="look">The look.</param>
    /// <param name="title">The heading.</param>
    /// <param name="message">The message.</param>
    /// <param name="closable">Whether it has a close button.</param>
    /// <returns>The size.</returns>
    public static ControlSize Measure(ControlLook look, string title, string message, bool closable)
    {
        ArgumentNullException.ThrowIfNull(look);
        var metrics = look.Metrics;
        var title2 = Labels.Width(look, title, look.Strong);
        var width = metrics.MarkLine + metrics.Padding + title2 + (title2 > 0 ? metrics.Spacing : 0) + Labels.Width(look, message, look.Body) + metrics.Padding;
        width += closable ? metrics.ControlHeight : 0;
        return new(Math.Ceiling(width), metrics.ControlHeight + metrics.Spacing);
    }

    /// <summary>Gets the close button's box, at the notice's end.</summary>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The notice.</param>
    /// <returns>The button's box.</returns>
    public static LayoutRect CloseBounds(ControlLook look, in LayoutRect bounds)
    {
        ArgumentNullException.ThrowIfNull(look);
        var side = look.Metrics.ControlHeight;
        return new(bounds.Right - side, bounds.Y + ((bounds.Height - side) * Ink.Half), side, side);
    }

    /// <summary>Gets the colour of a tone.</summary>
    /// <param name="look">The look.</param>
    /// <param name="tone">The tone: 0 information, 1 success, 2 warning, 3 error.</param>
    /// <returns>The colour.</returns>
    public static uint ToneOf(ControlLook look, int tone)
    {
        ArgumentNullException.ThrowIfNull(look);
        var window = look.Palette.Window;
        return tone switch
        {
            (int)InfoKind.Success => window.PositiveForeground,
            (int)InfoKind.Warning => window.NeutralForeground,
            (int)InfoKind.Error => window.NegativeForeground,
            _ => look.Palette.Accent,
        };
    }

    /// <summary>Draws a notice.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The notice.</param>
    /// <param name="tone">The tone: 0 information, 1 success, 2 warning, 3 error.</param>
    /// <param name="title">The heading.</param>
    /// <param name="message">The message.</param>
    /// <param name="closable">Whether it has a close button.</param>
    public static void Draw(IFramePass pass, ControlLook look, in LayoutRect bounds, int tone, string title, string message, bool closable)
    {
        ArgumentNullException.ThrowIfNull(pass);
        var metrics = look.Metrics;
        var window = look.Palette.Window;
        var color = ToneOf(look, tone);
        ShapePainter.Box(pass, look.Shapes, bounds, metrics.Radius, ColorMath.Mix(window.Background, color, Tint), ColorMath.Mix(window.Background, color, Edge), metrics.Line);
        pass.FillRect(new(bounds.X + metrics.Line, bounds.Y + metrics.Radius, metrics.MarkLine, Math.Max(0, bounds.Height - metrics.Radius - metrics.Radius)), color);
        var left = bounds.X + metrics.MarkLine + metrics.Padding;
        var titleWidth = Labels.Width(look, title, look.Strong);
        Labels.Leading(pass, look, bounds with { X = left }, title, window.Foreground, look.Strong);
        var messageLeft = left + titleWidth + (titleWidth > 0 ? metrics.Spacing : 0);
        var end = closable ? CloseBounds(look, bounds).X : bounds.Right - metrics.Padding;
        pass.SetClip(new(messageLeft, bounds.Y, Math.Max(0, end - messageLeft), bounds.Height));
        Labels.Leading(pass, look, bounds with { X = messageLeft }, message, window.Foreground, look.Body);
        pass.ClearClip();
        if (closable)
        {
            ButtonPainter.GlyphIn(pass, look, CloseBounds(look, bounds), GlyphKind.Close, window.Foreground);
        }
    }
}
