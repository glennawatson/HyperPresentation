// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Shapes;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Painting;

/// <summary>
/// Draws a carousel's strip: an arrow at each end, and between them a dot for each child with the one shown filled, or the position as
/// numbers when there are more than twenty children.
/// </summary>
public static class CarouselPainter
{
    /// <summary>No part of the strip.</summary>
    public static readonly int None = int.MinValue;

    /// <summary>The most children shown as dots; more are shown as numbers.</summary>
    public static readonly int MostDots = 20;

    /// <summary>The part of the strip that is the previous arrow.</summary>
    /// <remarks>Internal: it must stay a constant, because a switch in another file matches on it, and a public constant is rejected by the analyzer.</remarks>
    internal const int Previous = -1;

    /// <summary>The part of the strip that is the next arrow.</summary>
    /// <remarks>Internal: it must stay a constant, because a switch in another file matches on it, and a public constant is rejected by the analyzer.</remarks>
    internal const int Next = -2;

    /// <summary>The spacings a dot takes across: the dot and room either side to click it.</summary>
    private const int SpacingsPerDot = 3;

    /// <summary>The mark between the position and the count.</summary>
    private const string Of = "/";

    /// <summary>Gets the height of the strip.</summary>
    /// <param name="look">The look.</param>
    /// <returns>The height.</returns>
    public static double StripHeight(ControlLook look)
    {
        ArgumentNullException.ThrowIfNull(look);
        return look.Metrics.ControlHeight;
    }

    /// <summary>Gets the narrowest the strip gets: its arrows and its dots.</summary>
    /// <param name="look">The look.</param>
    /// <param name="count">The number of children.</param>
    /// <returns>The width.</returns>
    public static double StripWidth(ControlLook look, int count)
    {
        ArgumentNullException.ThrowIfNull(look);
        var side = look.Metrics.ControlHeight;
        return side + side + MiddleWidth(look, count);
    }

    /// <summary>Gets the strip's box: the bottom of a carousel's room.</summary>
    /// <param name="look">The look.</param>
    /// <param name="room">The carousel's room inside its padding.</param>
    /// <returns>The strip's box.</returns>
    public static LayoutRect StripBounds(ControlLook look, in LayoutRect room)
    {
        var height = Math.Min(StripHeight(look), room.Height);
        return new(room.X, room.Bottom - height, room.Width, height);
    }

    /// <summary>Draws the strip.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="strip">The strip's box.</param>
    /// <param name="content">The children, the one shown and the part under the pointer.</param>
    /// <param name="state">The carousel's state.</param>
    public static void Draw(IFramePass pass, ControlLook look, in LayoutRect strip, in CarouselContent content, ControlState state)
    {
        ArgumentNullException.ThrowIfNull(pass);
        ArgumentNullException.ThrowIfNull(look);
        var (count, index, hover, looping, texts) = content;
        ArgumentNullException.ThrowIfNull(texts);
        var side = look.Metrics.ControlHeight;
        var disabled = Shades.Has(state, ControlState.Disabled);
        Arrow(pass, look, strip with { Width = side }, GlyphKind.ChevronLeft, hover == Previous, disabled || (!looping && index <= 0));
        Arrow(pass, look, strip with { X = strip.Right - side, Width = side }, GlyphKind.ChevronRight, hover == Next, disabled || (!looping && index >= count - 1));
        var middle = new LayoutRect(strip.X + side, strip.Y, Math.Max(0, strip.Width - side - side), strip.Height);
        if (count > MostDots)
        {
            Position(pass, look, middle, texts.Of(index + 1), texts.Of(count), disabled);
        }
        else
        {
            Dots(pass, look, middle, content, disabled);
        }

        if (Shades.Has(state, ControlState.Focused))
        {
            ShapePainter.Outline(pass, look.Shapes, strip, look.Metrics.SmallRadius, look.Palette.Accent, look.Metrics.FocusLine);
        }
    }

    /// <summary>Gets the part of the strip under a point on it: an arrow, a dot's child, or none.</summary>
    /// <param name="look">The look.</param>
    /// <param name="strip">The strip's box.</param>
    /// <param name="count">The number of children.</param>
    /// <param name="x">The point's x, on the strip.</param>
    /// <returns>The part.</returns>
    public static int PartAt(ControlLook look, in LayoutRect strip, int count, double x)
    {
        var side = look.Metrics.ControlHeight;
        if (x < strip.X + side)
        {
            return Previous;
        }

        if (x >= strip.Right - side)
        {
            return Next;
        }

        if (count > MostDots)
        {
            return None;
        }

        var pitch = DotPitch(look);
        var start = strip.X + ((strip.Width - (pitch * count)) * Ink.Half);
        var dot = (int)Math.Floor((x - start) / pitch);
        return x >= start && dot < count ? dot : None;
    }

