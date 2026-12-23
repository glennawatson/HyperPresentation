// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;

namespace HyperPresentation.Automation.Tests;

/// <summary>Checks that a frame of premultiplied BGRA pixels is copied as plain RGBA.</summary>
public sealed class UiPicturesTests
{
    /// <summary>The bytes of one pixel.</summary>
    private const int PixelBytes = 4;

    /// <summary>The place of the green byte in a pixel.</summary>
    private const int Green = 1;

    /// <summary>The place of the red byte in a BGRA pixel, and of the blue byte in an RGBA one.</summary>
    private const int Far = 2;

    /// <summary>The place of the alpha byte in a pixel.</summary>
    private const int Alpha = 3;

    /// <summary>A dark colour.</summary>
    private const byte Dark = 10;

    /// <summary>A colour between dark and light.</summary>
    private const byte Middle = 20;

    /// <summary>A light colour.</summary>
    private const byte Light = 30;

    /// <summary>Half of full alpha.</summary>
    private const byte Half = 128;

    /// <summary>A quarter of full alpha.</summary>
    private const byte Quarter = 64;

    /// <summary>The most bytes a fuzzed frame has.</summary>
    private const int MostBytes = 64;

    /// <summary>Verifies that an opaque pixel swaps red and blue, a clear one is black, and a faint one has its alpha taken out.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ToRgba_SwapsRedAndBlueAndTakesOutAlpha()
    {
        byte[] frame = [Dark, Middle, Light, byte.MaxValue, Light, Light, Light, 0, 0, Quarter, Half, Half, Dark, Dark];
        byte[] expected = [Light, Middle, Dark, byte.MaxValue, 0, 0, 0, 0, byte.MaxValue, Half, 0, Half];

        var rgba = UiPictures.ToRgba(frame);

        await Assert.That(rgba).IsEquivalentTo(expected);
    }

    /// <summary>Verifies that a colour brighter than its alpha allows is kept within a byte.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Plain_KeepsWithinAByte()
    {
        await Assert.That(UiPictures.Plain(byte.MaxValue, 1)).IsEqualTo(byte.MaxValue);
        await Assert.That(UiPictures.Plain(Half, byte.MaxValue)).IsEqualTo(Half);
        await Assert.That(UiPictures.Plain(Half, 0)).IsEqualTo((byte)0);
    }

    /// <summary>Fuzzes frames of any bytes: the copy has every whole pixel, keeps each alpha, and keeps an opaque pixel's colours.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyFrame_KeepsItsPixelsAndAlpha() =>
        Gen.Byte.Array[0, MostBytes].Sample(
            static frame =>
            {
                var rgba = UiPictures.ToRgba(frame);
                if (rgba.Length != frame.Length / PixelBytes * PixelBytes)
                {
                    return false;
                }

                for (var i = 0; i < rgba.Length; i += PixelBytes)
                {
                    var alpha = frame[i + Alpha];
                    var opaqueKept = alpha != byte.MaxValue || (rgba[i] == frame[i + Far] && rgba[i + Green] == frame[i + Green] && rgba[i + Far] == frame[i]);
                    if (rgba[i + Alpha] != alpha || !opaqueKept)
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);
}
