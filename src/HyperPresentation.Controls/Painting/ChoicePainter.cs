// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Painting;

/// <summary>Draws the controls that choose a value by steps: a rating's stars, an item spinner and a pager's pages.</summary>
public static class ChoicePainter
{
    /// <summary>The share of an icon a star's gap is.</summary>
    private const double StarGapShare = 0.25;

    /// <summary>The icon sizes a star is across, so it is easy to hit.</summary>
    private const double StarIcons = 1.5;

    /// <summary>The text a gap in a pager shows.</summary>
    private const string GapText = "…";

    /// <summary>Gets the side of one star.</summary>
    /// <param name="look">The look.</param>
    /// <returns>The side.</returns>
    public static double StarSide(ControlLook look)
    {
        ArgumentNullException.ThrowIfNull(look);
        return Math.Round(look.Metrics.IconSize * StarIcons);
    }

    /// <summary>Measures a rating.</summary>
    /// <param name="look">The look.</param>
    /// <param name="stars">The number of stars.</param>
    /// <returns>The size.</returns>
    public static ControlSize MeasureRating(ControlLook look, int stars)
    {
        stars = StarsOf(stars);
        var side = StarSide(look);
        var gap = StarGap(look);
        return new((stars * side) + (Math.Max(0, stars - 1) * gap), Math.Max(side, look.Metrics.ControlHeight));
    }

    /// <summary>Gets the star at a point across a rating, from 1, or 0 left of the first star.</summary>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The rating.</param>
    /// <param name="stars">The number of stars.</param>
    /// <param name="x">The point's x.</param>
    /// <returns>The star.</returns>
    public static int StarAt(ControlLook look, in LayoutRect bounds, int stars, double x)
    {
        var pitch = StarSide(look) + StarGap(look);
        return x < bounds.X ? 0 : Math.Clamp((int)((x - bounds.X) / pitch) + 1, 1, Math.Max(1, StarsOf(stars)));
    }

    /// <summary>Draws a rating: the stars up to the score filled in the accent, the rest as outlines.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The rating.</param>
    /// <param name="value">The score.</param>
    /// <param name="stars">The number of stars.</param>
    /// <param name="hover">The star under the pointer, which lights the stars up to it, or 0.</param>
    /// <param name="state">The state.</param>
    public static void Rating(IFramePass pass, ControlLook look, in LayoutRect bounds, int value, int stars, int hover, ControlState state)
    {
        ArgumentNullException.ThrowIfNull(pass);
        var side = StarSide(look);
        var pitch = side + StarGap(look);
        var window = look.Palette.Window;
        var disabled = Shades.Has(state, ControlState.Disabled);
        var lit = hover > 0 && !disabled ? hover : value;
        var accent = disabled ? Shades.Fade(look.Palette.Accent, window.Background) : look.Palette.Accent;
        var y = Math.Round(bounds.Y + ((bounds.Height - side) * Ink.Half));
        stars = StarsOf(stars);
        for (var i = 0; i < stars; i++)
        {
            var star = new LayoutRect(bounds.X + (i * pitch), y, side, side);
            var filled = i < lit;
            ShapePainter.Glyph(pass, look.Shapes, filled ? GlyphKind.Star : GlyphKind.StarOutline, star, filled ? accent : window.InactiveForeground);
        }

        Focus(pass, look, bounds, state);
    }

    /// <summary>Measures an item spinner: a field of some characters with the stepper at its end.</summary>
    /// <param name="look">The look.</param>
    /// <param name="columns">The characters it is wide.</param>
    /// <returns>The size.</returns>
    public static ControlSize MeasureSpinner(ControlLook look, int columns) =>
        new(TextFieldPainter.Measure(look, columns).Width + StepperPainter.Width(look), look.Metrics.ControlHeight);

    /// <summary>Draws an item spinner: the chosen item in a field, with the stepper's arrows at its end.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The spinner.</param>
    /// <param name="item">The chosen item's text.</param>
    /// <param name="state">The state.</param>
    public static void Spinner(IFramePass pass, ControlLook look, in LayoutRect bounds, string item, ControlState state)
    {
        var content = new TextFieldContent(item, string.Empty, -1, 0, 0, 0) { EndRoom = StepperPainter.Width(look) };
        TextFieldPainter.Draw(pass, look, bounds, content, state);
        StepperPainter.Draw(pass, look, bounds, state);
    }

    /// <summary>Gets the side of one pager slot: a square the height of a control.</summary>
    /// <param name="look">The look.</param>
    /// <param name="count">The number of pages, so the widest number fits.</param>
    /// <returns>The slot's width.</returns>
    public static double SlotWidth(ControlLook look, int count)
    {
        ArgumentNullException.ThrowIfNull(look);
        var digits = Labels.Width(look, count.ToString(CultureInfo.CurrentCulture), look.Body) + look.Metrics.Padding + look.Metrics.Padding;
        return Math.Ceiling(Math.Max(look.Metrics.ControlHeight, digits));
    }

