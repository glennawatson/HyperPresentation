// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that a switch view shows the one child asked for, and docks the bar of a task under the window's other bars.</summary>
public sealed class SwitchViewTests
{
    /// <summary>The side of the window.</summary>
    private const int Side = 300;

    /// <summary>The name of the first task.</summary>
    private const string Draw = "draw";

    /// <summary>The name of the second task.</summary>
    private const string Sign = "sign";

    /// <summary>Verifies only the named child has room, is drawn, takes the pointer and is reached by the keyboard.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Shown_ShowsOneChild()
    {
        var parts = Build();
        using var driver = new ElementDriver(parts.Root, Side, Side);
        parts.Tasks.Shown = Sign;
        driver.Paint();

        _ = ElementInput.MoveFocus(driver.Host, false);

        await Assert.That(parts.Tasks.ShownChild).IsSameReferenceAs(parts.Sign);
        await Assert.That(parts.Draw.Bounds).IsEqualTo(default);
        await Assert.That(parts.Sign.Bounds).IsEqualTo(parts.Tasks.Bounds);
        await Assert.That(ElementInput.HitTest(driver.Host, parts.Sign.Bounds.X + parts.Sign.Children[0].Bounds.X + 1, ElementDriver.MiddleY(parts.Sign))).IsSameReferenceAs(parts.Sign.Children[0]);
        await Assert.That(driver.Host.Focused).IsSameReferenceAs(parts.Sign.Children[0]);
    }

    /// <summary>Verifies no name, a name no child has, and a hidden child show nothing and take no room.</summary>
    /// <param name="shown">The name asked for.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("")]
    [Arguments("missing")]
    [Arguments("DRAW")]
    [Arguments(Draw)]
    public async Task NoChild_TakesNoRoom(string shown)
    {
        var parts = Build();
        parts.Draw.IsVisible = false;
        parts.Tasks.Shown = shown;
        using var driver = new ElementDriver(parts.Root, Side, Side);

        await Assert.That(parts.Tasks.ShownChild).IsNull();
        await Assert.That(parts.Tasks.Bounds.Height).IsEqualTo(0);
        await Assert.That(parts.Page.Bounds.Y).IsEqualTo(parts.Main.Bounds.Bottom);
        await Assert.That(ElementBars.EdgeOf(parts.Main)).IsEqualTo(BarEdge.Bottom);
    }

    /// <summary>Verifies the bar of a task stands against the main bar, and one line parts both from the page.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TaskBar_DocksUnderTheMainBar()
    {
        var parts = Build();
        parts.Tasks.Shown = Draw;
        using var driver = new ElementDriver(parts.Root, Side, Side);

        await Assert.That(parts.Draw.Bounds.Y).IsEqualTo(parts.Main.Bounds.Bottom);
        await Assert.That(parts.Page.Bounds.Y).IsEqualTo(parts.Draw.Bounds.Bottom);
        await Assert.That(ElementBars.EdgeOf(parts.Main)).IsEqualTo(BarEdge.None);
        await Assert.That(ElementBars.EdgeOf(parts.Draw)).IsEqualTo(BarEdge.Bottom);
    }

    /// <summary>Verifies a bar inside plain columns docks as one that stands in the window itself, and columns with nothing in them take no room or gap.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BarsInPlainColumns_Dock()
    {
        var main = Bar(Draw);
        var inner = new Column();
        var task = Bar(Sign);
        inner.Add(task);
        var slots = new Column();
        slots.Add(new Column());
        slots.Add(inner);
        slots.Add(new Column());
        var first = new Label { Text = Draw };
        var second = new Label { Text = Sign };
        var root = new Column();
        foreach (var child in (IElement[])[main, slots, first, new Column(), second])
        {
            root.Add(child);
        }

        using var driver = new ElementDriver(root, Side, Side);

        await Assert.That(task.Bounds.Y).IsEqualTo(main.Bounds.Bottom);
        await Assert.That(first.Bounds.Y).IsEqualTo(task.Bounds.Bottom);
        await Assert.That(second.Bounds.Y).IsEqualTo(first.Bounds.Bottom + driver.Host.Look.Metrics.Spacing);
        await Assert.That(ElementBars.EdgeOf(main)).IsEqualTo(BarEdge.None);
        await Assert.That(ElementBars.EdgeOf(task)).IsEqualTo(BarEdge.Bottom);

        task.IsVisible = false;
        driver.Layout();

        await Assert.That(ElementBars.EdgeOf(main)).IsEqualTo(BarEdge.Bottom);
        await Assert.That(first.Bounds.Y).IsEqualTo(main.Bounds.Bottom);
    }

    /// <summary>Builds a window with a main bar and the bars of two tasks.</summary>
    /// <returns>The parts.</returns>
    private static TaskParts Build()
    {
        var main = new ToolBar();
        main.Add(new Label { Text = "Main" });
        var tasks = new SwitchView();
        var draw = Bar(Draw);
        var sign = Bar(Sign);
        tasks.Add(draw);
        tasks.Add(sign);
        var page = new Label { Text = "Page" };
        var root = new Column();
        root.Add(main);
        root.Add(tasks);
        root.Add(page);
        return new(root, main, tasks, draw, sign, page);
    }

    /// <summary>Makes the bar of a task.</summary>
    /// <param name="name">The task's name.</param>
    /// <returns>The bar.</returns>
    private static ToolBar Bar(string name)
    {
        var bar = new ToolBar { Name = name };
        bar.Add(new ToolButton { Text = name });
        return bar;
    }

    /// <summary>A window with the bars of tasks.</summary>
    /// <param name="Root">The window's tree.</param>
    /// <param name="Main">The main bar.</param>
    /// <param name="Tasks">The switch between tasks.</param>
    /// <param name="Draw">The first task's bar.</param>
    /// <param name="Sign">The second task's bar.</param>
    /// <param name="Page">What is under the bars.</param>
    private sealed record TaskParts(Column Root, ToolBar Main, SwitchView Tasks, ToolBar Draw, ToolBar Sign, Label Page);
}