    /// <summary>Draws an arrow at one end of the strip.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="box">The arrow's box.</param>
    /// <param name="glyph">The arrow.</param>
    /// <param name="lit">Whether the pointer is on it.</param>
    /// <param name="off">Whether it cannot be used.</param>
    private static void Arrow(IFramePass pass, ControlLook look, in LayoutRect box, GlyphKind glyph, bool lit, bool off)
    {
        var window = look.Palette.Window;
        if (lit && !off)
        {
            ShapePainter.Fill(pass, look.Shapes, box, look.Metrics.SmallRadius, Shades.Groove(window));
        }

        var icon = look.Metrics.IconSize;
        var place = new LayoutRect(Math.Round(box.X + ((box.Width - icon) * Ink.Half)), Math.Round(box.Y + ((box.Height - icon) * Ink.Half)), icon, icon);
        ShapePainter.Glyph(pass, look.Shapes, glyph, place, off ? window.InactiveForeground : window.Foreground);
    }

    /// <summary>Draws a dot for each child, the one shown filled with the selection colour.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="middle">The room between the arrows.</param>
    /// <param name="content">The children, the one shown and the part under the pointer.</param>
    /// <param name="disabled">Whether the carousel is off.</param>
    private static void Dots(IFramePass pass, ControlLook look, in LayoutRect middle, in CarouselContent content, bool disabled)
    {
        var pitch = DotPitch(look);
        var side = look.Metrics.Spacing;
        var start = middle.X + ((middle.Width - (pitch * content.Count)) * Ink.Half);
        var top = Math.Round(middle.Y + ((middle.Height - side) * Ink.Half));
        for (var i = 0; i < content.Count; i++)
        {
            var dot = new LayoutRect(Math.Round(start + (i * pitch) + ((pitch - side) * Ink.Half)), top, side, side);
            ShapePainter.Fill(pass, look.Shapes, dot, side >> 1, DotFill(look, i == content.Index && !disabled, i == content.Hover));
        }
    }

    /// <summary>Gets a dot's fill: the selection colour for the child shown, darker under the pointer, and quiet otherwise.</summary>
    /// <param name="look">The look.</param>
    /// <param name="shown">Whether its child is shown.</param>
    /// <param name="lit">Whether the pointer is on it.</param>
    /// <returns>The colour.</returns>
    private static uint DotFill(ControlLook look, bool shown, bool lit)
    {
        if (shown)
        {
            return look.Palette.Selection.Background;
        }

        return lit ? look.Palette.Window.InactiveForeground : Shades.Separator(look.Palette.Window);
    }

    /// <summary>Draws the position as numbers: the child shown, a stroke, and the count.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="middle">The room between the arrows.</param>
    /// <param name="position">The child shown, counted from 1.</param>
    /// <param name="count">The number of children.</param>
    /// <param name="disabled">Whether the carousel is off.</param>
    private static void Position(IFramePass pass, ControlLook look, in LayoutRect middle, string position, string count, bool disabled)
    {
        var ink = disabled ? look.Palette.Window.InactiveForeground : look.Palette.Window.Foreground;
        var mark = Math.Ceiling(Labels.Width(look, Of, look.Body)) + look.Metrics.Spacing + look.Metrics.Spacing;
        var left = Math.Round(middle.X + ((middle.Width - mark) * Ink.Half));
        Labels.Trailing(pass, look, middle with { Width = Math.Max(0, left - middle.X) }, position, ink, look.Strong);
        Labels.Centered(pass, look, middle with { X = left, Width = mark }, Of, ink, look.Body);
        Labels.Leading(pass, look, new(left + mark, middle.Y, Math.Max(0, middle.Right - left - mark), middle.Height), count, ink, look.Body);
    }

    /// <summary>Gets the room between the arrows: the dots, or the numbers when there are more than twenty children.</summary>
    /// <param name="look">The look.</param>
    /// <param name="count">The number of children.</param>
    /// <returns>The width.</returns>
    private static double MiddleWidth(ControlLook look, int count) =>
        count > MostDots ? look.Metrics.ButtonMinWidth : DotPitch(look) * Math.Max(0, count);

    /// <summary>Gets the width each dot takes, with room either side to click it.</summary>
    /// <param name="look">The look.</param>
    /// <returns>The width.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private static double DotPitch(ControlLook look) => look.Metrics.Spacing * SpacingsPerDot;
}
