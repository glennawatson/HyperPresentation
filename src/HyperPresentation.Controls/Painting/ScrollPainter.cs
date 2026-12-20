// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperCodecs.Imaging;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Painting;

/// <summary>
/// Draws a scroll bar as Breeze does: a slim rounded thumb with no track at rest, so it stays out of the way, and a track and
/// a lit thumb once pointed at. A bar taller than it is wide scrolls down; otherwise across.
/// </summary>
public static class ScrollPainter
{
    /// <summary>How much text is mixed into the window colour for the thumb at rest.</summary>
    private const double ThumbMix = 0.4;

    /// <summary>The parts of the bar's width the thumb takes at rest; it fills the bar when pointed at.</summary>
    private const int RestParts = 2;

    /// <summary>Gets the thumb's box.</summary>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The bar.</param>
    /// <param name="start">Where the view starts, as a share of the whole.</param>
    /// <param name="length">How much of the whole the view shows, as a share.</param>
    /// <returns>The thumb's box.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LayoutRect ThumbBounds(ControlLook look, in LayoutRect bounds, double start, double length) =>
        ThumbBounds(look, bounds, start, length, bounds.Height >= bounds.Width);

    /// <summary>Gets the thumb's box for an explicitly oriented bar.</summary>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The bar.</param>
    /// <param name="start">Where the view starts, as a share of the whole.</param>
    /// <param name="length">How much of the whole the view shows, as a share.</param>
    /// <param name="down">Whether the bar is vertical.</param>
    /// <returns>The thumb's box.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LayoutRect ThumbBounds(ControlLook look, in LayoutRect bounds, double start, double length, bool down) =>
        ThumbBounds(look, bounds, start, length, down, 0);

    /// <summary>Gets the thumb's box for an explicitly oriented bar whose thumb is at least a given length.</summary>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The bar.</param>
    /// <param name="start">Where the view starts, as a share of the whole.</param>
    /// <param name="length">How much of the whole the view shows, as a share.</param>
    /// <param name="down">Whether the bar is vertical.</param>
    /// <param name="least">The shortest the thumb gets, in device pixels, or 0 for the theme's handle size.</param>
    /// <returns>The thumb's box.</returns>
    public static LayoutRect ThumbBounds(ControlLook look, in LayoutRect bounds, double start, double length, bool down, double least)
    {
        ArgumentNullException.ThrowIfNull(look);
        var travel = down ? bounds.Height : bounds.Width;
        var shown = Math.Clamp(length, 0, 1);
        var size = Math.Min(travel, Math.Max(least > 0 ? least : look.Metrics.HandleSize, travel * shown));
        var offset = (travel - size) * Math.Clamp(shown >= 1 ? 0 : start / (1 - shown), 0, 1);
        return down
            ? new(bounds.X, Math.Round(bounds.Y + offset), bounds.Width, Math.Round(size))
            : new(Math.Round(bounds.X + offset), bounds.Y, Math.Round(size), bounds.Height);
    }

    /// <summary>Draws a scroll bar.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The bar.</param>
    /// <param name="start">Where the view starts, as a share of the whole.</param>
    /// <param name="length">How much of the whole the view shows, as a share.</param>
    /// <param name="state">The state: hovered shows the track, pressed lights the thumb.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Draw(IFramePass pass, ControlLook look, in LayoutRect bounds, double start, double length, ControlState state) =>
        Draw(pass, look, bounds, start, length, state, bounds.Height >= bounds.Width);

    /// <summary>Draws an explicitly oriented bar.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The bar.</param>
    /// <param name="start">Where the view starts, as a share of the whole.</param>
    /// <param name="length">How much of the whole the view shows, as a share.</param>
    /// <param name="state">Whether the bar is hovered or pressed.</param>
    /// <param name="down">Whether the bar is vertical.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Draw(IFramePass pass, ControlLook look, in LayoutRect bounds, double start, double length, ControlState state, bool down) =>
        Draw(pass, look, bounds, new(start, length, down), state, default);

    /// <summary>Draws a bar the way an element asks for.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The bar.</param>
    /// <param name="span">The part of the whole the view shows, and which way the bar runs.</param>
    /// <param name="state">Whether the bar is hovered or pressed.</param>
    /// <param name="options">When the bar shows and the shortest its thumb gets.</param>
    public static void Draw(IFramePass pass, ControlLook look, in LayoutRect bounds, in ScrollSpan span, ControlState state, in ScrollBarOptions options)
    {
        ArgumentNullException.ThrowIfNull(look);
        if (!options.Shows(span.Length))
        {
            return;
        }

        var down = span.IsVertical;
        var window = look.Palette.Window;
        var thumb = ThumbBounds(look, bounds, span.Start, span.Length, down, options.ThumbSize);
        var thick = down ? bounds.Width : bounds.Height;
        var style = look.ScrollBars;
        var active = style.AlwaysShowTrack || Shades.Has(state, ControlState.Hovered) || Shades.Has(state, ControlState.Pressed);
        if (active)
        {
            ShapePainter.Fill(pass, look.Shapes, bounds, (int)thick >> 1, style.TrackColor ?? Shades.Groove(window));
        }
        else
        {
            var slim = Math.Max(1, Math.Round(thick / RestParts));
            var inset = Math.Round((thick - slim) * Ink.Half);
            thumb = down ? new(thumb.X + inset, thumb.Y, slim, thumb.Height) : new(thumb.X, thumb.Y + inset, thumb.Width, slim);
        }

        var radius = (int)Math.Min(thumb.Width, thumb.Height) >> 1;
        ShapePainter.Fill(pass, look.Shapes, thumb, radius, style.ThumbColor ?? ThumbColor(window, state));
    }

    /// <summary>Chooses the palette color for the thumb when there is no override.</summary>
    /// <param name="window">The window colors.</param>
    /// <param name="state">The scroll bar's state.</param>
    /// <returns>The thumb color.</returns>
    private static uint ThumbColor(in ColorSet window, ControlState state)
    {
        if (Shades.Has(state, ControlState.Pressed))
        {
            return window.FocusDecoration;
        }

        return Shades.Has(state, ControlState.Hovered) ? window.HoverDecoration : ColorMath.Mix(window.Background, window.Foreground, ThumbMix);
    }
}
