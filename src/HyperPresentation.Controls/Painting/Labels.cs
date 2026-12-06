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
}
