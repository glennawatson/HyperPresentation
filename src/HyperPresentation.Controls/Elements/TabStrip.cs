// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Icons;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Elements;

/// <summary>Measures, draws and handles the strip of tabs over a <see cref="TabView"/>.</summary>
public static class TabStrip
{
    /// <summary>The smallest visible change in the strip's scroll offset.</summary>
    private const double Still = 0.01;

    /// <summary>Gets the height of a view's strip.</summary>
    /// <param name="look">The look.</param>
    /// <returns>The height.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double Height(ControlLook look) => TabPainter.Measure(look, string.Empty).Height;

    /// <summary>Gets the height a view gives its strip.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <returns>The height, which is 0 when the view does not show its tabs.</returns>
    public static double HeightOf(ControlLook look, TabView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        return view.ShowTabs ? Height(look) : 0;
    }

    /// <summary>Gets the strip of a view.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <returns>The strip's box.</returns>
    public static LayoutRect Bounds(ControlLook look, TabView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        var whole = WholeBounds(look, view);
        return view.CanAddTabs ? whole with { Width = Math.Max(0, whole.Width - whole.Height) } : whole;
    }

    /// <summary>Gets the button after the last tab, which asks for another page.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <returns>The button's box, or an empty one when the view has none.</returns>
    public static LayoutRect AddBounds(ControlLook look, TabView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        if (!view.CanAddTabs)
        {
            return default;
        }

        var strip = Bounds(look, view);
        return new(strip.X + Math.Min(strip.Width, Total(look, view, strip.Width)), strip.Y, strip.Height, strip.Height);
    }

    /// <summary>Gets the full box of a tab at the current strip offset, before clipping.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <param name="index">The tab.</param>
    /// <returns>The tab's box.</returns>
    public static LayoutRect TabBounds(ControlLook look, TabView view, int index)
    {
        ArgumentNullException.ThrowIfNull(view);
        var strip = Bounds(look, view);
        var x = strip.X - view.StripOffset;
        for (var i = 0; i < index; i++)
        {
            x += Width(look, view.Children[i], strip.Width);
        }

        return new(x, strip.Y, Width(look, view.Children[index], strip.Width), strip.Height);
    }

    /// <summary>Gets the visible part of a tab header, or an empty rectangle if it is outside the strip.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <param name="index">The tab.</param>
    /// <returns>The clipped tab box, in window coordinates.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static LayoutRect VisibleTabBounds(ControlLook look, TabView view, int index) =>
        TabBounds(look, view, index).Intersect(Bounds(look, view));

    /// <summary>Gets the tab at a point across the strip.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <param name="x">The point's x.</param>
    /// <returns>The tab, or -1 past the last.</returns>
    public static int TabAt(ControlLook look, TabView view, double x)
    {
        ArgumentNullException.ThrowIfNull(view);
        var strip = Bounds(look, view);
        if (x < strip.X || x >= strip.Right)
        {
            return -1;
        }

        var left = strip.X - view.StripOffset;
        for (var i = 0; i < view.Children.Count; i++)
        {
            // The point is past every tab before this one, so it is in this tab when it is before the tab's end.
            var width = Width(look, view.Children[i], strip.Width);
            if (x < left + width)
            {
                return i;
            }

            left += width;
        }

        return -1;
    }

    /// <summary>Lights and reports the tab header at a point, or none when the point is not on a tab header.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <param name="x">The point's x.</param>
    /// <param name="y">The point's y.</param>
    /// <returns><see langword="true"/> when the lit tab or the report changed.</returns>
    public static bool Hover(ControlLook look, TabView view, double x, double y)
    {
        ArgumentNullException.ThrowIfNull(view);
        var index = Bounds(look, view).Contains(x, y) ? TabAt(look, view, x) : -1;
        view.HoverX = x;
        var add = AddBounds(look, view).Contains(x, y);
        if (add != view.IsAddHovered)
        {
            view.IsAddHovered = add;
            view.Invalidate(false);
        }

        var hover = index >= 0 && view.Children[index] is TabPage page ? new(page, index, VisibleTabBounds(look, view, index)) : TabHover.None;
        return view.ShowHover(index, hover);
    }

