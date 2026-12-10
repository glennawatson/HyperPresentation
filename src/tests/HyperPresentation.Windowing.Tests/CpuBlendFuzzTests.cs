// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks that every vector path of the CPU blends gives the plain one-byte-at-a-time result, for any rows.</summary>
public sealed class CpuBlendFuzzTests
{
    /// <summary>The bytes of one pixel.</summary>
    private const int PixelBytes = 4;

    /// <summary>The most pixels in a row, enough for several 256 bit blocks and every tail length.</summary>
    private const int MostPixels = 40;

    /// <summary>The opaque alpha byte.</summary>
    private const byte Opaque = 0xFF;

    /// <summary>The largest weight of a mix.</summary>
    private const int MostWeight = 255;

    /// <summary>Gets one pixel: usually opaque, so whole rows of them are common, otherwise any bytes.</summary>
    private static Gen<byte[]> Pixel { get; } = Gen.Frequency(
        (FuzzCounts.Common, Gen.Select(Gen.Byte, Gen.Byte, Gen.Byte, static (b, g, r) => new[] { b, g, r, Opaque })),
        (FuzzCounts.Rare, Gen.Byte.Array[PixelBytes]));

    /// <summary>Gets a row of whole pixels.</summary>
    private static Gen<byte[]> Row { get; } = Pixel.Array[0, MostPixels].Select(static pixels => pixels.SelectMany(static pixel => pixel).ToArray());

    /// <summary>Verifies that checking a row with and without vectors gives the same answer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsOpaque_EveryPath_MatchesTheScalarLoop()
    {
        var checkedRows = 0;
        Row.Sample(
            row =>
            {
                _ = Interlocked.Increment(ref checkedRows);
                return CpuBlend.IsOpaque(row, true) == CpuBlend.IsOpaque(row, false);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedRows).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that the 256 bit, 128 bit and mixed paths mix every byte exactly as the scalar loop does.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MixRows_EveryPath_MatchesTheScalarLoop()
    {
        var checkedRows = 0;
        var rows = Row.SelectMany(upper => Gen.Byte.Array[upper.Length].Select(lower => (upper, lower)));
        Gen.Select(rows, Gen.Int[0, MostWeight]).Sample(
            (pair, weight) =>
            {
                var expected = new byte[pair.upper.Length];
                CpuBlend.MixRows(expected, pair.upper, pair.lower, (uint)weight, false, false);
                _ = Interlocked.Increment(ref checkedRows);
                return Mixes(pair.upper, pair.lower, (uint)weight, expected, true, true)
                    && Mixes(pair.upper, pair.lower, (uint)weight, expected, true, false)
                    && Mixes(pair.upper, pair.lower, (uint)weight, expected, false, true);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedRows).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Mixes two rows along one path and compares the result with the expected bytes.</summary>
    /// <param name="upper">The upper row.</param>
    /// <param name="lower">The lower row.</param>
    /// <param name="weight">The weight of the lower row.</param>
    /// <param name="expected">The scalar result.</param>
    /// <param name="wide">Whether to use 256 bit vectors.</param>
    /// <param name="narrow">Whether to use 128 bit vectors.</param>
    /// <returns>Whether the bytes match.</returns>
    private static bool Mixes(byte[] upper, byte[] lower, uint weight, byte[] expected, bool wide, bool narrow)
    {
        var actual = new byte[upper.Length];
        CpuBlend.MixRows(actual, upper, lower, weight, wide, narrow);
        return actual.AsSpan().SequenceEqual(expected);
    }
}
