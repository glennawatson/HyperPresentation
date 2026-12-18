// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks that every vector path of a tone gives the plain one-pixel-at-a-time result, for any paper, ink and pixels.</summary>
public sealed class SheetToneFuzzTests
{
    /// <summary>The bytes of one pixel.</summary>
    private const int PixelBytes = 4;

    /// <summary>The most pixels in a row, enough for several 256 bit blocks and every tail length.</summary>
    private const int MostPixels = 40;

    /// <summary>The largest 0xRRGGBB colour.</summary>
    private const int MostColor = 0xFFFFFF;

    /// <summary>The opaque alpha byte.</summary>
    private const byte Opaque = 0xFF;

    /// <summary>Gets one opaque pixel: often white, the paper's fast path, otherwise any colour.</summary>
    private static Gen<byte[]> Pixel { get; } = Gen.Frequency(
        (FuzzCounts.Common, Gen.Select(Gen.Byte, Gen.Byte, Gen.Byte, static (b, g, r) => new[] { b, g, r, Opaque })),
        (FuzzCounts.Common, Gen.Const(static () => new[] { Opaque, Opaque, Opaque, Opaque })));

    /// <summary>Gets a row of opaque pixels, sometimes with a few stray bytes after the last whole pixel.</summary>
    private static Gen<byte[]> Row { get; } = Gen.Select(
        Pixel.Array[0, MostPixels],
        Gen.Int[0, PixelBytes - 1],
        static (pixels, stray) => (byte[])[.. pixels.SelectMany(static pixel => pixel), .. new byte[stray]]);

    /// <summary>Verifies that the 256 bit, 128 bit and mixed paths tone every byte exactly as the scalar loop does.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Apply_EveryPath_MatchesTheScalarLoop()
    {
        var checkedRows = 0;
        Gen.Select(Gen.Int[0, MostColor], Gen.Int[0, MostColor], Row).Sample(
            (paper, ink, row) =>
            {
                var tone = new SheetTone((uint)paper, (uint)ink);
                var expected = (byte[])row.Clone();
                tone.Apply(expected, false, false);
                _ = Interlocked.Increment(ref checkedRows);
                return tone.Paper == (uint)paper && tone.Ink == (uint)ink
                    && Matches(tone, row, expected, true, true) && Matches(tone, row, expected, true, false) && Matches(tone, row, expected, false, true);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedRows).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies toning a whole buffer matches toning its rows, and leaves it alone for the plain tone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Apply_WholeBuffer_MatchesItsRows()
    {
        var checkedBuffers = 0;
        Gen.Select(Gen.Bool, Gen.Int[0, MostColor], Gen.Int[0, MostColor], Row).Sample(
            (plain, paper, ink, row) =>
            {
                _ = Interlocked.Increment(ref checkedBuffers);
                var tone = plain ? new SheetTone(MostColor, 0) : new SheetTone((uint)paper, (uint)ink);
                var width = row.Length / PixelBytes;
                if (width == 0)
                {
                    return tone.Equals(tone) && tone.GetHashCode() == tone.Id;
                }

                var whole = (byte[])row.Clone();
                tone.Apply(new RenderTarget(whole, width, 1, row.Length));
                var rows = (byte[])row.Clone();
                tone.Apply(rows.AsSpan(0, width * PixelBytes));
                return whole.AsSpan().SequenceEqual(rows) && tone.GetHashCode() == tone.Id && (!tone.IsIdentity || whole.AsSpan().SequenceEqual(row));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedBuffers).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Tones a copy of a row along one path and compares it with the expected bytes.</summary>
    /// <param name="tone">The tone.</param>
    /// <param name="row">The row before toning.</param>
    /// <param name="expected">The scalar result.</param>
    /// <param name="wide">Whether to use 256 bit vectors.</param>
    /// <param name="narrow">Whether to use 128 bit vectors.</param>
    /// <returns>Whether the bytes match.</returns>
    private static bool Matches(SheetTone tone, byte[] row, byte[] expected, bool wide, bool narrow)
    {
        var actual = (byte[])row.Clone();
        tone.Apply(actual, wide, narrow);
        return actual.AsSpan().SequenceEqual(expected);
    }
}
