// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;

namespace HyperPresentation.Text.Tests;

/// <summary>
/// Rasterises outlines into masks: any edges, finite or not, into any size and stride, where nothing but a documented refusal escapes
/// and the row padding is never written; a whole-pixel rectangle, which covers exactly the pixels inside it in either winding; and any
/// shape moved by whole pixels, whose mask moves with it.
/// </summary>
public sealed class OutlineRasterizerFuzzTests
{
    /// <summary>The largest mask side.</summary>
    private const int MostSide = 24;

    /// <summary>The most edges in one outline.</summary>
    private const int MostEdges = 12;

    /// <summary>How far outside the mask an ordinary coordinate may land.</summary>
    private const float Margin = 4;

    /// <summary>A coordinate past any signed pixel index, which the rasterizer widens before clipping.</summary>
    private const float PastPixels = 3e9F;

    /// <summary>The value of a padding byte, which the mask never writes.</summary>
    private const byte Untouched = 0xA5;

    /// <summary>The coverage of a fully covered pixel.</summary>
    private const byte Full = 255;

    /// <summary>Gets coordinates: mostly near the mask, sometimes far off or not finite.</summary>
    private static Gen<float> Coordinates { get; } = Gen.Frequency(
        (FuzzCounts.Common, Gen.Float[-Margin, MostSide + Margin]),
        (FuzzCounts.Rare, Gen.OneOf(float.NaN, float.PositiveInfinity, float.NegativeInfinity, float.MaxValue, float.MinValue, PastPixels, -PastPixels)));

    /// <summary>Gets any edges.</summary>
    private static Gen<OutlineEdge[]> Edges { get; } =
        Gen.Select(Coordinates, Coordinates, Coordinates, Coordinates, static (fromX, fromY, toX, toY) => new OutlineEdge(fromX, fromY, toX, toY)).Array[0, MostEdges];

    /// <summary>Verifies that any edges into any mask either fill it, leaving the padding alone, or are refused as documented.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AnyEdges_FillTheMaskOrAreRefused()
    {
        var checkedCases = 0;
        Gen.Select(Edges, Gen.Int[-1, MostSide], Gen.Int[-1, MostSide], Gen.Int[-1, 4], Gen.Int[-2, 2]).Sample(
            (edges, width, height, extra, shortBy) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var stride = width + extra;
                var length = Math.Max(0, ((Math.Max(height, 1) - 1) * stride) + width - shortBy);
                var mask = Enumerable.Repeat(Untouched, length).ToArray();
                try
                {
                    new OutlineRasterizer().WriteMask(edges, width, height, mask, stride);
                }
                catch (ArgumentException)
                {
                    // A size, stride, short mask or edge that is not finite is refused as the method documents.
                    return true;
                }

                return PaddingUntouched(mask, width, height, stride);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a whole-pixel rectangle covers exactly the pixels inside it, wound either way.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WholePixelRectangle_CoversExactlyItsPixels()
    {
        var checkedCases = 0;
        var corners = Gen.Int[0, MostSide];
        Gen.Select(corners, corners, corners, corners, Gen.Bool).Sample(
            (x1, y1, x2, y2, reversed) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var (left, right) = (Math.Min(x1, x2), Math.Max(x1, x2));
                var (top, bottom) = (Math.Min(y1, y2), Math.Max(y1, y2));
                var edges = Rectangle(left, top, right, bottom, reversed);
                var mask = new byte[MostSide * MostSide];
                new OutlineRasterizer().WriteMask(edges, MostSide, MostSide, mask, MostSide);
                for (var y = 0; y < MostSide; y++)
                {
                    for (var x = 0; x < MostSide; x++)
                    {
                        var inside = x >= left && x < right && y >= top && y < bottom;
                        if (mask[(y * MostSide) + x] != (inside ? Full : 0))
                        {
                            return false;
                        }
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that moving any shape by whole pixels moves its mask by the same pixels.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ShapeMovedByWholePixels_MovesItsMask()
    {
        const int half = MostSide / 2;
        var checkedCases = 0;
        var near = Gen.Float[0, half];
        var edges = Gen.Select(near, near, near, near, static (fromX, fromY, toX, toY) => new OutlineEdge(fromX, fromY, toX, toY)).Array[0, MostEdges];
        Gen.Select(edges, Gen.Int[0, half], Gen.Int[0, half]).Sample(
            (shape, dx, dy) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var rasterizer = new OutlineRasterizer();
                var still = new byte[MostSide * MostSide];
                var moved = new byte[MostSide * MostSide];
                rasterizer.WriteMask(shape, MostSide, MostSide, still, MostSide);
                rasterizer.WriteMask([.. shape.Select(edge => new OutlineEdge(edge.FromX + dx, edge.FromY + dy, edge.ToX + dx, edge.ToY + dy))], MostSide, MostSide, moved, MostSide);
                for (var y = 0; y + dy < MostSide; y++)
                {
                    for (var x = 0; x + dx < MostSide; x++)
                    {
                        if (Math.Abs(still[(y * MostSide) + x] - moved[((y + dy) * MostSide) + x + dx]) > 1)
                        {
                            return false;
                        }
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Makes the four edges of a rectangle.</summary>
    /// <param name="left">The left side.</param>
    /// <param name="top">The top side.</param>
    /// <param name="right">The right side.</param>
    /// <param name="bottom">The bottom side.</param>
    /// <param name="reversed">Whether to wind it the other way.</param>
    /// <returns>The edges.</returns>
    private static OutlineEdge[] Rectangle(int left, int top, int right, int bottom, bool reversed)
    {
        OutlineEdge[] edges = [new(left, top, right, top), new(right, top, right, bottom), new(right, bottom, left, bottom), new(left, bottom, left, top)];
        return reversed ? [.. edges.Reverse().Select(static edge => new OutlineEdge(edge.ToX, edge.ToY, edge.FromX, edge.FromY))] : edges;
    }

    /// <summary>Tells whether the bytes between rows, and past the last row, kept their value.</summary>
    /// <param name="mask">The mask.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="stride">The stride.</param>
    /// <returns><see langword="true"/> when they did.</returns>
    private static bool PaddingUntouched(byte[] mask, int width, int height, int stride)
    {
        for (var at = 0; at < mask.Length; at++)
        {
            if (!(at / stride < height && at % stride < width) && mask[at] != Untouched)
            {
                return false;
            }
        }

        return true;
    }
}
