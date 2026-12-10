// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Intrinsics.X86;
using CsCheck;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks that every vector path of the CPU blit's line scaling gives the plain one-pixel-at-a-time result.</summary>
public sealed class CpuBlitFuzzTests
{
    /// <summary>The bytes of one pixel.</summary>
    private const int PixelBytes = 4;

    /// <summary>The most pixels in a source row or a destination line, enough for several gathers and every tail length.</summary>
    private const int MostPixels = 40;

    /// <summary>The shift of a 16.16 position.</summary>
    private const int FixedShift = 16;

    /// <summary>Gets a source row: often one flat colour, as paper is, otherwise any pixels.</summary>
    private static Gen<uint[]> SourceRow { get; } = Gen.Frequency(
        (FuzzCounts.Common, Gen.Select(Gen.UInt, Gen.Int[1, MostPixels], static (pixel, width) => Enumerable.Repeat(pixel, width).ToArray())),
        (FuzzCounts.Common, Gen.UInt.Array[1, MostPixels]));

    /// <summary>Gets a source row with a destination length and a 16.16 start and step inside it.</summary>
    private static Gen<LineCase> Case { get; } =
        from row in SourceRow
        from length in Gen.Int[0, MostPixels]
        from start in Gen.Int[0, (row.Length << FixedShift) - 1]
        from step in Gen.Int[1, row.Length << FixedShift]
        select new LineCase(row, length, start, step);

    /// <summary>Verifies that picking the nearest pixels with and without gathers gives the same line.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SampleLineNearest_EveryPath_MatchesTheScalarLoop()
    {
        var checkedLines = 0;
        Case.Sample(
            line =>
            {
                var expected = new uint[line.Length];
                CpuBlit.SampleLineNearest(expected, line.Row, line.Start, line.Step, false);
                var actual = new uint[line.Length];
                CpuBlit.SampleLineNearest(actual, line.Row, line.Start, line.Step, Avx2.IsSupported);
                _ = Interlocked.Increment(ref checkedLines);
                return actual.AsSpan().SequenceEqual(expected);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedLines).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that stretching a row with gathers, four at a time, or both, gives exactly the line the scalar loop does.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task StretchLine_EveryPath_MatchesTheScalarLoop()
    {
        var checkedLines = 0;
        Case.Sample(
            line =>
            {
                var expected = Stretch(line, false, false);
                _ = Interlocked.Increment(ref checkedLines);
                return Stretch(line, false, true).AsSpan().SequenceEqual(expected)
                    && Stretch(line, Avx2.IsSupported, false).AsSpan().SequenceEqual(expected)
                    && Stretch(line, Avx2.IsSupported, true).AsSpan().SequenceEqual(expected);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedLines).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Stretches a case's row into a new line along one path.</summary>
    /// <param name="line">The case.</param>
    /// <param name="gather">Whether to use AVX2 gathers.</param>
    /// <param name="narrow">Whether to stretch four pixels at a time.</param>
    /// <returns>The line's bytes.</returns>
    private static byte[] Stretch(LineCase line, bool gather, bool narrow)
    {
        var source = MemoryMarshal.AsBytes(line.Row.AsSpan());
        var target = new byte[line.Length * PixelBytes];
        CpuBlit.StretchLine(target, source, new(line.Row.Length, 1, line.Row.Length * PixelBytes), 0, new(line.Start, line.Step), gather, narrow);
        return target;
    }
}
