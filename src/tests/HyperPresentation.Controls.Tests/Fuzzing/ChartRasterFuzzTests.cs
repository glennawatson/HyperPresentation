// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Fuzzes <see cref="ChartRaster.Write"/> and the <see cref="ChartInk"/> it draws, with any series, scale and target.</summary>
public sealed class ChartRasterFuzzTests
{
    /// <summary>The bytes of a pixel.</summary>
    private const int PixelBytes = 4;

    /// <summary>The value the padding starts with.</summary>
    private const byte Untouched = 0xA5;

    /// <summary>The widest or tallest target.</summary>
    private const int MostSide = 30;

    /// <summary>The most bytes a row is padded by.</summary>
    private const int MostPadding = 8;

    /// <summary>The most series in a chart.</summary>
    private const int MostSeries = 3;

    /// <summary>The most values in a series.</summary>
    private const int MostValues = 20;

    /// <summary>The farthest a value is drawn from nothing.</summary>
    private const double Farthest = 1_000;

    /// <summary>Gets the series of a chart.</summary>
    private static Gen<ChartSeries[]> Series { get; } =
        Gen.Double[-Farthest, Farthest].Array[0, MostValues].Select(static values => new ChartSeries("series", values)).Array[0, MostSeries];

    /// <summary>Verifies that a chart of any kind, scale and size stays inside its rows and draws the same pixels twice.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Write_AnyChart_StaysInTheRowsAndRepeats()
    {
        var kinds = Enum.GetValues<ChartKind>();
        var checkedCases = 0;
        using var shapes = new ShapeCache(new CpuSurfaceFactory());
        var look = TestLook.For(shapes);
        Gen.Select(
            Series,
            Gen.Int[0, kinds.Length - 1],
            Gen.Double[-Farthest, Farthest],
            Gen.Double[1, Farthest],
            Gen.Int[1, MostSide],
            Gen.Int[1, MostSide],
            Gen.Int[0, MostPadding],
            Gen.Bool).Sample(
            (series, kind, low, span, width, height, padding, flags) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var ink = new ChartInk(series, kinds[kind], new(low, low + span, span), ChartGeometry.PointCount(series), look, flags, !flags, new());
                var first = Paint(width, height, padding, ink);
                var second = Paint(width, height, padding, ink);
                return first.AsSpan().SequenceEqual(second) && PaddingUntouched(first, width, height, padding)
                    && ink.Series == series && ink.Kind == kinds[kind] && ink.HasGrid == flags && ink.Faded != flags && ink == ink with { };
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that a chart with no series, look or path is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Write_MissingParts_AreRefused() =>
        await Assert.That(static () => ChartRaster.Write(new(new byte[PixelBytes], 1, 1, PixelBytes), default)).Throws<ArgumentNullException>();

    /// <summary>Draws a chart on a new target.</summary>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="padding">The bytes each row is padded by.</param>
    /// <param name="ink">The chart.</param>
    /// <returns>The bytes.</returns>
    private static byte[] Paint(int width, int height, int padding, in ChartInk ink)
    {
        var stride = (width * PixelBytes) + padding;
        var bytes = new byte[stride * height];
        Array.Fill(bytes, Untouched);
        _ = ChartRaster.Write(new(bytes, width, height, stride), ink);
        return bytes;
    }

    /// <summary>Tells whether no row's padding was written.</summary>
    /// <param name="bytes">The target's bytes.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="padding">The bytes each row is padded by.</param>
    /// <returns>Whether the padding is untouched.</returns>
    private static bool PaddingUntouched(byte[] bytes, int width, int height, int padding)
    {
        var stride = (width * PixelBytes) + padding;
        for (var row = 0; row < height; row++)
        {
            for (var at = width * PixelBytes; at < stride; at++)
            {
                if (bytes[(row * stride) + at] != Untouched)
                {
                    return false;
                }
            }
        }

        return true;
    }
}
