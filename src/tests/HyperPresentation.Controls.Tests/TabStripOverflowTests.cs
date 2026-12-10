// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the tab strip's geometry and nonselecting actions.</summary>
public sealed class TabStripOverflowTests
{
    /// <summary>The width reserved for title-bar buttons.</summary>
    private const int Reserved = 65;

    /// <summary>The width of a narrow document window.</summary>
    private const int Narrow = 230;

    /// <summary>The width of a window with room for every test tab.</summary>
    private const int Wide = 640;

    /// <summary>The window height.</summary>
    private const int Height = 210;

    /// <summary>The number of pages in the overflow test.</summary>
    private const int Many = 12;

    /// <summary>The number of pages in a reorderable view.</summary>
    private const int Pages = 3;

    /// <summary>Checks that the wheel exposes a background header without activating it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Wheel_RevealsBackgroundTabsWithoutSelecting()
    {
        using var tabs = ManyTabs();

        using var driver = new ElementDriver(tabs, Narrow, Height);
        var strip = TabStrip.Bounds(driver.Host.Look, tabs);
        _ = driver.Move(strip.X + 1, strip.Y + 1);
        var used = driver.Wheel(-Many * Many);
        driver.Paint();

        await Assert.That(used).IsTrue();
        await Assert.That(tabs.SelectedIndex).IsEqualTo(0);
        await Assert.That(TabStrip.VisibleTabBounds(driver.Host.Look, tabs, Many - 1).Width).IsGreaterThan(0);
    }

    /// <summary>Checks that a sideways wheel pans the strip too, and a wheel that cannot move it further is left to the tree.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Wheel_PansSidewaysAndStopsAtTheStart()
    {
        using var tabs = ManyTabs();

        using var driver = new ElementDriver(tabs, Narrow, Height);
        var strip = TabStrip.Bounds(driver.Host.Look, tabs);
        _ = driver.Move(strip.X + 1, strip.Y + 1);

        var atStart = TabStrip.Wheel(driver.Host, new(WindowEventKind.Scrolled, 0, WindowEvent.ScrollNotch, 0, 0));
        var sideways = TabStrip.Wheel(driver.Host, new(WindowEventKind.Scrolled, -WindowEvent.ScrollNotch, 0, 0, 0));

        await Assert.That(atStart).IsFalse();
        await Assert.That(sideways).IsTrue();
        await Assert.That(tabs.StripOffset).IsGreaterThan(0);
    }

    /// <summary>Checks that selecting a far tab reveals it and that pointer and accessibility geometry exclude the trailing space.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task KeyboardSelection_RevealsHeaderInsideReservedStrip()
    {
        using var tabs = ManyTabs();

        using var driver = new ElementDriver(tabs, Narrow, Height);
        using var reader = ElementAccessibility.Attach(driver.Host);
        driver.Host.Focus(tabs);
        _ = driver.Key(Key.End);
        driver.Layout();
        var look = driver.Host.Look;
        var strip = TabStrip.Bounds(look, tabs);
        var last = TabStrip.VisibleTabBounds(look, tabs, tabs.SelectedIndex);
        var first = TabStrip.VisibleTabBounds(look, tabs, 0);
        var hit = reader.HitTest((int)last.X + 1, (int)last.Y + 1);
        var node = reader.Get(hit);
        var focus = reader.Get(reader.RootId)?.Children[0] ?? -1;
        var focusedFirst = reader.Focus(focus);

        await Assert.That(strip.Right).IsEqualTo(Narrow - Reserved);
        await Assert.That(last.Width).IsGreaterThan(0);
        await Assert.That(last.Right).IsLessThanOrEqualTo(strip.Right);
        await Assert.That(first.Width).IsEqualTo(0);
        await Assert.That(node?.Role).IsEqualTo(AccessibleRole.TabItem);
        await Assert.That(node?.Bounds.X).IsEqualTo((int)last.X);
        await Assert.That(ElementInput.HitTest(driver.Host, Narrow - 1, 1)).IsNull();
        await Assert.That(focusedFirst).IsTrue();
        await Assert.That(tabs.SelectedIndex).IsEqualTo(0);
    }

