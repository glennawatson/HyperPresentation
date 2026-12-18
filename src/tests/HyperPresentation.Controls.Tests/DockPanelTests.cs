// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks a dock panel puts its children around its edges, and a uniform grid makes its cells one size.</summary>
public sealed class DockPanelTests
{
    /// <summary>The frame's width.</summary>
    private const int Width = 640;

    /// <summary>The frame's height.</summary>
    private const int Height = 480;

    /// <summary>The side pane's label.</summary>
    private const string Pages = "Pages";

    /// <summary>The columns of the uniform grid.</summary>
    private const int Three = 3;

    /// <summary>The most children a property case docks.</summary>
    private const int MostChildren = 12;

    /// <summary>The largest side a property case gives a child or the panel.</summary>
    private const int LargestSide = 900;

    /// <summary>Checks each docked child keeps to its edge of the room left and the others share the middle from top to bottom.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dock_PlacesEachSideAroundTheMiddle()
    {
        var top = new Label { Text = "Tool bar", Dock = DockSide.Top };
        var bottom = new Label { Text = "Status", Dock = DockSide.Bottom };
        var left = new Button { Text = Pages, Dock = DockSide.Left };
        var right = new Button { Text = "Notes", Dock = DockSide.Right };
        var hidden = new Label { Text = "Hidden", Dock = DockSide.Top, IsVisible = false };
        var first = new Column();
        var second = new Column();
        using var panel = new DockPanel();
        panel.Add(top);
        panel.Add(hidden);
        panel.Add(first);
        panel.Add(bottom);
        panel.Add(left);
        panel.Add(second);
        panel.Add(right);
        using var driver = new ElementDriver(panel, Width, Height);

        driver.Layout();
        var content = ElementLayout.ContentOf(driver.Host.Look, panel, panel.Bounds);

        await Assert.That(top.Bounds.Y).IsEqualTo(content.Y);
        await Assert.That(top.Bounds.Width).IsEqualTo(content.Width);
        await Assert.That(bottom.Bounds.Bottom).IsEqualTo(content.Bottom);
        await Assert.That(left.Bounds.X).IsEqualTo(content.X);
        await Assert.That(left.Bounds.Y).IsGreaterThan(top.Bounds.Bottom);
        await Assert.That(left.Bounds.Bottom).IsLessThan(bottom.Bounds.Y);
        await Assert.That(right.Bounds.Right).IsEqualTo(content.Right);
        await Assert.That(first.Bounds.X).IsGreaterThan(left.Bounds.Right);
        await Assert.That(first.Bounds.Right).IsLessThan(right.Bounds.X);
        await Assert.That(second.Bounds.Y).IsGreaterThan(first.Bounds.Bottom);
        await Assert.That(Math.Abs(second.Bounds.Height - first.Bounds.Height)).IsLessThanOrEqualTo(1);
        await Assert.That(hidden.Bounds).IsEqualTo(default(LayoutRect));
    }

    /// <summary>Checks a dock panel asks for room for its edges around the widest and tallest of its middle.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Measure_AddsTheEdgesToTheMiddle()
    {
        var top = new Label { Text = "A long tool bar across the top", Dock = DockSide.Top };
        var left = new Button { Text = Pages, Dock = DockSide.Left };
        var middle = new Button { Text = "Middle" };
        var lower = new Button { Text = "Lower" };
        using var panel = new DockPanel();
        panel.Add(top);
        panel.Add(left);
        panel.Add(middle);
        panel.Add(lower);
        using var empty = new DockPanel();
        using var driver = new ElementDriver(panel, Width, Height);
        var look = driver.Host.Look;

        var size = ElementDocking.Measure(look, panel);
        var none = ElementDocking.Measure(look, empty);

        await Assert.That(size.Width).IsGreaterThanOrEqualTo(top.ElementState.Desired.Width);
        await Assert.That(size.Width).IsGreaterThan(left.ElementState.Desired.Width + middle.ElementState.Desired.Width);
        await Assert.That(size.Height).IsGreaterThan(top.ElementState.Desired.Height + middle.ElementState.Desired.Height + lower.ElementState.Desired.Height);
        await Assert.That(none.Width).IsEqualTo(none.Height);
    }

