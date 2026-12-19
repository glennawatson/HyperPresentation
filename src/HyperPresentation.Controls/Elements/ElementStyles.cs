// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Elements;

/// <summary>Finds the look an element's named style gives it and what is in it.</summary>
internal static class ElementStyles
{
    /// <summary>Gets the look an element is drawn with inside another.</summary>
    /// <param name="around">The look around the element.</param>
    /// <param name="state">The element's state, which names its style and keeps the look made for it.</param>
    /// <returns>The look; <paramref name="around"/> when the element names no style, or one the theme does not have.</returns>
    internal static ControlLook LookOf(ControlLook around, ElementState state)
    {
        var name = state.Style;
        if (name.Length == 0)
        {
            return around;
        }

        if (state.StyledLook is { } kept && ReferenceEquals(kept.Around, around) && ReferenceEquals(kept.Name, name))
        {
            return kept.Look;
        }

        var look = around.Palette.Styles.Find(name) is { } style
            ? around with { Palette = style.ApplyTo(around.Palette), Metrics = style.ApplyTo(around.Metrics) }
            : around;
        state.StyledLook = new(around, name, look);
        return look;
    }

    /// <summary>Fills a panel that has no surface of its own with its style's background.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look with the style.</param>
    /// <param name="panel">The panel.</param>
    internal static void Fill(IFramePass pass, ControlLook look, IPanel panel)
    {
        var name = panel.ElementState.Style;
        if (name.Length > 0 && look.Palette.Styles.Find(name) is { Background: { } background })
        {
            ShapePainter.Fill(pass, look.Shapes, panel.Bounds, look.Metrics.Radius, background);
        }
    }
}