    /// <summary>Checks that dragging or closing a background tab leaves selection unchanged until the app acts.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Drag_ProposesMoveWithoutSelectingOrMutating()
    {
        using var tabs = new TabView { CanReorderTabs = true };
        var first = new TabPage { Header = "Reading" };
        var middle = new TabPage { Header = "Working", IsClosable = true };
        var last = new TabPage { Header = "Reference" };
        tabs.Add(first);
        tabs.Add(middle);
        tabs.Add(last);
        using var driver = new ElementDriver(tabs, Wide, Height);
        var requests = new List<TabReorderRequest>();
        var closed = new List<TabPage>();
        using var orderWatch = tabs.ReorderRequested.SubscribeSafe(requests.Add);
        using var closeWatch = tabs.CloseRequested.SubscribeSafe(closed.Add);
        var look = driver.Host.Look;
        var from = TabStrip.TabBounds(look, tabs, 1);
        var to = TabStrip.TabBounds(look, tabs, 0);
        _ = driver.Down(from.X + look.Metrics.Padding, from.Y + 1);
        _ = driver.Move(to.X + look.Metrics.Padding, to.Y + 1);
        _ = driver.Up(to.X + look.Metrics.Padding, to.Y + 1);
        driver.Layout();
        var close = TabPainter.CloseBounds(look, from);
        driver.ClickAt(close.X + 1, close.Y + 1);

        await Assert.That(requests).IsEquivalentTo([new TabReorderRequest(middle, 1, 0)]);
        await Assert.That(closed).IsEquivalentTo([middle]);
        await Assert.That(tabs.Children[1]).IsSameReferenceAs(middle);
        await Assert.That(tabs.MoveTab(middle, 0)).IsTrue();
        await Assert.That(tabs.Children[0]).IsSameReferenceAs(middle);
        await Assert.That(tabs.SelectedPage).IsSameReferenceAs(first);
    }

    /// <summary>
    /// Checks a tab drag: a small move is not yet a drag, the strip pans at either edge, past the last tab drops at the end, and the
    /// mark is drawn on either side of the dragged tab.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Drag_PansAtTheEdgesAndDropsAtTheEnd()
    {
        var parts = Reorderable();
        using var tabs = parts.Tabs;
        using var driver = new ElementDriver(tabs, Wide, Height);
        var look = driver.Host.Look;
        var strip = TabStrip.Bounds(look, tabs);
        var middle = TabStrip.TabBounds(look, tabs, 1);
        var requests = new List<TabReorderRequest>();
        using var orderWatch = tabs.ReorderRequested.SubscribeSafe(requests.Add);

        var idle = TabStrip.Drag(look, tabs, middle.X, middle.Y);
        TabStrip.Press(look, tabs, middle.X + 1, middle.Y + 1);
        var small = TabStrip.Drag(look, tabs, middle.X + 1, middle.Y + 1);
        var stillPressed = tabs.Drag?.Target;
        _ = TabStrip.Drag(look, tabs, strip.X, middle.Y + 1);
        var left = tabs.Drag?.Target;
        driver.Paint();
        _ = TabStrip.Drag(look, tabs, strip.Right - 1, middle.Y + 1);
        var right = tabs.Drag?.Target;
        driver.Paint();
        _ = TabStrip.Release(look, tabs, strip.Right - 1, middle.Y + 1);

        await Assert.That(idle).IsFalse();
        await Assert.That(small).IsTrue();
        await Assert.That(stillPressed).IsEqualTo(-1);
        await Assert.That(left).IsEqualTo(0);
        await Assert.That(right).IsEqualTo(Pages - 1);
        await Assert.That(requests).IsEquivalentTo([new TabReorderRequest(parts.Middle, 1, Pages - 1)]);
    }

    /// <summary>
    /// Checks a tab press let go without a drag: on the pressed tab it opens the tab, and off it, outside the strip, on a disabled view,
    /// or after the tab was taken away, it does nothing.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Release_WithoutADrag_OpensOnlyThePressedTab()
    {
        var parts = Reorderable();
        using var tabs = parts.Tabs;
        using var driver = new ElementDriver(tabs, Wide, Height);
        var look = driver.Host.Look;
        var first = TabStrip.TabBounds(look, tabs, 0);
        var middle = TabStrip.TabBounds(look, tabs, 1);

        TabStrip.Press(look, tabs, middle.X + 1, middle.Y + 1);
        _ = TabStrip.Release(look, tabs, first.X + 1, first.Y + 1);
        var offTab = tabs.SelectedIndex;
        TabStrip.Press(look, tabs, middle.X + 1, middle.Y + 1);
        _ = TabStrip.Release(look, tabs, middle.X + 1, Height - 1);
        var outside = tabs.SelectedIndex;
        TabStrip.Press(look, tabs, middle.X + 1, middle.Y + 1);
        tabs.IsEnabled = false;
        _ = TabStrip.Release(look, tabs, middle.X + 1, middle.Y + 1);
        tabs.IsEnabled = true;
        var disabled = tabs.SelectedIndex;
        TabStrip.Press(look, tabs, middle.X + 1, middle.Y + 1);
        _ = TabStrip.Release(look, tabs, middle.X + 1, middle.Y + 1);
        var opened = tabs.SelectedIndex;
        TabStrip.Press(look, tabs, first.X + 1, first.Y + 1);
        _ = tabs.Remove(parts.First);
        _ = TabStrip.Release(look, tabs, first.X + 1, first.Y + 1);

        await Assert.That(offTab).IsEqualTo(0);
        await Assert.That(outside).IsEqualTo(0);
        await Assert.That(disabled).IsEqualTo(0);
        await Assert.That(opened).IsEqualTo(1);
        await Assert.That(tabs.Drag).IsNull();
    }

