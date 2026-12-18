// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Icons;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that a baked icon is loaded only in the format of its end point, and written into a surface exactly as it was baked.</summary>
public sealed class IconImageTests
{
    /// <summary>The bytes in a pixel of a surface.</summary>
    private const int PixelBytes = 4;

    /// <summary>The colour a mask is drawn in, as 0xAARRGGBB.</summary>
    private const uint Ink = 0x80336699;

    /// <summary>The number to halve a side with, to find the middle of it.</summary>
    private const int Halves = 2;

    /// <summary>The number of the picture in the names of the samples.</summary>
    private const int PictureNumber = 2;

    /// <summary>The shift of alpha in an ARGB colour.</summary>
    private const int AlphaShift = 24;

    /// <summary>The shift of red in an ARGB colour.</summary>
    private const int RedShift = 16;

    /// <summary>The shift of green in an ARGB colour.</summary>
    private const int GreenShift = 8;

    /// <summary>The most a channel holds.</summary>
    private const int Full = byte.MaxValue;

    /// <summary>Verifies that bytes that are not what the end point's loader accepts are refused with the reason, and a good icon is described.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_AcceptsOnlyWhatTheEndPointReads()
    {
        var mask = BakedSamples.Open("mark", BakeTarget.Direct3D12, BakedSamples.SquareMask(BakeTarget.Direct3D12));
        var picture = BakedSamples.Open("art", BakeTarget.Metal, BakedSamples.RedPicture(BakeTarget.Metal));

        await Assert.That(mask.Name).IsEqualTo("mark");
        await Assert.That(mask.IsMask).IsTrue();
        await Assert.That(mask.Target).IsEqualTo(BakeTarget.Direct3D12);
        await Assert.That(mask.Levels.Length).IsEqualTo(BakedSamples.Sizes().Length);
        await Assert.That(mask.HeldBytes).IsEqualTo(BakedLayout.HeaderBytes + (BakedSamples.Sizes().Length * BakedLayout.LevelBytes));
        await Assert.That(picture.IsMask).IsFalse();
        await Assert.That(static () => BakedSamples.Open("wrong", BakeTarget.Vulkan, BakedSamples.SquareMask(BakeTarget.Metal))).Throws<InvalidDataException>();
        await Assert.That(static () => BakedSamples.Open("empty", BakeTarget.Vulkan, [])).Throws<InvalidDataException>();
        await Assert.That(static () => IconImage.Open(string.Empty, BakeTarget.Vulkan, static _ => default, 0)).Throws<ArgumentException>();
        await Assert.That(static () => IconImage.Open("nothing", BakeTarget.Vulkan, null!, 0)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that a mask follows the control's colour and a picture ignores it, so surfaces of a picture are shared between colours.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ColorFor_FollowsOnlyMasks()
    {
        var mask = BakedSamples.Image(true, 1, BakeTarget.Vulkan);
        var picture = BakedSamples.Image(false, PictureNumber, BakeTarget.Vulkan);

        await Assert.That(mask.ColorFor(Ink)).IsEqualTo(Ink);
        await Assert.That(picture.ColorFor(Ink)).IsEqualTo(0U);
    }

    /// <summary>Verifies that the size drawn is the smallest baked size that is big enough, or else the biggest.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LevelFor_TakesTheNextSizeUp()
    {
        var image = BakedSamples.Image(true, 1, BakeTarget.Vulkan);

        await Assert.That(image.LevelFor(1).Size).IsEqualTo(BakedSamples.Small);
        await Assert.That(image.LevelFor(BakedSamples.Small).Size).IsEqualTo(BakedSamples.Small);
        await Assert.That(image.LevelFor(BakedSamples.Small + 1).Size).IsEqualTo(BakedSamples.Medium);
        await Assert.That(image.LevelFor(BakedSamples.Large).Size).IsEqualTo(BakedSamples.Large);
        await Assert.That(image.LevelFor(BakedSamples.Large + 1).Size).IsEqualTo(BakedSamples.Large);
    }

    /// <summary>Verifies that every end point's mask is written as the opacity of the baked rows in the colour given, without the padding of its rows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Write_TintsMasksFromTheBakedRows()
    {
        foreach (var target in new[] { BakeTarget.Vulkan, BakeTarget.Direct3D12, BakeTarget.Metal })
        {
            var image = BakedSamples.Image(true, 1, target);
            var pixels = new byte[BakedSamples.Medium * BakedSamples.Medium * PixelBytes];

            await Assert.That(Write(image, pixels, BakedSamples.Medium, BakedSamples.Medium, Ink)).IsTrue();
            await Assert.That(Middle(pixels, BakedSamples.Medium)).IsEqualTo(Expected(Ink, byte.MaxValue));
            await Assert.That(BitConverter.ToUInt32(pixels, 0)).IsEqualTo(0U);
        }
    }

    /// <summary>Verifies that a picture is copied as it was baked, and that a size that is not baked, a surface of another size, or bytes that changed are refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Write_CopiesPicturesAndRefusesWhatDoesNotFit()
    {
        var image = BakedSamples.Image(false, 1, BakeTarget.Direct3D12);
        var pixels = new byte[BakedSamples.Small * BakedSamples.Small * PixelBytes];
        var wide = new byte[(BakedSamples.Small + 1) * (BakedSamples.Small + 1) * PixelBytes];
        var changing = new[] { BakedSamples.RedPicture(BakeTarget.Vulkan), BakedSamples.SquareMask(BakeTarget.Vulkan) };
        var which = 0;
        var moving = IconImage.Open("moving", BakeTarget.Vulkan, _ => changing[which], 0);
        which = 1;

        await Assert.That(Write(image, pixels, BakedSamples.Small, BakedSamples.Small, 0)).IsTrue();
        await Assert.That(Middle(pixels, BakedSamples.Small)).IsEqualTo(0x80800000U);
        await Assert.That(BitConverter.ToUInt32(pixels, 0)).IsEqualTo(0U);
        await Assert.That(Write(image, pixels, BakedSamples.Small, BakedSamples.Small + 1, 0)).IsFalse();
        await Assert.That(Write(image, wide, BakedSamples.Small + 1, BakedSamples.Small, 0)).IsFalse();
        await Assert.That(Write(moving, pixels, BakedSamples.Small, BakedSamples.Small, 0)).IsFalse();
    }

    /// <summary>Verifies that icons are equal when their pixels are, whatever their names.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Equals_FollowsThePixels()
    {
        var one = BakedSamples.Open("one", BakeTarget.Vulkan, BakedSamples.SquareMask(BakeTarget.Vulkan));
        var same = BakedSamples.Open("same", BakeTarget.Vulkan, BakedSamples.SquareMask(BakeTarget.Vulkan));
        var other = BakedSamples.Open("other", BakeTarget.Vulkan, BakedSamples.RedPicture(BakeTarget.Vulkan));

        await Assert.That(one.Equals(same)).IsTrue();
        await Assert.That(one.Equals((object)same)).IsTrue();
        await Assert.That(one.GetHashCode()).IsEqualTo(same.GetHashCode());
        await Assert.That(one.Equals(other)).IsFalse();
        await Assert.That(one.Equals((object)"one")).IsFalse();
        await Assert.That(one.Equals((IconImage?)null)).IsFalse();
    }

    /// <summary>Fuzzes writing: any baked icon at any size and colour writes the pixels the format describes, and a size that was not baked writes nothing.</summary>
    [Test]
    [Category("Fuzz")]
    public void Write_AnyIconAtAnySizeAndColor_MatchesTheFormat() =>
        Gen.Select(BakedSamples.Images, Gen.Int[1, BakedSamples.Large + 1], Gen.UInt).Sample(
            static (image, size, argb) =>
            {
                var pixels = new byte[size * size * PixelBytes];
                var written = Write(image, pixels, size, size, argb);
                if (written != Array.Exists(BakedSamples.Sizes(), baked => baked == size))
                {
                    throw new InvalidOperationException("A size was written that is not baked, or a baked size was not.");
                }

                if (written && image.IsMask && Middle(pixels, size) != Expected(argb, byte.MaxValue))
                {
                    throw new InvalidOperationException("The middle of a mask is not its colour.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes opening: any bytes, damaged or not, for any end point are accepted or refused with the reason, never a crash.</summary>
    [Test]
    [Category("Fuzz")]
    public void Open_AnyBytes_AreAcceptedOrRefusedWithTheirReason() =>
        Gen.Select(Gen.Byte.Array[0, BakedSamples.Large], Gen.Enum<BakeTarget>(), BakedSamples.Images).Sample(
            static (noise, target, image) =>
            {
                var baked = noise.Length % Halves == 0 ? noise : BakedSamples.SquareMask(target);
                try
                {
                    _ = IconImage.Open("fuzz", target, _ => baked, 0);
                }
                catch (InvalidDataException)
                {
                    // The loader refused the bytes with the reason.
                }

                if (image.Levels.IsEmpty)
                {
                    throw new InvalidOperationException("An icon without sizes was accepted.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Writes an icon into a square surface.</summary>
    /// <param name="image">The icon.</param>
    /// <param name="pixels">The surface's pixels.</param>
    /// <param name="side">The side of the surface.</param>
    /// <param name="size">The size asked for.</param>
    /// <param name="argb">The colour.</param>
    /// <returns><see langword="true"/> when the icon was written.</returns>
    private static bool Write(IconImage image, byte[] pixels, int side, int size, uint argb) => image.Write(new(pixels, side, side, side * PixelBytes), size, argb);

    /// <summary>Reads the pixel in the middle of a surface's pixels.</summary>
    /// <param name="pixels">The pixels.</param>
    /// <param name="size">The side.</param>
    /// <returns>The pixel as 0xAARRGGBB.</returns>
    private static uint Middle(byte[] pixels, int size) => BitConverter.ToUInt32(pixels, ((size / Halves * size) + (size / Halves)) * PixelBytes);

    /// <summary>Works out the pixel a mask of some opacity gives in a colour.</summary>
    /// <param name="argb">The colour.</param>
    /// <param name="opacity">The mask's opacity.</param>
    /// <returns>The premultiplied pixel as 0xAARRGGBB.</returns>
    private static uint Expected(uint argb, byte opacity)
    {
        var alpha = opacity * (int)(argb >> AlphaShift) / Full;
        var red = (int)((argb >> RedShift) & Full) * alpha / Full;
        var green = (int)((argb >> GreenShift) & Full) * alpha / Full;
        return ((uint)alpha << AlphaShift) | ((uint)red << RedShift) | ((uint)green << GreenShift) | (uint)((int)(argb & Full) * alpha / Full);
    }
}