    /// <summary>Checks a uniform grid gives every cell the widest child's width and the tallest child's height, and shares room left evenly.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UniformGrid_MakesEveryCellOneSize()
    {
        var grid = new Grid { Columns = Three, IsUniform = true };
        var buttons = new Button[Three + 1];
        for (var i = 0; i < buttons.Length; i++)
        {
            buttons[i] = new Button { Text = new('W', (i * Three) + 1) };
            grid.Add(buttons[i]);
        }

        grid.Add(new Label { Text = "Hidden", IsVisible = false });
        var small = new Button { Text = "Small", Width = 1 + 1, Height = 1 + 1 };
        grid.Add(small);
        var empty = new Grid { IsUniform = true };
        using var column = new Column();
        column.Add(grid);
        column.Add(empty);
        using var driver = new ElementDriver(column, Width, Height);

        driver.Layout();
        double[] widths = [.. buttons.Select(static button => button.Bounds.Width).Distinct()];
        double[] heights = [.. buttons.Select(static button => button.Bounds.Height).Distinct()];

        await Assert.That(widths.Length).IsEqualTo(1);
        await Assert.That(heights.Length).IsEqualTo(1);
        await Assert.That(buttons[Three].Bounds.Y).IsGreaterThan(buttons[0].Bounds.Bottom);
        await Assert.That(buttons[Three].Bounds.X).IsEqualTo(buttons[0].Bounds.X);
        await Assert.That(buttons[Three - 1].Bounds.Right).IsLessThanOrEqualTo(grid.Bounds.Right);
        await Assert.That(widths[0] * Three).IsGreaterThan(grid.Bounds.Width * Three / (Three + 1));
        await Assert.That(empty.Bounds.Height).IsGreaterThanOrEqualTo(0);
        await Assert.That(small.Bounds.Width).IsEqualTo(1 + 1);
        await Assert.That(small.Bounds.Height).IsEqualTo(1 + 1);
    }

    /// <summary>Draws a dock panel holding a uniform grid, a masked field and a shortcut field into the gallery for review.</summary>
    /// <param name="cancellationToken">The test's cancellation.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Gallery_DrawsDockedLayout(CancellationToken cancellationToken)
    {
        using var frame = new CpuFrame(Width, Height);
        using var root = new DockPanel();
        using var bar = new Row { Dock = DockSide.Top };
        bar.Add(new Button { Text = "Open" });
        bar.Add(new Button { Text = "Save" });
        root.Add(bar);
        root.Add(new Label { Text = "Ready", Dock = DockSide.Bottom });
        root.Add(new Label { Text = Pages, Dock = DockSide.Left });
        using var form = new Column();
        form.Add(new TextField { Mask = "(000) 000-0000", Text = "021234" });
        form.Add(new ShortcutField { Shortcut = new(Core.Input.Key.S, Core.Input.KeyModifiers.Control | Core.Input.KeyModifiers.Shift) });
        form.Add(new ShortcutField { Placeholder = "Press a shortcut" });
        var keys = new Grid { Columns = Three, IsUniform = true };
        for (var i = 1; i <= Three + Three; i++)
        {
            keys.Add(new Button { Text = i == Three ? "Longest" : i.ToString(System.Globalization.CultureInfo.InvariantCulture) });
        }

        form.Add(keys);
        root.Add(form);
        using var host = await ElementsGallery.DrawAsync(frame, Theming.SoftPalettes.Light, "elements-docked.png", root, cancellationToken);

        foreach (var child in root.Children)
        {
            await Assert.That(child.Bounds.Height).IsGreaterThan(0);
        }
    }

    /// <summary>Checks any children docked to any sides, in a panel of any size, are placed inside the panel with no negative size.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyDocks_StayInsideThePanel()
    {
        var child = Gen.Select(Gen.Enum<DockSide>(), Gen.Int[0, LargestSide], Gen.Int[0, LargestSide], Gen.Bool, static (side, width, height, shown) => new DockedChild(side, width, height, shown));
        Gen.Select(child.Array[0, MostChildren], Gen.Int[1, LargestSide], Gen.Int[1, LargestSide]).Sample(static (children, width, height) =>
        {
            using var panel = new DockPanel { Width = width, Height = height };
            foreach (var shape in children)
            {
                panel.Add(new Column { Dock = shape.Side, Width = shape.Width, Height = shape.Height, IsVisible = shape.Shown });
            }

            using var root = new Column();
            root.Add(panel);
            using var driver = new ElementDriver(root, LargestSide, LargestSide);
            driver.Layout();
            return panel.Children.All(element => Inside(element.Bounds, panel.Bounds));
        });
    }

    /// <summary>Gets whether a box is empty or inside another, with no negative size.</summary>
    /// <param name="box">The box.</param>
    /// <param name="outer">The box it must be in.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    private static bool Inside(in LayoutRect box, in LayoutRect outer) =>
        box == default || (box.Width >= 0 && box.Height >= 0 && box.X >= outer.X && box.Y >= outer.Y && box.Right <= outer.Right && box.Bottom <= outer.Bottom);

    /// <summary>One child of a property case.</summary>
    /// <param name="Side">Its edge.</param>
    /// <param name="Width">Its width.</param>
    /// <param name="Height">Its height.</param>
    /// <param name="Shown">Whether it is shown.</param>
    private sealed record DockedChild(DockSide Side, int Width, int Height, bool Shown);
}
