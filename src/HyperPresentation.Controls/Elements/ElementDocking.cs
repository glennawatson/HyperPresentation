// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Elements;

/// <summary>Measures and places a <see cref="DockPanel"/>'s children along its edges, with the rest sharing the room left.</summary>
internal static class ElementDocking
{
    /// <summary>Measures a dock panel: the docked children around the edges and the others stacked in the middle.</summary>
    /// <param name="look">The look.</param>
    /// <param name="panel">The panel.</param>
    /// <returns>The size.</returns>
    internal static ControlSize Measure(ControlLook look, DockPanel panel)
    {
        var spacing = ElementLayout.SpacingOf(look, panel);
        var across = new DockRoom(0, 0, 0, 0);
        var middleWidth = 0.0;
        var middleHeight = 0.0;
        var middle = 0;
        var children = panel.Children;
        for (var i = 0; i < children.Count; i++)
        {
            var child = children[i];
            var size = ElementLayout.Measure(look, child);
            if (!child.IsVisible)
            {
                continue;
            }

            if (child.Dock == DockSide.None)
            {
                middleWidth = Math.Max(middleWidth, size.Width);
                middleHeight += size.Height;
                middle++;
                continue;
            }

            across = Docked(across, child.Dock, size, spacing);
        }

        middleHeight += Math.Max(0, middle - 1) * spacing;
        var edge = ElementLayout.PaddingOf(look, panel);
        var width = Math.Max(across.MostWidth, across.UsedWidth + middleWidth);
        var height = Math.Max(across.MostHeight, across.UsedHeight + middleHeight);
        return new(width + edge + edge, height + edge + edge);
    }

    /// <summary>Places a dock panel's children: each docked child along its edge of the room left, then the others stacked in what remains.</summary>
    /// <param name="look">The look.</param>
    /// <param name="panel">The panel.</param>
    /// <param name="bounds">The panel's box.</param>
    internal static void Arrange(ControlLook look, DockPanel panel, in LayoutRect bounds)
    {
        var spacing = ElementLayout.SpacingOf(look, panel);
        var room = ElementLayout.ContentOf(look, panel, bounds);
        var middle = 0;
        var children = panel.Children;
        for (var i = 0; i < children.Count; i++)
        {
            var child = children[i];
            if (!child.IsVisible)
            {
                child.ElementState.Bounds = default;
                continue;
            }

            if (child.Dock == DockSide.None)
            {
                middle++;
                continue;
            }

            room = Place(look, child, room, spacing);
        }

        Stack(look, panel, room, middle, spacing);
    }

    /// <summary>Adds a docked child's size to what the docked children take.</summary>
    /// <param name="taken">What the docked children before it take.</param>
    /// <param name="side">Its edge.</param>
    /// <param name="size">Its size.</param>
    /// <param name="spacing">The gap after it.</param>
    /// <returns>What they take with it.</returns>
    private static DockRoom Docked(in DockRoom taken, DockSide side, ControlSize size, double spacing) => side is DockSide.Left or DockSide.Right
        ? taken with { MostHeight = Math.Max(taken.MostHeight, taken.UsedHeight + size.Height), UsedWidth = taken.UsedWidth + size.Width + spacing }
        : taken with { MostWidth = Math.Max(taken.MostWidth, taken.UsedWidth + size.Width), UsedHeight = taken.UsedHeight + size.Height + spacing };

    /// <summary>Places a docked child along its edge of the room left and takes its band, with the gap after it, from the room.</summary>
    /// <param name="look">The look.</param>
    /// <param name="child">The child.</param>
    /// <param name="room">The room left.</param>
    /// <param name="spacing">The gap after it.</param>
    /// <returns>The room left after it.</returns>
    private static LayoutRect Place(ControlLook look, IElement child, in LayoutRect room, double spacing)
    {
        var size = child.ElementState.Desired;
        var height = Math.Min(Math.Round(size.Height), room.Height);
        var width = Math.Min(Math.Round(size.Width), room.Width);
        switch (child.Dock)
        {
            case DockSide.Top:
            {
                ElementLayout.Arrange(look, child, room with { Height = height });
                return Shrink(room, 0, height + spacing, 0, height + spacing);
            }

            case DockSide.Bottom:
            {
                ElementLayout.Arrange(look, child, room with { Y = room.Bottom - height, Height = height });
                return Shrink(room, 0, 0, 0, height + spacing);
            }

            case DockSide.Left:
            {
                ElementLayout.Arrange(look, child, room with { Width = width });
                return Shrink(room, width + spacing, 0, width + spacing, 0);
            }

            default:
            {
                ElementLayout.Arrange(look, child, room with { X = room.Right - width, Width = width });
                return Shrink(room, 0, 0, width + spacing, 0);
            }
        }
    }

    /// <summary>Takes a band from the room, never leaving less than none.</summary>
    /// <param name="room">The room.</param>
    /// <param name="moveX">How far its left edge moves right.</param>
    /// <param name="moveY">How far its top edge moves down.</param>
    /// <param name="narrower">How much narrower it gets.</param>
    /// <param name="shorter">How much shorter it gets.</param>
    /// <returns>The room left.</returns>
    private static LayoutRect Shrink(in LayoutRect room, double moveX, double moveY, double narrower, double shorter)
    {
        var width = Math.Max(0, room.Width - narrower);
        var height = Math.Max(0, room.Height - shorter);
        return new(Math.Min(room.X + moveX, room.Right), Math.Min(room.Y + moveY, room.Bottom), width, height);
    }

    /// <summary>Shares the room left between the children with no edge, top to bottom, each the full width.</summary>
    /// <param name="look">The look.</param>
    /// <param name="panel">The panel.</param>
    /// <param name="room">The room left.</param>
    /// <param name="count">How many children have no edge.</param>
    /// <param name="spacing">The gap between them.</param>
    private static void Stack(ControlLook look, DockPanel panel, in LayoutRect room, int count, double spacing)
    {
        if (count == 0)
        {
            return;
        }

        var share = Math.Max(0, (room.Height - ((count - 1) * spacing)) / count);
        var y = room.Y;
        var children = panel.Children;
        for (var i = 0; i < children.Count; i++)
        {
            var child = children[i];
            if (!child.IsVisible || child.Dock != DockSide.None)
            {
                continue;
            }

            // Rounding the edges rather than the share keeps the last child inside the room.
            var top = Math.Min(Math.Round(y), room.Bottom);
            var bottom = Math.Min(Math.Round(y + share), room.Bottom);
            ElementLayout.Arrange(look, child, new(room.X, top, room.Width, Math.Max(0, bottom - top)));
            y += share + spacing;
        }
    }
}
