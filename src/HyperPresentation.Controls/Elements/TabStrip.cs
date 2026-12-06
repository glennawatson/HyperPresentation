// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Elements;

/// <summary>Measures, draws and handles the strip of tabs over a <see cref="TabView"/>.</summary>
public static class TabStrip
{
    /// <summary>Gets the height of a view's strip.</summary>
    /// <param name="look">The look.</param>
    /// <returns>The height.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double Height(ControlLook look) => TabPainter.Measure(look, string.Empty).Height;

    /// <summary>Gets the strip of a view.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <returns>The strip's box.</returns>
    public static LayoutRect Bounds(ControlLook look, TabView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        return view.Bounds with { Height = Height(look) };
    }

    /// <summary>Gets the box of a tab.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <param name="index">The tab.</param>
    /// <returns>The tab's box.</returns>
    public static LayoutRect TabBounds(ControlLook look, TabView view, int index)
    {
        ArgumentNullException.ThrowIfNull(view);
        var x = view.Bounds.X;
        for (var i = 0; i < index; i++)
        {
            x += Width(look, view.Children[i]);
        }

        return new(x, view.Bounds.Y, Width(look, view.Children[index]), Height(look));
    }

    /// <summary>Gets the tab at a point across the strip.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <param name="x">The point's x.</param>
    /// <returns>The tab, or -1 past the last.</returns>
    public static int TabAt(ControlLook look, TabView view, double x)
    {
        ArgumentNullException.ThrowIfNull(view);
        var left = view.Bounds.X;
        for (var i = 0; i < view.Children.Count; i++)
        {
            var width = Width(look, view.Children[i]);
            if (x >= left && x < left + width)
            {
                return i;
            }

            left += width;
        }

        return -1;
    }

    /// <summary>Draws a view's strip and tabs.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <param name="state">The view's state; focused shows the ring on the open tab.</param>
    public static void Draw(IFramePass pass, ControlLook look, TabView view, ControlState state)
    {
        ArgumentNullException.ThrowIfNull(view);
        TabPainter.Strip(pass, look, Bounds(look, view));
        var disabled = state & ControlState.Disabled;
        for (var i = 0; i < view.Children.Count; i++)
        {
            var tab = disabled;
            tab |= i == view.SelectedIndex ? ControlState.Checked | (state & ControlState.Focused) : ControlState.None;
            tab |= i == view.HoverTab ? ControlState.Hovered : ControlState.None;
            TabPainter.Draw(pass, look, TabBounds(look, view, i), HeaderOf(view.Children[i]), IsClosable(view.Children[i]), tab);
        }
    }

    /// <summary>Lets the strip use a key: Left and Right open the page beside the open one, Home and End the first and last.</summary>
    /// <param name="view">The view.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    public static bool Key(TabView view, Key key)
    {
        ArgumentNullException.ThrowIfNull(view);
        int? page = key switch
        {
            Core.Input.Key.Left => view.SelectedIndex - 1,
            Core.Input.Key.Right => view.SelectedIndex + 1,
            Core.Input.Key.Home => 0,
            Core.Input.Key.End => view.Children.Count - 1,
            _ => null,
        };

        if (key == Core.Input.Key.Delete && view.SelectedPage is { IsClosable: true })
        {
            view.RequestClose(view.SelectedIndex);
            return true;
        }

        if (page is not { } chosen)
        {
            return false;
        }

        view.Choose(Math.Clamp(chosen, 0, view.Children.Count - 1));
        return true;
    }

    /// <summary>Opens the next or previous page of the tab view around an element, wrapping, as Control+Tab does.</summary>
    /// <param name="from">The element the keyboard is on, or the tree's root.</param>
    /// <param name="backwards">Whether to go to the previous page.</param>
    /// <returns><see langword="true"/> when a view changed page.</returns>
    public static bool Cycle(Element from, bool backwards)
    {
        ArgumentNullException.ThrowIfNull(from);
        if (Around(from) is not { Children.Count: > 1 } view)
        {
            return false;
        }

        var count = view.Children.Count;
        view.Choose((view.SelectedIndex + (backwards ? count - 1 : 1)) % count);
        return true;
    }

    /// <summary>Gets the header of a page, or empty for a child that is not a page.</summary>
    /// <param name="child">The child.</param>
    /// <returns>The header.</returns>
    internal static string HeaderOf(Element child) => child is TabPage page ? page.Header : string.Empty;

    /// <summary>Gets whether a page's tab has a close button.</summary>
    /// <param name="child">The page.</param>
    /// <returns><see langword="true"/> when it has.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool IsClosable(Element child) => child is TabPage { IsClosable: true };

    /// <summary>Presses a tab: its close button asks to close the page, anywhere else opens it.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <param name="x">The press's x.</param>
    /// <param name="y">The press's y.</param>
    internal static void Press(ControlLook look, TabView view, double x, double y)
    {
        var index = TabAt(look, view, x);
        if (index >= 0 && IsClosable(view.Children[index]) && TabPainter.CloseBounds(look, TabBounds(look, view, index)).Inflate(look.Metrics.Line, look.Metrics.Line).Contains(x, y))
        {
            view.RequestClose(index);
            return;
        }

        view.Choose(index);
    }

    /// <summary>Gets the width of a page's tab.</summary>
    /// <param name="look">The look.</param>
    /// <param name="child">The page.</param>
    /// <returns>The width.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static double Width(ControlLook look, Element child) => TabPainter.Measure(look, HeaderOf(child), IsClosable(child)).Width;

    /// <summary>Finds the tab view an element is in, or the first in a tree below it.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The view, or <see langword="null"/>.</returns>
    private static TabView? Around(Element element)
    {
        for (var at = element; at is not null; at = at.Parent)
        {
            if (at is TabView view)
            {
                return view;
            }
        }

        return First(element);
    }

    /// <summary>Finds the first tab view in a tree, in reading order.</summary>
    /// <param name="element">The tree.</param>
    /// <returns>The view, or <see langword="null"/>.</returns>
    private static TabView? First(Element element)
    {
        if (element is TabView view)
        {
            return view;
        }

        if (element is not Panel panel)
        {
            return null;
        }

        for (var i = 0; i < panel.Children.Count; i++)
        {
            if (First(panel.Children[i]) is { } found)
            {
                return found;
            }
        }

        return null;
    }
}
