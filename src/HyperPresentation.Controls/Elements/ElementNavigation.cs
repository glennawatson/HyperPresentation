// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Elements;

/// <summary>Measures and places a <see cref="NavigationView"/>: its list of pages down the side and every page in the room beside it.</summary>
public static class ElementNavigation
{
    /// <summary>Measures a navigation view: the list, and beside it the largest page so the view keeps its size from page to page.</summary>
    /// <param name="look">The look.</param>
    /// <param name="navigation">The view.</param>
    /// <returns>The size.</returns>
    public static ControlSize Measure(ControlLook look, NavigationView navigation)
    {
        navigation.SyncPane();
        var pane = ElementLayout.Measure(look, navigation.Pane);
        var width = 0.0;
        var height = 0.0;

        // The pages are every child after the list.
        for (var i = 1; i < navigation.Children.Count; i++)
        {
            var size = ElementLayout.Measure(look, navigation.Children[i]);
            width = Math.Max(width, size.Width);
            height = Math.Max(height, size.Height);
        }

        var open = navigation.IsPaneOpen;
        var paneWidth = open ? pane.Width + ElementLayout.SpacingOf(look, navigation) : 0;
        var edge = ElementLayout.PaddingOf(look, navigation);
        return new(paneWidth + width + edge + edge, Math.Max(open ? pane.Height : 0, height) + edge + edge);
    }

    /// <summary>Places the list down the side, full height, and every page in the room beside it; only the page chosen shows.</summary>
    /// <param name="look">The look.</param>
    /// <param name="navigation">The view.</param>
    /// <param name="bounds">The view's box.</param>
    public static void Arrange(ControlLook look, NavigationView navigation, in LayoutRect bounds)
    {
        var content = ElementLayout.ContentOf(look, navigation, bounds);
        var room = content;
        if (navigation.IsPaneOpen)
        {
            var paneWidth = Math.Min(Math.Round(navigation.Pane.ElementState.Desired.Width), content.Width);
            ElementLayout.Arrange(look, navigation.Pane, content with { Width = paneWidth });
            var taken = Math.Min(content.Width, paneWidth + ElementLayout.SpacingOf(look, navigation));
            room = content with { X = content.X + taken, Width = content.Width - taken };
        }
        else
        {
            navigation.Pane.ElementState.Bounds = default;
        }

        // Every page is placed, so choosing another shows it at once without a new layout.
        for (var i = 1; i < navigation.Children.Count; i++)
        {
            ElementLayout.Arrange(look, navigation.Children[i], room);
        }
    }
}
