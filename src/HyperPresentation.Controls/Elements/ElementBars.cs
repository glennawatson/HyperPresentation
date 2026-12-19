// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Painting;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// The rules shared by the bars of a window: menu bars, tool bars and status bars. Every button on a bar is flat until it is pointed
/// at, as desktop tool bars draw them, and bars stacked in a column dock against their neighbours with no gap between them.
/// </summary>
internal static class ElementBars
{
    /// <summary>Gets whether an element is a bar of a window.</summary>
    /// <param name="element">The element.</param>
    /// <returns><see langword="true"/> for a menu bar, a tool bar or a status bar.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool IsBar(IElement element) => element is MenuBar or ToolBar or StatusBar;

    /// <summary>Gets whether a control stands on a tool bar or status bar, directly or inside the rows and panels on it.</summary>
    /// <param name="element">The control.</param>
    /// <returns><see langword="true"/> when the nearest surface under it is a bar.</returns>
    internal static bool IsOnBar(IElement element)
    {
        for (var at = element.Parent; at is not null; at = at.Parent)
        {
            if (at is ToolBar or StatusBar)
            {
                return true;
            }

            // These put a surface of their own between the control and the bar.
            if (at is TabPage or Dialog or Popover or Card or Group)
            {
                return false;
            }
        }

        return false;
    }

    /// <summary>Gets whether a notice runs across a whole window or pane, and so is a band with no frame: nothing around it has padding.</summary>
    /// <param name="info">The notice.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    internal static bool IsBand(InfoBar info)
    {
        for (var at = info.Parent; at is not null; at = at.Parent)
        {
            if (at is TabPage or SplitView or DockPanel)
            {
                return true;
            }

            if (at is not Column { Padding: double.NaN or <= 0 })
            {
                return false;
            }
        }

        return info.Parent is not null;
    }

    /// <summary>Gets the control a person sees at the top or the foot of an element: a plain column or a switch shows only what is in it.</summary>
    /// <param name="element">The element.</param>
    /// <param name="foot">Whether to look from the foot.</param>
    /// <returns>The control, or <see langword="null"/> for a column or a switch with nothing to show, which takes no room.</returns>
    internal static IElement? ShownAt(IElement element, bool foot)
    {
        if (element is SwitchView view)
        {
            return view.ShownChild is { } shown ? ShownAt(shown, foot) : null;
        }

        if (element is not Column { Padding: double.NaN or <= 0, Height: double.NaN, Grow: <= 0 } column)
        {
            return element;
        }

        var children = column.Children;
        for (var i = 0; i < children.Count; i++)
        {
            var child = children[foot ? children.Count - 1 - i : i];
            if (child.IsVisible && ShownAt(child, foot) is { } shown)
            {
                return shown;
            }
        }

        return null;
    }

    /// <summary>Gets the edge of a bar that faces the window's content: the top of a status bar, the foot of the last of a stack of bars.</summary>
    /// <param name="bar">The bar.</param>
    /// <returns>The edge, or none for a bar with another bar under it, which read as one block.</returns>
    internal static BarEdge EdgeOf(IElement bar)
    {
        if (bar is StatusBar)
        {
            return BarEdge.Top;
        }

        // What follows the last bar in a plain column or a switch is what follows the column or the switch.
        for (var at = bar; at.Parent is IPanel panel; at = (IElement)panel)
        {
            if (panel is not SwitchView && NextShown(panel, at) is { } next)
            {
                return next is MenuBar or ToolBar ? BarEdge.None : BarEdge.Bottom;
            }

            if (panel is not (SwitchView or Column))
            {
                break;
            }
        }

        return BarEdge.Bottom;
    }

    /// <summary>Gets whether a view of rows fills a pane of the window, whose edges and dividers already frame it.</summary>
    /// <param name="element">The view.</param>
    /// <returns><see langword="true"/> when a split view, dock panel or unpadded tab page is the nearest surface around it.</returns>
    internal static bool IsDocked(IElement element)
    {
        for (var at = element.Parent; at is not null; at = at.Parent)
        {
            if (at is SplitView or DockPanel or TabView { Padding: <= 0 })
            {
                return true;
            }

            if (at is TabView or Dialog or Popover or Card or Group)
            {
                return false;
            }
        }

        return false;
    }

    /// <summary>Gets the flat state of a control whose frame would only repeat the edge of what it stands on.</summary>
    /// <param name="element">The control.</param>
    /// <returns><see cref="ControlState.Flat"/>, or no state.</returns>
    internal static ControlState FlatState(IElement element)
    {
        var flat = element switch
        {
            Button or MenuButton => IsOnBar(element),
            ListView or IRowView => IsDocked(element),
            _ => false,
        };
        return flat ? ControlState.Flat : ControlState.None;
    }

    /// <summary>Gets the gap a panel leaves before a child: none before the first, before one that takes no room, or beside a bar docked in a column, unless the panel asks for a spacing.</summary>
    /// <param name="panel">The panel.</param>
    /// <param name="spacing">The panel's spacing.</param>
    /// <param name="last">The child before that takes room, or <see langword="null"/>; becomes this one when it takes room.</param>
    /// <param name="child">The child, which is visible.</param>
    /// <returns>The gap.</returns>
    internal static double GapBefore(IPanel panel, double spacing, ref IElement? last, IElement child)
    {
        if (ShownAt(child, false) is not { } top)
        {
            return 0;
        }

        var before = last;
        last = child;
        if (before is null)
        {
            return 0;
        }

        var docks = double.IsNaN(panel.Spacing) && panel.Orientation == Orientation.Vertical;
        return docks && (Docks(top) || (ShownAt(before, true) is { } foot && Docks(foot))) ? 0 : spacing;
    }

    /// <summary>Gets the space between the children of a panel that asks for none of its own: tight on the bars, the look's spacing elsewhere.</summary>
    /// <param name="look">The look.</param>
    /// <param name="panel">The panel.</param>
    /// <returns>The space.</returns>
    internal static double DefaultSpacing(ControlLook look, IPanel panel) => panel switch
    {
        MenuBar => 0,
        ToolBar or StatusBar => look.Metrics.Spacing >> 1,
        _ => look.Metrics.Spacing,
    };

    /// <summary>Gets what a person sees under a child of a panel.</summary>
    /// <param name="panel">The panel.</param>
    /// <param name="child">The child.</param>
    /// <returns>The control at the top of the next child that takes room, or <see langword="null"/> for the last.</returns>
    private static IElement? NextShown(IPanel panel, IElement child)
    {
        var passed = false;
        var children = panel.Children;
        for (var i = 0; i < children.Count; i++)
        {
            if (passed && children[i].IsVisible && ShownAt(children[i], false) is { } shown)
            {
                return shown;
            }

            passed |= children[i] == child;
        }

        return null;
    }

    /// <summary>Gets whether a child of a column stands against its neighbours.</summary>
    /// <param name="element">The child.</param>
    /// <returns><see langword="true"/> for a bar, and a notice across the window.</returns>
    private static bool Docks(IElement element) => element is InfoBar info ? IsBand(info) : IsBar(element);
}
