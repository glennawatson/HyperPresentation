// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Input;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that a window's bars read as one block: no gaps, one line, and flat buttons of every kind.</summary>
public sealed class ElementBarsTests
{
    /// <summary>The window's width.</summary>
    private const int Width = 400;

    /// <summary>The window's height.</summary>
    private const int Height = 300;

    /// <summary>Verifies bars stacked in a column touch each other and what follows, and the controls after them keep their spacing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task StackedBars_Touch()
    {
        var bars = Window();
        using var driver = new ElementDriver(bars.Root, Width, Height);

        await Assert.That(bars.Tools.Bounds.Y).IsEqualTo(bars.Menus.Bounds.Bottom);
        await Assert.That(bars.First.Bounds.Y).IsEqualTo(bars.Tools.Bounds.Bottom);
        await Assert.That(bars.Second.Bounds.Y - bars.First.Bounds.Bottom).IsEqualTo(driver.Host.Look.Metrics.Spacing);
        await Assert.That(bars.Status.Bounds.Y).IsEqualTo(bars.Second.Bounds.Bottom);
    }

    /// <summary>Verifies a column that asks for a spacing keeps it beside a bar.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AskedSpacing_IsKeptBesideABar()
    {
        const double Asked = 5;
        var bars = Window();
        bars.Root.Spacing = Asked;
        using var driver = new ElementDriver(bars.Root, Width, Height);

        await Assert.That(bars.Tools.Bounds.Y - bars.Menus.Bounds.Bottom).IsEqualTo(Asked);
    }

    /// <summary>Verifies only the last bar of a stack has a line, and a status bar's is along its top.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Line_IsOnlyWhereTheContentStarts()
    {
        var bars = Window();

        await Assert.That(ElementBars.EdgeOf(bars.Menus)).IsEqualTo(BarEdge.None);
        await Assert.That(ElementBars.EdgeOf(bars.Tools)).IsEqualTo(BarEdge.Bottom);
        await Assert.That(ElementBars.EdgeOf(bars.Status)).IsEqualTo(BarEdge.Top);

        bars.Tools.IsVisible = false;

        await Assert.That(ElementBars.EdgeOf(bars.Menus)).IsEqualTo(BarEdge.Bottom);
        await Assert.That(ElementBars.EdgeOf(new ToolBar())).IsEqualTo(BarEdge.Bottom);
    }

    /// <summary>Verifies push buttons and menu buttons are flat on a bar, even inside a row on it, and framed elsewhere.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Buttons_AreFlatOnlyOnABar()
    {
        var onBar = new Button { Text = "a" };
        var menuOnBar = new MenuButton { Text = "b" };
        var nested = new Button { Text = "c" };
        var row = new Row();
        row.Add(nested);
        var bar = new ToolBar();
        bar.Add(onBar);
        bar.Add(menuOnBar);
        bar.Add(row);
        var inForm = new Button { Text = "a" };
        var root = new Column();
        root.Add(bar);
        root.Add(inForm);
        using var driver = new ElementDriver(root, Width, Height);

        await Assert.That(IsFlat(driver, onBar) && IsFlat(driver, menuOnBar) && IsFlat(driver, nested)).IsTrue();
        await Assert.That(IsFlat(driver, inForm)).IsFalse();
        await Assert.That(onBar.Bounds.Width).IsLessThan(inForm.Bounds.Width);
    }

    /// <summary>Verifies a disabled flat button keeps no frame.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DisabledButton_StaysFlat()
    {
        var button = new Button { Text = "a", IsEnabled = false };
        var bar = new ToolBar();
        bar.Add(button);
        using var driver = new ElementDriver(bar, Width, Height);

        var colors = Shades.Button(driver.Host.Look, ElementPainter.StateOf(driver.Host, button));

        await Assert.That(colors.Fill).IsEqualTo(0U);
        await Assert.That(colors.Line).IsEqualTo(0);
    }

    /// <summary>Verifies a list that fills a pane has no frame of its own, and one in a form or a padded tab page has.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Views_AreFramelessOnlyInAPane()
    {
        var docked = new ListView { Items = ["a"] };
        var split = new SplitView();
        split.Add(docked);
        split.Add(new Column());
        var loose = new ListView { Items = ["a"] };
        var group = new Group();
        group.Add(loose);
        var root = new Column();
        root.Add(split);
        root.Add(group);

        await Assert.That(ElementBars.IsDocked(docked)).IsTrue();
        await Assert.That(ElementBars.IsDocked(loose)).IsFalse();
        await Assert.That(ElementBars.IsDocked(InTab(0))).IsTrue();
        await Assert.That(ElementBars.IsDocked(InTab(double.NaN))).IsFalse();
        await Assert.That(ElementBars.IsDocked(new TreeView())).IsFalse();
    }

