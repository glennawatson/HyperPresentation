// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Scrolls lists and scrolled views: by the wheel over them, by the keys of a list, and to bring the control the keyboard moves
/// to into view, so the keyboard never lands somewhere the user cannot see.
/// </summary>
public static class ElementScrolling
{
    /// <summary>A scroll change too small to see, in device pixels.</summary>
    private const double Still = 0.01;

    /// <summary>The rows one notch of the wheel scrolls.</summary>
    private const int RowsPerNotch = 3;

    /// <summary>Scrolls the list or scrolled view under the pointer by a wheel amount.</summary>
    /// <param name="host">The host.</param>
    /// <param name="amount">The amount, in wheel units: 120 a notch, positive to scroll up.</param>
    /// <returns><see langword="true"/> when something scrolled.</returns>
    public static bool Wheel(ElementHost host, int amount)
    {
        ArgumentNullException.ThrowIfNull(host);
        for (var at = host.Hovered ?? ScrolledAt(host.InputRoot, host.PointerAt.X, host.PointerAt.Y); at is not null; at = at.Parent)
        {
            if (Scroll(host, at, -Step(host, at, amount)))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Scrolls what is under the pointer by the wheel: across with Shift held, for a view wider than its box.</summary>
    /// <param name="host">The host.</param>
    /// <param name="amount">The wheel's movement.</param>
    /// <param name="held">The modifiers held.</param>
    /// <returns><see langword="true"/> when anything scrolled.</returns>
    public static bool Wheel(ElementHost host, int amount, KeyModifiers held)
    {
        ArgumentNullException.ThrowIfNull(host);
        if ((held & KeyModifiers.Shift) == 0)
        {
            return Wheel(host, amount);
        }

        for (var at = host.Hovered ?? ScrolledAt(host.InputRoot, host.PointerAt.X, host.PointerAt.Y); at is not null; at = at.Parent)
        {
            if (at is ScrollView view && ScrollAcross(host, view, -Step(host, view, amount)))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Scrolls the scrolled views around an element so it shows.</summary>
    /// <param name="host">The host.</param>
    /// <param name="element">The element.</param>
    public static void IntoView(ElementHost host, IElement element)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(element);
        _ = ElementLayout.Update(host);
        for (var at = element.Parent; at is not null; at = at.Parent)
        {
            if (at is not ScrollView view)
            {
                continue;
            }

            var bounds = element.Bounds;
            var viewport = ElementLayout.ScrolledArea(host.Look, view, view.Bounds);
            var by = bounds.Y < viewport.Y ? bounds.Y - viewport.Y : Math.Max(0, bounds.Bottom - viewport.Bottom);
            var across = bounds.X < viewport.X ? bounds.X - viewport.X : Math.Max(0, Math.Min(bounds.Right - viewport.Right, bounds.X - viewport.X));
            _ = by != 0 && Scroll(host, view, by);
            _ = across != 0 && ScrollAcross(host, view, across);
        }
    }

    /// <summary>Lets a list use a key: the arrows, Home, End and the page keys choose a row, Enter opens it.</summary>
    /// <param name="host">The host.</param>
    /// <param name="list">The list.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    public static bool ListKey(ElementHost host, ListView list, Key key)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(list);
        if (key == Key.Enter)
        {
            list.Activate();
            return list.SelectedIndex >= 0;
        }

        if (key == Key.Space && list.IsMultiSelect)
        {
            list.Toggle(list.SelectedIndex);
            return list.SelectedIndex >= 0;
        }

        var page = Math.Max(1, (int)(ListPainter.RowArea(host.Look, list.Bounds).Height / host.Look.Metrics.RowHeight) - 1);
        int? row = key switch
        {
            Key.Down => list.SelectedIndex + 1,
            Key.Up => Math.Max(0, list.SelectedIndex - 1),
            Key.PageDown => list.SelectedIndex + page,
            Key.PageUp => list.SelectedIndex - page,
            Key.Home => 0,
            Key.End => list.Items.Count - 1,
            _ => null,
        };
        if (row is not { } chosen || list.Items.Count == 0)
        {
            return false;
        }

        list.Choose(Math.Clamp(chosen, 0, list.Items.Count - 1));
        RowIntoView(host, list);
        return true;
    }

    /// <summary>Follows the pointer over a list, lighting the row under it.</summary>
    /// <param name="host">The host.</param>
    /// <param name="list">The list.</param>
    /// <param name="y">The pointer's y.</param>
    /// <returns><see langword="true"/> when the lit row changed.</returns>
    public static bool Hover(ElementHost host, ListView list, double y)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(list);
        var row = ListPainter.RowAt(host.Look, list.Bounds, list.Scroll, y);
        row = row >= 0 && row < list.Items.Count ? row : -1;
        if (row == list.HoverRow)
        {
            return false;
        }

        list.HoverRow = row;
        list.Invalidate(false);
        return true;
    }

    /// <summary>Chooses the row of a list under a press.</summary>
    /// <param name="host">The host.</param>
    /// <param name="list">The list.</param>
    /// <param name="y">The press's y.</param>
    public static void Press(ElementHost host, ListView list, double y)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(list);
        var row = ListPainter.RowAt(host.Look, list.Bounds, list.Scroll, y);
        if (row < 0 || row >= list.Items.Count)
        {
            return;
        }

        list.Choose(row);
        list.Toggle(row);
    }

