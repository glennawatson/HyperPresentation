// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks how a grid and a row of dialog buttons lay out their children, including hidden, fixed and short ones.</summary>
public sealed class GridLayoutTests
{
    /// <summary>Two columns.</summary>
    private const int Pair = 2;

    /// <summary>The width a child is given.</summary>
    private const int FixedWidth = 90;

    /// <summary>The height a child is given.</summary>
    private const int FixedHeight = 70;

    /// <summary>Verifies a grid places hidden, fixed and panel children, and a last row with fewer cells than columns.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Grid_PlacesEveryKindOfChild()
    {
        var grid = new Grid { Columns = Pair };
        var panel = new Column { Width = FixedWidth, Height = FixedHeight };
        var fill = new Column();
        fill.Add(new Label { Text = "inside" });
        var hidden = new Label { Text = "hidden", IsVisible = false };
        grid.Add(new Label { Text = "a" });
        grid.Add(new Button { Text = "Wide", Width = FixedWidth });
        grid.Add(panel);
        grid.Add(fill);
        grid.Add(hidden);
        grid.Add(new TextField());
        grid.Add(new Label { Text = "last" });
        var column = new Column();
        column.Add(grid);
        using var driver = new ElementDriver(column);

        driver.Layout();
        driver.Paint();

        await Assert.That(panel.Bounds.Height).IsGreaterThan(0);
        await Assert.That(fill.Bounds.Width).IsGreaterThan(0);
        await Assert.That(grid.Bounds.Height).IsGreaterThan(panel.Bounds.Height);
    }

    /// <summary>Verifies a row of dialog buttons gives buttons without a width the width of the widest, and keeps a width a button has.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DialogButtons_ShareTheWidestWidth()
    {
        var buttons = new DialogButtons();
        var short1 = new Button { Text = "OK" };
        var long1 = new Button { Text = "Save all changes" };
        var fixedWide = new Button { Text = "Fixed", Width = FixedWidth };
        var hidden = new Button { Text = "Hidden", IsVisible = false };
        buttons.Add(short1);
        buttons.Add(long1);
        buttons.Add(fixedWide);
        buttons.Add(hidden);
        var column = new Column();
        column.Add(buttons);
        using var driver = new ElementDriver(column);

        driver.Layout();

        await Assert.That(short1.Bounds.Width).IsEqualTo(long1.Bounds.Width);
        await Assert.That(fixedWide.Bounds.Width).IsEqualTo(FixedWidth);
    }

    /// <summary>Verifies a split view with no room for its panes ignores a drag.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SplitView_WithNoRoom_IgnoresDrags()
    {
        var split = new SplitView { Width = 1, Height = 1 };
        split.Add(new Label { Text = "one" });
        split.Add(new Label { Text = "two" });
        var column = new Column();
        column.Add(split);
        using var driver = new ElementDriver(column);
        var before = split.Position;

        ElementPanels.Drag(driver.Host.Look, split, 0, 0);

        await Assert.That(split.Position).IsEqualTo(before);
    }
}
