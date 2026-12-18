// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Shapes;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Painting;

/// <summary>
/// Draws a step indicator: a circle for each step, ticked once done, filled for the step the user is on and outlined for those to come,
/// a line joining them, and each step's name under its circle. Every step takes the same width, and at most twenty are drawn.
/// </summary>
public static class StepIndicatorPainter
{
    /// <summary>The most steps drawn.</summary>
    /// <remarks>Internal: it must stay a constant, because another file builds a constant from it, and a public constant is rejected by the analyzer.</remarks>
    internal const int MostSteps = 20;

    /// <summary>Measures a step indicator.</summary>
    /// <param name="look">The look.</param>
    /// <param name="steps">The names of the steps.</param>
    /// <returns>The size.</returns>
    public static ControlSize Measure(ControlLook look, IReadOnlyList<string> steps)
    {
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(steps);
        var shown = Math.Min(steps.Count, MostSteps);
        return new(StepWidth(look, steps) * shown, CircleSide(look) + look.Metrics.Spacing + look.Metrics.RowHeight);
    }

    /// <summary>Gets the step under a point of a step indicator.</summary>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The step indicator.</param>
    /// <param name="steps">The names of the steps.</param>
    /// <param name="x">The point's x.</param>
    /// <returns>The step, or -1 outside them.</returns>
    public static int StepAt(ControlLook look, in LayoutRect bounds, IReadOnlyList<string> steps, double x)
    {
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(steps);
        var width = StepWidth(look, steps);
        var shown = Math.Min(steps.Count, MostSteps);
        if (x < bounds.X)
        {
            return -1;
        }

        var step = (int)((x - bounds.X) / width);
        return step < shown ? step : -1;
    }

    /// <summary>Draws a step indicator.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The step indicator.</param>
    /// <param name="content">The steps, the one the user is on and the one under the pointer.</param>
    /// <param name="state">The state.</param>
    public static void Draw(IFramePass pass, ControlLook look, in LayoutRect bounds, in StepIndicatorContent content, ControlState state)
    {
        ArgumentNullException.ThrowIfNull(pass);
        ArgumentNullException.ThrowIfNull(look);
        var (steps, current, hover, texts) = content;
        ArgumentNullException.ThrowIfNull(steps);
        ArgumentNullException.ThrowIfNull(texts);
        var width = StepWidth(look, steps);
        var side = CircleSide(look);
        var shown = Math.Min(steps.Count, MostSteps);
        for (var i = 0; i < shown; i++)
        {
            var slot = new LayoutRect(bounds.X + (i * width), bounds.Y, width, bounds.Height);
            var circle = new LayoutRect(Math.Round(slot.X + ((width - side) * Ink.Half)), bounds.Y, side, side);
            if (i > 0)
            {
                Joint(pass, look, circle, width - side, i <= current && !Shades.Has(state, ControlState.Disabled));
            }

            Circle(pass, look, circle, i, current, texts, state | (i == hover ? ControlState.Hovered : ControlState.None));
            var label = new LayoutRect(slot.X, circle.Bottom + look.Metrics.Spacing, width, look.Metrics.RowHeight);
            Labels.Centered(pass, look, label, steps[i], InkOf(look, i > current, state), i == current ? look.Strong : look.Body);
        }

        if (Shades.Has(state, ControlState.Focused))
        {
            ShapePainter.Outline(pass, look.Shapes, bounds, look.Metrics.SmallRadius, look.Palette.Accent, look.Metrics.FocusLine);
        }
    }

    /// <summary>Draws the line from the step before to a step's circle.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="circle">The step's circle.</param>
    /// <param name="gap">The room between two circles.</param>
    /// <param name="reached">Whether the user has reached the step.</param>
    private static void Joint(IFramePass pass, ControlLook look, in LayoutRect circle, double gap, bool reached)
    {
        var thickness = look.Metrics.MarkLine;
        var space = look.Metrics.Spacing * Ink.Half;
        var length = Math.Max(0, gap - space - space);
        var line = new LayoutRect(Math.Round(circle.X - space - length), Math.Round(circle.Y + ((circle.Height - thickness) * Ink.Half)), Math.Round(length), thickness);
        ShapePainter.Fill(pass, look.Shapes, line, 0, reached ? look.Palette.Selection.Background : Shades.Groove(look.Palette.Window));
    }

