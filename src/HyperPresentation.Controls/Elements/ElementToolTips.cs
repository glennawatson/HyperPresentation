// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Elements;

/// <summary>Finds and draws the tool tip of what the pointer rests on, which is a tab of its own inside a tab view.</summary>
internal static class ElementToolTips
{
    /// <summary>Gets the tool tip of an element, or of the tab of it under the pointer.</summary>
    /// <param name="element">The element under the pointer, or <see langword="null"/>.</param>
    /// <returns>The text, or empty for none.</returns>
    internal static string TextOf(IElement? element)
    {
        if (element is not TabView { HoverTab: >= 0 } tabs || tabs.HoverTab >= tabs.Children.Count || tabs.Children[tabs.HoverTab] is not TabPage page)
        {
            return element is null ? string.Empty : OwnTextOf(element);
        }

        if (page.ToolTip.Length > 0)
        {
            return page.ToolTip;
        }

        return page.ShowText ? tabs.ToolTip : page.Header;
    }

    /// <summary>Draws the tool tip of the element under the pointer, below it and inside the viewport.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="host">The host.</param>
    /// <param name="element">The element.</param>
    /// <param name="text">The tool tip.</param>
    internal static void Draw(IFramePass pass, ElementHost host, IElement element, string text)
    {
        var look = host.Look;
        var anchor = AnchorOf(look, element);
        var size = TooltipPainter.Measure(look, text);
        var viewport = host.Viewport;
        var x = Math.Clamp(anchor.X, viewport.X, Math.Max(viewport.X, viewport.Right - size.Width));
        var below = anchor.Bottom + look.Metrics.Spacing;
        var y = below + size.Height > viewport.Bottom ? anchor.Y - look.Metrics.Spacing - size.Height : below;
        TooltipPainter.Draw(pass, look, new(x, y, size.Width, size.Height), text);
    }

    /// <summary>Gets an element's tool tip, or the name a button does not show, or the whole text of a label that is cut short.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The text, or empty for none.</returns>
    private static string OwnTextOf(IElement element) => element switch
    {
        { ToolTip.Length: > 0 } => element.ToolTip,
        ToolButton { ShowText: false } button => button.SpokenName,
        Label label when label.Bounds.Width < label.ElementState.Desired.Width => label.Text,
        _ => string.Empty,
    };

    /// <summary>Gets what a tool tip stands under: the element, or the tab of it under the pointer.</summary>
    /// <param name="look">The look.</param>
    /// <param name="element">The element.</param>
    /// <returns>The box.</returns>
    private static LayoutRect AnchorOf(ControlLook look, IElement element) =>
        element is TabView { HoverTab: >= 0 } tabs && tabs.HoverTab < tabs.Children.Count ? TabStrip.VisibleTabBounds(look, tabs, tabs.HoverTab) : element.Bounds;
}
