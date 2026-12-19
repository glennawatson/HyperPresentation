// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Elements;

/// <summary>Measures and places panels whose children flow into rows: wrap panels, and command bars set to wrap.</summary>
public static class ElementFlows
{
    /// <summary>Gets whether a panel's children flow into rows instead of the normal single line.</summary>
    /// <param name="panel">The panel.</param>
    /// <returns>Whether wrapping is enabled.</returns>
    public static bool Wraps(IPanel panel) => panel is WrapPanel or ToolBar { Wrap: true } or MenuBar { Wrap: true };

    /// <summary>Uses the same row breaks to measure and place the panel's visible children.</summary>
    /// <param name="look">The look.</param>
    /// <param name="panel">The panel.</param>
    /// <param name="area">The area inside the panel's padding.</param>
    /// <param name="arrange">Whether to place the children as well as measure.</param>
    /// <returns>The height of the rows, including the gaps between them.</returns>
    public static double Flow(ControlLook look, IPanel panel, in LayoutRect area, bool arrange)
    {
        var spacing = ElementLayout.SpacingOf(look, panel);
        var children = panel.Children;
        var y = area.Y;
        var height = 0.0;
        for (var first = 0; first < children.Count;)
        {
            var row = RowFrom(children, first, spacing, area.Width);
            if (arrange)
            {
                PlaceRow(look, children, row, new(area.X, y, area.Width, row.Height), spacing);
            }

            height = y - area.Y + row.Height;
            y += row.Height + spacing;
            first = row.End;
        }

        return height;
    }

    /// <summary>Finds where a row ends: before the first child that does not fit beside the ones before it.</summary>
    /// <param name="children">The panel's children.</param>
    /// <param name="first">The row's first child.</param>
    /// <param name="spacing">The space between children.</param>
    /// <param name="available">The width a row has.</param>
    /// <returns>The row.</returns>
    private static FlowRow RowFrom(IReadOnlyList<IElement> children, int first, double spacing, double available)
    {
        var used = 0.0;
        var height = 0.0;
        for (var i = first; i < children.Count; i++)
        {
            var child = children[i];
            var size = child.ElementState.Desired;
            var width = Math.Min(size.Width, available);
            if (!child.IsVisible || PartsNothing(child, used, spacing + width, available))
            {
                continue;
            }

            if (used > 0 && used + spacing + width > available)
            {
                return new(first, i, height);
            }

            used += used > 0 ? spacing + width : width;
            height = Math.Max(height, size.Height);
        }

        return new(first, children.Count, height);
    }

    /// <summary>Gets whether a child is a separator at an end of its row, where it has no two groups to part and is left out.</summary>
    /// <param name="child">The child.</param>
    /// <param name="used">The width the row has used.</param>
    /// <param name="needed">The width the child needs, with the space before it.</param>
    /// <param name="available">The width the row has.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    private static bool PartsNothing(IElement child, double used, double needed, double available) =>
        child is Separator && (used <= 0 || used + needed > available);

    /// <summary>Gets whether a separator has anything after it on its row to part from what is before it.</summary>
    /// <param name="children">The panel's children.</param>
    /// <param name="index">The separator's index.</param>
    /// <param name="end">The index after the row's last child.</param>
    /// <returns><see langword="true"/> when a shown child that is no separator follows.</returns>
    private static bool IsFollowed(IReadOnlyList<IElement> children, int index, int end)
    {
        for (var i = index + 1; i < end; i++)
        {
            if (children[i] is { IsVisible: true } and not Separator)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Places a row's children side by side, each centred down the row so labels and buttons share a middle line.</summary>
    /// <param name="look">The look.</param>
    /// <param name="children">The panel's children.</param>
    /// <param name="row">The row.</param>
    /// <param name="area">The row's box.</param>
    /// <param name="spacing">The space between children.</param>
    private static void PlaceRow(ControlLook look, IReadOnlyList<IElement> children, in FlowRow row, in LayoutRect area, double spacing)
    {
        var used = 0.0;
        for (var i = row.First; i < row.End; i++)
        {
            var child = children[i];
            var size = child.ElementState.Desired;
            var width = Math.Min(size.Width, area.Width);
            if (!child.IsVisible || PartsNothing(child, used, spacing + width, area.Width) || (child is Separator && !IsFollowed(children, i, row.End)))
            {
                child.ElementState.Bounds = default;
                continue;
            }

            used += used > 0 ? spacing : 0;
            var height = child is Separator ? area.Height : size.Height;
            ElementLayout.Arrange(look, child, new(area.X + used, area.Y + Math.Round((area.Height - height) * Ink.Half), width, height));
            used += width;
        }
    }
}
