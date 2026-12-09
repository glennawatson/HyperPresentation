// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks expanders, grids and split views.</summary>
public sealed class PanelElementsTests
{
    /// <summary>The viewport's width.</summary>
    private const int Width = 640;

    /// <summary>The viewport's height.</summary>
    private const int Height = 400;

    /// <summary>Where a split view's divider is dragged to across the window.</summary>
    private const int DragTo = 160;

    /// <summary>How far the divider may sit from the pointer: half its grab area and rounding.</summary>
    private const double Slack = 8;

    /// <summary>Verifies that an expander opens and closes from its heading and the keyboard, and signals each change.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Expander_OpensFromHeadingAndKeys()
    {
        using var window = new FakeWindow(Width, Height);
        var expander = new Expander { Header = "More" };
        var inside = new Button { Text = "Inside" };
        expander.Add(inside);
        using var ui = Open(window, expander);
        var changes = new List<bool>();
        using var watch = expander.ExpandedChanged.SubscribeSafe(changes.Add);
        var closedHeight = expander.Bounds.Height;

        Click(window, ExpanderPainter.HeaderBounds(ui.Host.Look, expander.Bounds));
        Draw(window);
        var openHeight = expander.Bounds.Height;
        var insideShown = inside.Bounds.Height > 0;
        Press(window, Key.Left, KeyModifiers.None);
        Press(window, Key.Left, KeyModifiers.None);
        Press(window, Key.Space, KeyModifiers.None);

        await Assert.That(insideShown).IsTrue();
        await Assert.That(openHeight).IsGreaterThan(closedHeight);
        await Assert.That(changes).IsEquivalentTo([true, false, true]);
    }

    /// <summary>Verifies that Tab passes over the controls in a closed expander and reaches them once it is open.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Expander_HidesClosedControlsFromTab()
    {
        using var window = new FakeWindow(Width, Height);
        var expander = new Expander { Header = "More" };
        var inside = new Button { Text = "Inside" };
        var after = new Button { Text = "After" };
        expander.Add(inside);
        var column = new Column();
        column.Add(expander);
        column.Add(after);
        using var ui = Open(window, column);

        ui.Host.Focus(expander);
        _ = ElementInput.MoveFocus(ui.Host, false);
        var closedNext = ui.Host.Focused;
        expander.IsExpanded = true;
        Draw(window);
        ui.Host.Focus(expander);
        _ = ElementInput.MoveFocus(ui.Host, false);

        await Assert.That(closedNext).IsEqualTo(after);
        await Assert.That(ui.Host.Focused).IsEqualTo(inside);
    }

    /// <summary>Verifies that a grid lines its columns up and gives the last one the room left.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Grid_LinesUpColumns()
    {
        using var window = new FakeWindow(Width, Height);
        var grid = new Grid();
        var shortLabel = new Label { Text = "Name" };
        var nameField = new TextField();
        var longLabel = new Label { Text = "A much longer label" };
        var check = new CheckBox { Text = "On" };
        grid.Add(shortLabel);
        grid.Add(nameField);
        grid.Add(longLabel);
        grid.Add(check);
        using var ui = Open(window, grid);

        await Assert.That(nameField.Bounds.X).IsEqualTo(check.Bounds.X);
        await Assert.That(nameField.Bounds.X).IsGreaterThan(longLabel.Bounds.Right);
        await Assert.That(nameField.Bounds.Right).IsEqualTo(grid.Bounds.Right);
        await Assert.That(check.Bounds.Y).IsGreaterThanOrEqualTo(nameField.Bounds.Bottom);
        await Assert.That(check.Bounds.Width).IsLessThan(nameField.Bounds.Width);
    }

    /// <summary>Verifies that a split view's divider follows a drag and the arrows, and signals.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SplitView_MovesByDragAndKeys()
    {
        using var window = new FakeWindow(Width, Height);
        var split = new SplitView { Grow = 1 };
        var first = new Column();
        var second = new Column();
        split.Add(first);
        split.Add(second);
        using var ui = Open(window, split);
        var moves = new List<double>();
        using var watch = split.PositionChanged.SubscribeSafe(moves.Add);
        var middle = split.Divider;

        var y = (int)(middle.Y + (middle.Height / (1 + 1)));
        window.Raise(new(WindowEventKind.PointerDown, (int)middle.X + 1, y, (uint)PointerButtons.Left, 0));
        window.Raise(new(WindowEventKind.PointerMoved, DragTo, y, (uint)PointerButtons.Left, 0));
        window.Raise(new(WindowEventKind.PointerUp, DragTo, y, (uint)PointerButtons.Left, 0));
        Draw(window);
        var dragged = first.Bounds.Width;
        var draggedTo = split.Divider.X;
        Press(window, Key.Right, KeyModifiers.None);
        Draw(window);

        await Assert.That(middle.X).IsGreaterThan(DragTo);
        await Assert.That(Math.Abs(draggedTo - DragTo)).IsLessThan(Slack);
        await Assert.That(dragged).IsLessThan(second.Bounds.Width);
        await Assert.That(moves.Count).IsEqualTo(1 + 1);
        await Assert.That(moves[1]).IsGreaterThan(moves[0]);
        await Assert.That(first.Bounds.Width).IsGreaterThan(dragged);
    }