    /// <summary>Verifies the button after the last tab asks for a page, follows the tabs, and lights under the pointer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AddButton_AsksForAPage()
    {
        var tabs = new TabView { CanAddTabs = true };
        tabs.Add(new TabPage { Header = "One" });
        using var driver = new ElementDriver(tabs, Width, Height);
        var asked = 0;
        using var watch = tabs.AddRequested.SubscribeSafe(_ => asked++);
        var look = driver.Host.Look;
        var add = TabStrip.AddBounds(look, tabs);
        var x = add.X + 1;
        var y = add.Y + 1;

        _ = driver.Move(x, y);
        var lit = tabs.IsAddHovered;
        _ = driver.Leave();
        var left = tabs.IsAddHovered;
        driver.ClickAt(x, y);
        tabs.CanAddTabs = false;
        driver.Paint();
        driver.ClickAt(x, y);
        tabs.RequestAdd();

        await Assert.That(add.X).IsEqualTo(TabStrip.TabBounds(look, tabs, 0).Right);
        await Assert.That(lit).IsTrue();
        await Assert.That(left).IsFalse();
        await Assert.That(asked).IsEqualTo(1);
        await Assert.That(TabStrip.AddBounds(look, tabs)).IsEqualTo(default);
    }

    /// <summary>Verifies a tab view with no padding gives its page the whole area under the strip.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnpaddedTabs_GiveThePageTheWholeArea()
    {
        var page = new TabPage { Header = "One" };
        var tabs = new TabView { Padding = 0, Grow = 1 };
        tabs.Add(page);
        var root = new Column();
        root.Add(tabs);
        using var driver = new ElementDriver(root, Width, Height);

        await Assert.That(page.Bounds.X).IsEqualTo(tabs.Bounds.X);
        await Assert.That(page.Bounds.Right).IsEqualTo(tabs.Bounds.Right);
        await Assert.That(page.Bounds.Bottom).IsEqualTo(tabs.Bounds.Bottom);
    }

    /// <summary>Verifies separators span their row of a wrapped bar, and one left at the end of a row is dropped.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WrappedSeparator_SpansItsRowOrIsLeftOut()
    {
        const int Narrow = 60;
        var first = new ToolButton { Text = "One" };
        var separator = new Separator();
        var second = new ToolButton { Text = "Two" };
        var bar = new ToolBar { Wrap = true };
        bar.Add(first);
        bar.Add(separator);
        bar.Add(second);
        var root = new Column();
        root.Add(bar);
        using var driver = new ElementDriver(root, Width, Height);
        var wide = separator.Bounds.Height;

        driver.Resize(Narrow, Height);

        await Assert.That(wide).IsEqualTo(first.Bounds.Height);
        await Assert.That(separator.Bounds).IsEqualTo(default);
        await Assert.That(second.Bounds.Y).IsGreaterThan(first.Bounds.Y);
        await Assert.That(second.Bounds.X).IsEqualTo(first.Bounds.X);
    }

    /// <summary>Verifies Alt pressed on its own underlines the access keys until it comes up, the pointer is pressed or the window is left.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AltAlone_ShowsAccessKeys()
    {
        Action<ElementHost>[] endings =
        [
            static host => ElementInput.KeyUp(host, new(Key.Other, KeyModifiers.None)),
            static host => ElementInput.PointerDown(host, new(0, 0, PointerButtons.None, KeyModifiers.None)),
            ElementInput.StateChanged,
        ];
        var bars = Window();
        using var driver = new ElementDriver(bars.Root, Width, Height);

        foreach (var ending in endings)
        {
            _ = ElementInput.KeyDown(driver.Host, new(Key.Other, KeyModifiers.Alt));
            var held = driver.Host.AccessKeysShown;
            ending(driver.Host);

            await Assert.That(held).IsTrue();
            await Assert.That(driver.Host.AccessKeysShown).IsFalse();
        }
    }

    /// <summary>Gets whether a button is drawn with no frame at rest.</summary>
    /// <param name="driver">The driver.</param>
    /// <param name="button">The button.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    private static bool IsFlat(ElementDriver driver, IElement button) => Shades.Has(ElementPainter.StateOf(driver.Host, button), ControlState.Flat);

    /// <summary>Puts a list on a page of a tab view.</summary>
    /// <param name="padding">The tab view's padding.</param>
    /// <returns>The list.</returns>
    private static ListView InTab(double padding)
    {
        var list = new ListView();
        var page = new TabPage();
        page.Add(list);
        var tabs = new TabView { Padding = padding };
        tabs.Add(page);
        return list;
    }

    /// <summary>Makes a window with a menu bar, a tool bar, two labels and a status bar.</summary>
    /// <returns>The parts.</returns>
    private static WindowParts Window()
    {
        var menus = new MenuBar();
        menus.Add(new MenuItem { Text = "_File" });
        var tools = new ToolBar();
        tools.Add(new ToolButton { Text = "Open" });
        var status = new StatusBar();
        status.Add(new Label { Text = "Ready" });
        var first = new Label { Text = "a" };
        var second = new Label { Text = "b" };
        var root = new Column();
        root.Add(menus);
        root.Add(tools);
        root.Add(first);
        root.Add(second);
        root.Add(status);
        return new(root, menus, tools, first, second, status);
    }

    /// <summary>The parts of a window.</summary>
    /// <param name="Root">The column that holds them.</param>
    /// <param name="Menus">The menu bar.</param>
    /// <param name="Tools">The tool bar.</param>
    /// <param name="First">The first label.</param>
    /// <param name="Second">The second label.</param>
    /// <param name="Status">The status bar.</param>
    private sealed record WindowParts(Column Root, MenuBar Menus, ToolBar Tools, Label First, Label Second, StatusBar Status);
}