    /// <summary>Measures a pager: as many slots as it can show, so its width does not change from page to page.</summary>
    /// <param name="look">The look.</param>
    /// <param name="count">The number of pages.</param>
    /// <returns>The size.</returns>
    public static ControlSize MeasurePager(ControlLook look, int count)
    {
        Span<int> slots = stackalloc int[PagerSlots.Most];
        var shown = PagerSlots.Fill(1, count, slots);
        return new((SlotWidth(look, count) * shown) + (look.Metrics.Line * (shown - 1)), look.Metrics.ControlHeight);
    }

    /// <summary>Gets the slot at a point across a pager, counted from the previous arrow, or -1 off the slots.</summary>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The pager.</param>
    /// <param name="count">The number of pages.</param>
    /// <param name="shown">The number of slots shown.</param>
    /// <param name="x">The point's x.</param>
    /// <returns>The slot's index.</returns>
    public static int SlotAt(ControlLook look, in LayoutRect bounds, int count, int shown, double x)
    {
        ArgumentNullException.ThrowIfNull(look);
        var pitch = SlotWidth(look, count) + look.Metrics.Line;
        var slot = (int)Math.Floor((x - bounds.X) / pitch);
        return slot >= 0 && slot < shown ? slot : -1;
    }

    /// <summary>Draws a pager: arrows at the ends, the current page filled as a selection, other pages as quiet buttons.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The pager.</param>
    /// <param name="content">The pages, the current one and the slot under the pointer.</param>
    /// <param name="state">The state.</param>
    public static void Pager(IFramePass pass, ControlLook look, in LayoutRect bounds, in PagerContent content, ControlState state)
    {
        ArgumentNullException.ThrowIfNull(pass);
        var (page, count, hover, texts) = content;
        ArgumentNullException.ThrowIfNull(texts);
        Span<int> slots = stackalloc int[PagerSlots.Most];
        var shown = PagerSlots.Fill(page, count, slots);
        var width = SlotWidth(look, count);
        var disabled = state & ControlState.Disabled;
        for (var i = 0; i < shown; i++)
        {
            var box = new LayoutRect(bounds.X + (i * (width + look.Metrics.Line)), bounds.Y, width, bounds.Height);
            var slot = slots[i];
            var usable = slot != PagerSlots.Gap && !(slot == PagerSlots.Previous && page <= 1) && !(slot == PagerSlots.Next && page >= count);
            var slotState = usable ? disabled | (i == hover ? ControlState.Hovered : ControlState.None) : ControlState.Disabled;
            Slot(pass, look, box, slot, slot <= 0 ? GapText : texts.Of(slot), slot == page, slotState);
        }

        Focus(pass, look, bounds, state);
    }

    /// <summary>Draws one pager slot.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="box">The slot.</param>
    /// <param name="slot">The slot's value: a page, a gap or an arrow.</param>
    /// <param name="text">The slot's text: its page number, or the gap mark.</param>
    /// <param name="current">Whether it is the current page.</param>
    /// <param name="state">The slot's state.</param>
    private static void Slot(IFramePass pass, ControlLook look, in LayoutRect box, int slot, string text, bool current, ControlState state)
    {
        var window = look.Palette.Window;
        var ink = Shades.Has(state, ControlState.Disabled) ? window.InactiveForeground : window.Foreground;
        if (current)
        {
            ShapePainter.Fill(pass, look.Shapes, box, look.Metrics.SmallRadius, look.Palette.Selection.Background);
            ink = look.Palette.Selection.Foreground;
        }
        else if (Shades.Has(state, ControlState.Hovered))
        {
            ShapePainter.Fill(pass, look.Shapes, box, look.Metrics.SmallRadius, Shades.Groove(window));
        }

        if (slot is PagerSlots.Previous or PagerSlots.Next)
        {
            var side = look.Metrics.IconSize;
            var glyph = new LayoutRect(Math.Round(box.X + ((box.Width - side) * Ink.Half)), Math.Round(box.Y + ((box.Height - side) * Ink.Half)), side, side);
            ShapePainter.Glyph(pass, look.Shapes, slot == PagerSlots.Previous ? GlyphKind.ChevronLeft : GlyphKind.ChevronRight, glyph, ink);
            return;
        }

        Labels.Centered(pass, look, box, text, ink, current ? look.Strong : look.Body);
    }

    /// <summary>Gets the gap between stars.</summary>
    /// <param name="look">The look.</param>
    /// <returns>The gap.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static double StarGap(ControlLook look) => Math.Round(look.Metrics.IconSize * StarGapShare);

    /// <summary>Gets the number of stars a rating draws, from none to the most a rating holds, so a caller's count never makes a frame queue billions of stars.</summary>
    /// <param name="stars">The number asked for.</param>
    /// <returns>The number drawn.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int StarsOf(int stars) => Math.Clamp(stars, 0, Elements.Rating.MostStars);

    /// <summary>Draws the focus outline round a control that has the keyboard.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The control.</param>
    /// <param name="state">The state.</param>
    private static void Focus(IFramePass pass, ControlLook look, in LayoutRect bounds, ControlState state)
    {
        if (Shades.Has(state, ControlState.Focused))
        {
            ShapePainter.Outline(pass, look.Shapes, bounds, look.Metrics.SmallRadius, look.Palette.Accent, look.Metrics.FocusLine);
        }
    }
}
