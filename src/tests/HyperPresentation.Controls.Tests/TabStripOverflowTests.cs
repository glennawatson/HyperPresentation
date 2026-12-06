// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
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

    /// <summary>Checks that the wheel exposes a background header without activating it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Wheel_RevealsBackgroundTabsWithoutSelecting()
    {
        using var tabs = new TabView { TabStripTrailingSpace = Reserved };
        for (var i = 0; i < Many; i++)
        {
            tabs.Add(new TabPage { Header = "Document tab" });
        }

        using var driver = new ElementDriver(tabs, Narrow, Height);
        var strip = TabStrip.Bounds(driver.Host.Look, tabs);
        _ = driver.Move(strip.X + 1, strip.Y + 1);
        var used = driver.Wheel(-Many * Many);
        driver.Paint();

        await Assert.That(used).IsTrue();
        await Assert.That(tabs.SelectedIndex).IsEqualTo(0);
        await Assert.That(TabStrip.VisibleTabBounds(driver.Host.Look, tabs, Many - 1).Width).IsGreaterThan(0);
    }

    /// <summary>Checks that selecting a far tab reveals it and that pointer and accessibility geometry exclude the trailing space.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task KeyboardSelection_RevealsHeaderInsideReservedStrip()
    {
        using var tabs = new TabView { TabStripTrailingSpace = Reserved };
        for (var i = 0; i < Many; i++)
        {
            tabs.Add(new TabPage { Header = "Document tab" });
        }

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
}
