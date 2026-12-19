// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Blocks;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Layout;
using HyperPresentation.Text;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Elements;

/// <summary>Breaks the plain text of labels and tool tips into lines, and measures and draws them.</summary>
internal static class ElementWrapping
{
    /// <summary>The most characters a line of a tool tip holds, about what an eye follows back to the next line with ease.</summary>
    internal const int TipLineChars = 60;

    /// <summary>Divides a space into the halves above and below.</summary>
    private const double Halves = 2;

    /// <summary>The character a line's length is counted in.</summary>
    private const string Digit = "0";

    /// <summary>Gets whether an element is text that wraps, which stretches across a column so it wraps to it.</summary>
    /// <param name="element">The element.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool Owns(IElement element) => element is RichLabel or Label { Wraps: true };

    /// <summary>Breaks a text into lines, keeping the last breaking when nothing it depends on changed.</summary>
    /// <param name="cache">The last breaking.</param>
    /// <param name="look">The look.</param>
    /// <param name="text">The text.</param>
    /// <param name="style">The style it is drawn in.</param>
    /// <param name="width">The width a line may take; infinite to break only at the text's own line ends.</param>
    /// <returns>The lines.</returns>
    internal static WrappedText Wrap(WrapCache cache, ControlLook look, string text, in TextStyle style, double width)
    {
        if (ReferenceEquals(cache.Source, text) && cache.Style == style && ElementRichLabels.SameWidth(cache.Width, width))
        {
            return cache.Wrapped;
        }

        var wrapped = BlockTypesetter.Wrap(look, text, style, width);
        var widest = 0.0;
        foreach (var line in wrapped.Lines)
        {
            widest = Math.Max(widest, Labels.Width(look, line, style));
        }

        cache.Source = text;
        cache.Style = style;
        cache.Width = width;
        cache.Widest = Math.Ceiling(widest);
        cache.Wrapped = wrapped;
        return wrapped;
    }

    /// <summary>Limits a width to a number of characters, so lines stay easy to follow in a wide window.</summary>
    /// <param name="look">The look.</param>
    /// <param name="style">The style of the text.</param>
    /// <param name="most">The most characters on a line; 0 for no limit.</param>
    /// <param name="width">The width there is.</param>
    /// <returns>The width a line may take.</returns>
    internal static double Limit(ControlLook look, in TextStyle style, int most, double width) =>
        most <= 0 ? width : Math.Min(width, Math.Ceiling(look.Text.Measure(Digit, style) * most));

    /// <summary>Measures a label that wraps.</summary>
    /// <param name="look">The look.</param>
    /// <param name="label">The label.</param>
    /// <param name="width">The width there is.</param>
    /// <returns>The size: its widest line across and its lines down.</returns>
    internal static ControlSize MeasureLabel(ControlLook look, Label label, double width)
    {
        var style = LabelPainter.StyleOf(look, label.Kind);
        var wrapped = Wrap(label.Wrapping, look, label.Text, style, Limit(look, style, label.MaxLineChars, width));
        return new(label.Wrapping.Widest, Math.Max(wrapped.Lines.Length * look.Text.LineHeight(style), look.Metrics.RowHeight));
    }

    /// <summary>Draws a label that wraps, its lines centred down its box.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="label">The label.</param>
    /// <param name="state">Its state.</param>
    internal static void DrawLabel(IFramePass pass, ControlLook look, Label label, ControlState state)
    {
        var style = LabelPainter.StyleOf(look, label.Kind);
        var bounds = label.Bounds;
        var lines = Wrap(label.Wrapping, look, label.Text, style, Limit(look, style, label.MaxLineChars, bounds.Width)).Lines;
        var height = look.Text.LineHeight(style);
        var ink = LabelPainter.InkOf(look, label.Kind, state);
        var top = bounds.Y + (Math.Max(0, bounds.Height - (lines.Length * height)) / Halves);
        for (var i = 0; i < lines.Length; i++)
        {
            Labels.Fitted(pass, look, new(bounds.X, top + (i * height), bounds.Width, height), lines[i], ink, style);
        }
    }

    /// <summary>Draws a tool tip under an element, inside the viewport, with a long one on several lines.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="host">The host.</param>
    /// <param name="anchor">What the tip stands under.</param>
    /// <param name="text">The tip.</param>
    internal static void DrawTip(IFramePass pass, ElementHost host, in LayoutRect anchor, string text)
    {
        var look = host.Look;
        var viewport = host.Viewport;
        var room = Math.Max(0, viewport.Width - look.Metrics.Padding - look.Metrics.Padding);
        var wrapped = Wrap(host.TipWrapping, look, text, look.Body, Limit(look, look.Body, TipLineChars, room));
        var size = TooltipPainter.Measure(look, wrapped, host.TipWrapping.Widest);
        var x = Math.Clamp(anchor.X, viewport.X, Math.Max(viewport.X, viewport.Right - size.Width));
        var below = anchor.Bottom + look.Metrics.Spacing;
        var y = below + size.Height > viewport.Bottom ? Math.Max(viewport.Y, anchor.Y - look.Metrics.Spacing - size.Height) : below;
        TooltipPainter.Draw(pass, look, new(x, y, size.Width, size.Height), wrapped);
    }
}
