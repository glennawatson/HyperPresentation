// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperCodecs.Imaging;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Painting;

/// <summary>Draws text fields on the view colours: the text, a faded hint while empty, the selection and the caret, clipped to the field.</summary>
public static class TextFieldPainter
{
    /// <summary>The alpha of the selection behind selected text when the field has no focus.</summary>
    private const double UnfocusedSelection = 0.35;

    /// <summary>Measures a text field that shows about a number of average characters.</summary>
    /// <param name="look">The look.</param>
    /// <param name="characters">The characters it should fit, as a measure of its width.</param>
    /// <returns>The size.</returns>
    public static ControlSize Measure(ControlLook look, int characters)
    {
        ArgumentNullException.ThrowIfNull(look);
        var metrics = look.Metrics;
        var width = (Math.Max(1, characters) * metrics.TextSize * Ink.Half) + metrics.Padding + metrics.Padding;
        return new(Math.Ceiling(width), metrics.ControlHeight);
    }

    /// <summary>Gets the area the text is drawn in, inside the field's padding.</summary>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The field.</param>
    /// <returns>The area.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LayoutRect TextArea(ControlLook look, in LayoutRect bounds) => TextArea(look, bounds, 0);

    /// <summary>Gets the area the text is drawn in, inside the field's padding and short of room kept at its end.</summary>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The field.</param>
    /// <param name="endRoom">The room kept clear at the end, as for a button.</param>
    /// <returns>The area.</returns>
    public static LayoutRect TextArea(ControlLook look, in LayoutRect bounds, double endRoom)
    {
        ArgumentNullException.ThrowIfNull(look);
        var padding = look.Metrics.Padding;
        return new(bounds.X + padding, bounds.Y, Math.Max(0, bounds.Width - padding - padding - endRoom), bounds.Height);
    }

    /// <summary>Draws a text field.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The field.</param>
    /// <param name="content">What it shows.</param>
    /// <param name="state">The state.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Draw(IFramePass pass, ControlLook look, in LayoutRect bounds, in TextFieldContent content, ControlState state) =>
        Draw(pass, look, bounds, content, state, default);

    /// <summary>Draws a text field inside a clip, such as a scrolled view's, which is put back after.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The field.</param>
    /// <param name="content">What it shows.</param>
    /// <param name="state">The state.</param>
    /// <param name="clip">The clip in force around the field; empty for none.</param>
    public static void Draw(IFramePass pass, ControlLook look, in LayoutRect bounds, in TextFieldContent content, ControlState state, in LayoutRect clip)
    {
        ArgumentNullException.ThrowIfNull(pass);
        var colors = Shades.View(look, state);
        Frames.Draw(pass, look, bounds, colors);
        var area = TextArea(look, bounds, content.EndRoom);
        pass.SetClip(Clipping.Within(area, clip));
        var x = area.X - content.Scroll;
        if (string.IsNullOrEmpty(content.Text))
        {
            Labels.Leading(pass, look, area with { X = x }, content.Placeholder, look.Palette.View.InactiveForeground, look.Body);
        }
        else
        {
            Selection(pass, look, area, in content, x, Shades.Has(state, ControlState.Focused));
            Labels.Leading(pass, look, area with { X = x }, content.Text, colors.Text, look.Body);
            Composition(pass, look, area, in content, x, colors.Text);
            Misspelled(pass, look, area, in content, x);
        }

        if (content.Caret >= 0 && Shades.Has(state, ControlState.Focused))
        {
            Caret(pass, look, area, in content, x, colors.Text);
        }

        Clipping.Restore(pass, in clip);
    }

    /// <summary>Underlines text being composed: a line under it, so it is told apart from typed text without colour.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="span">The composed text's box: its left, its top and its width, as high as a line of text.</param>
    /// <param name="argb">The colour.</param>
    internal static void Underline(IFramePass pass, ControlLook look, in LayoutRect span, uint argb)
    {
        var thickness = Math.Max(1, Math.Round(look.Metrics.FocusLine * Ink.Half));
        pass.FillRect(new(Math.Round(span.X), span.Y + span.Height - thickness, Math.Round(span.Width), thickness), argb);
    }

