// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that a menu button draws its glyph before its label.</summary>
public sealed class MenuButtonPainterTests
{
    /// <summary>The frame's width.</summary>
    private const int FrameWidth = 200;

    /// <summary>The frame's height.</summary>
    private const int FrameHeight = 40;

    /// <summary>The button's label.</summary>
    private const string Text = "Open";

    /// <summary>Verifies a glyph changes the pixels at the start of the button, where the label would otherwise begin.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Draw_PutsTheGlyphBeforeTheLabel()
    {
        using var plain = new CpuFrame(FrameWidth, FrameHeight);
        using var marked = new CpuFrame(FrameWidth, FrameHeight);
        var bounds = new LayoutRect(0, 0, FrameWidth, FrameHeight);
        Draw(plain, bounds, GlyphKind.None);
        Draw(marked, bounds, GlyphKind.Check);

        var metrics = TestLook.For(plain.Shapes).Metrics;
        var start = metrics.Padding;
        var end = start + metrics.IconSize;
        var differing = 0;
        for (var y = 0; y < FrameHeight; y++)
        {
            for (var x = start; x < end; x++)
            {
                differing += plain.Pixel(x, y) != marked.Pixel(x, y) ? 1 : 0;
            }
        }

        await Assert.That(differing).IsGreaterThan(0);
    }

    /// <summary>Draws a split menu button into a frame.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="bounds">The button's box.</param>
    /// <param name="glyph">The glyph before the label.</param>
    private static void Draw(CpuFrame frame, in LayoutRect bounds, GlyphKind glyph)
    {
        var look = TestLook.For(frame.Shapes);
        using var pass = frame.Backend.BeginFrame();
        MenuButtonPainter.Draw(pass, look, bounds, glyph, Text, true, ControlState.None);
    }
}
