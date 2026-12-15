// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperCodecs.Imaging;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Checks painting shapes into surface targets of any size and row padding: a clear empties every pixel, a fill of a whole-pixel
/// rectangle paints exactly its pixels in the premultiplied BGRA colour, and neither touches the padding at the end of each row.
/// </summary>
public sealed class RenderTargetShapesFuzzTests
{
    /// <summary>The bytes of one pixel.</summary>
    private const int PixelBytes = 4;

    /// <summary>The largest side of a target.</summary>
    private const int MostSide = 24;

    /// <summary>The most padding bytes at the end of a row.</summary>
    private const int MostPadding = 12;

    /// <summary>A byte every pixel and the padding hold before a test, which a clear or a fill changes only where it should.</summary>
    private const byte Before = 0x5A;

    /// <summary>Gets a target's width, height and row padding.</summary>
    private static Gen<(int Width, int Height, int Padding)> Targets { get; } =
        Gen.Select(Gen.Int[1, MostSide], Gen.Int[1, MostSide], Gen.Int[0, MostPadding]);

    /// <summary>Verifies that clearing any target zeroes every pixel, leaves the row padding alone, and gives its layout.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Clear_AnyTarget_EmptiesThePixelsAndKeepsThePadding()
    {
        var checkedCases = 0;
        Targets.Sample(
            target =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var stride = (target.Width * PixelBytes) + target.Padding;
                var pixels = Enumerable.Repeat(Before, stride * target.Height).ToArray();
                var surface = new RenderTarget(pixels, target.Width, target.Height, stride);
                var layout = RenderTargetShapes.LayoutOf(surface);
                RenderTargetShapes.Clear(surface);
                return layout.Size.Width == target.Width && layout.Size.Height == target.Height && layout.Stride == stride
                    && Holds(pixels, stride, target.Width * PixelBytes, static (_, _) => 0, Before);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>
    /// Verifies that filling a whole-pixel rectangle on a clear target paints its pixels in the colour premultiplied in BGRA order,
    /// leaves every other pixel clear, and leaves the row padding alone, for any rectangle, including ones past the target's edges.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Fill_AnyRectangle_PaintsExactlyItsPixels()
    {
        var checkedCases = 0;
        var rectangles = Gen.Select(Gen.Int[-MostSide, MostSide], Gen.Int[-MostSide, MostSide], Gen.Int[0, MostSide], Gen.Int[0, MostSide]);
        Gen.Select(Targets, rectangles, Gen.UInt).Sample(
            (target, area, argb) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var stride = (target.Width * PixelBytes) + target.Padding;
                var pixels = Enumerable.Repeat(Before, stride * target.Height).ToArray();
                var surface = new RenderTarget(pixels, target.Width, target.Height, stride);
                RenderTargetShapes.Clear(surface);
                var (left, top, width, height) = area;
                var path = new ImagePath().AddRectangle(new(left, top), new(width, height));
                RenderTargetShapes.Fill(surface, path, argb, ImageFillRule.NonZero);
                var colour = PremultipliedColor.FromArgb(argb);
                return Holds(
                    pixels,
                    stride,
                    target.Width * PixelBytes,
                    (x, y) => x >= left && x < left + width && y >= top && y < top + height ? colour : 0,
                    Before);
            },
            iter: FuzzCounts.Iterations,
            print: static fuzz => $"{fuzz.Item1} rectangle {fuzz.Item2} colour {fuzz.Item3:X8}");

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Tells whether every pixel holds the value a model gives it and every padding byte is unchanged.</summary>
    /// <param name="pixels">The target's bytes.</param>
    /// <param name="stride">The bytes per row.</param>
    /// <param name="rowBytes">The bytes of the pixels in a row.</param>
    /// <param name="expected">The pixel expected at each column and row, read as a little endian integer.</param>
    /// <param name="padding">The byte the padding holds.</param>
    /// <returns><see langword="true"/> when the target matches.</returns>
    private static bool Holds(byte[] pixels, int stride, int rowBytes, Func<int, int, uint> expected, byte padding)
    {
        for (var y = 0; y < pixels.Length / stride; y++)
        {
            var row = pixels.AsSpan(y * stride, stride);
            for (var x = 0; x < rowBytes / PixelBytes; x++)
            {
                if (BitConverter.ToUInt32(row.Slice(x * PixelBytes, PixelBytes)) != expected(x, y))
                {
                    return false;
                }
            }

            if (row[rowBytes..].ContainsAnyExcept(padding))
            {
                return false;
            }
        }

        return true;
    }
}
