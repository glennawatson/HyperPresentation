// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks how element trees are measured, placed and drawn.</summary>
public sealed class ElementLayoutTests
{
    /// <summary>The viewport's width.</summary>
    private const int ViewWidth = 500;

    /// <summary>The viewport's height.</summary>
    private const int ViewHeight = 400;

    /// <summary>The height a view asks for of its own.</summary>
    private const int SizedHeight = 50;

    /// <summary>The buttons in a bar, more than fit across the viewport.</summary>
    private const int WrappedButtons = 8;

    /// <summary>Verifies that a column stretches a field across and keeps a button at its own width.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Column_StretchesFieldsAndKeepsButtons()
    {
        using var frame = new CpuFrame(ViewWidth, ViewHeight);
        var field = new TextField();
        var button = new Button { Text = "Go" };
        var column = new Column();
        column.Add(field);
        column.Add(button);
        using var host = Laid(frame, column);

        await Assert.That(field.Bounds.Width).IsEqualTo(ViewWidth);
        await Assert.That(button.Bounds.Width).IsEqualTo(host.Look.Metrics.ButtonMinWidth);
        await Assert.That(button.Bounds.Y).IsEqualTo(field.Bounds.Bottom + host.Look.Metrics.Spacing);
    }

    /// <summary>Verifies that a row shares its spare width by grow weights and that a hidden child takes no room.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Row_SharesSpareRoomByGrow()
    {
        using var frame = new CpuFrame(ViewWidth, ViewHeight);
        var one = new Button { Text = "A", Grow = 1 };
        var hidden = new Button { Text = "Hidden", IsVisible = false };
        var three = new Button { Text = "B", Grow = 1 + 1 };
        var row = new Row();
        row.Add(one);
        row.Add(hidden);
        row.Add(three);
        using var host = Laid(frame, row);

        var spare = ViewWidth - one.ElementState.Desired.Width - three.ElementState.Desired.Width - host.Look.Metrics.Spacing;
        await Assert.That(three.Bounds.Width - three.ElementState.Desired.Width).IsEqualTo(Math.Round(spare * (1 + 1) / (1 + 1 + 1))).Within(1);
        await Assert.That(three.Bounds.X).IsEqualTo(one.Bounds.Right + host.Look.Metrics.Spacing).Within(1);
        await Assert.That(hidden.Bounds.Width).IsEqualTo(0);
    }

    /// <summary>Verifies that views of an area fill a row's height, while a button and a view with a height of its own keep theirs.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Row_StretchesAreaViewsDown()
    {
        using var frame = new CpuFrame(ViewWidth, ViewHeight);
        var list = new ListView { Items = ["One"] };
        var tree = new TreeView();
        var canvas = new Canvas();
        var sheets = new SheetView { Grow = 1 };
        var sized = new ListView { Height = SizedHeight };
        var button = new Button { Text = "Go" };
        var row = new Row();
        row.Add(list);
        row.Add(tree);
        row.Add(canvas);
        row.Add(sheets);
        row.Add(sized);
        row.Add(button);
        using var host = Laid(frame, row);

        await Assert.That(list.Bounds.Height).IsEqualTo(ViewHeight);
        await Assert.That(tree.Bounds.Height).IsEqualTo(ViewHeight);
        await Assert.That(canvas.Bounds.Height).IsEqualTo(ViewHeight);
        await Assert.That(sheets.Bounds.Height).IsEqualTo(ViewHeight);
        await Assert.That(sized.Bounds.Height).IsEqualTo(SizedHeight);
        await Assert.That(button.Bounds.Height).IsEqualTo(button.ElementState.Desired.Height);
    }