    /// <summary>Verifies that a stacked split view keeps each pane at least a button wide however far the divider goes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SplitView_KeepsPanesOpen()
    {
        using var window = new FakeWindow(Width, Height);
        var split = new SplitView { Grow = 1, IsStacked = true };
        var first = new Column();
        var second = new Column();
        split.Add(first);
        split.Add(second);
        using var ui = Open(window, split);
        ui.Host.Focus(split);

        Press(window, Key.End, KeyModifiers.None);
        Draw(window);

        await Assert.That(split.Position).IsEqualTo(1);
        await Assert.That(second.Bounds.Height).IsGreaterThanOrEqualTo(ui.Host.Look.Metrics.ButtonMinWidth);
        await Assert.That(first.Bounds.Width).IsEqualTo(split.Bounds.Width);
    }

    /// <summary>Verifies that a window short of room takes it from its growing view, so the bars at its edges stay in it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ShortWindow_ShrinksTheGrowingView()
    {
        using var window = new FakeWindow(Width, Height >> 1);
        var bar = new ToolBar();
        bar.Add(new ToolButton { Text = "Tool" });
        var list = new ListView { Items = ["One", "Two"], VisibleRows = Height, Grow = 1 };
        var status = new StatusBar();
        status.Add(new Label { Text = "Ready" });
        var column = new Column { Spacing = 0 };
        column.Add(bar);
        column.Add(list);
        column.Add(status);
        var ui = Hosting.UiWindow.Attach(window, column, new("Short", 0, 0));
        using (ui)
        {
            Draw(window);

            await Assert.That(status.Bounds.Bottom).IsEqualTo(Height >> 1);
            await Assert.That(list.Bounds.Height).IsLessThan(list.Desired.Height);
            await Assert.That(list.Bounds.Y).IsEqualTo(bar.Bounds.Bottom);
        }
    }

    /// <summary>Draws the panels in the soft light scheme.</summary>
    /// <param name="cancellationToken">Cancels saving the picture.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Gallery_DrawsPanels(CancellationToken cancellationToken)
    {
        using var frame = new CpuFrame(Width + Width, Height + Height);
        using var host = await ElementsGallery.DrawAsync(frame, Theming.SoftPalettes.Light, "elements-panels.png", ElementsGallery.BuildPanels(), cancellationToken);
        var split = (SplitView)((Column)host.Content).Children[0];

        await Assert.That(split.Divider.Width).IsGreaterThan(0);
        await Assert.That(split.Bounds.Bottom).IsEqualTo(Height + Height);
    }

    /// <summary>Draws the navigation, feedback and display parts in the soft light scheme, every one given room.</summary>
    /// <param name="cancellationToken">Cancels saving the picture.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Gallery_DrawsExtras(CancellationToken cancellationToken)
    {
        using var frame = new CpuFrame(Width + Width, Height + Height + Height);
        using var host = await ElementsGallery.DrawAsync(frame, Theming.SoftPalettes.Light, "elements-extras.png", ElementsGallery.BuildExtras(), cancellationToken);
        var children = ((Column)host.Content).Children;

        foreach (var child in children)
        {
            await Assert.That(child.Bounds.Height).IsGreaterThan(0);
        }
    }

    /// <summary>Opens a window on one element in a column.</summary>
    /// <param name="window">The window.</param>
    /// <param name="element">The element.</param>
    /// <returns>The running window.</returns>
    private static Hosting.UiWindow Open(FakeWindow window, Element element)
    {
        var column = new Column();
        column.Add(element);
        var ui = Hosting.UiWindow.Attach(window, column, new("Panels", 0, 0));
        Draw(window);
        return ui;
    }

    /// <summary>Asks the window to draw, which lays the tree out again.</summary>
    /// <param name="window">The window.</param>
    private static void Draw(FakeWindow window) => window.Raise(new(WindowEventKind.Exposed, 0, 0, 0, 0));

    /// <summary>Clicks the middle of a box.</summary>
    /// <param name="window">The window.</param>
    /// <param name="bounds">The box.</param>
    private static void Click(FakeWindow window, in LayoutRect bounds)
    {
        var x = (int)(bounds.X + (bounds.Width / (1 + 1)));
        var y = (int)(bounds.Y + (bounds.Height / (1 + 1)));
        window.Raise(new(WindowEventKind.PointerDown, x, y, (uint)PointerButtons.Left, 0));
        window.Raise(new(WindowEventKind.PointerUp, x, y, (uint)PointerButtons.Left, 0));
    }

    /// <summary>Presses a key.</summary>
    /// <param name="window">The window.</param>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers.</param>
    private static void Press(FakeWindow window, Key key, KeyModifiers held) =>
        window.Raise(new(WindowEventKind.KeyDown, 0, 0, (uint)key, (uint)held));
}
