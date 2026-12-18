// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Layout;
using HyperPresentation.Text;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Painting;

/// <summary>Places a control's text in its bounds: centred on its middle line, from its start, or against its end.</summary>
public static class Labels
{
    /// <summary>Gets the top of a line of text centred down an area.</summary>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The area.</param>
    /// <param name="style">The style.</param>
    /// <returns>The top of the line, on a whole pixel.</returns>
    public static double TopOf(ControlLook look, in LayoutRect bounds, in TextStyle style)
    {
        ArgumentNullException.ThrowIfNull(look);
        return Math.Round(bounds.Y + ((bounds.Height - look.Text.LineHeight(style)) * Ink.Half));
    }

    /// <summary>Draws text centred in an area.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The area.</param>
    /// <param name="text">The text.</param>
    /// <param name="argb">The colour.</param>
    /// <param name="style">The style.</param>
    public static void Centered(IFramePass pass, ControlLook look, in LayoutRect bounds, string text, uint argb, in TextStyle style)
    {
        ArgumentNullException.ThrowIfNull(look);
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        var width = look.Text.Measure(text, style);
        look.Text.Draw(pass, text, Math.Round(bounds.X + ((bounds.Width - width) * Ink.Half)), TopOf(look, bounds, style), argb, style);
    }

    /// <summary>Draws text held in a buffer centred in an area, without making a string of it.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The area.</param>
    /// <param name="text">The text.</param>
    /// <param name="argb">The colour.</param>
    /// <param name="style">The style.</param>
    public static void Centered(IFramePass pass, ControlLook look, in LayoutRect bounds, ReadOnlySpan<char> text, uint argb, in TextStyle style)
    {
        ArgumentNullException.ThrowIfNull(look);
        if (text.IsEmpty)
        {
            return;
        }

        var width = look.Text.Measure(text, style);
        look.Text.Draw(pass, text, Math.Round(bounds.X + ((bounds.Width - width) * Ink.Half)), TopOf(look, bounds, style), argb, style);
    }

    /// <summary>Draws text from the start of an area, centred down it.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The area.</param>
    /// <param name="text">The text.</param>
    /// <param name="argb">The colour.</param>
    /// <param name="style">The style.</param>
    public static void Leading(IFramePass pass, ControlLook look, in LayoutRect bounds, string text, uint argb, in TextStyle style)
    {
        ArgumentNullException.ThrowIfNull(look);
        if (!string.IsNullOrEmpty(text))
        {
            look.Text.Draw(pass, text, Math.Round(bounds.X), TopOf(look, bounds, style), argb, style);
        }
    }

    /// <summary>Draws text against the end of an area, centred down it.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The area.</param>
    /// <param name="text">The text.</param>
    /// <param name="argb">The colour.</param>
    /// <param name="style">The style.</param>
    public static void Trailing(IFramePass pass, ControlLook look, in LayoutRect bounds, string text, uint argb, in TextStyle style)
    {
        ArgumentNullException.ThrowIfNull(look);
        if (!string.IsNullOrEmpty(text))
        {
            look.Text.Draw(pass, text, Math.Round(bounds.Right - look.Text.Measure(text, style)), TopOf(look, bounds, style), argb, style);
        }
    }

    /// <summary>Measures text, which is empty when there is none.</summary>
    /// <param name="look">The look.</param>
    /// <param name="text">The text.</param>
    /// <param name="style">The style.</param>
    /// <returns>The width.</returns>
    public static double Width(ControlLook look, string text, in TextStyle style)
    {
        ArgumentNullException.ThrowIfNull(look);
        return string.IsNullOrEmpty(text) ? 0 : look.Text.Measure(text, style);
    }

    /// <summary>Underlines one character of body text drawn from a point, such as the access key of a menu item.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="left">The left of the text.</param>
    /// <param name="top">The top of the text's line.</param>
    /// <param name="text">The text.</param>
    /// <param name="index">The character's place in the text.</param>
    /// <param name="argb">The colour.</param>
    public static void Underline(IFramePass pass, ControlLook look, double left, double top, string text, int index, uint argb)
    {
        ArgumentNullException.ThrowIfNull(pass);
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(text);
        if ((uint)index >= (uint)text.Length)
        {
            return;
        }

        var style = look.Body;
        var start = look.Text.Measure(text, index, style);
        var width = look.Text.Measure(text, index + 1, style) - start;
        var line = look.Metrics.Line;
        var y = top + look.Text.LineHeight(style) - line;
        pass.FillRect(new(Math.Round(left + start), Math.Round(y), Math.Max(line, Math.Round(width)), line), argb);
    }
}
