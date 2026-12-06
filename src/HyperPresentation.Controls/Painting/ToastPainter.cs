// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Shapes;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Painting;

/// <summary>Draws a toast: a raised box over the bottom middle of the window with a mark in its kind's colour and its text.</summary>
public static class ToastPainter
{
    /// <summary>Gets a toast's box in a window.</summary>
    /// <param name="look">The look.</param>
    /// <param name="window">The window.</param>
    /// <param name="text">What it says.</param>
    /// <returns>The box.</returns>
    public static LayoutRect Bounds(ControlLook look, in LayoutRect window, string text)
    {
        ArgumentNullException.ThrowIfNull(look);
        var metrics = look.Metrics;
        var width = Math.Min(window.Width - metrics.Margin - metrics.Margin, Math.Ceiling(Labels.Width(look, text, look.Body) + metrics.IconSize + (metrics.Padding * (1 + 1 + 1))));
        var height = metrics.ControlHeight + metrics.Spacing;
        return new(Math.Round(window.X + ((window.Width - width) * Ink.Half)), window.Bottom - metrics.Margin - metrics.Margin - height, Math.Max(0, width), height);
    }

    /// <summary>Draws a toast.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The toast's box.</param>
    /// <param name="text">What it says.</param>
    /// <param name="kind">Its kind, as <c>InfoKind</c> numbers it.</param>
    public static void Draw(IFramePass pass, ControlLook look, in LayoutRect bounds, string text, int kind)
    {
        ArgumentNullException.ThrowIfNull(look);
        var metrics = look.Metrics;
        var window = look.Palette.Window;
        MenuPainter.Popup(pass, look, bounds);
        var mark = new LayoutRect(bounds.X + metrics.Padding, Math.Round(bounds.Y + ((bounds.Height - metrics.IconSize) * Ink.Half)), metrics.IconSize, metrics.IconSize);
        var color = kind switch
        {
            1 => window.PositiveForeground,
            1 + 1 => window.NeutralForeground,
            1 + 1 + 1 => window.NegativeForeground,
            _ => look.Palette.Accent,
        };

        ShapePainter.Fill(pass, look.Shapes, mark, metrics.IconSize >> 1, color);
        var left = mark.Right + metrics.Padding;
        Labels.Leading(pass, look, new(left, bounds.Y, Math.Max(0, bounds.Right - metrics.Padding - left), bounds.Height), text, window.Foreground, look.Body);
    }
}
