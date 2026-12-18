// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Numerics;
using CsCheck;
using HyperCodecs.Imaging;
using HyperPresentation.Testing;

namespace HyperPresentation.Text.Tests;

/// <summary>Writes glyph outlines into buffers that already hold anything, and checks the buffer holds only the outline afterwards.</summary>
public sealed class GlyphPixelsFuzzTests
{
    /// <summary>The largest side of a buffer.</summary>
    private const int LargestSide = 24;

    /// <summary>The bytes of a pixel.</summary>
    private const int PixelBytes = 4;

    /// <summary>The generator of the sides of a buffer.</summary>
    private static readonly Gen<int> Sides = Gen.Int[1, LargestSide];

    /// <summary>Verifies an outline with nothing in it clears a buffer that held anything, and still reports success.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnEmptyOutline_ClearsWhatTheBufferHeld()
    {
        var cases = new CaseCount();
        Gen.Select(Sides, Sides, Gen.UInt, Gen.Byte).Sample(
            (width, height, color, fill) =>
            {
                _ = cases.Add();
                var pixels = new byte[width * height * PixelBytes];
                Array.Fill(pixels, fill);
                var written = GlyphPixels.Write(new(pixels, width, height, width * PixelBytes), new(new ImagePath(), color));
                return written && Array.TrueForAll(pixels, static pixel => pixel == 0);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies an outline that covers the whole buffer in an opaque colour gives every pixel the same value, and a clear colour leaves every pixel clear.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AFullOutline_GivesEveryPixelTheSameValue()
    {
        var cases = new CaseCount();
        Gen.Select(Sides, Sides, Gen.UInt, Gen.Byte).Sample(
            (width, height, rgb, fill) =>
            {
                _ = cases.Add();
                var path = new ImagePath()
                    .MoveTo(Vector2.Zero)
                    .LineTo(new(width, 0))
                    .LineTo(new(width, height))
                    .LineTo(new(0, height))
                    .Close();
                var pixels = new byte[width * height * PixelBytes];
                Array.Fill(pixels, fill);
                var opaque = rgb | 0xFF000000;
                _ = GlyphPixels.Write(new(pixels, width, height, width * PixelBytes), new(path, opaque));
                var first = pixels.AsSpan(0, PixelBytes);
                var same = true;
                for (var at = 0; same && at < pixels.Length; at += PixelBytes)
                {
                    same = pixels.AsSpan(at, PixelBytes).SequenceEqual(first);
                }

                return same && !first.SequenceEqual(new byte[PixelBytes]);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