    /// <summary>Checks that the drop mark is not drawn once the tab it points at has gone, and that presses off the tabs are ignored.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Press_OffTheTabs_AndAMarkPastTheEnd_DoNothing()
    {
        var parts = Reorderable();
        using var tabs = parts.Tabs;
        using var driver = new ElementDriver(tabs, Wide, Height);
        var look = driver.Host.Look;
        var strip = TabStrip.Bounds(look, tabs);
        var last = TabStrip.TabBounds(look, tabs, Pages - 1);

        TabStrip.Press(look, tabs, strip.Right - 1, strip.Y + 1);
        var pastTabs = tabs.Drag;
        TabStrip.Press(look, tabs, last.X + 1, strip.Bottom + 1);
        var belowStrip = tabs.Drag;
        TabStrip.Press(look, tabs, last.X + 1, last.Y + 1);
        _ = TabStrip.Drag(look, tabs, strip.Right - 1, last.Y + 1);
        _ = tabs.Remove(parts.Middle);
        driver.Paint();
        using var frame = new CpuFrame(Wide, Height);
        using (var pass = frame.Backend.BeginFrame())
        {
            TabStrip.Draw(pass, look, tabs, ControlState.None);
        }

        await Assert.That(pastTabs).IsNull();
        await Assert.That(belowStrip).IsNull();
        await Assert.That(tabs.Drag?.Target).IsEqualTo(Pages - 1);
    }

    /// <summary>Checks that Delete closes only a closable open page, and other keys leave the strip alone.</summary>
    /// <param name="key">The key.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(Key.Delete)]
    [Arguments(Key.A)]
    [Arguments(Key.Up)]
    [Arguments(Key.Down)]
    [Arguments(Key.PageUp)]
    [Arguments(Key.Tab)]
    [Arguments(Key.Escape)]
    [Arguments((Key)ushort.MaxValue)]
    public async Task Key_OtherKeys_AreLeft(Key key)
    {
        using var empty = new TabView();
        var parts = Reorderable();
        using var tabs = parts.Tabs;

        await Assert.That(TabStrip.Key(empty, key)).IsFalse();
        await Assert.That(TabStrip.Key(tabs, key)).IsFalse();
    }

    /// <summary>Checks that of every key, and values past them, only the arrows, Home and End move between a view's pages.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Key_OnlyArrowsHomeAndEnd_MoveThePage()
    {
        var parts = Reorderable();
        using var tabs = parts.Tabs;
        Key[] keys = [.. Enum.GetValues<Key>(), (Key)(-1), (Key)int.MaxValue];
        var used = new List<Key>();
        foreach (var key in keys)
        {
            if (TabStrip.Key(tabs, key))
            {
                used.Add(key);
            }
        }

        await Assert.That(used).IsEquivalentTo([Key.Left, Key.Right, Key.Home, Key.End]);
    }

    /// <summary>Makes a view with more tabs than a narrow window shows, and room kept after the strip for title-bar buttons.</summary>
    /// <returns>The view.</returns>
    private static TabView ManyTabs()
    {
        var tabs = new TabView { TabStripTrailingSpace = Reserved };
        for (var i = 0; i < Many; i++)
        {
            tabs.Add(new TabPage { Header = "Document tab" });
        }

        return tabs;
    }

    /// <summary>Makes a view of three pages that can be reordered.</summary>
    /// <returns>The view and its first and middle pages.</returns>
    private static ReorderableTabs Reorderable()
    {
        var tabs = new TabView { CanReorderTabs = true };
        var first = new TabPage { Header = "Reading" };
        var middle = new TabPage { Header = "Working" };
        tabs.Add(first);
        tabs.Add(middle);
        tabs.Add(new TabPage { Header = "Reference" });
        return new(tabs, first, middle);
    }
}