    /// <summary>Underlines the part of a run that is on one line of text, in the error colour.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="text">The line's text.</param>
    /// <param name="run">The run, in characters of the whole text.</param>
    /// <param name="lineStart">Where the line starts in the whole text.</param>
    /// <param name="left">Where the line's text starts.</param>
    /// <param name="top">The top of the line's box.</param>
    internal static void UnderlineRun(IFramePass pass, ControlLook look, string text, in Elements.TextUnderline run, int lineStart, double left, double top)
    {
        var from = Math.Clamp(run.Start - lineStart, 0, text.Length);
        var to = Math.Clamp(run.Start + Math.Max(0, run.Length) - lineStart, from, text.Length);
        if (to <= from)
        {
            return;
        }

        var start = left + look.Text.Measure(text, from, look.Body);
        var end = left + look.Text.Measure(text, to, look.Body);
        Underline(pass, look, new(start, top, end - start, look.Text.LineHeight(look.Body)), look.Palette.Window.NegativeForeground);
    }

    /// <summary>Underlines the runs of text a spell checker marked.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="area">The text area.</param>
    /// <param name="content">What the field shows.</param>
    /// <param name="x">Where the text starts.</param>
    private static void Misspelled(IFramePass pass, ControlLook look, in LayoutRect area, in TextFieldContent content, double x)
    {
        var top = Labels.TopOf(look, area, look.Body);
        foreach (var run in content.Underlines)
        {
            UnderlineRun(pass, look, content.Text, run, 0, x, top);
        }
    }

    /// <summary>Underlines the part of the text being composed, if any.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="area">The text area.</param>
    /// <param name="content">What the field shows.</param>
    /// <param name="x">Where the text starts.</param>
    /// <param name="argb">The colour.</param>
    private static void Composition(IFramePass pass, ControlLook look, in LayoutRect area, in TextFieldContent content, double x, uint argb)
    {
        var text = content.Text;
        var start = Math.Clamp(content.ComposedStart, 0, text.Length);
        var end = start + Math.Clamp(content.ComposedLength, 0, text.Length - start);
        if (end <= start)
        {
            return;
        }

        var style = look.Body;
        var left = x + look.Text.Measure(text, start, style);
        var right = x + look.Text.Measure(text, end, style);
        Underline(pass, look, new(left, Labels.TopOf(look, area, style), right - left, look.Text.LineHeight(style)), argb);
    }

    /// <summary>Draws the selection behind the text.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="area">The text area.</param>
    /// <param name="content">What the field shows.</param>
    /// <param name="x">Where the text starts.</param>
    /// <param name="focused">Whether the field has the keyboard.</param>
    private static void Selection(IFramePass pass, ControlLook look, in LayoutRect area, in TextFieldContent content, double x, bool focused)
    {
        var text = content.Text;
        var start = Math.Clamp(content.SelectionStart, 0, text.Length);
        var end = Math.Clamp(content.SelectionStart + content.SelectionLength, start, text.Length);
        if (end <= start)
        {
            return;
        }

        var style = look.Body;
        var left = x + look.Text.Measure(text, start, style);
        var right = x + look.Text.Measure(text, end, style);
        var line = look.Text.LineHeight(style);
        var fill = look.Palette.Selection.Background;
        pass.FillRect(new(Math.Round(left), Labels.TopOf(look, area, style), Math.Round(right - left), line), focused ? fill : ColorMath.WithAlpha(fill, UnfocusedSelection));
    }

    /// <summary>Draws the caret: a line the height of the text, as thick as the focus ring so it is easy to find.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="area">The text area.</param>
    /// <param name="content">What the field shows.</param>
    /// <param name="x">Where the text starts.</param>
    /// <param name="argb">The colour.</param>
    private static void Caret(IFramePass pass, ControlLook look, in LayoutRect area, in TextFieldContent content, double x, uint argb)
    {
        var style = look.Body;
        var at = x + look.Text.Measure(content.Text, Math.Clamp(content.Caret, 0, content.Text.Length), style);
        pass.FillRect(new(Math.Round(at), Labels.TopOf(look, area, style), look.Metrics.FocusLine, look.Text.LineHeight(style)), argb);
    }
}