    /// <summary>Verifies that a tab view measures its pages within its width, so a wrapping bar asks for every row it lays out.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TabView_MeasuresWrappingBarsWithinItsWidth()
    {
        using var frame = new CpuFrame(ViewWidth, ViewHeight);
        var bar = new ToolBar { Wrap = true };
        for (var i = 0; i < WrappedButtons; i++)
        {
            bar.Add(new Button { Text = "A wide button" });
        }

        var after = new Button { Text = "After" };
        var content = new Column();
        content.Add(bar);
        content.Add(after);
        var page = new TabPage { Header = "Page" };
        page.Add(content);
        var tabs = new TabView();
        tabs.Add(page);
        using var host = Laid(frame, tabs);

        var last = bar.Children[^1];
        await Assert.That(last.Bounds.Y).IsGreaterThan(bar.Children[0].Bounds.Y);
        await Assert.That(after.Bounds.Y).IsGreaterThanOrEqualTo(last.Bounds.Bottom);
    }

    /// <summary>Verifies that a group puts its children inside its frame, below its heading and the look's margin.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Group_InsetsItsChildren()
    {
        using var frame = new CpuFrame(ViewWidth, ViewHeight);
        var check = new CheckBox { Text = "Inside" };
        var group = new Group { Title = "Options" };
        group.Add(check);
        var column = new Column();
        column.Add(group);
        using var host = Laid(frame, column);

        var heading = ElementLayout.HeadingHeight(host.Look, group);
        await Assert.That(check.Bounds.X).IsEqualTo(host.Look.Metrics.Margin);
        await Assert.That(check.Bounds.Y).IsEqualTo(heading + host.Look.Metrics.Margin);
    }

    /// <summary>Verifies that the host signals once for many changes and again only after a frame is drawn.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Host_SignalsOncePerFrame()
    {
        using var frame = new CpuFrame(ViewWidth, ViewHeight);
        var label = new Label();
        var column = new Column();
        column.Add(label);
        using var host = Laid(frame, column);
        using (var pass = frame.Backend.BeginFrame())
        {
            ElementPainter.Paint(pass, host);
        }

        var signals = 0;
        using var subscription = host.Invalidated.SubscribeSafe(_ => signals++);
        label.Text = "One";
        label.Text = "Two";
        var beforeFrame = signals;
        using (var pass = frame.Backend.BeginFrame())
        {
            ElementPainter.Paint(pass, host);
        }

        label.Text = "Three";

        await Assert.That(beforeFrame).IsEqualTo(1);
        await Assert.That(signals).IsEqualTo(1 + 1);
        await Assert.That(host.NeedsLayout).IsTrue();
    }

    /// <summary>Verifies that a combo box's list opens above it when only that side has room, and a list too long for either side keeps inside the window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ListOf_OpensWhereThereIsRoom_InsideTheWindow()
    {
        const int many = 40;
        var combo = new ComboBox { Items = ["a", "b"] };
        var column = new Column();
        column.Add(new Spacer());
        column.Add(combo);
        using var driver = new ElementDriver(column, ViewWidth, ViewHeight);

        var above = ElementLayout.ListOf(driver.Host, combo);
        combo.Items = [.. Enumerable.Range(0, many).Select(static item => item.ToString(System.Globalization.CultureInfo.InvariantCulture))];
        var tall = ElementLayout.ListOf(driver.Host, combo);

        await Assert.That(above.Bottom).IsLessThanOrEqualTo(combo.Bounds.Y);
        await Assert.That(tall.Bottom).IsLessThanOrEqualTo(combo.Bounds.Y);
        await Assert.That(tall.Y).IsGreaterThanOrEqualTo(0);
    }

    /// <summary>Verifies that a popup with no element to open under sits at the top of the viewport.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Popup_WithoutAnAnchor_OpensAtTheTop()
    {
        var popup = new Label { Text = "Loose" };
        using var driver = new ElementDriver(new Column(), ViewWidth, ViewHeight);

        driver.Host.OpenPopup(popup);
        driver.Layout();

        await Assert.That(popup.Bounds.X).IsEqualTo(0);
        await Assert.That(popup.Bounds.Y).IsEqualTo(ElementLayout.ListGap(driver.Host.Look));
    }

    /// <summary>Makes a host over a tree and lays it out.</summary>
    /// <param name="frame">The frame whose backend the look draws with.</param>
    /// <param name="content">The tree.</param>
    /// <returns>The host.</returns>
    private static ElementHost Laid(CpuFrame frame, IElement content) => HostInput.Laid(frame, content, ViewWidth, ViewHeight);
}
