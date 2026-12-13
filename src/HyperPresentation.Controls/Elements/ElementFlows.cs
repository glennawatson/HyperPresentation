// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Elements;

/// <summary>Measures and places panels whose children flow into rows: wrap panels, and command bars set to wrap.</summary>
internal static class ElementFlows
{
    /// <summary>Gets whether a panel's children flow into rows instead of the normal single line.</summary>
    /// <param name="panel">The panel.</param>
    /// <returns>Whether wrapping is enabled.</returns>
    internal static bool Wraps(IPanel panel) => panel is WrapPanel or ToolBar { Wrap: true } or MenuBar { Wrap: true };

    /// <summary>Uses the same row breaks to measure and place the panel's visible children.</summary>
    /// <param name="look">The look.</param>
    /// <param name="panel">The panel.</param>
    /// <param name="area">The area inside the panel's padding.</param>
    /// <param name="arrange">Whether to place the children as well as measure.</param>
    /// <returns>The height of the rows, including the gaps between them.</returns>
    internal static double Flow(ControlLook look, IPanel panel, in LayoutRect area, bool arrange)
    {
        var spacing = ElementLayout.SpacingOf(look, panel);
        var right = area.X;
        var y = area.Y;
        var rowHeight = 0.0;
        var children = panel.Children;
        for (var i = 0; i < children.Count; i++)
        {
            var child = children[i];
            if (!child.IsVisible)
            {
                if (arrange)
                {
                    child.ElementState.Bounds = default;
                }

                continue;
            }

            var size = child.ElementState.Desired;
            var width = Math.Min(size.Width, area.Width);
            if (right > area.X && right + spacing + width > area.Right)
            {
                right = area.X;
                y += rowHeight + spacing;
                rowHeight = 0;
            }

            var x = right > area.X ? right + spacing : right;
            if (arrange)
            {
                ElementLayout.Arrange(look, child, new(x, y, width, size.Height));
            }

            right = x + width;
            rowHeight = Math.Max(rowHeight, size.Height);
        }

        return y - area.Y + rowHeight;
    }
}
