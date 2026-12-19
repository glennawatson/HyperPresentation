// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;
using static HyperPresentation.Controls.Tests.HostInput;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks a tab view: one page at a time, a steady size, and pages turned by pointer and keyboard.</summary>
public sealed class TabViewTests
{
    /// <summary>The viewport's side.</summary>
    private const int Side = 500;

    /// <summary>Verifies that only the open page is placed, and the view's size does not change when the page does.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OnlyTheOpenPageIsPlaced()
    {
        using var frame = new CpuFrame(Side, Side);
        var parts = Tabs();
        using var host = Host(frame, parts.Column);
        var height = parts.Tabs.Bounds.Height;

        var firstShown = parts.First.Bounds.Width > 0;
        var secondShown = parts.Second.Bounds.Width > 0;
        parts.Tabs.SelectedIndex = 1;
        _ = ElementLayout.Update(host);

        await Assert.That(firstShown).IsTrue();
        await Assert.That(secondShown).IsFalse();
        await Assert.That(parts.Second.Bounds.Width).IsGreaterThan(0);
        await Assert.That(parts.Tabs.Bounds.Height).IsEqualTo(height);
    }

    /// <summary>Verifies that a click on a tab opens its page and signals it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ClickOnATab_OpensItsPage()
    {
        using var frame = new CpuFrame(Side, Side);
        var parts = Tabs();
        using var host = Host(frame, parts.Column);
        var opened = new List<int>();
        using var watch = parts.Tabs.SelectedIndexChanged.SubscribeSafe(opened.Add);
        var tab = TabStrip.TabBounds(host.Look, parts.Tabs, 1);
        var x = (int)(tab.X + (tab.Width / (1 + 1)));
        var y = (int)(tab.Y + (tab.Height / (1 + 1)));

        _ = ElementInput.Handle(host, new(WindowEventKind.PointerDown, x, y, (uint)PointerButtons.Left, 0));
        _ = ElementInput.Handle(host, new(WindowEventKind.PointerUp, x, y, (uint)PointerButtons.Left, 0));

        await Assert.That(parts.Tabs.SelectedIndex).IsEqualTo(1);
        await Assert.That(opened).IsEquivalentTo([1]);
        await Assert.That(host.Focused).IsEqualTo(parts.Tabs);
    }

    /// <summary>Verifies that Tab goes from the strip into the open page only, and Control+Tab turns pages from inside one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Keyboard_MovesIntoTheOpenPageAndTurnsPages()
    {
        using var frame = new CpuFrame(Side, Side);
        var parts = Tabs();
        using var host = Host(frame, parts.Column);

        _ = Press(host, Key.Tab, KeyModifiers.None);
        var strip = host.Focused;
        _ = Press(host, Key.Tab, KeyModifiers.None);
        var inPage = host.Focused;
        _ = Press(host, Key.Tab, KeyModifiers.Control);
        var turned = parts.Tabs.SelectedIndex;
        _ = Press(host, Key.Tab, KeyModifiers.Control | KeyModifiers.Shift);

        await Assert.That(strip).IsEqualTo(parts.Tabs);
        await Assert.That(inPage).IsEqualTo(parts.FirstField);
        await Assert.That(turned).IsEqualTo(1);
        await Assert.That(parts.Tabs.SelectedIndex).IsEqualTo(0);
    }

    /// <summary>Verifies that the arrows on the strip open the page beside the open one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Arrows_OnTheStripTurnPages()
    {
        using var frame = new CpuFrame(Side, Side);
        var parts = Tabs();
        using var host = Host(frame, parts.Column);
        host.Focus(parts.Tabs);

        _ = Press(host, Key.Right, KeyModifiers.None);
        var right = parts.Tabs.SelectedIndex;
        _ = Press(host, Key.Right, KeyModifiers.None);
        _ = Press(host, Key.Home, KeyModifiers.None);

        await Assert.That(right).IsEqualTo(1);
        await Assert.That(parts.Tabs.SelectedIndex).IsEqualTo(0);
    }

    /// <summary>Verifies that a hidden page has no tab: the strip closes up, the pointer finds the next tab there, and the keys step over it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HiddenPage_HasNoTab()
    {
        using var frame = new CpuFrame(Side, Side);
        var parts = Tabs();
        var third = new TabPage { Header = "More" };
        parts.Tabs.Add(third);
        using var host = Host(frame, parts.Column);
        host.Focus(parts.Tabs);
        parts.Second.IsVisible = false;
        _ = ElementLayout.Update(host);
        var hidden = TabStrip.TabBounds(host.Look, parts.Tabs, 1);
        var after = TabStrip.TabBounds(host.Look, parts.Tabs, 1 + 1);
        var under = TabStrip.TabAt(host.Look, parts.Tabs, after.X + 1);

        _ = Press(host, Key.Right, KeyModifiers.None);
        var right = parts.Tabs.SelectedIndex;
        _ = Press(host, Key.Right, KeyModifiers.None);
        var stopped = parts.Tabs.SelectedIndex;
        _ = Press(host, Key.Tab, KeyModifiers.Control);
        var wrapped = parts.Tabs.SelectedIndex;
        _ = Press(host, Key.Tab, KeyModifiers.Control | KeyModifiers.Shift);
        var back = parts.Tabs.SelectedIndex;
        _ = Press(host, Key.Left, KeyModifiers.None);
        var left = parts.Tabs.SelectedIndex;
        _ = Press(host, Key.End, KeyModifiers.None);

        await Assert.That(hidden.Width).IsEqualTo(0);
        await Assert.That(under).IsEqualTo(1 + 1);
        await Assert.That(right).IsEqualTo(1 + 1);
        await Assert.That(stopped).IsEqualTo(1 + 1);
        await Assert.That(wrapped).IsEqualTo(0);
        await Assert.That(back).IsEqualTo(1 + 1);
        await Assert.That(left).IsEqualTo(0);
        await Assert.That(parts.Tabs.SelectedIndex).IsEqualTo(1 + 1);
    }

    /// <summary>Builds a tab view of two pages in a column.</summary>
    /// <returns>The parts.</returns>
    private static TabParts Tabs()
    {
        var first = new TabPage { Header = "General" };
        var firstField = new TextField { Placeholder = "Name" };
        first.Add(firstField);
        var second = new TabPage { Header = "Reading" };
        second.Add(new CheckBox { Text = "Dark colours" });
        second.Add(new CheckBox { Text = "Reduce motion" });
        second.Add(new Slider());
        var tabs = new TabView();
        tabs.Add(first);
        tabs.Add(second);
        var column = new Column();
        column.Add(tabs);
        return new(column, tabs, first, second, firstField);
    }

    /// <summary>Makes a host over a tree and lays it out.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="content">The tree.</param>
    /// <returns>The host.</returns>
    private static ElementHost Host(CpuFrame frame, IElement content) => HostInput.Laid(frame, content, Side, Side);
}
