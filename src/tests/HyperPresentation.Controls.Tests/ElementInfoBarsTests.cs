// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Input;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks a notice with actions, and that one across a window is a flat band under the bars.</summary>
public sealed class ElementInfoBarsTests
{
    /// <summary>The width of the window.</summary>
    private const int Width = 500;

    /// <summary>The height of the window.</summary>
    private const int Height = 200;

    /// <summary>Verifies the actions stand at the end in order, before the close button, and take their own clicks.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Actions_StandBeforeTheCloseButton()
    {
        var info = new InfoBar { Message = "The file changed on disk." };
        var reload = new Button { Text = "Reload" };
        var ignore = new Button { Text = "Ignore" };
        info.Add(reload);
        info.Add(ignore);
        var root = new Column();
        root.Add(info);
        using var driver = new ElementDriver(root, Width, Height);
        var reloaded = 0;
        using var watch = reload.Clicked.SubscribeSafe(_ => reloaded++);
        var close = InfoBarPainter.CloseBounds(driver.Host.Look, info.Bounds);

        driver.Paint();
        driver.Click(reload);
        var stillShown = info.IsVisible;
        driver.ClickAt(close.X + 1, close.Y + 1);

        await Assert.That(ignore.Bounds.Right).IsEqualTo(close.X);
        await Assert.That(reload.Bounds.Right).IsLessThan(ignore.Bounds.X);
        await Assert.That(reloaded).IsEqualTo(1);
        await Assert.That(stillShown).IsTrue();
        await Assert.That(info.IsVisible).IsFalse();
    }

    /// <summary>Verifies the keyboard reaches a notice that can be closed, shows where it is, and closes it.</summary>
    /// <param name="key">The key.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(Key.Space)]
    [Arguments(Key.Enter)]
    [Arguments(Key.Escape)]
    public async Task Keyboard_ClosesTheNotice(Key key)
    {
        var root = new Column();
        root.Add(new InfoBar { Message = "fixed", IsClosable = false });
        var info = new InfoBar { Message = "saved" };
        root.Add(info);
        using var driver = new ElementDriver(root, Width, Height);
        var closed = 0;
        using var watch = info.Closed.SubscribeSafe(_ => closed++);
        var close = InfoBarPainter.CloseBounds(driver.Host.Look, info.Bounds);
        driver.Paint();
        var before = driver.Frame.Pixel((int)close.X + (int)(close.Width / (1 + 1)), (int)close.Y);
        _ = driver.Key(Key.Tab);
        driver.Paint();
        var after = driver.Frame.Pixel((int)close.X + (int)(close.Width / (1 + 1)), (int)close.Y);
        var reached = driver.Host.Focused;
        var ignored = driver.Key(Key.Home);
        _ = driver.Key(key);

        await Assert.That(reached).IsSameReferenceAs(info);
        await Assert.That(after).IsNotEqualTo(before);
        await Assert.That(ignored).IsFalse();
        await Assert.That(info.IsVisible).IsFalse();
        await Assert.That(closed).IsEqualTo(1);
    }

    /// <summary>Verifies a screen reader can close a notice that can be closed, and is offered nothing on one that cannot.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ScreenReader_ClosesTheNotice()
    {
        using var info = new InfoBar { Message = "saved" };
        using var kept = new InfoBar { Message = "fixed", IsClosable = false };

        await Assert.That(ElementKinds.Actions(info)).IsNotNull();
        await Assert.That(ElementKinds.Actions(kept)).IsNull();
        await Assert.That(ElementKinds.Act(kept)).IsFalse();
        await Assert.That(ElementKinds.Act(info)).IsTrue();
        await Assert.That(info.IsVisible).IsFalse();
    }

    /// <summary>Verifies a notice with no close button puts its actions against its padding, and hidden ones keep no room.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HiddenActions_KeepNoRoom()
    {
        var info = new InfoBar { Message = "a", IsClosable = false };
        var shown = new Button { Text = "Open" };
        info.Add(shown);
        info.Add(new Button { Text = "Later", IsVisible = false });
        using var driver = new ElementDriver(info, Width, Height);
        var look = driver.Host.Look;

        await Assert.That(shown.Bounds.Right).IsEqualTo(info.Bounds.Right - look.Metrics.Padding);
        await Assert.That(ElementInfoBars.FaceOf(look, info).Actions).IsEqualTo(shown.Bounds.Width + look.Metrics.Spacing);

        shown.IsVisible = false;
        driver.Layout();

        await Assert.That(ElementInfoBars.FaceOf(look, info).Actions).IsEqualTo(0);
    }

    /// <summary>Verifies a notice in an unpadded column is a band against the bar over it, with the tone's line along its foot.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AcrossTheWindow_IsABand()
    {
        var bar = new ToolBar();
        bar.Add(new ToolButton { Text = "Open" });
        var info = new InfoBar { Message = "a", Kind = InfoKind.Warning };
        var root = new Column();
        root.Add(bar);
        root.Add(info);
        using var driver = new ElementDriver(root, Width, Height);

        driver.Paint();
        var look = driver.Host.Look;

        await Assert.That(info.Bounds.Y).IsEqualTo(bar.Bounds.Bottom);
        await Assert.That(driver.Frame.Pixel(0, (int)info.Bounds.Bottom - 1)).IsEqualTo(look.Palette.Window.NeutralForeground);
        await Assert.That(driver.Frame.Pixel(0, (int)info.Bounds.Y)).IsEqualTo(driver.Frame.Pixel(Width - 1, (int)info.Bounds.Y));
    }

    /// <summary>Verifies which notices are bands: only those nothing with padding or a frame is around.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Band_IsOnlyOneWithNothingPaddedAroundIt()
    {
        await Assert.That(ElementBars.IsBand(new())).IsFalse();
        await Assert.That(ElementBars.IsBand(In(new Column()))).IsTrue();
        await Assert.That(ElementBars.IsBand(In(new Column { Padding = 0 }))).IsTrue();
        await Assert.That(ElementBars.IsBand(In(new Column { Padding = 1 }))).IsFalse();
        await Assert.That(ElementBars.IsBand(In(new Group()))).IsFalse();
        await Assert.That(ElementBars.IsBand(In(new TabPage()))).IsTrue();
    }

    /// <summary>Puts a notice in a panel.</summary>
    /// <param name="panel">The panel.</param>
    /// <returns>The notice.</returns>
    private static InfoBar In(IPanel panel)
    {
        var info = new InfoBar();
        panel.Add(info);
        return info;
    }
}
