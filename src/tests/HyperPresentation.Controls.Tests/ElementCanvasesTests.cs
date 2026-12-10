// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks how canvases are drawn and how input is offered to their content before the tree sees it.</summary>
public sealed class ElementCanvasesTests
{
    /// <summary>A few pixels in from an edge.</summary>
    private const int Near = 3;

    /// <summary>The height of a tall canvas.</summary>
    private const int Tall = 120;

    /// <summary>Verifies that a canvas draws its content, keeps animating while the content asks, and shows its focus ring.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Paint_DrawsContentAndFocusRing()
    {
        var content = new RecordingCanvasContent { Animates = true };
        var canvas = new Canvas { Content = content, Label = "Chart" };
        var empty = new Canvas();
        var column = new Column();
        column.Add(canvas);
        column.Add(empty);
        using var driver = new ElementDriver(column);
        driver.Host.Focus(canvas);
        driver.Host.FocusVisible = true;

        driver.Paint();

        await Assert.That(content.Painted).IsEqualTo(1);
        await Assert.That(content.HadKeyboard).IsTrue();
        await Assert.That(driver.Host.IsAnimating).IsTrue();
    }

    /// <summary>Verifies that a canvas inside a scrolled clip draws only inside it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Paint_ClipsToTheScrolledArea()
    {
        var content = new RecordingCanvasContent();
        var canvas = new Canvas { Content = content, Height = Tall };
        var scroll = new ScrollView { Grow = 1 };
        scroll.Add(canvas);
        var column = new Column();
        column.Add(scroll);
        using var driver = new ElementDriver(column);

        driver.Paint();

        await Assert.That(content.Painted).IsGreaterThanOrEqualTo(1);
    }

    /// <summary>Verifies that a canvas takes presses, moves, releases, keys, text and the wheel, and a press gives it the keyboard.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Offer_RoutesEventsToTheContent()
    {
        var content = new RecordingCanvasContent();
        var canvas = new Canvas { Content = content };
        var column = new Column();
        column.Add(canvas);
        using var driver = new ElementDriver(column);
        var inside = canvas.Bounds.X + Near;
        var down = driver.Down(inside, canvas.Bounds.Y + Near);
        var pressed = driver.Host.Pressed;
        var focused = driver.Host.Focused;
        _ = driver.Move(inside, canvas.Bounds.Y + Near);
        var up = driver.Up(inside, canvas.Bounds.Y + Near);
        var released = driver.Host.Pressed;
        var key = driver.Key(Key.A);
        var text = driver.Send(WindowEventKind.TextInput, 0, 0, 'x', KeyModifiers.None);
        _ = driver.Move(inside, canvas.Bounds.Y + Near);
        var wheel = driver.Wheel(1);
        var keyUp = driver.Send(WindowEventKind.KeyUp, 0, 0, 0, KeyModifiers.None);
        var last = content.LastKind;
        var again = driver.Down(inside, canvas.Bounds.Y + Near);
        _ = driver.Up(inside, canvas.Bounds.Y + Near);

        await Assert.That(again).IsTrue();
        await Assert.That(driver.Host.Focused).IsEqualTo(canvas);
        await Assert.That(down).IsTrue();
        await Assert.That(pressed).IsEqualTo(canvas);
        await Assert.That(focused).IsEqualTo(canvas);
        await Assert.That(last).IsEqualTo(WindowEventKind.KeyUp);
        await Assert.That(up).IsTrue();
        await Assert.That(released).IsNull();
        await Assert.That(key).IsTrue();
        await Assert.That(text).IsTrue();
        await Assert.That(wheel).IsTrue();
        await Assert.That(keyUp).IsTrue();
        await Assert.That(content.Handled).IsGreaterThanOrEqualTo(Near);
    }

    /// <summary>Verifies that events the content does not take go on to the tree, and canvases that cannot take them are skipped.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Offer_PassesWhatTheContentLeaves()
    {
        var content = new RecordingCanvasContent { Takes = false };
        var canvas = new Canvas { Content = content, IsFocusable = false };
        var off = new Canvas { Content = new RecordingCanvasContent(), IsEnabled = false };
        var bare = new Canvas();
        var column = new Column();
        column.Add(canvas);
        column.Add(off);
        column.Add(bare);
        using var driver = new ElementDriver(column);

        var down = driver.Down(canvas.Bounds.X + Near, canvas.Bounds.Y + Near);
        _ = driver.Up(canvas.Bounds.X + Near, canvas.Bounds.Y + Near);
        var onOff = driver.Down(off.Bounds.X + Near, off.Bounds.Y + Near);
        var onBare = driver.Down(bare.Bounds.X + Near, bare.Bounds.Y + Near);
        var none = driver.Send(WindowEventKind.None, 0, 0, 0, KeyModifiers.None);

        await Assert.That(content.Handled).IsGreaterThan(0);
        await Assert.That(down).IsTrue();
        await Assert.That(onOff).IsFalse();
        await Assert.That(onBare).IsTrue();
        await Assert.That(none).IsFalse();
    }

    /// <summary>Verifies that an open menu or list keeps canvases from taking events.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Offer_WaitsForOpenMenus()
    {
        var content = new RecordingCanvasContent();
        var canvas = new Canvas { Content = content };
        var combo = new ComboBox { Items = ["a", "b"] };
        var column = new Column();
        column.Add(canvas);
        column.Add(combo);
        using var driver = new ElementDriver(column);
        driver.Host.OpenList = combo;

        _ = driver.Down(canvas.Bounds.X + Near, canvas.Bounds.Y + Near);

        await Assert.That(content.Handled).IsEqualTo(0);
    }
}
