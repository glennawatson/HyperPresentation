// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Rendering;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the pixels of the colour chooser's square, hue bar and alpha bar.</summary>
public sealed class ColorRastersTests
{
    /// <summary>The width of the surfaces.</summary>
    private const int Width = 9;

    /// <summary>The height of the surfaces.</summary>
    private const int Height = 5;

    /// <summary>The bytes of a pixel.</summary>
    private const int PixelBytes = 4;

    /// <summary>The bytes added to each row so the stride is wider than the pixels.</summary>
    private const int RowPadding = 8;

    /// <summary>The number of halves in a whole.</summary>
    private const int Halves = 2;

    /// <summary>The row in the middle of a surface.</summary>
    private const int MiddleRow = Height / Halves;

    /// <summary>The column in the middle of a surface.</summary>
    private const int MiddleColumn = Width / Halves;

    /// <summary>The pixels of a surface a wider stride gives.</summary>
    private const int PaddedStride = (Width * PixelBytes) + RowPadding;

    /// <summary>The hue of the square the tests draw.</summary>
    private const float Hue = 120;

    /// <summary>The padding byte that the bars must leave alone.</summary>
    private const byte Padding = 0xAB;

    /// <summary>The colour the alpha bar fades in, as RGB.</summary>
    private const uint Orange = 0x00FF8000;

    /// <summary>Verifies the square is white at the top left, the hue at the top right, and black along the bottom.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Square_Corners_AreWhiteTheHueAndBlack()
    {
        var pixels = Fill(static target => ColorRasters.Square(target, Hue));

        using (Assert.Multiple())
        {
            await Assert.That(pixels[0]).IsEqualTo(0xFFFFFFFFU);
            await Assert.That(pixels[Width - 1]).IsEqualTo(0xFF00FF00U);
            await Assert.That(pixels[(Height - 1) * Width]).IsEqualTo(0xFF000000U);
            await Assert.That(pixels[(Height * Width) - 1]).IsEqualTo(0xFF000000U);
        }
    }

    /// <summary>Verifies the square gets darker going down and paler going left.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Square_GoesDarkerDownAndPalerLeft()
    {
        var pixels = Fill(static target => ColorRasters.Square(target, 0));

        using (Assert.Multiple())
        {
            await Assert.That(Green(pixels[MiddleRow * Width])).IsGreaterThan(Green(pixels[(Height - 1) * Width]));
            await Assert.That(Green(pixels[0])).IsGreaterThan(Green(pixels[MiddleRow * Width]));
            await Assert.That(Green(pixels[MiddleColumn])).IsLessThan(Green(pixels[0]));
        }
    }

    /// <summary>Verifies a surface one pixel across and down still fills, with white.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Square_OnePixel_IsWhite()
    {
        var pixels = new uint[1];
        ColorRasters.Square(new(MemoryMarshal.AsBytes(pixels.AsSpan()), 1, 1, PixelBytes), 0);

        await Assert.That(pixels[0]).IsEqualTo(0xFFFFFFFFU);
    }

    /// <summary>Verifies the hue bar runs from red round to red, and every row is the same.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HueBar_RunsRoundFromRedToRed_TheSameDownEveryRow()
    {
        var pixels = Fill(ColorRasters.HueBar);

        using (Assert.Multiple())
        {
            await Assert.That(pixels[0]).IsEqualTo(0xFFFF0000U);
            await Assert.That(pixels[Width - 1]).IsEqualTo(0xFFFF0000U);
            await Assert.That(pixels[MiddleColumn]).IsEqualTo(0xFF00FFFFU);
            await Assert.That(pixels[((Height - 1) * Width) + 1]).IsEqualTo(pixels[1]);
        }
    }

    /// <summary>Verifies the alpha bar fades from clear to the solid colour, premultiplied, and every row is the same.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AlphaBar_FadesFromClearToSolid_TheSameDownEveryRow()
    {
        var pixels = Fill(static target => ColorRasters.AlphaBar(target, Orange));

        using (Assert.Multiple())
        {
            await Assert.That(pixels[0]).IsEqualTo(0U);
            await Assert.That(pixels[Width - 1]).IsEqualTo(0xFFFF8000U);
            await Assert.That(pixels[((Height - 1) * Width) + Width - 1]).IsEqualTo(0xFFFF8000U);
            await Assert.That(pixels[MiddleColumn] >> 24).IsEqualTo(0x80U);
            await Assert.That(Green(pixels[MiddleColumn])).IsLessThanOrEqualTo(pixels[MiddleColumn] >> 24);
        }
    }

    /// <summary>Verifies the bars fill only the pixels of a row, leaving the padding of a wider stride alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Bars_WiderStride_LeaveThePaddingAlone()
    {
        var bytes = new byte[PaddedStride * Height];
        Array.Fill(bytes, Padding);
        ColorRasters.HueBar(new(bytes, Width, Height, PaddedStride));

        using (Assert.Multiple())
        {
            await Assert.That(bytes[Width * PixelBytes]).IsEqualTo(Padding);
            await Assert.That(bytes[(PaddedStride * (Height - 1)) + (Width * PixelBytes)]).IsEqualTo(Padding);
            await Assert.That(bytes[(PaddedStride * (Height - 1)) + Halves]).IsEqualTo((byte)0xFF);
        }
    }

    /// <summary>Verifies a hue bar one pixel across still fills.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HueBar_OnePixelAcross_IsRed()
    {
        var pixels = new uint[Halves];
        ColorRasters.HueBar(new(MemoryMarshal.AsBytes(pixels.AsSpan()), 1, Halves, PixelBytes));

        using (Assert.Multiple())
        {
            await Assert.That(pixels[0]).IsEqualTo(0xFFFF0000U);
            await Assert.That(pixels[1]).IsEqualTo(0xFFFF0000U);
        }
    }

    /// <summary>Fills a surface of the test's size and reads its pixels.</summary>
    /// <param name="fill">Fills the surface.</param>
    /// <returns>The pixels as 0xAARRGGBB, row by row.</returns>
    private static uint[] Fill(Action<RenderTarget> fill)
    {
        var pixels = new uint[Width * Height];
        fill(new(MemoryMarshal.AsBytes(pixels.AsSpan()), Width, Height, Width * PixelBytes));
        return pixels;
    }

    /// <summary>Gets a pixel's green channel.</summary>
    /// <param name="pixel">The pixel.</param>
    /// <returns>The channel.</returns>
    private static uint Green(uint pixel) => (pixel >> 8) & 0xFF;
}
