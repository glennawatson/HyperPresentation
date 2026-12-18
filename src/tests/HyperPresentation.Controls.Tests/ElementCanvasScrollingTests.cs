// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the canvas scroll bars' pointer handling at the edges: an unusable canvas, a missing track and a press before the thumb.</summary>
public sealed class ElementCanvasScrollingTests
{
    /// <summary>The width and height of the virtual content, in pixels.</summary>
    private const int Extent = 10_000;

    /// <summary>The width and height of the window, in pixels.</summary>
    private const int Side = 300;

    /// <summary>Verifies that a canvas that cannot take input still holds a bar press it owns, without moving, and ignores movement otherwise.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OfferPointer_WhenUnusable_HoldsOnlyItsOwnBarPress()
    {
        using var canvas = new Canvas();
        using var driver = new ElementDriver(canvas, Side, Side);
        canvas.SetScrollExtent(new(Extent, Extent));
        var moved = new WindowEvent(WindowEventKind.PointerMoved, Side - 1, Side >> 1, 0, 0);
        driver.Host.Pressed = canvas;
        canvas.BarPress = new(Orientation.Vertical, 0);

        var held = ElementCanvasScrolling.OfferPointer(driver.Host, canvas, moved, false);
        var releasedOwn = ElementCanvasScrolling.OfferPointer(driver.Host, canvas, moved with { Kind = WindowEventKind.PointerUp }, false);
        canvas.BarPress = null;
        var unpressed = ElementCanvasScrolling.OfferPointer(driver.Host, canvas, moved, false);
        driver.Host.Pressed = null;
        var elsewhere = ElementCanvasScrolling.OfferPointer(driver.Host, canvas, moved, false);
        var pressed = ElementCanvasScrolling.OfferPointer(driver.Host, canvas, moved with { Kind = WindowEventKind.PointerDown }, false);
        var released = ElementCanvasScrolling.OfferPointer(driver.Host, canvas, moved with { Kind = WindowEventKind.PointerUp }, false);

        await Assert.That(held).IsTrue();
        await Assert.That(releasedOwn).IsTrue();
        await Assert.That(unpressed).IsFalse();
        await Assert.That(elsewhere).IsFalse();
        await Assert.That(pressed).IsFalse();
        await Assert.That(released).IsFalse();
        await Assert.That(canvas.Scroll.Y).IsEqualTo(0);
    }

    /// <summary>Verifies that a thumb drag on a canvas with no room for a track leaves the offset alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Drag_WithoutATrack_DoesNotScroll()
    {
        using var canvas = new Canvas();
        using var driver = new ElementDriver(canvas, Side, Side);
        canvas.ElementState.Bounds = default;
        canvas.SetScrollExtent(new(Extent, Extent));
        driver.Host.Pressed = canvas;
        canvas.BarPress = new(Orientation.Vertical, 0);

        var held = ElementCanvasScrolling.OfferPointer(driver.Host, canvas, new(WindowEventKind.PointerMoved, 0, Side, 0, 0), true);

        await Assert.That(held).IsTrue();
        await Assert.That(canvas.Scroll.Y).IsEqualTo(0);
    }

    /// <summary>Verifies that a bar whose content fits has no thumb.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Thumb_WhenContentFits_IsEmpty()
    {
        using var canvas = new Canvas();
        using var driver = new ElementDriver(canvas, Side, Side);

        var thumb = new CanvasScrollBar(new(0, 0, Side, Side), Orientation.Vertical, Side, Side, 0).Thumb(driver.Host.Look);

        await Assert.That(thumb).IsEqualTo(default(LayoutRect));
    }

    /// <summary>Verifies that pressing the track before the thumb pages back by one viewport.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Press_OnTheTrackBeforeTheThumb_PagesBack()
    {
        using var canvas = new Canvas();
        using var driver = new ElementDriver(canvas, Side, Side);
        canvas.SetScrollExtent(new(Extent, Extent));
        canvas.ScrollTo(0, Extent);
        var end = canvas.Scroll.Y;

        driver.ClickAt(Side - 1, 1);

        await Assert.That(canvas.Scroll.Y).IsEqualTo(end - canvas.Scroll.Viewport.Height);
    }

    /// <summary>Verifies that an extent or position that is not a number, or is endless, is never stored.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ResizeAndMoveTo_NotFiniteNumbers_AreNotStored()
    {
        using var canvas = new Canvas();
        using var driver = new ElementDriver(canvas, Side, Side);
        _ = ElementCanvasScrolling.Resize(canvas, new(double.NaN, double.PositiveInfinity));
        var none = canvas.Scroll.Extent;
        _ = ElementCanvasScrolling.Resize(canvas, new(Extent, Extent));
        _ = ElementCanvasScrolling.MoveTo(canvas, Side, Side);
        _ = ElementCanvasScrolling.MoveTo(canvas, double.NaN, double.NaN);
        var held = canvas.Scroll;
        _ = ElementCanvasScrolling.MoveTo(canvas, double.PositiveInfinity, double.NegativeInfinity);

        using (Assert.Multiple())
        {
            await Assert.That(none).IsEqualTo(default);
            await Assert.That(held.X).IsEqualTo(Side);
            await Assert.That(held.Y).IsEqualTo(Side);
            await Assert.That(canvas.Scroll.X).IsEqualTo(Extent - canvas.Scroll.Viewport.Width);
            await Assert.That(canvas.Scroll.Y).IsEqualTo(0);
        }
    }

    /// <summary>Verifies that the bars draw hovered and held, and with a press that belongs to no bar.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Draw_ShowsHoveredAndHeldBars()
    {
        using var canvas = new Canvas();
        using var driver = new ElementDriver(canvas, Side, Side);
        canvas.SetScrollExtent(new(Extent, Extent));
        driver.Paint();
        byte[] plain = [.. driver.Frame.Backend.FramePixels];
        driver.Host.Hovered = canvas;
        driver.Host.PointerAt = new(Side - 1, 1, 0, 0);
        driver.Host.Pressed = canvas;
        driver.Paint();
        byte[] hovered = [.. driver.Frame.Backend.FramePixels];
        canvas.BarPress = new(Orientation.Vertical, null);
        driver.Paint();

        await Assert.That(hovered).IsNotEquivalentTo(plain);
        await Assert.That(driver.Frame.Backend.FramePixels.ToArray()).IsNotEquivalentTo(hovered);
    }
}