    /// <summary>Draws a step's circle: ticked once done, filled with its number for the current step, outlined with its number to come.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="circle">The circle's box.</param>
    /// <param name="step">The step.</param>
    /// <param name="current">The step the user is on.</param>
    /// <param name="texts">The step numbers' text.</param>
    /// <param name="state">The step's state.</param>
    private static void Circle(IFramePass pass, ControlLook look, in LayoutRect circle, int step, int current, NumberTexts texts, ControlState state)
    {
        var radius = (int)circle.Width >> 1;
        var selection = look.Palette.Selection;
        var window = look.Palette.Window;
        if (step > current)
        {
            var empty = Shades.Has(state, ControlState.Hovered) ? Shades.Groove(window) : window.Background;
            ShapePainter.Box(pass, look.Shapes, circle, radius, empty, Shades.Separator(window), look.Metrics.Line);
            Labels.Centered(pass, look, circle, texts.Of(step + 1), InkOf(look, true, state), look.Body);
            return;
        }

        // A step reached shows in the selection colours, muted to the groove while the control is off.
        var disabled = Shades.Has(state, ControlState.Disabled);
        var fill = disabled ? Shades.Groove(window) : selection.Background;
        var ink = disabled ? window.InactiveForeground : selection.Foreground;
        ShapePainter.Fill(pass, look.Shapes, circle, radius, fill);
        if (Shades.Has(state, ControlState.Hovered))
        {
            ShapePainter.Outline(pass, look.Shapes, circle, radius, look.Palette.Accent, look.Metrics.FocusLine);
        }

        if (step == current)
        {
            Labels.Centered(pass, look, circle, texts.Of(step + 1), ink, look.Strong);
            return;
        }

        var tick = look.Metrics.IconSize;
        var glyph = new LayoutRect(Math.Round(circle.X + ((circle.Width - tick) * Ink.Half)), Math.Round(circle.Y + ((circle.Height - tick) * Ink.Half)), tick, tick);
        ShapePainter.Glyph(pass, look.Shapes, GlyphKind.Check, glyph, ink);
    }

    /// <summary>Gets the ink of a step's name and number: quiet for steps to come and when the control is off.</summary>
    /// <param name="look">The look.</param>
    /// <param name="toCome">Whether the step is still to come.</param>
    /// <param name="state">The state.</param>
    /// <returns>The colour.</returns>
    private static uint InkOf(ControlLook look, bool toCome, ControlState state) =>
        toCome || Shades.Has(state, ControlState.Disabled) ? look.Palette.Window.InactiveForeground : look.Palette.Window.Foreground;

    /// <summary>Gets the width every step takes: the widest name, and never less than its circle, with room either side.</summary>
    /// <param name="look">The look.</param>
    /// <param name="steps">The names of the steps.</param>
    /// <returns>The width.</returns>
    private static double StepWidth(ControlLook look, IReadOnlyList<string> steps)
    {
        var widest = (double)CircleSide(look);
        var shown = Math.Min(steps.Count, MostSteps);
        for (var i = 0; i < shown; i++)
        {
            widest = Math.Max(widest, Labels.Width(look, steps[i], look.Strong));
        }

        // Never nothing, so the step under a point can always be found by dividing by it.
        return Math.Max(1, Math.Ceiling(widest + look.Metrics.Spacing + look.Metrics.Spacing));
    }

    /// <summary>Gets the side of a step's circle.</summary>
    /// <param name="look">The look.</param>
    /// <returns>The side.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private static int CircleSide(ControlLook look) => look.Metrics.ControlHeight - look.Metrics.Spacing;
}
