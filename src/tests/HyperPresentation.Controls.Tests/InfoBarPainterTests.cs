// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Theming;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the colour each kind of notice is tinted with, which banners, toasts and badges share.</summary>
public sealed class InfoBarPainterTests
{
    /// <summary>The frame's side.</summary>
    private const int Side = 32;

    /// <summary>A number that is no kind of notice.</summary>
    private const int NoKind = 99;

    /// <summary>Verifies that each kind of notice is tinted with the scheme's colour for it, and information with the accent.</summary>
    /// <param name="dark">Whether the scheme is dark.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ToneOf_EachKind_IsTheSchemesColour(bool dark)
    {
        using var frame = new CpuFrame(Side, Side);
        var palette = SoftPalettes.For(dark);
        var look = TestLook.For(frame.Shapes) with { Palette = palette };

        using (Assert.Multiple())
        {
            await Assert.That(InfoBarPainter.ToneOf(look, (int)InfoKind.Information)).IsEqualTo(palette.Accent);
            await Assert.That(InfoBarPainter.ToneOf(look, (int)InfoKind.Success)).IsEqualTo(palette.Window.PositiveForeground);
            await Assert.That(InfoBarPainter.ToneOf(look, (int)InfoKind.Warning)).IsEqualTo(palette.Window.NeutralForeground);
            await Assert.That(InfoBarPainter.ToneOf(look, (int)InfoKind.Error)).IsEqualTo(palette.Window.NegativeForeground);
        }
    }

    /// <summary>Verifies that a number that is no kind, however far from the kinds, takes the accent.</summary>
    /// <param name="tone">The number.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(-1)]
    [Arguments(NoKind)]
    [Arguments(int.MaxValue)]
    [Arguments(int.MinValue)]
    public async Task ToneOf_NoKind_IsTheAccent(int tone)
    {
        using var frame = new CpuFrame(Side, Side);
        var look = TestLook.For(frame.Shapes);

        await Assert.That(InfoBarPainter.ToneOf(look, tone)).IsEqualTo(look.Palette.Accent);
    }
}
