// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks that a picture is fitted to a square the way the bake promises: its shape kept, centred, each new pixel the average of the old ones.</summary>
public sealed class ResamplerTests
{
    /// <summary>The bytes in a pixel.</summary>
    private const int PixelBytes = 4;

    /// <summary>A side of two pixels.</summary>
    private const int Pair = 2;

    /// <summary>A side of four pixels.</summary>
    private const int Quad = 4;

    /// <summary>The most a side is in a fuzzer.</summary>
    private const int MostSide = 12;

    /// <summary>The brightness of the first pixel in the averaging test.</summary>
    private const byte Dim = 100;

    /// <summary>The brightness of the second pixel in the averaging test.</summary>
    private const byte Bright = 200;

    /// <summary>The average of the two.</summary>
    private const byte Mean = 75;

    /// <summary>Verifies that a picture the size of the square is copied as it is.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Fit_ASquareOfTheSameSize_IsCopied()
    {
        byte[] pixels = [.. Enumerable.Range(0, Pair * Pair * PixelBytes).Select(static value => (byte)value)];

        await Assert.That(Resampler.Fit(new(Pair, Pair, pixels), Pair)).IsEquivalentTo(pixels);
    }

    /// <summary>Verifies that a picture twice the size is averaged into the pixels of the square.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Fit_ABiggerPicture_IsAveraged()
    {
        var pixels = new byte[Pair * Pair * PixelBytes];
        pixels[0] = Dim;
        pixels[PixelBytes] = Bright;

        var fitted = Resampler.Fit(new(Pair, Pair, pixels), 1);

        await Assert.That(fitted[0]).IsEqualTo(Mean);
        await Assert.That(fitted.Length).IsEqualTo(PixelBytes);
    }

    /// <summary>Verifies that a picture that is wider than it is high keeps its shape and sits in the middle, leaving clear pixels above and below.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Fit_AWidePicture_IsCentred()
    {
        var pixels = new byte[Quad * Pair * PixelBytes];
        Array.Fill(pixels, byte.MaxValue);

        var fitted = Resampler.Fit(new(Quad, Pair, pixels), Quad);

        await Assert.That(fitted[0]).IsEqualTo((byte)0);
        await Assert.That(fitted[Quad * PixelBytes]).IsEqualTo(byte.MaxValue);
        await Assert.That(fitted[Pair * Quad * PixelBytes]).IsEqualTo(byte.MaxValue);
        await Assert.That(fitted[(Pair + 1) * Quad * PixelBytes]).IsEqualTo((byte)0);
    }

    /// <summary>Verifies that a picture with no pixels gives a clear square, and a missing picture or a side below one is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Fit_WithoutPixels_GivesAClearSquareAndTheRestIsRefused()
    {
        await Assert.That(Resampler.Fit(new(Pair, Pair, new byte[PixelBytes]), Pair)).IsEquivalentTo(new byte[Pair * Pair * PixelBytes]);
        await Assert.That(static () => Resampler.Fit(null!, Pair)).Throws<ArgumentNullException>();
        await Assert.That(static () => Resampler.Fit(new(1, 1, new byte[PixelBytes]), 0)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Verifies that a buffer too small for the square is refused, as are a missing picture and a side below one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Fit_IntoABufferItCannotUse_IsRefused()
    {
        await Assert.That(static () => Resampler.Fit(new(1, 1, new byte[PixelBytes]), Pair, new byte[PixelBytes])).Throws<ArgumentException>();
        await Assert.That(static () => Resampler.Fit(null!, 1, new byte[PixelBytes])).Throws<ArgumentNullException>();
        await Assert.That(static () => Resampler.Fit(new(1, 1, new byte[PixelBytes]), 0, new byte[PixelBytes])).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Fuzzes fitting into a used buffer: the square is what a new one holds, and the bytes after it are left alone.</summary>
    [Test]
    [Category("Fuzz")]
    public void Fit_IntoAUsedBuffer_ReplacesTheSquareOnly() =>
        Gen.Select(Gen.Int[1, MostSide], Gen.Int[1, MostSide], Gen.Int[1, MostSide], Gen.Byte).Sample(
            static (width, height, side, value) =>
            {
                var pixels = new byte[width * height * PixelBytes];
                Array.Fill(pixels, value);
                var length = side * side * PixelBytes;
                var buffer = new byte[length + PixelBytes];
                Array.Fill(buffer, byte.MaxValue);
                Resampler.Fit(new(width, height, pixels), side, buffer);
                if (!buffer.AsSpan(0, length).SequenceEqual(Resampler.Fit(new(width, height, pixels), side)) || buffer.AsSpan(length).ContainsAnyExcept(byte.MaxValue))
                {
                    throw new InvalidOperationException("The buffer does not hold the square alone.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes fitting: any picture to any side gives a square of that side whose pixels never exceed the brightest of the picture.</summary>
    [Test]
    [Category("Fuzz")]
    public void Fit_AnyPicture_GivesASquareWithinItsRange() =>
        Gen.Select(Gen.Int[1, MostSide], Gen.Int[1, MostSide], Gen.Int[1, MostSide], Gen.Byte).Sample(
            static (width, height, side, value) =>
            {
                var pixels = new byte[width * height * PixelBytes];
                Array.Fill(pixels, value);
                var fitted = Resampler.Fit(new(width, height, pixels), side);
                if (fitted.Length != side * side * PixelBytes || Array.Exists(fitted, pixel => pixel > value))
                {
                    throw new InvalidOperationException("The square is not within the picture's range.");
                }
            },
            iter: FuzzCounts.Iterations);
}
