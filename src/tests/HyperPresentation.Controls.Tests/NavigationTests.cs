// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the navigation parts: menu headings and sets of choices, closable tabs, and the breadcrumb trail.</summary>
public sealed class NavigationTests
{
    /// <summary>The viewport's width.</summary>
    private const int Width = 640;

    /// <summary>The viewport's height.</summary>
    private const int Height = 400;

    /// <summary>Verifies that the keys pass over a menu heading, and choosing one of a set ticks it and clears the other.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MenuSet_SkipsHeadingAndTicksOne()
    {
        using var frame = new CpuFrame(Width, Height);
        var column = new Column();
        column.Add(new Label { Text = "Body" });
        using var host = Host(frame, column);
        var single = new MenuItem { Text = "One page", Group = "layout", IsChecked = true };
        var spread = new MenuItem { Text = "Two pages", Group = "layout" };
        var menu = new Menu();
        menu.Add(new MenuItem { Text = "Layout", IsHeading = true });
        menu.Add(single);
        menu.Add(spread);
        var changes = new List<bool>();
        using var watch = single.CheckedChanged.SubscribeSafe(changes.Add);

        host.ShowMenu(menu, 1, 1);
        _ = Press(host, Key.Down);
        var first = host.MenuFocus;
        _ = Press(host, Key.Down);
        _ = Press(host, Key.Enter);

        await Assert.That(first).IsEqualTo(single);
        await Assert.That(spread.IsChecked).IsTrue();
        await Assert.That(single.IsChecked).IsFalse();
        await Assert.That(changes).IsEquivalentTo([false]);
    }

    /// <summary>Verifies that a closable tab's close button and Delete ask to close the page, and a press elsewhere on it opens it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ClosableTab_AsksToClose()
    {
        using var frame = new CpuFrame(Width, Height);
        var tabs = new TabView();
        var first = new TabPage { Header = "Notes", IsClosable = true };
        first.Add(new Label { Text = "First" });
        var second = new TabPage { Header = "Guide", IsClosable = true };
        second.Add(new Label { Text = "Second" });
        tabs.Add(first);
        tabs.Add(second);
        var column = new Column();
        column.Add(tabs);
        using var host = Host(frame, column);
        var asked = new List<TabPage>();
        using var watch = tabs.CloseRequested.SubscribeSafe(asked.Add);
        var look = host.Look;

        var close = TabPainter.CloseBounds(look, TabStrip.TabBounds(look, tabs, 1));
        Click(host, close.X + (close.Width / (1 + 1)), close.Y + (close.Height / (1 + 1)));
        var tab = TabStrip.TabBounds(look, tabs, 1);
        Click(host, tab.X + look.Metrics.Padding, tab.Y + (tab.Height / (1 + 1)));
        var opened = tabs.SelectedIndex;
        _ = Press(host, Key.Delete);

        await Assert.That(asked).IsEquivalentTo([second, second]);
        await Assert.That(opened).IsEqualTo(1);
    }

    /// <summary>Verifies that a breadcrumb goes back to a place pressed or reached by the keys, and the place the user is in is not a link.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Breadcrumb_GoesBack()
    {
        using var frame = new CpuFrame(Width, Height);
        var crumbs = new Breadcrumb { Items = ["Library", "Guides", "Comfort"] };
        var column = new Column();
        column.Add(crumbs);
        using var host = Host(frame, column);
        var went = new List<int>();
        using var watch = crumbs.Activated.SubscribeSafe(went.Add);
        var look = host.Look;

        var library = BreadcrumbPainter.CrumbBounds(look, crumbs.Bounds, crumbs.Items, 0);
        Click(host, library.X + (library.Width / (1 + 1)), library.Y + (library.Height / (1 + 1)));
        var current = BreadcrumbPainter.CrumbBounds(look, crumbs.Bounds, crumbs.Items, crumbs.Items.Count - 1);
        Click(host, current.X + (current.Width / (1 + 1)), current.Y + (current.Height / (1 + 1)));
        host.Focus(crumbs);
        _ = Press(host, Key.Right);
        _ = Press(host, Key.Right);
        _ = Press(host, Key.Enter);

        await Assert.That(went).IsEquivalentTo([0, 1]);
    }

    /// <summary>Makes a host.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="content">The content.</param>
    /// <returns>The host.</returns>
    private static ElementHost Host(CpuFrame frame, Element content)
    {
        var host = ElementHost.Attach(content, TestLook.For(frame.Shapes));
        host.Resize(new(0, 0, Width, Height));
        _ = ElementLayout.Update(host);
        return host;
    }

    /// <summary>Presses and releases the left button at a point.</summary>
    /// <param name="host">The host.</param>
    /// <param name="x">The point's x.</param>
    /// <param name="y">The point's y.</param>
    private static void Click(ElementHost host, double x, double y)
    {
        _ = ElementInput.Handle(host, new(WindowEventKind.PointerDown, (int)x, (int)y, (uint)PointerButtons.Left, 0));
        _ = ElementInput.Handle(host, new(WindowEventKind.PointerUp, (int)x, (int)y, (uint)PointerButtons.Left, 0));
    }

    /// <summary>Presses a key.</summary>
    /// <param name="host">The host.</param>
    /// <param name="key">The key.</param>
    /// <returns>Whether it was used.</returns>
    private static bool Press(ElementHost host, Key key) =>
        ElementInput.Handle(host, new(WindowEventKind.KeyDown, 0, 0, (uint)key, 0));
}
