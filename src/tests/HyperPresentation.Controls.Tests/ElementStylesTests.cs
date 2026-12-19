// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Theming;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that an element's named style draws it and what is in it in the app's colours, and leaves everything else alone.</summary>
public sealed class ElementStylesTests
{
    /// <summary>The side of the window.</summary>
    private const int Side = 200;

    /// <summary>The space from a panel's edge to a point with nothing on it.</summary>
    private const double Inside = 3;

    /// <summary>The style's name.</summary>
    private const string Warning = "warning";

    /// <summary>The style's background.</summary>
    private const uint Sand = 0xFFF4E3B2;

    /// <summary>The style's accent.</summary>
    private const uint Rust = 0xFFA04010;

    /// <summary>Verifies a styled panel is filled with the style's background, and the panel beside it is not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Panel_IsFilledWithItsStylesBackground()
    {
        var styled = Panel(Warning);
        var plain = Panel(string.Empty);
        var root = new Column();
        root.Add(styled);
        root.Add(plain);
        using var driver = Driver(root);

        driver.Paint();

        await Assert.That(Pixel(driver, styled)).IsEqualTo(Sand);
        await Assert.That(Pixel(driver, plain)).IsNotEqualTo(Sand);
    }

    /// <summary>Verifies the controls in a styled panel take its accent, and the window's look is as it was once the frame is drawn.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Children_TakeTheStylesAccent()
    {
        var bar = new ToolBar { Style = Warning };
        var button = new ToolButton { Text = "On", IsToggle = true, IsChecked = true };
        bar.Add(button);
        var root = new Column();
        root.Add(bar);
        using var driver = Driver(root);
        var look = driver.Host.Look;

        driver.Paint();

        await Assert.That(driver.Frame.Pixel((int)ElementDriver.MiddleX(button), (int)button.Bounds.Y)).IsEqualTo(Rust);
        await Assert.That(driver.Host.Look).IsSameReferenceAs(look);
    }

    /// <summary>Verifies a style the theme does not have changes nothing, and that setting one asks for a frame and moves nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnknownStyle_DrawsAsTheTheme()
    {
        var panel = Panel(string.Empty);
        var root = new Column();
        root.Add(panel);
        using var driver = Driver(root);
        driver.Paint();
        var before = Pixel(driver, panel);
        var bounds = panel.Bounds;

        panel.Style = "missing";
        var layout = driver.Host.NeedsLayout;
        driver.Paint();

        await Assert.That(Pixel(driver, panel)).IsEqualTo(before);
        await Assert.That(panel.Bounds).IsEqualTo(bounds);
        await Assert.That(layout).IsFalse();
    }

    /// <summary>Verifies the look made for a style is kept between frames, and made again when the window's look changes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Look_IsKeptUntilTheWindowsChanges()
    {
        var panel = Panel(Warning);
        using var driver = Driver(panel);

        driver.Paint();
        var first = panel.ElementState.StyledLook;
        driver.Paint();
        var second = panel.ElementState.StyledLook;
        driver.Host.Look = driver.Host.Look with { ReduceMotion = true };
        driver.Paint();

        await Assert.That(second).IsSameReferenceAs(first);
        await Assert.That(panel.ElementState.StyledLook).IsNotSameReferenceAs(first);
    }

    /// <summary>Makes a panel that holds a label.</summary>
    /// <param name="style">Its style.</param>
    /// <returns>The panel.</returns>
    private static Column Panel(string style)
    {
        var panel = new Column { Style = style, Padding = Side >> 1 >> 1 };
        panel.Add(new Label { Text = "x" });
        return panel;
    }

    /// <summary>Puts a tree in a window whose theme has the style.</summary>
    /// <param name="root">The tree.</param>
    /// <returns>The driver.</returns>
    private static ElementDriver Driver(IElement root)
    {
        var driver = new ElementDriver(root, Side, Side);
        var styles = ControlStyles.Of([new(Warning, new() { Background = Sand, Accent = Rust, Radius = 0 })]);
        driver.Host.Look = driver.Host.Look with { Palette = driver.Host.Look.Palette with { Styles = styles } };
        return driver;
    }

    /// <summary>Gets the colour just inside a panel's corner.</summary>
    /// <param name="driver">The driver.</param>
    /// <param name="panel">The panel.</param>
    /// <returns>The colour.</returns>
    private static uint Pixel(ElementDriver driver, Column panel) =>
        driver.Frame.Pixel((int)(panel.Bounds.X + Inside), (int)(panel.Bounds.Y + Inside));
}