    /// <summary>Draws a view's strip and tabs.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <param name="state">The view's state; focused shows the ring on the open tab.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Draw(IFramePass pass, ControlLook look, TabView view, ControlState state) => Draw(pass, look, view, state, default);

    /// <summary>Draws only the headers that intersect the strip and the existing clip.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <param name="state">The view's state.</param>
    /// <param name="outer">The existing clip, or default when unclipped.</param>
    public static void Draw(IFramePass pass, ControlLook look, TabView view, ControlState state, in LayoutRect outer)
    {
        ArgumentNullException.ThrowIfNull(pass);
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(view);
        var strip = Bounds(look, view);
        var whole = WholeBounds(look, view);
        var around = Clipping.Within(whole, outer);
        if (around.Width <= 0 || around.Height <= 0)
        {
            return;
        }

        pass.SetClip(around);
        TabPainter.Strip(pass, look, whole);
        if (AddBounds(look, view) is { Width: > 0 } add)
        {
            var hovered = view.IsAddHovered ? ControlState.Hovered : ControlState.None;
            ToolButtonPainter.Draw(pass, look, add.Inflate(-look.Metrics.Line, -look.Metrics.Line), Shapes.GlyphKind.Plus, (state & ControlState.Disabled) | hovered);
        }

        var clip = Clipping.Within(strip, outer);
        if (clip is { Width: > 0, Height: > 0 })
        {
            pass.SetClip(clip);
            DrawHeaders(pass, look, view, state, strip, clip);
            DrawDropMark(pass, look, view);
        }

        Clipping.Restore(pass, outer);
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
            Core.Input.Key.Left => ShownFrom(view, view.SelectedIndex - 1, -1),
            Core.Input.Key.Right => ShownFrom(view, view.SelectedIndex + 1, 1),
            Core.Input.Key.Home => ShownFrom(view, 0, 1),
            Core.Input.Key.End => ShownFrom(view, view.Children.Count - 1, -1),
            _ => null,
        };

        if (key == Core.Input.Key.Delete && view.SelectedPage is { IsClosable: true })
        {
            view.RequestClose(view.SelectedIndex);
            return true;
        }

        if (page is not { } chosen || view.Children.Count == 0)
        {
            return false;
        }

