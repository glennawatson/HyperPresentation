// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Verifies that virtual canvas input, rendering and navigation agree on one scroll state.</summary>
public sealed class CanvasScrollTests
{
    /// <summary>The width and height of the virtual content, in pixels.</summary>
    private const int Extent = 10_000;

    /// <summary>The width and height of the window, in pixels.</summary>
    private const int Side = 300;

    /// <summary>Checks that the renderer and app input see the same viewport, without sizing the canvas to its content.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SetScrollExtent_ReservesBarsWithoutGrowingCanvas()
    {
        var content = new RecordingCanvasContent();
        using var canvas = new Canvas { Content = content };
        using var driver = new ElementDriver(canvas, Side, Side);

        // The vertical bar leaves too little space for content that fit across before.
        canvas.SetScrollExtent(new(Side, Extent));
        driver.Paint();
        _ = driver.MoveTo(canvas);

        var inner = Side - driver.Host.Look.Metrics.ScrollBarWidth;
        var expected = new LayoutRect(0, 0, inner, inner);
        await Assert.That(canvas.Bounds.Width).IsEqualTo(Side);
        await Assert.That(canvas.Bounds.Height).IsEqualTo(Side);
        await Assert.That(canvas.Scroll.Viewport).IsEqualTo(new(inner, inner));
        await Assert.That(content.PaintedBounds).IsEqualTo(expected);
        await Assert.That(content.PaintedClip).IsEqualTo(expected);
        await Assert.That(content.InputBounds).IsEqualTo(expected);
    }

    /// <summary>Checks that programmatic navigation clamps immediately and extent and viewport changes notify once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ScrollTo_ClampsAfterZoomAndResize()
    {
        const int expectedChanges = 5;
        using var canvas = new Canvas();
        var changes = new List<CanvasScrollState>();
        using var watch = canvas.ScrollChanged.SubscribeSafe(changes.Add);
        canvas.SetScrollExtent(new(Extent, Extent));
        using var driver = new ElementDriver(canvas, Side, Side);
        canvas.ScrollTo(Extent, Extent);
        canvas.ScrollTo(Extent, Extent);
        var atEnd = canvas.Scroll;
        canvas.SetScrollExtent(new(Side + 1, Side + 1));
        var zoomed = canvas.Scroll;
        driver.Resize(Side + 1, Side + 1);

        await Assert.That(atEnd.X).IsEqualTo(Extent - atEnd.Viewport.Width);
        await Assert.That(atEnd.Y).IsEqualTo(Extent - atEnd.Viewport.Height);
        await Assert.That(zoomed.X).IsEqualTo(Side + 1 - zoomed.Viewport.Width);
        await Assert.That(zoomed.Y).IsEqualTo(Side + 1 - zoomed.Viewport.Height);
        await Assert.That(canvas.Scroll).IsEqualTo(new(new(Side + 1, Side + 1), new(Side + 1, Side + 1), 0, 0));
        await Assert.That(changes.Count).IsEqualTo(expectedChanges);
        await Assert.That(changes[^1]).IsEqualTo(canvas.Scroll);
    }

    /// <summary>Checks that unhandled wheel and keyboard events move the same offset, while the app can claim an event.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Navigate_WheelAndKeysShareOffset()
    {
        var content = new RecordingCanvasContent { Takes = false };
        using var canvas = new Canvas { Content = content };
        using var driver = new ElementDriver(canvas, Side, Side);
        canvas.SetScrollExtent(new(Extent, Extent));
        _ = driver.MoveTo(canvas);
        _ = driver.Wheel(-1);
        var wheel = canvas.Scroll;
        _ = driver.Wheel(-1, KeyModifiers.Shift);
        var shifted = canvas.Scroll;
        _ = driver.Send(WindowEventKind.Scrolled, -WindowEvent.ScrollNotch, 0, 0, KeyModifiers.None);
        var horizontal = canvas.Scroll;
        driver.Host.Focus(canvas);
        _ = driver.Key(Key.PageDown);
        var page = canvas.Scroll;
        _ = driver.Key(Key.Right);
        var arrow = canvas.Scroll;
        content.Takes = true;
        _ = driver.Key(Key.Home);

        await Assert.That(wheel.Y).IsGreaterThan(0);
        await Assert.That(shifted.X).IsGreaterThan(0);
        await Assert.That(shifted.Y).IsEqualTo(wheel.Y);
        await Assert.That(horizontal.X).IsGreaterThan(shifted.X);
        await Assert.That(page.Y).IsEqualTo(horizontal.Y + page.Viewport.Height);
        await Assert.That(arrow.X).IsGreaterThan(page.X);
        await Assert.That(canvas.Scroll).IsEqualTo(arrow);
    }

