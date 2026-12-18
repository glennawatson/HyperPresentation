// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Layout;
using HyperPresentation.Text;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks text is drawn centred in an area from a string or from a buffer, the same either way.</summary>
public sealed class LabelsTests
{
    /// <summary>The frame's width.</summary>
    private const int Wide = 120;

    /// <summary>The frame's height.</summary>
    private const int Tall = 40;

    /// <summary>The text drawn.</summary>
    private const string Words = "Hello";

    /// <summary>Opaque black, the colour the text is drawn in.</summary>
    private const uint Black = 0xFF000000;

    /// <summary>Verifies that text in a buffer is drawn where and as the same text in a string is, and that no text draws nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Centered_Span_DrawsAsTheStringDoes()
    {
        var bounds = new LayoutRect(0, 0, Wide, Tall);
        var fromString = Drawn(bounds, static (pass, look, area) => Labels.Centered(pass, look, area, Words, Black, look.Body));
        var fromSpan = Drawn(bounds, static (pass, look, area) => Labels.Centered(pass, look, area, Words.AsSpan(), Black, look.Body));
        var empty = Drawn(bounds, static (pass, look, area) => Labels.Centered(pass, look, area, ReadOnlySpan<char>.Empty, Black, look.Body));
        var none = Drawn(bounds, static (pass, look, area) => Labels.Centered(pass, look, area, string.Empty, Black, look.Body));

        await Assert.That(fromSpan).IsEquivalentTo(fromString);
        await Assert.That(Array.Exists(fromString, static value => value != byte.MaxValue)).IsTrue();
        await Assert.That(Array.TrueForAll(empty, static value => value == byte.MaxValue)).IsTrue();
        await Assert.That(none).IsEquivalentTo(empty);
    }

    /// <summary>Verifies that a missing look is refused for either kind of text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Centered_WithoutALook_IsRefused()
    {
        using var frame = new CpuFrame(Wide, Tall);
        using var pass = frame.Backend.BeginFrame();
        var style = new TextStyle(Tall, TextWeight.Normal);
        var bounds = new LayoutRect(0, 0, Wide, Tall);

        await Assert.That(() => Labels.Centered(pass, null!, bounds, Words, Black, style)).Throws<ArgumentNullException>();
        await Assert.That(() => Labels.Centered(pass, null!, bounds, Words.AsSpan(), Black, style)).Throws<ArgumentNullException>();
    }

    /// <summary>Draws into a white frame and gives the frame's bytes.</summary>
    /// <param name="bounds">The area.</param>
    /// <param name="draw">What to draw.</param>
    /// <returns>The frame's pixels.</returns>
    private static byte[] Drawn(in LayoutRect bounds, Action<HyperPresentation.Windowing.Rendering.IFramePass, ControlLook, LayoutRect> draw)
    {
        using var frame = new CpuFrame(Wide, Tall);
        var look = new ControlLook(SoftPalettes.Light, ControlMetrics.Default, frame.Shapes, new BlockTextPainter());
        using (var pass = frame.Backend.BeginFrame())
        {
            pass.Clear(uint.MaxValue);
            draw(pass, look, bounds);
        }

        return [.. frame.Backend.FramePixels];
    }
}
