// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Shapes;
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
        ShapePainter.Box(pass, look.Shapes, bounds, look.Metrics.Radius, colors.Fill, colors.Outline, colors.Line);
        var area = TextArea(look, bounds, content.EndRoom);
        pass.SetClip(clip.Width > 0 ? area.Intersect(clip) : area);
        var x = area.X - content.Scroll;
        if (string.IsNullOrEmpty(content.Text))
        {
            Labels.Leading(pass, look, area with { X = x }, content.Placeholder, look.Palette.View.InactiveForeground, look.Body);
        }
        else
        {
            Selection(pass, look, area, in content, x, Shades.Has(state, ControlState.Focused));
            Labels.Leading(pass, look, area with { X = x }, content.Text, colors.Text, look.Body);
        }

        if (content.Caret >= 0 && Shades.Has(state, ControlState.Focused))
        {
            Caret(pass, look, area, in content, x, colors.Text);
        }

        ListPainter.Restore(pass, in clip);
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
