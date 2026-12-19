// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Input;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the strip of a tab view: finding tabs, drawing them, closing them and turning pages by key.</summary>
public sealed class TabStripTests
{
    /// <summary>A few pixels in from an edge.</summary>
    private const int Near = 3;

    /// <summary>A half.</summary>
    private const double Half = 0.5;

    /// <summary>Verifies that tabs are found by position, the strip is drawn in each state, and closing a tab asks the view.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Tabs_AreFoundDrawnAndClosed()
    {
        var tabs = Tabs();
        var column = new Column();
        column.Add(tabs);
        using var driver = new ElementDriver(column);
        var look = driver.Host.Look;
        var closing = new List<TabPage>();
        using var watch = tabs.CloseRequested.SubscribeSafe(closing.Add);
        var first = TabStrip.TabBounds(look, tabs, 0);
        var close = TabPainter.CloseBounds(look, first);

        var found = TabStrip.TabAt(look, tabs, first.X + Near);
        var past = TabStrip.TabAt(look, tabs, tabs.Bounds.Right + tabs.Bounds.Width);
        var before = TabStrip.TabAt(look, tabs, tabs.Bounds.X - Near);
        _ = driver.Move(first.X + Near, first.Y + Near);
        driver.Host.Focus(tabs);
        driver.Paint();
        driver.ClickAt(close.X + (close.Width * Half), close.Y + (close.Height * Half));
        tabs.IsEnabled = false;
        driver.Paint();

        await Assert.That(found).IsEqualTo(0);
        await Assert.That(past).IsEqualTo(-1);
        await Assert.That(before).IsEqualTo(-1);
        await Assert.That(closing.Count).IsEqualTo(1);
        await Assert.That(TabStrip.HeaderOf(new Label())).IsEmpty();
        await Assert.That(TabStrip.IsClosable(new Label())).IsFalse();
    }

    /// <summary>Verifies a view that does not show its tabs gives the whole room to the open page, draws no strip and takes no keyboard.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HiddenTabs_LeaveTheRoomToThePage()
    {
        var tabs = Tabs();
        tabs.Padding = 0;
        tabs.Grow = 1;
        var column = new Column();
        column.Add(tabs);
        using var driver = new ElementDriver(column);
        var shown = tabs.SelectedPage!.Bounds.Y;
        tabs.ShowTabs = false;
        driver.Paint();
        var look = driver.Host.Look;

        await Assert.That(shown).IsEqualTo(tabs.Bounds.Y + TabStrip.Height(look));
        await Assert.That(tabs.SelectedPage.Bounds).IsEqualTo(tabs.Bounds);
        await Assert.That(TabStrip.HeightOf(look, tabs)).IsEqualTo(0);
        await Assert.That(ElementInput.IsFocusable(tabs)).IsFalse();
    }

    /// <summary>Verifies the keys of the strip: the arrows clamp, Home and End jump, Delete closes a closable page, others are refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Keys_TurnPagesAndClose()
    {
        var tabs = Tabs();
        var closing = new List<TabPage>();
        using var watch = tabs.CloseRequested.SubscribeSafe(closing.Add);

        var right = TabStrip.Key(tabs, Key.Right);
        var rightAgain = TabStrip.Key(tabs, Key.Right);
        var end = TabStrip.Key(tabs, Key.End);
        var left = TabStrip.Key(tabs, Key.Left);
        var home = TabStrip.Key(tabs, Key.Home);
        var delete = TabStrip.Key(tabs, Key.Delete);
        tabs.Choose(1);
        var deleteFixed = TabStrip.Key(tabs, Key.Delete);
        var other = TabStrip.Key(tabs, Key.A);

        await Assert.That(right).IsTrue();
        await Assert.That(rightAgain).IsTrue();
        await Assert.That(end).IsTrue();
        await Assert.That(left).IsTrue();
        await Assert.That(home).IsTrue();
        await Assert.That(delete).IsTrue();
        await Assert.That(deleteFixed).IsFalse();
        await Assert.That(other).IsFalse();
        await Assert.That(closing.Count).IsEqualTo(1);
        await Assert.That(static () => TabStrip.Key(null!, Key.A)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that cycling finds the tab view around or below an element, wraps, and does nothing with fewer than two pages.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Cycle_FindsTheViewAroundOrBelow()
    {
        var tabs = Tabs();
        var inner = tabs.Children[0];
        var column = new Column();
        column.Add(new Label { Text = "before" });
        column.Add(tabs);
        var lonely = new TabView();
        lonely.Add(new TabPage { Header = "Only" });
        var bare = new Column();
        bare.Add(new Label { Text = "x" });
        bare.Add(lonely);

        var below = TabStrip.Cycle(column, false);
        var around = TabStrip.Cycle(inner, true);
        var single = TabStrip.Cycle(bare, false);
        var label = TabStrip.Cycle(new Label(), false);

        await Assert.That(below).IsTrue();
        await Assert.That(around).IsTrue();
        await Assert.That(single).IsFalse();
        await Assert.That(label).IsFalse();
        await Assert.That(tabs.SelectedIndex).IsEqualTo(0);
        await Assert.That(static () => TabStrip.Cycle(null!, false)).Throws<ArgumentNullException>();
        await Assert.That(static () => TabStrip.TabAt(null!, null!, 0)).Throws<ArgumentNullException>();
    }

    /// <summary>Makes a tab view of a closable page and a fixed one.</summary>
    /// <returns>The tab view.</returns>
    private static TabView Tabs()
    {
        var tabs = new TabView();
        var first = new TabPage { Header = "First", IsClosable = true };
        first.Add(new Label { Text = "One" });
        var second = new TabPage { Header = "Second" };
        second.Add(new Label { Text = "Two" });
        tabs.Add(first);
        tabs.Add(second);
        tabs.Add(new Label { Text = "stray" });
        return tabs;
    }
}
