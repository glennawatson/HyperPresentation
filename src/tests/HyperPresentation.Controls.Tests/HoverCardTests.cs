// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks a popover that leaves the pointer to what is beneath it, as a tab preview does.</summary>
public sealed class HoverCardTests
{
    /// <summary>The window's side.</summary>
    private const int Side = 400;

    /// <summary>How far inside a tab's corner the tests point.</summary>
    private const int Inset = 2;

    /// <summary>Verifies a card over a tab view keeps the tab hovered and takes neither the pointer nor the keyboard.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Showing_OverAHoveredTab_KeepsTheTabHovered()
    {
        var tabs = Tabs();
        using var driver = new ElementDriver(tabs, Side, Side);
        driver.Paint();
        var host = driver.Host;
        var box = TabStrip.VisibleTabBounds(host.Look, tabs, 0);
        _ = driver.Move((int)box.X + Inset, (int)box.Y + Inset);
        var card = Card();
        var reports = new List<TabHover>();
        using var watching = tabs.HoveredTabChanged.SubscribeSafe(reports.Add);
        var focused = host.Focused;

        host.ShowPopover(card, box);
        driver.Paint();
        _ = driver.Move((int)box.X + Inset + 1, (int)box.Y + Inset);
        host.ShowPopover(card, box);
        driver.Paint();

        await Assert.That(host.HoverCard).IsSameReferenceAs(card);
        await Assert.That(host.Popup).IsNull();
        await Assert.That(host.Focused).IsSameReferenceAs(focused);
        await Assert.That(reports).IsEmpty();
        await Assert.That(tabs.HoveredIndex).IsEqualTo(0);
        await Assert.That(card.Bounds.Y).IsGreaterThanOrEqualTo(box.Bottom);
        await Assert.That(AccessibleOverlays.IsOverlay(host, card)).IsTrue();
        var listed = new List<IElement>();
        AccessibleOverlays.AddTo(host, listed);
        await Assert.That(listed).Contains(card);
    }

    /// <summary>Verifies Escape, a press, and closing each take the card away and say so, and a second card replaces the first.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Closing_ByEscapePressOrCode_SignalsClosed()
    {
        var button = new Button { Text = "Under" };
        using var driver = new ElementDriver(button, Side, Side);
        driver.Paint();
        var host = driver.Host;
        var clicks = 0;
        using var clicked = button.Clicked.SubscribeSafe(_ => clicks++);
        var first = Card();
        var closed = 0;
        using var watching = first.Closed.SubscribeSafe(_ => closed++);
        LayoutRect anchor = new(0, 0, Inset, Inset);

        host.ShowPopover(first, anchor);
        var escaped = driver.Send(WindowEventKind.KeyDown, 0, 0, (uint)Key.Escape, KeyModifiers.None);
        var again = driver.Send(WindowEventKind.KeyDown, 0, 0, (uint)Key.Escape, KeyModifiers.None);
        host.ShowPopover(first, anchor);
        driver.Paint();
        var x = (int)button.Bounds.X + Inset;
        var y = (int)button.Bounds.Y + Inset;
        _ = driver.Send(WindowEventKind.PointerDown, x, y, (uint)PointerButtons.Left, KeyModifiers.None);
        _ = driver.Send(WindowEventKind.PointerUp, x, y, (uint)PointerButtons.Left, KeyModifiers.None);
        host.ShowPopover(first, anchor);
        host.ShowPopover(Card(), anchor);
        host.ClosePopover();
        host.CloseHoverCard();

        await Assert.That(escaped).IsTrue();
        await Assert.That(again).IsFalse();
        await Assert.That(clicks).IsEqualTo(1);
        await Assert.That(closed).IsEqualTo(1 + 1 + 1);
        await Assert.That(host.HoverCard).IsNull();
    }

    /// <summary>Verifies screen readers are given a card while it shows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Showing_InAWindow_IsPublishedToScreenReaders()
    {
        using var window = new FakeWindow(Side, Side);
        using var ui = UiWindow.Attach(window, new Column(), new("Form", 0, 0));
        window.Raise(new(WindowEventKind.Exposed, 0, 0, 0, 0));
        var card = Card();

        ui.Host.ShowPopover(card, new LayoutRect(0, 0, Inset, Inset));
        ui.Draw();
        var listed = new List<IElement>();
        AccessibleOverlays.AddTo(ui.Host, listed);
        var reader = ui.Host.Reader;
        ui.Host.ClosePopover();

        await Assert.That(reader).IsNotNull();
        await Assert.That(listed).Contains(card);
        await Assert.That(ui.Host.HoverCard).IsNull();
    }

    /// <summary>Verifies screen readers that arrive while a card shows are given it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Attaching_WhileACardShows_IncludesIt()
    {
        using var driver = new ElementDriver(new Column(), Side, Side);
        driver.Paint();
        var card = Card();
        driver.Host.ShowPopover(card, new LayoutRect(0, 0, Inset, Inset));
        driver.Paint();

        using var tree = ElementAccessibility.Attach(driver.Host);

        await Assert.That(tree.Get(WindowContents.Window(tree).Children[^1])).IsNotNull();
    }

    /// <summary>Verifies the fluent method marks a popover as one that leaves the pointer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LeavesPointer_IsBuiltInCode() => await Assert.That(new Popover().LeavesPointer(true).LeavesPointer).IsTrue();

    /// <summary>Makes a card with a line of text.</summary>
    /// <returns>The popover.</returns>
    private static Popover Card()
    {
        var card = new Popover { LeavesPointer = true };
        card.Add(new Label { Text = "Preview" });
        return card;
    }

    /// <summary>Makes a view of two pages.</summary>
    /// <returns>The view.</returns>
    private static TabView Tabs()
    {
        var tabs = new TabView();
        tabs.Add(new TabPage { Header = "First" });
        tabs.Add(new TabPage { Header = "Second" });
        return tabs;
    }
}
