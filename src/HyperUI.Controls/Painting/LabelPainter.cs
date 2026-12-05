// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperUI.Controls.Text;
using HyperUI.Core.Layout;
using HyperUI.Windowing.Rendering;

namespace HyperUI.Controls.Painting;

/// <summary>Draws plain text on the window colours.</summary>
public static class LabelPainter
{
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
        var window = look.Palette.Window;
        var ink = kind == LabelKind.Hint || Shades.Has(state, ControlState.Disabled) ? window.InactiveForeground : window.Foreground;
        Labels.Leading(pass, look, bounds, text, ink, StyleOf(look, kind));
    }

    /// <summary>Gets the text style of a kind of label.</summary>
    /// <param name="look">The look.</param>
    /// <param name="kind">The kind.</param>
    /// <returns>The style.</returns>
    private static TextStyle StyleOf(ControlLook look, LabelKind kind) => kind == LabelKind.Heading ? look.Strong : look.Body;
}