    /// <summary>Checks that each bar pages on a track click, captures its thumb and releases outside the canvas.</summary>
    /// <param name="vertical">Whether to exercise the vertical rather than horizontal bar.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Pointer_TrackAndThumbUseTheSameOffset(bool vertical)
    {
        const int trackAcross = Side - 1;
        const int trackAlong = Side >> 1;
        var content = new RecordingCanvasContent();
        using var canvas = new Canvas { Content = content };
        using var driver = new ElementDriver(canvas, Side, Side);
        canvas.SetScrollExtent(new(Extent, Extent));
        driver.ClickAt(vertical ? trackAcross : trackAlong, vertical ? trackAlong : trackAcross);
        var paged = canvas.Scroll;
        canvas.ScrollTo(0, 0);

        _ = driver.Down(vertical ? trackAcross : 1, vertical ? 1 : trackAcross);
        _ = driver.Move(Extent, Extent);
        _ = driver.Up(Extent, Extent);
        var dragged = canvas.Scroll;

        await Assert.That(vertical ? paged.Y : paged.X).IsEqualTo(vertical ? paged.Viewport.Height : paged.Viewport.Width);
        await Assert.That(vertical ? dragged.Y : dragged.X).IsEqualTo(Extent - (vertical ? dragged.Viewport.Height : dragged.Viewport.Width));
        await Assert.That(vertical ? dragged.X : dragged.Y).IsEqualTo(0);
        await Assert.That(content.Handled).IsEqualTo(0);
        await Assert.That(driver.Host.Pressed).IsNull();
    }

    /// <summary>
    /// Checks that a thumb grabbed before the canvas is disabled no longer drags, a press on the track does not drag as the pointer
    /// moves, and a canvas that takes no focus is pressed without focus.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Pointer_ThumbOfADisabledCanvas_StaysPut()
    {
        const int trackAcross = Side - 1;
        var content = new RecordingCanvasContent();
        using var canvas = new Canvas { Content = content, IsFocusable = false };
        using var driver = new ElementDriver(canvas, Side, Side);
        canvas.SetScrollExtent(new(Extent, Extent));

        _ = driver.Down(trackAcross, 1);
        var focused = driver.Host.Focused;
        var grabbed = canvas.BarPress?.ThumbGrab is not null && driver.Host.Pressed == canvas;
        canvas.IsEnabled = false;
        _ = driver.Move(Extent, Extent);
        var scroll = canvas.Scroll;
        _ = driver.Up(Extent, Extent);
        canvas.IsEnabled = true;
        _ = driver.Down(trackAcross, Side >> 1);
        var paged = canvas.Scroll;
        _ = driver.Move(trackAcross, Side - 1);
        var afterTrackMove = canvas.Scroll;
        _ = driver.Up(trackAcross, Side - 1);

        await Assert.That(afterTrackMove).IsEqualTo(paged);
        await Assert.That(grabbed).IsTrue();
        await Assert.That(focused).IsNull();
        await Assert.That(scroll.Y).IsEqualTo(0);
    }

    /// <summary>Checks that a canvas with an accessible tree resizes its viewport without a screen reader, and after leaving its window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Resize_WithAnAccessibleTreeButNoReader_KeepsTheViewport()
    {
        using var canvas = new Canvas { AccessibleContent = new RecordingAccessibleCanvas() };
        using var root = new Column();
        root.Add(canvas);
        using var driver = new ElementDriver(root, Side, Side);
        canvas.SetScrollExtent(new(Extent, Extent));
        var attached = canvas.Scroll.Viewport;
        _ = root.Remove(canvas);
        canvas.SetScrollExtent(default);

        await Assert.That(attached.Width).IsLessThan(canvas.Bounds.Width);
        await Assert.That(canvas.Scroll.Viewport).IsEqualTo(new(canvas.Bounds.Width, canvas.Bounds.Height));
    }

    /// <summary>Checks that invalid ranges cannot poison the viewport or offsets.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SetScrollExtent_RejectsNonFiniteOrNegativeDimensions()
    {
        using var canvas = new Canvas();
        await Assert.That(() => canvas.SetScrollExtent(new(double.NaN, 0))).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => canvas.SetScrollExtent(new(0, double.PositiveInfinity))).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => canvas.SetScrollExtent(new(0, -1))).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => canvas.ScrollTo(double.NaN, 0)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(canvas.Scroll).IsEqualTo(default(CanvasScrollState));
    }
}
