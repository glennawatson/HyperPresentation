// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the rounded frame shared by buttons, fields and lists.</summary>
public sealed class FramesTests
{
    /// <summary>The side of the test frame.</summary>
    private const int Side = 64;

    /// <summary>A width wider than any short label needs.</summary>
    private const int Wide = 500;

    /// <summary>Verifies that a framed label is never narrower than the least width, grows with its label, and is one control high.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MeasureLabel_KeepsTheLeastWidthAndTheControlHeight()
    {
        using var frame = new CpuFrame(Side, Side);
        var look = TestLook.For(frame.Shapes);

        var least = Frames.MeasureLabel(look, "Go", Wide);
        var grown = Frames.MeasureLabel(look, "A much longer label than the narrowest", 0);
        var empty = Frames.MeasureLabel(look, string.Empty, 0);

        await Assert.That(least.Width).IsEqualTo(Wide);
        await Assert.That(grown.Width).IsGreaterThan(empty.Width);
        await Assert.That(empty.Width).IsEqualTo(look.Metrics.Padding << 1);
        await Assert.That(least.Height).IsEqualTo(look.Metrics.ControlHeight);
        await Assert.That(static () => Frames.MeasureLabel(null!, "x", 0)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that a framed label fills its frame with the fill colour and draws the label inside.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Labelled_FillsTheFrameAndDrawsTheLabel()
    {
        const uint fill = 0xFF336699;
        using var frame = new CpuFrame(Side, Side);
        var look = TestLook.For(frame.Shapes);
        var box = new LayoutRect(0, 0, Side, Side);
        using (var pass = frame.Backend.BeginFrame())
        {
            Frames.Labelled(pass, look, box, "W", new(fill, fill, 1, 0xFFFFFFFF));
        }

        var pixels = frame.Backend.FramePixels.ToArray();

        await Assert.That(frame.Pixel(Side >> 2, Side >> 2)).IsEqualTo(fill);
        await Assert.That(pixels.Distinct().Count()).IsGreaterThan(1 + 1);
    }
}
