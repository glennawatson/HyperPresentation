// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the scroll bar contrast option through a real canvas frame.</summary>
public sealed class ScrollBarStyleTests
{
    /// <summary>The contrasting thumb color.</summary>
    private const uint Thumb = 0xFF00FFFF;

    /// <summary>The contrasting track color.</summary>
    private const uint Track = 0xFF14001E;

    /// <summary>The canvas side in pixels.</summary>
    private const int Side = 200;

    /// <summary>The virtual content size in each direction.</summary>
    private const int Extent = 1_000;

    /// <summary>Checks that both tracks and both thumbs use the configured colors with no pointer over them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Canvas_PaintsBothContrastingBarsAtRest()
    {
        const int trackAt = Side >> 1;
        using var canvas = new Canvas();
        using var driver = new ElementDriver(canvas, Side, Side);
        canvas.SetScrollExtent(new(Extent, Extent));
        driver.Host.Look = driver.Host.Look with { ScrollBars = new(true, Track, Thumb) };
        driver.Paint();
        var look = driver.Host.Look;
        var down = CanvasScrollBar.From(canvas, Orientation.Vertical);
        var across = CanvasScrollBar.From(canvas, Orientation.Horizontal);
        var column = (int)down.Bounds.X + (look.Metrics.ScrollBarWidth >> 1);
        var row = (int)across.Bounds.Y + (look.Metrics.ScrollBarWidth >> 1);

        await Assert.That(driver.Frame.Pixel(column, (int)down.Thumb(look).Height >> 1)).IsEqualTo(Thumb);
        await Assert.That(driver.Frame.Pixel((int)across.Thumb(look).Width >> 1, row)).IsEqualTo(Thumb);
        await Assert.That(driver.Frame.Pixel(column, trackAt)).IsEqualTo(Track);
        await Assert.That(driver.Frame.Pixel(trackAt, row)).IsEqualTo(Track);
    }
}