        view.Choose(chosen);
        return true;
    }

    /// <summary>Opens the next or previous page of the tab view around an element, wrapping, as Control+Tab does.</summary>
    /// <param name="from">The element the keyboard is on, or the tree's root.</param>
    /// <param name="backwards">Whether to go to the previous page.</param>
    /// <returns><see langword="true"/> when a view changed page.</returns>
    public static bool Cycle(IElement from, bool backwards)
    {
        ArgumentNullException.ThrowIfNull(from);
        if (Around(from) is not { Children.Count: > 1 } view)
        {
            return false;
        }

        var step = backwards ? -1 : 1;
        var next = ShownFrom(view, view.SelectedIndex + step, step);
        view.Choose(next >= 0 ? next : ShownFrom(view, backwards ? view.Children.Count - 1 : 0, step));
        return true;
    }

    /// <summary>Takes Control+W and Control+F4, which ask the tab shown to close. A menu item with the same shortcut has had the key first.</summary>
    /// <param name="host">The host.</param>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers held.</param>
    /// <returns><see langword="true"/> when the key closed a tab.</returns>
    public static bool CloseKey(ElementHost host, Key key, KeyModifiers held)
    {
        ArgumentNullException.ThrowIfNull(host);
        return held == KeyModifiers.Control && key is (Core.Input.Key.W or Core.Input.Key.F4) && CloseShown(host.Focused ?? host.InputRoot);
    }

    /// <summary>Asks to close the page shown by the tab view around an element, as Control+W and Control+F4 do.</summary>
    /// <param name="from">The element the keyboard is on, or the tree's root.</param>
    /// <returns><see langword="true"/> when the view has a closable page shown, and it was asked to close.</returns>
    public static bool CloseShown(IElement from)
    {
        ArgumentNullException.ThrowIfNull(from);
        if (Around(from) is not { SelectedPage.IsClosable: true } view)
        {
            return false;
        }

        view.RequestClose(view.SelectedIndex);
        return true;
    }

    /// <summary>Gets the header of a page, or empty for a child that is not a page.</summary>
    /// <param name="child">The child.</param>
    /// <returns>The header.</returns>
    public static string HeaderOf(IElement child) => child is TabPage page ? page.Header : string.Empty;

    /// <summary>Gets whether a page's tab has a close button.</summary>
    /// <param name="child">The page.</param>
    /// <returns><see langword="true"/> when it has.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsClosable(IElement child) => child is TabPage { IsClosable: true };

    /// <summary>Gets what the tab of a page shows.</summary>
    /// <param name="look">The look, which carries the icons.</param>
    /// <param name="child">The page.</param>
    /// <returns>The face: the icon and the header, unless the page shows its icon alone.</returns>
    public static TabFace FaceOf(ControlLook look, IElement child)
    {
        if (child is not TabPage page)
        {
            return new(string.Empty, null, false);
        }

        var image = IconPainter.Find(look, page.IconName);
        return new(page.ShowText || image is null ? page.Header : string.Empty, image, page.IsClosable);
    }

    /// <summary>Fits the selected header inside the current strip after layout or a tab drag.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    public static void ShowSelected(ControlLook look, TabView view)
    {
        if (view.Children.Count == 0)
        {
            view.StripOffset = 0;
            return;
        }

        var strip = Bounds(look, view);
        var tab = TabBounds(look, view, view.SelectedIndex);
        var by = tab.X < strip.X ? tab.X - strip.X : Math.Max(0, tab.Right - strip.Right);
        view.StripOffset = Math.Clamp(view.StripOffset + by, 0, Most(look, view, strip.Width));
    }

    /// <summary>Pans the tab headers without changing selection, so background tabs can be acted on.</summary>
    /// <param name="host">The element host.</param>
    /// <param name="windowEvent">The wheel movement.</param>
    /// <returns>Whether the strip scrolled.</returns>
    public static bool Wheel(ElementHost host, in WindowEvent windowEvent)
    {
        var point = host.PointerAt;
        if (ElementInput.HitTest(host, point.X, point.Y) is not TabView view || !ElementInput.IsUsable(view))
        {
            return false;
        }

        var look = host.Look;
        var delta = windowEvent.X == 0 ? windowEvent.Y : windowEvent.X;
        var offset = view.StripOffset - (delta * (double)look.Metrics.RowHeight / WindowEvent.ScrollNotch);
        var next = Math.Clamp(offset, 0, Most(look, view, Bounds(look, view).Width));
        if (Math.Abs(next - view.StripOffset) < Still)
        {
            return false;
        }

        view.StripOffset = next;
        _ = Hover(look, view, point.X, point.Y);
        view.Invalidate(false);
        return true;
    }

    /// <summary>Handles a middle or right press on a tab header: middle click asks to close a closable tab, right click raises a context request, then opens the view's context menu.</summary>
    /// <param name="host">The element host.</param>
    /// <param name="x">The press's x coordinate.</param>
    /// <param name="y">The press's y coordinate.</param>
    /// <param name="buttons">The pressed pointer buttons.</param>
    /// <returns><see langword="true"/> when a tab header handled the press.</returns>
    public static bool AlternatePress(ElementHost host, double x, double y, PointerButtons buttons)
    {
        if (host.OpenList is not null || ElementInput.HitTest(host, x, y) is not TabView view || !ElementInput.IsUsable(view))
        {
            return false;
        }

        var index = TabAt(host.Look, view, x);
        if (index < 0 || !Bounds(host.Look, view).Contains(x, y) || view.Children[index] is not TabPage page)
        {
            return false;
        }

        if ((buttons & PointerButtons.Middle) != 0)
        {
            if (!page.IsClosable)
            {
                return false;
            }

            view.RequestClose(index);
            return true;
        }

        view.RequestContext(page, index, x, y);
        _ = view.ContextMenu is not null && ElementContextMenus.Open(host, view, x, y);
        return true;
    }

    /// <summary>Presses a tab: its close button asks to close the page, anywhere else opens it.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <param name="x">The press's x.</param>
    /// <param name="y">The press's y.</param>
    public static void Press(ControlLook look, TabView view, double x, double y)
    {
        view.Drag = null;
        if (AddBounds(look, view).Contains(x, y))
        {
            view.RequestAdd();
            return;
        }

        var index = TabAt(look, view, x);
        if (index < 0 || !Bounds(look, view).Contains(x, y))
        {
            return;
        }

        if (IsClosable(view.Children[index]) && TabPainter.CloseBounds(look, TabBounds(look, view, index)).Inflate(look.Metrics.Line, look.Metrics.Line).Contains(x, y))
        {
            view.RequestClose(index);
            return;
        }

        if (view.CanReorderTabs && view.Children[index] is TabPage page)
        {
            view.Drag = new(page, x, y, -1);
            return;
        }

        view.Choose(index);
    }

    /// <summary>Updates a proposed drop slot, panning the strip when the pointer moves near its edges.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <param name="x">The pointer's x coordinate.</param>
    /// <param name="y">The pointer's y coordinate.</param>
    /// <returns>Whether a tab capture used the movement.</returns>
    public static bool Drag(ControlLook look, TabView view, double x, double y)
    {
        if (view.Drag is not { } drag)
        {
            return false;
        }

        var threshold = look.Metrics.Spacing;
        if (drag.Target < 0 && Math.Abs(drag.X - x) < threshold && Math.Abs(drag.Y - y) < threshold)
        {
            return true;
        }

        var strip = Bounds(look, view);
        var edge = Math.Min(look.Metrics.IconSize, strip.Width * Ink.Half);
        var shift = x < strip.X + edge ? -edge : 0;
        shift = x > strip.Right - edge ? edge : shift;
        view.StripOffset = Math.Clamp(view.StripOffset + shift, 0, Most(look, view, strip.Width));
        view.Drag = drag with { Target = DropAt(look, view, strip, x) };
        view.Invalidate(false);
        return true;
    }

    /// <summary>Finishes a tab press as a click or as a reorder request.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <param name="x">The release's x coordinate.</param>
    /// <param name="y">The release's y coordinate.</param>
    /// <returns>Whether a tab press was held.</returns>
    public static bool Release(ControlLook look, TabView view, double x, double y)
    {
        if (view.Drag is not { } drag)
        {
            return false;
        }

        view.Drag = null;
        var strip = Bounds(look, view);
        if (ElementInput.IsUsable(view) && strip.Contains(x, y) && IndexOf(view, drag.Page) is >= 0 and var from)
        {
            CompleteDrop(look, view, drag, from, x, strip);
        }

        view.Invalidate(true);
        return true;
    }

    /// <summary>Gets the current index of a page.</summary>
    /// <param name="view">The view.</param>
    /// <param name="page">The page.</param>
    /// <returns>The index, or -1 if the page is not in the view.</returns>
    public static int IndexOf(TabView view, TabPage page)
    {
        for (var i = 0; i < view.Children.Count; i++)
        {
            if (view.Children[i] == page)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>Finds the nearest page whose tab shows.</summary>
    /// <param name="view">The view.</param>
    /// <param name="index">The page to start at.</param>
    /// <param name="step">1 to look later in the strip, -1 to look earlier.</param>
    /// <returns>The page, or -1 when none that way shows.</returns>
    private static int ShownFrom(TabView view, int index, int step)
    {
        var children = view.Children;
        for (var i = index; (uint)i < (uint)children.Count; i += step)
        {
            if (children[i].IsVisible)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>Gets the width of a page's tab, which is none while the page is hidden.</summary>
    /// <param name="look">The look.</param>
    /// <param name="child">The page.</param>
    /// <param name="available">The largest width the strip can show.</param>
    /// <returns>The width.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static double Width(ControlLook look, IElement child, double available) =>
        child.IsVisible ? Math.Min(available, TabPainter.Measure(look, FaceOf(look, child)).Width) : 0;

    /// <summary>Gets the greatest horizontal offset that still shows the end of the strip.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <param name="width">The visible width.</param>
    /// <returns>The offset at the end.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static double Most(ControlLook look, TabView view, double width) => Math.Max(0, Total(look, view, width) - width);

    /// <summary>Gets the strip's box with the button after the last tab, less the space the app keeps at its end.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <returns>The box.</returns>
    private static LayoutRect WholeBounds(ControlLook look, TabView view)
    {
        var bounds = view.Bounds;
        return bounds with { Width = Math.Max(0, bounds.Width - view.TabStripTrailingSpace), Height = Math.Min(bounds.Height, HeightOf(look, view)) };
    }

    /// <summary>Gets the width of all the tab headers.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <param name="width">The visible width, which no header is wider than.</param>
    /// <returns>The width.</returns>
    private static double Total(ControlLook look, TabView view, double width)
    {
        var total = 0.0;
        var children = view.Children;
        for (var i = 0; i < children.Count; i++)
        {
            total += Width(look, children[i], width);
        }

        return total;
    }

    /// <summary>Draws the visible headers in one pass over their widths.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <param name="state">The view's state.</param>
    /// <param name="strip">The strip's bounds.</param>
    /// <param name="clip">The visible part of the strip.</param>
    private static void DrawHeaders(IFramePass pass, ControlLook look, TabView view, ControlState state, in LayoutRect strip, in LayoutRect clip)
    {
        var left = strip.X - view.StripOffset;
        var selected = view.SelectedIndex;
        for (var i = 0; i < view.Children.Count && left < clip.Right; i++)
        {
            var child = view.Children[i];
            var width = Width(look, child, strip.Width);
            var box = new LayoutRect(left, strip.Y, width, strip.Height);
            left += width;
            if (width <= 0 || left <= clip.X)
            {
                continue;
            }

            var tab = state & ControlState.Disabled;
            tab |= i == selected ? ControlState.Checked | (state & ControlState.Focused) : ControlState.None;
            tab |= i == view.HoverTab ? ControlState.Hovered : ControlState.None;
            TabPainter.Draw(pass, look, box, FaceOf(look, child), tab);
        }
    }

    /// <summary>Shows the proposed destination without changing the selected tab.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    private static void DrawDropMark(IFramePass pass, ControlLook look, TabView view)
    {
        if (view.Drag is not { Target: >= 0 } drag || drag.Target >= view.Children.Count)
        {
            return;
        }

        var tab = TabBounds(look, view, drag.Target);
        var line = look.Metrics.FocusLine;
        var x = drag.Target > IndexOf(view, drag.Page) ? tab.Right - line : tab.X;
        pass.FillRect(new(x, tab.Y, line, tab.Height), look.Palette.Accent);
    }

    /// <summary>Gets the drop index, including the empty area after the last tab.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <param name="strip">The visible strip.</param>
    /// <param name="x">The pointer's x coordinate.</param>
    /// <returns>The proposed final index.</returns>
    private static int DropAt(ControlLook look, TabView view, in LayoutRect strip, double x)
    {
        var at = TabAt(look, view, Math.Clamp(x, strip.X, Math.Max(strip.X, Math.BitDecrement(strip.Right))));
        return at >= 0 ? at : view.Children.Count - 1;
    }

    /// <summary>Chooses a clicked header or signals a drop, with no selection change on a drag.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <param name="drag">The captured press.</param>
    /// <param name="from">The pressed page's current index.</param>
    /// <param name="x">The release x coordinate.</param>
    /// <param name="strip">The visible strip.</param>
    private static void CompleteDrop(ControlLook look, TabView view, in TabDrag drag, int from, double x, in LayoutRect strip)
    {
        if (drag.Target < 0)
        {
            if (TabAt(look, view, x) == from)
            {
                view.Choose(from);
            }

            return;
        }

        var target = DropAt(look, view, strip, x);
        if (target != from)
        {
            view.RequestReorder(drag.Page, from, target);
        }
    }

    /// <summary>Finds the tab view an element is in, or the first in a tree below it.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The view, or <see langword="null"/>.</returns>
    private static TabView? Around(IElement element)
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
    private static TabView? First(IElement element)
    {
        if (element is TabView view)
        {
            return view;
        }

        if (element is not IPanel panel)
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
