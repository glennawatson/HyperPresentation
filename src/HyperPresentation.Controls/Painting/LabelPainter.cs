// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Layout;
using HyperPresentation.Text;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Painting;

/// <summary>Draws plain text on the window colours.</summary>
public static class LabelPainter
{
    /// <summary>How much larger a title is than the interface text.</summary>
    private const double TitleGrowth = 1.4;

    /// <summary>The digits, to measure each from the width of the text up to it.</summary>
    private const string Digits = "0123456789";

    /// <summary>Measures a label.</summary>
    /// <param name="look">The look.</param>
    /// <param name="text">The text.</param>
    /// <param name="kind">The kind.</param>
    /// <returns>The size.</returns>
    public static ControlSize Measure(ControlLook look, string text, LabelKind kind)
    {
        ArgumentNullException.ThrowIfNull(look);
        var style = StyleOf(look, kind);
        return new(Math.Ceiling(Labels.Width(look, text, style)), Math.Max(look.Text.LineHeight(style), look.Metrics.RowHeight));
    }

    /// <summary>Measures a label that keeps its width while its text changes: as wide as a template with each digit as wide as the font's widest, or its own text if wider.</summary>
    /// <param name="look">The look.</param>
    /// <param name="text">The text.</param>
    /// <param name="kind">The kind.</param>
    /// <param name="template">The longest text the label will show; empty for none.</param>
    /// <returns>The size.</returns>
    public static ControlSize Measure(ControlLook look, string text, LabelKind kind, string template)
    {
        var size = Measure(look, text, kind);
        return string.IsNullOrEmpty(template)
            ? size
            : size with { Width = Math.Max(size.Width, Math.Ceiling(WidthWithWidestDigits(look, template, StyleOf(look, kind)))) };
    }

    /// <summary>Draws a label from the start of its bounds.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The label.</param>
    /// <param name="text">The text.</param>
    /// <param name="kind">The kind.</param>
    /// <param name="state">The state.</param>
    public static void Draw(IFramePass pass, ControlLook look, in LayoutRect bounds, string text, LabelKind kind, ControlState state)
    {
        ArgumentNullException.ThrowIfNull(look);
        Labels.Fitted(pass, look, bounds, text, InkOf(look, kind, state), StyleOf(look, kind));
    }

    /// <summary>Gets the colour of a kind of label.</summary>
    /// <param name="look">The look.</param>
    /// <param name="kind">The kind.</param>
    /// <param name="state">The state.</param>
    /// <returns>The colour as 0xAARRGGBB.</returns>
    internal static uint InkOf(ControlLook look, LabelKind kind, ControlState state)
    {
        var window = look.Palette.Window;
        return kind switch
        {
            _ when Shades.Has(state, ControlState.Disabled) => window.InactiveForeground,
            LabelKind.Hint => window.InactiveForeground,
            LabelKind.Error => window.NegativeForeground,
            _ => window.Foreground,
        };
    }

    /// <summary>Gets the text style of a kind of label.</summary>
    /// <param name="look">The look.</param>
    /// <param name="kind">The kind.</param>
    /// <returns>The style.</returns>
    internal static TextStyle StyleOf(ControlLook look, LabelKind kind) => kind switch
    {
        LabelKind.Heading => look.Strong,
        LabelKind.Title => look.Strong with { Size = (int)Math.Round(look.Strong.Size * TitleGrowth) },
        _ => look.Body,
    };

    /// <summary>Measures text as if every digit were the widest digit of the font, so any digits of the same count are as wide.</summary>
    /// <param name="look">The look.</param>
    /// <param name="text">The text.</param>
    /// <param name="style">The style.</param>
    /// <returns>The width.</returns>
    private static double WidthWithWidestDigits(ControlLook look, string text, in TextStyle style)
    {
        var widest = 0.0;
        for (var i = 0; i < Digits.Length; i++)
        {
            widest = Math.Max(widest, look.Text.Measure(Digits, i + 1, style) - look.Text.Measure(Digits, i, style));
        }

        var width = 0.0;
        var before = 0.0;
        for (var i = 0; i < text.Length; i++)
        {
            var after = look.Text.Measure(text, i + 1, style);
            width += char.IsAsciiDigit(text[i]) ? widest : after - before;
            before = after;
        }

        return width;
    }
}