    /// <summary>Scrolls a list so its chosen row shows.</summary>
    /// <param name="host">The host.</param>
    /// <param name="list">The list.</param>
    public static void RowIntoView(ElementHost host, ListView list)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(list);
        var row = host.Look.Metrics.RowHeight;
        var height = ListPainter.RowArea(host.Look, list.Bounds).Height;
        var top = list.SelectedIndex * (double)row;

        // A list shorter than a row cannot show all of it, so it shows the row's top.
        list.Scroll = Math.Clamp(list.Scroll, Math.Min(top + row - height, top), top);
        list.Invalidate(false);
    }

    /// <summary>Gets how far a wheel movement scrolls an element: its own step for one notch when it has one, otherwise a few rows.</summary>
    /// <param name="host">The host.</param>
    /// <param name="element">The element.</param>
    /// <param name="amount">The wheel's movement, 120 a notch.</param>
    /// <returns>The distance, in device pixels.</returns>
    private static double Step(ElementHost host, IElement element, int amount)
    {
        var notch = element switch
        {
            ScrollView { ScrollStep: > 0 } view => view.ScrollStep,
            ListView { ScrollStep: > 0 } list => list.ScrollStep,
            IRowView { RowViewState.ScrollStep: > 0 } rows => rows.RowViewState.ScrollStep,
            _ => (double)host.Look.Metrics.RowHeight * RowsPerNotch,
        };
        return amount * notch / WindowEvent.ScrollNotch;
    }

    /// <summary>Scrolls a view across.</summary>
    /// <param name="host">The host.</param>
    /// <param name="view">The view.</param>
    /// <param name="by">How far right; negative scrolls left.</param>
    /// <returns><see langword="true"/> when it scrolled.</returns>
    private static bool ScrollAcross(ElementHost host, ScrollView view, double by)
    {
        var shown = ElementLayout.ScrolledArea(host.Look, view, view.Bounds).Width;
        var scrolled = Math.Clamp(view.ScrollAcross + by, 0, Math.Max(0, view.ExtentAcross - shown));
        if (Math.Abs(scrolled - view.ScrollAcross) < Still)
        {
            return false;
        }

        view.ScrollAcross = scrolled;
        view.Invalidate(true);
        return true;
    }

    /// <summary>Finds the innermost scrolled view under a point, for a wheel turned over the gaps between its controls.</summary>
    /// <param name="element">The tree.</param>
    /// <param name="x">The point's x.</param>
    /// <param name="y">The point's y.</param>
    /// <returns>The view, or <see langword="null"/>.</returns>
    private static ScrollView? ScrolledAt(IElement element, double x, double y)
    {
        if (!element.IsVisible || !element.Bounds.Contains(x, y) || element is not IPanel panel)
        {
            return null;
        }

        // Indexed, because a foreach over the interface boxes an enumerator for every panel the wheel passes.
        var children = panel.Children;
        for (var i = 0; i < children.Count; i++)
        {
            if (ScrolledAt(children[i], x, y) is { } inner)
            {
                return inner;
            }
        }

        return panel as ScrollView;
    }

    /// <summary>Scrolls one list or scrolled view, when it can scroll that way.</summary>
    /// <param name="host">The host.</param>
    /// <param name="element">The element.</param>
    /// <param name="by">How far down to scroll; negative scrolls up.</param>
    /// <returns><see langword="true"/> when it scrolled.</returns>
    private static bool Scroll(ElementHost host, IElement element, double by)
    {
        switch (element)
        {
            case ListView list:
            {
                var most = ListPainter.MostScroll(host.Look, list.Bounds, list.Items.Count);
                var scrolled = Math.Clamp(list.Scroll + by, 0, most);
                if (Math.Abs(scrolled - list.Scroll) < Still)
                {
                    return false;
                }

                list.Scroll = scrolled;
                list.Invalidate(false);
                return true;
            }

            case IRowView view:
            {
                var scrolled = ElementRows.ScrollBy(host, view, by);
                if (Math.Abs(scrolled - view.RowViewState.Scroll) < Still)
                {
                    return false;
                }

                view.RowViewState.Scroll = scrolled;
                view.Invalidate(false);
                return true;
            }

            case TextField { Kind: TextFieldKind.MultiLine } area:
            {
                var scrolled = ElementTextArea.ScrollBy(host.Look, area, by);
                if (Math.Abs(scrolled - area.ScrollTop) < Still)
                {
                    return false;
                }

                area.ScrollTop = scrolled;
                area.Invalidate(false);
                return true;
            }

            case ScrollView view:
            {
                var scrolled = Math.Clamp(view.Scroll + by, 0, ElementLayout.MostScroll(view));
                if (Math.Abs(scrolled - view.Scroll) < Still)
                {
                    return false;
                }

                view.Scroll = scrolled;
                view.Invalidate(true);
                return true;
            }

            default:
            {
                return false;
            }
        }
    }
}
