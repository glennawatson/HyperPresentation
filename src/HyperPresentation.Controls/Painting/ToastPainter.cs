// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Painting;

/// <summary>Draws a toast: a raised box over the bottom middle of the window with a mark in its kind's colour, its text and, when it has one, an action drawn as a link.</summary>
public static class ToastPainter
{
    /// <summary>The paddings a toast has across: before the mark, between the mark and the text, and after the text.</summary>
    private const int PaddingsAround = 3;

    /// <summary>Gets a toast's box in a window.</summary>
    /// <param name="look">The look.</param>
    /// <param name="window">The window.</param>
    /// <param name="text">What it says.</param>
    /// <returns>The box.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LayoutRect Bounds(ControlLook look, in LayoutRect window, string text) => Bounds(look, in window, text, string.Empty);

    /// <summary>Gets a toast's box in a window, wide enough for its action.</summary>
    /// <param name="look">The look.</param>
    /// <param name="window">The window.</param>
    /// <param name="text">What it says.</param>
    /// <param name="actionText">The label of its action; empty for none.</param>
    /// <returns>The box.</returns>
    public static LayoutRect Bounds(ControlLook look, in LayoutRect window, string text, string actionText)
    {
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(actionText);
        var metrics = look.Metrics;
        var action = ActionWidth(look, actionText);
        var width = Math.Min(window.Width - metrics.Margin - metrics.Margin, Math.Ceiling(Labels.Width(look, text, look.Body) + metrics.IconSize + (metrics.Padding * PaddingsAround) + action));
        var height = metrics.ControlHeight + metrics.Spacing;
        return new(Math.Round(window.X + ((window.Width - width) * Ink.Half)), window.Bottom - metrics.Margin - metrics.Margin - height, Math.Max(0, width), height);
    }

    /// <summary>Gets the box of a toast's action: at the right end of the toast, in the middle of its height.</summary>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The toast's box.</param>
    /// <param name="actionText">The label of its action.</param>
    /// <returns>The box.</returns>
    public static LayoutRect ActionBounds(ControlLook look, in LayoutRect bounds, string actionText)
    {
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(actionText);
        var size = LinkPainter.Measure(look, actionText);
        var width = Math.Min(size.Width, Math.Max(0, bounds.Width - look.Metrics.Padding));
        return new(bounds.Right - look.Metrics.Padding - width, Math.Round(bounds.Y + ((bounds.Height - size.Height) * Ink.Half)), width, size.Height);
    }

    /// <summary>Draws a toast.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The toast's box.</param>
    /// <param name="text">What it says.</param>
    /// <param name="kind">Its kind, as <c>InfoKind</c> numbers it.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Draw(IFramePass pass, ControlLook look, in LayoutRect bounds, string text, int kind) =>
        Draw(pass, look, in bounds, text, kind, string.Empty, ControlState.None);

    /// <summary>Draws a toast with an action.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The toast's box.</param>
    /// <param name="text">What it says.</param>
    /// <param name="kind">Its kind, as <c>InfoKind</c> numbers it.</param>
    /// <param name="actionText">The label of its action; empty for none.</param>
    /// <param name="actionState">The state the action is drawn in.</param>
    public static void Draw(IFramePass pass, ControlLook look, in LayoutRect bounds, string text, int kind, string actionText, ControlState actionState)
    {
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(actionText);
        var metrics = look.Metrics;
        var window = look.Palette.Window;
        MenuPainter.Popup(pass, look, bounds);
        var mark = new LayoutRect(bounds.X + metrics.Padding, Math.Round(bounds.Y + ((bounds.Height - metrics.IconSize) * Ink.Half)), metrics.IconSize, metrics.IconSize);
        ShapePainter.Fill(pass, look.Shapes, mark, metrics.IconSize >> 1, InfoBarPainter.ToneOf(look, kind));
        var left = mark.Right + metrics.Padding;
        var right = bounds.Right - metrics.Padding - ActionWidth(look, actionText);
        Labels.Leading(pass, look, new(left, bounds.Y, Math.Max(0, right - left), bounds.Height), text, window.Foreground, look.Body);
        if (actionText.Length > 0)
        {
            LinkPainter.Draw(pass, look, ActionBounds(look, in bounds, actionText), actionText, actionState);
        }
    }

    /// <summary>Gets the room an action takes at the end of a toast: its link and a padding before it.</summary>
    /// <param name="look">The look.</param>
    /// <param name="actionText">The label of the action; empty for none.</param>
    /// <returns>The width, 0 for none.</returns>
    private static double ActionWidth(ControlLook look, string actionText) =>
        actionText.Length == 0 ? 0 : LinkPainter.Measure(look, actionText).Width + look.Metrics.Padding;
}
